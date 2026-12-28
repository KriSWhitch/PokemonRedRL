param(
    [ValidateRange(1, 65535)]
    [int]$Port = 23459,
    [int]$RequestId = 1,
    [ValidateRange(250, 10000)]
    [int]$TimeoutMilliseconds = 2500
)

$ErrorActionPreference = 'Stop'
$runtimeRoot = [System.IO.Path]::GetFullPath($PSScriptRoot)
$expectedExecutable = [System.IO.Path]::GetFullPath((Join-Path $runtimeRoot 'mGBA.exe'))
$expectedRom = [System.IO.Path]::GetFullPath((Join-Path $runtimeRoot 'roms\pokemon_red.gb'))
$expectedState = [System.IO.Path]::GetFullPath((Join-Path $runtimeRoot 'roms\pokemon_red.ss4'))
$expectedExecutableHash = '5A3C98C2984DD04BD0D7C9378CDFAE937AE0D73A196C880BB2EECF3B254AF247'
$expectedRomHash = '5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B'
$expectedStateHash = '01EA82B43FF3713BF3B590B20CEFD901D2D856A35B6BB6FDFDA4D73689E231C1'

$config = Get-Content -LiteralPath (Join-Path $runtimeRoot 'config.ini') -Raw
if ($config -notmatch '(?m)^autoload=0\s*$' -or $config -notmatch '(?m)^autosave=0\s*$') {
    throw 'Scratch mGBA config must keep autoload=0 and autosave=0.'
}

$exeHash = (Get-FileHash -LiteralPath $expectedExecutable -Algorithm SHA256).Hash
$romHash = (Get-FileHash -LiteralPath $expectedRom -Algorithm SHA256).Hash
$stateHash = (Get-FileHash -LiteralPath $expectedState -Algorithm SHA256).Hash
$bridgeScriptHash = (Get-FileHash -LiteralPath (Join-Path $runtimeRoot 'trace.lua') -Algorithm SHA256).Hash
if ($exeHash -ne $expectedExecutableHash -or $romHash -ne $expectedRomHash -or $stateHash -ne $expectedStateHash) {
    throw 'Scratch executable, ROM, or State 4 hash does not match the pinned copy.'
}

$listeners = @(Get-NetTCPConnection -State Listen -LocalAddress '127.0.0.1' -LocalPort $Port -ErrorAction SilentlyContinue)
if ($listeners.Count -ne 1) {
    throw "Expected exactly one IPv4 loopback listener on $Port; found $($listeners.Count)."
}
$listener = $listeners[0]
$owner = Get-CimInstance Win32_Process -Filter "ProcessId = $($listener.OwningProcess)"
if (-not $owner -or [System.IO.Path]::GetFullPath($owner.ExecutablePath) -ine $expectedExecutable) {
    throw 'Listener owner executable path is not the pinned isolated mGBA executable.'
}
$ownerHash = (Get-FileHash -LiteralPath $owner.ExecutablePath -Algorithm SHA256).Hash
if ($ownerHash -ne $expectedExecutableHash) {
    throw 'Listener owner executable hash is not the pinned isolated mGBA executable.'
}
$otherOwners = @(Get-CimInstance Win32_Process | Where-Object {
    $_.ExecutablePath -and [System.IO.Path]::GetFullPath($_.ExecutablePath) -ieq $expectedExecutable
})
if (@($otherOwners | Where-Object { $_.ProcessId -eq $owner.ProcessId }).Count -ne 1) {
    throw 'Listener PID could not be matched uniquely to the pinned mGBA process.'
}
$existingClients = @(Get-NetTCPConnection -State Established -LocalAddress '127.0.0.1' -LocalPort $Port -ErrorAction SilentlyContinue)
if ($existingClients.Count -ne 0) {
    throw 'The read-only bridge already has an established client; refusing a competing request.'
}

$request = "get_trace,$RequestId"
$client = [System.Net.Sockets.TcpClient]::new()
$client.SendTimeout = $TimeoutMilliseconds
$client.ReceiveTimeout = $TimeoutMilliseconds
$response = $null
$connectWait = $null
$requestSent = $false
$clock = [System.Diagnostics.Stopwatch]::StartNew()

try {
    $connectWait = $client.BeginConnect('127.0.0.1', $Port, $null, $null)
    if (-not $connectWait.AsyncWaitHandle.WaitOne($TimeoutMilliseconds)) {
        throw "Single connection attempt timed out after $TimeoutMilliseconds ms."
    }
    $client.EndConnect($connectWait)
    $stream = $client.GetStream()
    $stream.ReadTimeout = $TimeoutMilliseconds
    $stream.WriteTimeout = $TimeoutMilliseconds
    $reader = [System.IO.StreamReader]::new($stream, [System.Text.Encoding]::ASCII, $false, 1024, $true)
    $bytes = [System.Text.Encoding]::ASCII.GetBytes("$request`n")
    $requestSent = $true
    $stream.Write($bytes, 0, $bytes.Length)
    $response = $reader.ReadLine()
}
finally {
    if ($reader) { $reader.Dispose() }
    if ($client) { $client.Dispose() }
    if ($connectWait) { $connectWait.AsyncWaitHandle.Dispose() }
    $clock.Stop()
}

$fields = if ($null -ne $response) { $response.Split(',') } else { @() }
$valid = $fields.Count -eq 10 -and $fields[0] -ceq "$RequestId" -and
    $fields[2] -match '^[0-9A-Fa-f]{2}$' -and
    $fields[3] -match '^[0-9A-Fa-f]{2}$' -and
    $fields[4] -match '^[0-9A-Fa-f]{2}$' -and
    $fields[1] -match '^\d+$' -and $fields[5] -match '^[01]$' -and
    $fields[6] -match '^\d+$' -and $fields[7] -match '^\d+$' -and
    $fields[8] -match '^\d+$' -and $fields[9] -match '^\d+$'

$record = [ordered]@{
    kind = 'user_attested_state4_endpoint_diagnostic'
    capturedAtUtc = [DateTime]::UtcNow.ToString('o')
    bridgeHost = $listener.LocalAddress
    bridgePort = $listener.LocalPort
    listenerPid = $listener.OwningProcess
    listenerExecutablePath = $owner.ExecutablePath
    listenerExecutableSha256 = $ownerHash
    expectedExecutableSha256 = $expectedExecutableHash
    bridgeScriptSha256OnDisk = $bridgeScriptHash
    romSha256OnDisk = $romHash
    state4Sha256OnDisk = $stateHash
    configAutoload = 0
    configAutosave = 0
    loadedStateLabel = 'State 4 (user-reported; loaded file identity not independently observable)'
    request = $request
    requestSent = $requestSent
    requestCount = [int]($requestSent)
    elapsedMilliseconds = $clock.ElapsedMilliseconds
    rawResponse = $response
    responseValidAndCorrelated = [bool]$valid
    responseFields = $fields
}
if ($valid) {
    $record.frame = [int64]$fields[1]
    $record.d356 = $fields[2]
    $record.d72a = $fields[3]
    $record.d755 = $fields[4]
    $record.brockEventBit = [int]$fields[5]
    $record.map = [int]$fields[6]
    $record.x = [int]$fields[7]
    $record.y = [int]$fields[8]
    $record.direction = [int]$fields[9]
}

$outputDirectory = Join-Path $runtimeRoot 'evidence'
New-Item -ItemType Directory -Force -Path $outputDirectory | Out-Null
$outputPath = Join-Path $outputDirectory ("state4-endpoint-once-{0}.json" -f [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ'))
$json = $record | ConvertTo-Json -Depth 6
[System.IO.File]::WriteAllText($outputPath, $json + [Environment]::NewLine, [System.Text.UTF8Encoding]::new($false))
$artifactHash = (Get-FileHash -LiteralPath $outputPath -Algorithm SHA256).Hash

Write-Output ("recordPath={0}" -f $outputPath)
Write-Output ("recordSha256={0}" -f $artifactHash)
Write-Output ("responseValidAndCorrelated={0}" -f $valid)
Write-Output ("requestSent={0}" -f $requestSent)
Write-Output ("rawResponse={0}" -f $response)

if (-not $requestSent) {
    throw 'The single request was not sent.'
}
if (-not $valid) {
    throw "The single response was malformed or not correlated; preserved raw response at $outputPath"
}
