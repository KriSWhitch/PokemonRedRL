param(
    [ValidateRange(1, 65535)]
    [int]$Port = 23459,
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string]$LoadedRomPath,
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string]$LoadedStatePath,
    [Parameter(Mandatory = $true)]
    [ValidateNotNullOrEmpty()]
    [string]$PreSceneDescription,
    [ValidateRange(10, 3600)]
    [int]$TimeoutSeconds = 900,
    [ValidateRange(20, 1000)]
    [int]$PollMilliseconds = 100
)

$ErrorActionPreference = 'Stop'
$runtimeRoot = [System.IO.Path]::GetFullPath($PSScriptRoot)
$expectedRomPath = [System.IO.Path]::GetFullPath((Join-Path $runtimeRoot 'roms\pokemon_red.gb'))
$expectedStatePath = [System.IO.Path]::GetFullPath((Join-Path $runtimeRoot 'roms\pokemon_red.ss4'))
$emulatorPath = [System.IO.Path]::GetFullPath((Join-Path $runtimeRoot 'mGBA.exe'))
$romHashExpected = '5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B'
$stateHashExpected = '01EA82B43FF3713BF3B590B20CEFD901D2D856A35B6BB6FDFDA4D73689E231C1'
$emulatorHashExpected = '5A3C98C2984DD04BD0D7C9378CDFAE937AE0D73A196C880BB2EECF3B254AF247'

if ([System.IO.Path]::GetFullPath($LoadedRomPath) -ine $expectedRomPath) {
    throw "LoadedRomPath must be the verified scratch ROM: $expectedRomPath"
}
if ([System.IO.Path]::GetFullPath($LoadedStatePath) -ine $expectedStatePath) {
    throw "LoadedStatePath must be the verified scratch State 4: $expectedStatePath"
}

$config = Get-Content -LiteralPath (Join-Path $runtimeRoot 'config.ini') -Raw
if ($config -notmatch '(?m)^autoload=0\s*$' -or $config -notmatch '(?m)^autosave=0\s*$') {
    throw 'Scratch mGBA config must keep autoload=0 and autosave=0.'
}

$romHash = (Get-FileHash -LiteralPath $expectedRomPath -Algorithm SHA256).Hash
$stateHash = (Get-FileHash -LiteralPath $expectedStatePath -Algorithm SHA256).Hash
$emulatorHash = (Get-FileHash -LiteralPath $emulatorPath -Algorithm SHA256).Hash
if ($romHash -ne $romHashExpected -or $stateHash -ne $stateHashExpected -or $emulatorHash -ne $emulatorHashExpected) {
    throw 'Scratch ROM/State 4/emulator hashes differ from the previously verified copies.'
}
$bridgeHash = (Get-FileHash -LiteralPath (Join-Path $runtimeRoot 'trace.lua') -Algorithm SHA256).Hash

$listeners = @(Get-NetTCPConnection -State Listen -LocalPort $Port -ErrorAction SilentlyContinue)
if ($listeners.Count -ne 1) {
    throw "Expected exactly one listener on port $Port; found $($listeners.Count)."
}
$owner = Get-CimInstance Win32_Process -Filter "ProcessId = $($listeners[0].OwningProcess)"
if (-not $owner -or [System.IO.Path]::GetFullPath($owner.ExecutablePath) -ine $emulatorPath) {
    throw "Port $Port is not owned by the isolated scratch mGBA executable."
}

$outputDirectory = Join-Path $runtimeRoot 'evidence'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$outputPath = Join-Path $outputDirectory ("brock-0-to-1-{0}.jsonl" -f [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssZ'))
$clock = [System.Diagnostics.Stopwatch]::StartNew()
$writer = [System.IO.StreamWriter]::new($outputPath, $false, [System.Text.UTF8Encoding]::new($false))
$writer.AutoFlush = $true
$client = [System.Net.Sockets.TcpClient]::new()
$client.ReceiveTimeout = 2000
$client.SendTimeout = 2000

function Write-Record {
    param([hashtable]$Record)
    $Record.observedAtUtc = [DateTime]::UtcNow.ToString('o')
    $Record.elapsedMs = $clock.ElapsedMilliseconds
    $writer.WriteLine(($Record | ConvertTo-Json -Compress -Depth 8))
}

function Send-TraceCommand {
    param(
        [ValidateSet('ping', 'get_trace')]
        [string]$Command,
        [int]$RequestId
    )
    $request = "$Command,$RequestId"
    $bytes = [System.Text.Encoding]::ASCII.GetBytes("$request`n")
    $stream.Write($bytes, 0, $bytes.Length)
    $line = $reader.ReadLine()
    if ($null -eq $line) {
        throw "Bridge closed while awaiting request $RequestId."
    }
    $responseRequestId = $line.Split(',')[0]
    if ($Command -eq 'ping') {
        if ($line -ne "pong,$RequestId") {
            throw "Response/request mismatch for $request`: $line"
        }
    }
    elseif ($responseRequestId -ne "$RequestId") {
        throw "Response/request mismatch for $request`: $line"
    }
    return $line
}

try {
    $client.Connect('127.0.0.1', $Port)
    $stream = $client.GetStream()
    $reader = [System.IO.StreamReader]::new($stream, [System.Text.Encoding]::ASCII, $false, 1024, $true)

    $ping = Send-TraceCommand -Command 'ping' -RequestId 0

    Write-Record @{
        type = 'capture_header'
        policy = 'read-only; no button commands sent'
        runtimeExecutable = $owner.ExecutablePath
        runtimeProcessId = $owner.ProcessId
        runtimeExecutableSha256 = $emulatorHash
        bridgeScriptSha256 = $bridgeHash
        bridgeHost = '127.0.0.1'
        bridgePort = $Port
        loadedRomPathAttestedByOperator = $expectedRomPath
        loadedStatePathAttestedByOperator = $expectedStatePath
        romSha256 = $romHash
        stateSha256 = $stateHash
        preSceneDescription = $PreSceneDescription
        bridgeHandshake = $ping
        sampleIntervalMs = $PollMilliseconds
    }

    $requestId = [int64]1
    $initialResponse = Send-TraceCommand -Command 'get_trace' -RequestId $requestId
    $initialParts = $initialResponse.Split(',')
    if ($initialParts.Length -ne 10) {
        throw "Unexpected get_trace response shape: $initialResponse"
    }
    if ($initialParts[2] -notmatch '^[0-9A-Fa-f]{2}$' -or
        $initialParts[3] -notmatch '^[0-9A-Fa-f]{2}$' -or
        $initialParts[4] -notmatch '^[0-9A-Fa-f]{2}$') {
        throw "Malformed memory bytes in get_trace response: $initialResponse"
    }
    $initial = @{
        requestId = [int64]$initialParts[0]
        frame = [int64]$initialParts[1]
        badgesHex = $initialParts[2]
        d72aHex = $initialParts[3]
        eventsD755Hex = $initialParts[4]
        beatBrockEvent = [int]$initialParts[5]
        map = [int]$initialParts[6]
        x = [int]$initialParts[7]
        y = [int]$initialParts[8]
        direction = [int]$initialParts[9]
        responseRaw = $initialResponse
    }
    Write-Record (@{ type = 'sample'; command = 'get_trace' } + $initial)

    if ($initial.badgesHex -ne '00' -or $initial.beatBrockEvent -ne 0) {
        throw 'Precondition failed: first sample must show 0 badges and Beat Brock event bit 7 clear.'
    }

    $deadline = [DateTime]::UtcNow.AddSeconds($TimeoutSeconds)
    $transitionSeen = $false
    while ([DateTime]::UtcNow -lt $deadline) {
        $requestId++
        $response = Send-TraceCommand -Command 'get_trace' -RequestId $requestId
        $parts = $response.Split(',')
        if ($parts.Length -ne 10) {
            throw "Unexpected get_trace response shape: $response"
        }
        if ($parts[2] -notmatch '^[0-9A-Fa-f]{2}$' -or
            $parts[3] -notmatch '^[0-9A-Fa-f]{2}$' -or
            $parts[4] -notmatch '^[0-9A-Fa-f]{2}$') {
            throw "Malformed memory bytes in get_trace response: $response"
        }
        $badgeValue = [Convert]::ToInt32($parts[2], 16)
        $eventBit = [int]$parts[5]
        Write-Record @{
            type = 'sample'
            command = 'get_trace'
            requestId = [int64]$parts[0]
            frame = [int64]$parts[1]
            badgesHex = $parts[2]
            d72aHex = $parts[3]
            eventsD755Hex = $parts[4]
            beatBrockEvent = $eventBit
            map = [int]$parts[6]
            x = [int]$parts[7]
            y = [int]$parts[8]
            direction = [int]$parts[9]
            responseRaw = $response
        }

        if ($badgeValue -gt 1) {
            throw "Unexpected badge byte $($parts[2]); expected the first single 0-to-1 transition."
        }
        if ($badgeValue -eq 1 -and $eventBit -eq 1) {
            $transitionSeen = $true
            Write-Record @{
                type = 'transition_observed'
                requestId = [int64]$parts[0]
                frame = [int64]$parts[1]
                badgesHex = $parts[2]
                d72aHex = $parts[3]
                eventsD755Hex = $parts[4]
                beatBrockEvent = $eventBit
                responseRaw = $response
            }
            break
        }
        Start-Sleep -Milliseconds $PollMilliseconds
    }

    if (-not $transitionSeen) {
        throw "Timed out after $TimeoutSeconds seconds without observing badges=01 and Beat Brock event=1. Partial log: $outputPath"
    }

    Write-Host "Transition captured. Leave the emulator on the award/summary screen while entering its visible text below."
    $postScene = Read-Host 'Observed post-transition scene'
    Write-Record @{ type = 'operator_scene_note'; postSceneDescription = $postScene }
    Write-Host "Read-only capture saved to $outputPath"
}
finally {
    if ($reader) { $reader.Dispose() }
    if ($client) { $client.Dispose() }
    if ($writer) { $writer.Dispose() }
}
