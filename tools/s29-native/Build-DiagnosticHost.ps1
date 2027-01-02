param(
    [Parameter(Mandatory = $true)] [string] $SourceArchive,
    [Parameter(Mandatory = $true)] [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
$root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$archive = [System.IO.Path]::GetFullPath($SourceArchive)
$output = [System.IO.Path]::GetFullPath($OutputDirectory)
$patchDirectory = Join-Path $root 'tools\s10-native\reference\native-core-prototype'
$image = 'sha256:9f81265f4ce30c8e09e3cdf73fab19715bc60990e584e92a834510e7ad166fe4'
$archiveHash = '679CD118A152446139624934636182C904F3DADAA0D3479756ACA7A9AC752252'
$patches = [ordered]@{
    'state-load-observer.patch' = '42E65DB10C384CCF9F54A195ABDFAE37333D4F2DDAA083E7DACA9250D00EE930'
    'reset-observer.patch' = 'F7B5F2C2416FACADD1D382A3B40E80C8E40F5FCB5B7477CCF6C16A86D91DFF72'
    'named-load-observer.patch' = 'F0E528F375224B967D69FD5A80AFF298722FCB4FAA0689D25D5FFCE26BE88F48'
    'lifetime-observer.patch' = '1E17CA032F1EF6EB86745346E1B95EB0CD484238658B4CABC0C2B465DE6D998C'
    'progress-evidence.patch' = '37BAC532931FD80097950DAD7C4CBB66727A0E6BFAF7242A289C20006098272C'
}

if (Test-Path -LiteralPath $output) { throw "Output path already exists: $output" }
if ($output.StartsWith($root.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase) -or
    $output -eq $root -or $output -eq [System.IO.Path]::GetPathRoot($output)) {
    throw 'Output must be a new directory outside the repository and not a drive root.'
}
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $archiveHash) {
    throw 'Source archive hash mismatch.'
}
foreach ($name in $patches.Keys) {
    if ((Get-FileHash -LiteralPath (Join-Path $patchDirectory $name) -Algorithm SHA256).Hash -ne $patches[$name]) {
        throw "Patch hash mismatch: $name"
    }
}
$imageId = & docker image inspect $image --format '{{.Id}}'
if ($LASTEXITCODE -ne 0 -or $imageId -ne $image) { throw 'The pinned offline build image is unavailable.' }

$sourceFiles = @('CMakeLists.txt', 'action-sequencer.h', 'action-sequencer.c',
    'action-sequencer-test.c', 'mgba-owner-action.h', 'mgba-owner-action.c',
    'mgba-owner-action-test.c', 'diagnostic-host.c', 'diagnostic-stall-host.c')
$scriptHash = (Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash
$sourceHashes = [ordered]@{}
foreach ($name in $sourceFiles) {
    $sourceHashes[$name] = (Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $name) -Algorithm SHA256).Hash
}
New-Item -ItemType Directory -Path $output | Out-Null
$build = @'
set -eu
export SOURCE_DATE_EPOCH=1700000000
printf '%s  %s\n' 679CD118A152446139624934636182C904F3DADAA0D3479756ACA7A9AC752252 /source.tar | sha256sum --check
for n in 1 2; do
    mkdir -p "/tmp/source$n"
    tar -xf /source.tar -C "/tmp/source$n"
    for patchname in state-load-observer.patch reset-observer.patch named-load-observer.patch lifetime-observer.patch progress-evidence.patch; do
        patch --binary --fuzz=0 -d "/tmp/source$n" -p1 < "/patches/$patchname"
    done
    cmake -S /s29 -B "/tmp/build$n" \
        -DS29_BUILD_HOST=ON -DS29_MGBA_SOURCE="/tmp/source$n" \
        -DCMAKE_SYSTEM_NAME=Windows \
        -DCMAKE_C_COMPILER=x86_64-w64-mingw32-gcc \
        -DCMAKE_CXX_COMPILER=x86_64-w64-mingw32-g++ \
        -DCMAKE_BUILD_TYPE=Release -DSKIP_GIT=ON \
        "-DCMAKE_C_FLAGS=-ffile-prefix-map=/tmp/source$n=/source -ffile-prefix-map=/tmp/build$n=/build" \
        '-DCMAKE_EXE_LINKER_FLAGS=-static -Wl,--no-insert-timestamp' \
        -DBUILD_STATIC=ON -DBUILD_SHARED=OFF -DBUILD_LTO=OFF \
        -DM_CORE_GB=ON -DM_CORE_GBA=OFF \
        -DBUILD_QT=OFF -DBUILD_SDL=OFF -DBUILD_GL=OFF \
        -DBUILD_GLES2=OFF -DBUILD_GLES3=OFF \
        -DBUILD_TEST=OFF -DBUILD_SUITE=OFF -DBUILD_HEADLESS=OFF \
        -DENABLE_SCRIPTING=OFF -DENABLE_DEBUGGERS=OFF \
        -DUSE_ZLIB=OFF -DUSE_MINIZIP=OFF -DUSE_LIBZIP=OFF \
        -DUSE_PNG=OFF -DUSE_SQLITE3=OFF -DUSE_FFMPEG=OFF \
        -DUSE_LZMA=OFF -DUSE_DISCORD_RPC=OFF -DUSE_ELF=OFF > "/out/configure$n.log" 2>&1
    cmake --build "/tmp/build$n" --target s29-diagnostic-host --parallel 1 > "/out/build$n.log" 2>&1
    cp "/tmp/build$n/s29-diagnostic-host.exe" "/out/s29-diagnostic-host$n.exe"
done
cmp /out/s29-diagnostic-host1.exe /out/s29-diagnostic-host2.exe
'@
$build = $build.Replace("`r`n", "`n")
& docker run --rm --network none `
    --mount "type=bind,source=$archive,target=/source.tar,readonly" `
    --mount "type=bind,source=$patchDirectory,target=/patches,readonly" `
    --mount "type=bind,source=$PSScriptRoot,target=/s29,readonly" `
    --mount "type=bind,source=$output,target=/out" `
    $image sh -c $build
if ($LASTEXITCODE -ne 0) { throw "Diagnostic build failed; inspect retained logs in $output." }
foreach ($name in $sourceFiles) {
    if ((Get-FileHash -LiteralPath (Join-Path $PSScriptRoot $name) -Algorithm SHA256).Hash -ne $sourceHashes[$name]) {
        throw "Host source changed during build: $name"
    }
}
foreach ($name in $patches.Keys) {
    if ((Get-FileHash -LiteralPath (Join-Path $patchDirectory $name) -Algorithm SHA256).Hash -ne $patches[$name]) {
        throw "Patch changed during build: $name"
    }
}
if ((Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash -ne $archiveHash) {
    throw 'Source archive changed during build.'
}
if ((Get-FileHash -LiteralPath $PSCommandPath -Algorithm SHA256).Hash -ne $scriptHash) {
    throw 'Build script changed during build.'
}
$first = (Get-FileHash -LiteralPath (Join-Path $output 's29-diagnostic-host1.exe') -Algorithm SHA256).Hash
$second = (Get-FileHash -LiteralPath (Join-Path $output 's29-diagnostic-host2.exe') -Algorithm SHA256).Hash
if ($first -ne $second) { throw 'Host build hashes differ.' }
[ordered]@{
    status = 'experimental-unqualified'
    source_archive_sha256 = $archiveHash
    patches = $patches
    host_source_sha256 = $sourceHashes
    build_script_sha256 = $scriptHash
    image_id = $imageId
    executable_sha256 = $first
    two_builds_identical = $true
} | ConvertTo-Json -Depth 5 | Set-Content -LiteralPath (Join-Path $output 'provenance.json') -Encoding utf8
Write-Output "Unqualified diagnostic build: $output"
