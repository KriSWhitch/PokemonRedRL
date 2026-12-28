param([switch]$Prepare)

$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$archive = Join-Path $repo 'runs/s10-native/archive/reference'
$work = Join-Path $repo 'runs/s10-native/work/native-core-prototype'
$canonical = Join-Path $PSScriptRoot 'reference/native-core-prototype'
$rom = Join-Path $archive 'native-sampler-input.gb'
$image = 'sha256:9f81265f4ce30c8e09e3cdf73fab19715bc60990e584e92a834510e7ad166fe4'
$container = 's10-native-' + [Guid]::NewGuid().ToString('N')

if ($Prepare) {
    if (Test-Path -LiteralPath $work) { throw 'Refusing to overwrite an existing working tree' }
    $archivedCore = Join-Path $archive 'native-core-prototype'
    New-Item -ItemType Directory -Path $work -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $archivedCore 'source.tar') -Destination $work
    Get-ChildItem -LiteralPath $canonical -File | Copy-Item -Destination $work
}
if (-not (Test-Path -LiteralPath $work)) { throw 'Run with -Prepare to create the D: working tree from the preserved archive' }
foreach ($file in Get-ChildItem -LiteralPath $canonical -File) {
    $mirror = Join-Path $work $file.Name
    if (-not (Test-Path -LiteralPath $mirror) -or
        (Get-FileHash -LiteralPath $mirror).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash) {
        throw "Reviewed source synchronization required: $($file.Name); no working edit was overwritten"
    }
}
if ((Get-FileHash -LiteralPath $rom).Hash -ne '5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B') {
    throw 'Isolated reference ROM hash mismatch'
}

function Invoke-Bounded([string]$File, [string[]]$Arguments, [int]$Seconds) {
    $info = [Diagnostics.ProcessStartInfo]::new($File)
    $info.UseShellExecute = $false
    $info.RedirectStandardOutput = $true
    $info.RedirectStandardError = $true
    $info.WorkingDirectory = $work
    foreach ($argument in $Arguments) { $info.ArgumentList.Add($argument) }
    $process = [Diagnostics.Process]::new()
    $process.StartInfo = $info
    try {
        if (-not $process.Start()) { throw "Unable to start $File" }
        $stdout = $process.StandardOutput.ReadToEndAsync()
        $stderr = $process.StandardError.ReadToEndAsync()
        if (-not $process.WaitForExit($Seconds * 1000)) {
            $process.Kill($true)
            throw "Owned $File process exceeded ${Seconds}s"
        }
        Write-Host $stdout.GetAwaiter().GetResult()
        Write-Host $stderr.GetAwaiter().GetResult()
        if ($process.ExitCode -ne 0) { throw "$File exited $($process.ExitCode)" }
    } finally {
        $process.Dispose()
    }
}

function Get-CMakeCacheValues([string]$RelativePath) {
    $cachePath = Join-Path $work $RelativePath
    $keys = @(
        'CMAKE_BUILD_TYPE', 'CMAKE_C_COMPILER', 'M_CORE_GB', 'M_CORE_GBA',
        'BUILD_STATIC', 'BUILD_SHARED', 'BUILD_LTO', 'BUILD_TEST',
        'ENABLE_SCRIPTING', 'USE_LUA'
    )
    $values = [ordered]@{}
    $cacheLines = [IO.File]::ReadAllLines($cachePath)
    foreach ($key in $keys) {
        $line = $cacheLines | Where-Object { $_ -match "^$([regex]::Escape($key)):[^=]+=" } | Select-Object -First 1
        if ($line -and $line -match '^[^=]+=(.*)$') {
            $values[$key] = $Matches[1]
        }
    }
    return $values
}

function Get-Sha256([string]$Path) {
    return (Get-FileHash -LiteralPath $Path -Algorithm SHA256).Hash.ToLowerInvariant()
}

try {
    $buildArguments = @('run', '--pull=never', '--rm', '--init', '--name', $container,
        '--network', 'none', '--cpus=2', '--memory=2g', '--entrypoint', '/usr/bin/timeout',
        '--mount', "type=bind,source=$work,target=/work", $image,
        '--signal=TERM', '--kill-after=5s', '210s', '/bin/sh', '/work/build-unified-probe.sh')
    if ($Prepare) { $buildArguments += '--prepare-source' }
    Invoke-Bounded 'docker' $buildArguments 230
    $arguments = @($rom,
        '5CA7BA01642A3B27B0CC0B5349B52792795B62D3ED977E98A09390659AF96B7B',
        'BAE055F1971577195D29440E18E90FC8631913E6C023728E8FDA35F5DFFDC93C')
    $unifiedExecutable = Join-Path $work 'build/native_sampler_unified.exe'
    $lifetimeExecutable = Join-Path $work 'build/native_sampler_lifetime_unified_regression.exe'
    $scriptingLibrary = Join-Path $work 'build-scripting/core/libmgba.a'
    Invoke-Bounded $unifiedExecutable $arguments 10
    Invoke-Bounded $lifetimeExecutable $arguments 10
} catch {
    $failure = $_
    try { Invoke-Bounded 'docker' @('rm', '--force', $container) 10 } catch { Write-Warning $_ }
    throw $failure
}

$sourceArchive = Join-Path $work 'source.tar'
$sourceArchiveHash = Get-Sha256 $sourceArchive
if ($sourceArchiveHash -ne '679CD118A152446139624934636182C904F3DADAA0D3479756ACA7A9AC752252'.ToLowerInvariant()) {
    throw 'Cannot record provenance for an unexpected pinned source archive'
}

$producerSource = Join-Path $work 'source/src/core/scripting.c'
$producerSourceText = [IO.File]::ReadAllText($producerSource)
$producerBuildMatch = [regex]::Match($producerSourceText, '"(mgba-s10-evidence-v1\+[0-9a-f]{40})"')
if (-not $producerBuildMatch.Success) {
    throw 'The patched source does not expose the expected S10 producer build ID'
}
$producerBuildId = $producerBuildMatch.Groups[1].Value
$expectedSourceRevision = 'c65e8a3d4666b0ea68a01578232452f31b185332'
$expectedProducerBuildId = "mgba-s10-evidence-v1+$expectedSourceRevision"
if ($producerBuildId -ne $expectedProducerBuildId) {
    throw "Producer build ID does not match the pinned source revision: $producerBuildId"
}
$unifiedProfile = Get-CMakeCacheValues 'build/CMakeCache.txt'
$scriptingProfile = Get-CMakeCacheValues 'build-scripting/CMakeCache.txt'
if (($unifiedProfile.M_CORE_GB -ne 'ON') -or
    ($unifiedProfile.M_CORE_GBA -ne 'OFF') -or
    ($unifiedProfile.ENABLE_SCRIPTING -ne 'OFF') -or
    ($scriptingProfile.M_CORE_GB -ne 'ON') -or
    ($scriptingProfile.M_CORE_GBA -ne 'ON') -or
    ($scriptingProfile.ENABLE_SCRIPTING -ne 'ON') -or
    ($scriptingProfile.USE_LUA -ne 'OFF')) {
    throw 'Native CMake profiles differ from the reviewed unified/scripting configuration'
}

$runId = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ') + '-' + [Guid]::NewGuid().ToString('N').Substring(0, 8)
$runDirectory = Join-Path $work "provenance/$runId"
$inputDirectory = Join-Path $runDirectory 'inputs'
$profileDirectory = Join-Path $runDirectory 'profiles'
$artifactDirectory = Join-Path $runDirectory 'artifacts'
New-Item -ItemType Directory -Path $inputDirectory, $profileDirectory, $artifactDirectory -Force | Out-Null

$inputHashes = @()
foreach ($file in Get-ChildItem -LiteralPath $canonical -File | Sort-Object Name) {
    $destination = Join-Path $inputDirectory $file.Name
    Copy-Item -LiteralPath $file.FullName -Destination $destination
    $sourceHash = Get-Sha256 $file.FullName
    $copyHash = Get-Sha256 $destination
    if ($sourceHash -ne $copyHash) {
        throw "Provenance input copy hash mismatch: $($file.Name)"
    }
    $inputHashes += [ordered]@{
        path = "tools/s10-native/reference/native-core-prototype/$($file.Name)"
        preserved_path = "inputs/$($file.Name)"
        sha256 = $copyHash
        bytes = (Get-Item -LiteralPath $destination).Length
    }
}
$launcherPath = $PSCommandPath
$launcherCopy = Join-Path $inputDirectory 'Invoke-Native.ps1'
Copy-Item -LiteralPath $launcherPath -Destination $launcherCopy
$launcherHash = Get-Sha256 $launcherPath
if ((Get-Sha256 $launcherCopy) -ne $launcherHash) {
    throw 'Provenance launcher copy hash mismatch'
}

$unifiedCachePath = Join-Path $work 'build/CMakeCache.txt'
$scriptingCachePath = Join-Path $work 'build-scripting/CMakeCache.txt'
$unifiedCacheCopy = Join-Path $profileDirectory 'unified-CMakeCache.txt'
$scriptingCacheCopy = Join-Path $profileDirectory 'scripting-CMakeCache.txt'
Copy-Item -LiteralPath $unifiedCachePath -Destination $unifiedCacheCopy
Copy-Item -LiteralPath $scriptingCachePath -Destination $scriptingCacheCopy
$unifiedCacheHash = Get-Sha256 $unifiedCacheCopy
$scriptingCacheHash = Get-Sha256 $scriptingCacheCopy
$profileInputs = [ordered]@{
    source_archive_sha256 = $sourceArchiveHash
    canonical_inputs = $inputHashes
    build_script_sha256 = (Get-Sha256 (Join-Path $work 'build-unified-probe.sh'))
    launcher_sha256 = $launcherHash
}
$artifacts = @()
foreach ($path in @($unifiedExecutable, $lifetimeExecutable, $scriptingLibrary)) {
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) {
        throw "Expected build output missing during provenance capture: $path"
    }
    $destination = Join-Path $artifactDirectory (Split-Path -Leaf $path)
    Copy-Item -LiteralPath $path -Destination $destination
    $sourceHash = Get-Sha256 $path
    $copyHash = Get-Sha256 $destination
    if ($sourceHash -ne $copyHash) {
        throw "Provenance artifact copy hash mismatch: $path"
    }
    $artifacts += [ordered]@{
        path = "artifacts/$(Split-Path -Leaf $path)"
        sha256 = $copyHash
        bytes = (Get-Item -LiteralPath $destination).Length
    }
}

$manifest = [ordered]@{
    schema = 's10.native-build-provenance.v1'
    run_id = $runId
    created_utc = [DateTime]::UtcNow.ToString('O')
    source = [ordered]@{
        revision = $expectedSourceRevision
        archive_path = 'runs/s10-native/archive/reference/native-core-prototype/source.tar'
        archive_sha256 = $sourceArchiveHash
        applied_inputs = $profileInputs.canonical_inputs
    }
    build = [ordered]@{
        docker_image = $image
        network = 'none'
        timeout_seconds = 210
        script_path = 'inputs/build-unified-probe.sh'
        script_sha256 = $profileInputs.build_script_sha256
        launcher_path = 'inputs/Invoke-Native.ps1'
        launcher_sha256 = $profileInputs.launcher_sha256
        profiles = [ordered]@{
            unified = [ordered]@{
                options = $unifiedProfile
                cache_path = 'profiles/unified-CMakeCache.txt'
                cache_sha256 = $unifiedCacheHash
            }
            scripting_core = [ordered]@{
                options = $scriptingProfile
                cache_path = 'profiles/scripting-CMakeCache.txt'
                cache_sha256 = $scriptingCacheHash
            }
        }
    }
    producer = [ordered]@{
        build_id = $producerBuildId
        build_id_source_path = 'source/src/core/scripting.c'
        admission_status = 'not-trusted-for-runtime'
        trust_note = 'This manifest binds a local build to its recorded inputs and outputs; the self-reported protocol build ID does not attest a live TCP peer.'
    }
    verification = [ordered]@{
        native_unified_regression = 'passed'
        native_lifetime_regression = 'passed'
        scripting_core_compile = 'passed; ENABLE_SCRIPTING=ON, USE_LUA=OFF'
    }
    artifacts = $artifacts
}

$manifestPath = Join-Path $runDirectory 'manifest.json'
$manifestJson = ConvertTo-Json -InputObject $manifest -Depth 8
[IO.File]::WriteAllText($manifestPath, $manifestJson + [Environment]::NewLine, [Text.UTF8Encoding]::new($false))
$manifestReadBack = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if (($manifestReadBack.schema -ne 's10.native-build-provenance.v1') -or
    ($manifestReadBack.producer.build_id -ne $producerBuildId) -or
    ($manifestReadBack.source.archive_sha256 -ne $sourceArchiveHash) -or
    ($manifestReadBack.artifacts.Count -ne $artifacts.Count)) {
    throw 'Generated native provenance manifest failed its read-back checks'
}
foreach ($artifact in $manifestReadBack.artifacts) {
    $artifactPath = Join-Path $runDirectory ($artifact.path -replace '/', '\')
    if ((Get-Sha256 $artifactPath) -ne $artifact.sha256) {
        throw "Generated native provenance manifest has an artifact hash mismatch: $($artifact.path)"
    }
}
foreach ($input in $manifestReadBack.source.applied_inputs) {
    $inputPath = Join-Path $runDirectory ($input.preserved_path -replace '/', '\')
    if ((Get-Sha256 $inputPath) -ne $input.sha256) {
        throw "Generated native provenance manifest has an input hash mismatch: $($input.path)"
    }
}
foreach ($profile in @($manifestReadBack.build.profiles.unified, $manifestReadBack.build.profiles.scripting_core)) {
    $cachePath = Join-Path $runDirectory ($profile.cache_path -replace '/', '\')
    if ((Get-Sha256 $cachePath) -ne $profile.cache_sha256) {
        throw "Generated native provenance manifest has a CMake cache hash mismatch: $($profile.cache_path)"
    }
}
if ((Get-Sha256 (Join-Path $runDirectory ($manifestReadBack.build.script_path -replace '/', '\'))) -ne $manifestReadBack.build.script_sha256) {
    throw 'Generated native provenance manifest has a build-script hash mismatch'
}
if ((Get-Sha256 (Join-Path $runDirectory ($manifestReadBack.build.launcher_path -replace '/', '\'))) -ne $manifestReadBack.build.launcher_sha256) {
    throw 'Generated native provenance manifest has a launcher hash mismatch'
}

Write-Output "PASS: pinned native checks and local build provenance recorded at $manifestPath"