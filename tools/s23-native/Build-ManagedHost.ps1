param(
    [Parameter(Mandatory = $true)]
    [string] $OutputDirectory,
    # Optional clean checkout of the pinned mGBA commit (for a worktree without the submodule).
    [string] $SourceDirectory
)

# Builds s23-managed-host.exe and lua54.dll twice, offline, from the pinned mGBA
# source and programs\lua-5.4.7.tar.gz, then writes a bundle directory with
# provenance.json and the MPL-2.0 / MIT notices. Nothing is installed anywhere.
$ErrorActionPreference = 'Stop'
$root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$source = if ($SourceDirectory) { [System.IO.Path]::GetFullPath($SourceDirectory) } else { Join-Path $root 'external\mgba' }
$luaArchive = Join-Path $root 'programs\lua-5.4.7.tar.gz'
$output = [System.IO.Path]::GetFullPath($OutputDirectory)
$expectedCommit = 'c65e8a3d4666b0ea68a01578232452f31b185332'
$image = 'mgba/windows:w64'
$expectedImage = 'sha256:9f81265f4ce30c8e09e3cdf73fab19715bc60990e584e92a834510e7ad166fe4'

if (Test-Path -LiteralPath $output) { throw "Output path already exists: $output" }
if ($output.StartsWith($root.TrimEnd('\') + '\', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Output must be outside the repository.'
}
$commit = & git -C $source rev-parse HEAD
if ($LASTEXITCODE -ne 0 -or $commit -ne $expectedCommit) {
    throw "The mGBA submodule must be initialized at $expectedCommit."
}
$changes = & git -C $source status --porcelain --untracked-files=all
if ($LASTEXITCODE -ne 0 -or $changes) { throw 'The mGBA source tree must be clean.' }
$imageId = & docker image inspect $image --format '{{.Id}}'
if ($LASTEXITCODE -ne 0 -or $imageId -ne $expectedImage) { throw "The local build image must have ID $expectedImage." }

New-Item -ItemType Directory -Path $output -ErrorAction Stop | Out-Null
$build = @'
set -eu
export PKG_CONFIG_LIBDIR=/opt/win64/lib/pkgconfig SOURCE_DATE_EPOCH=1700000000
for n in 1 2; do
    lua=/tmp/lua$n
    mkdir -p $lua
    tar -xzf /lua.tar.gz -C $lua --strip-components=1
    cd $lua/src
    x86_64-w64-mingw32-gcc -O2 -DLUA_BUILD_AS_DLL -shared -static-libgcc \
        -Wl,--no-insert-timestamp -Wl,--out-implib,liblua54.dll.a -o lua54.dll \
        $(ls *.c | grep -v -E '^(lua|luac)\.c$' | LC_ALL=C sort)
    cd /
    cmake -S /probe -B /tmp/build$n \
        -DCMAKE_SYSTEM_NAME=Windows \
        -DCMAKE_C_COMPILER=x86_64-w64-mingw32-gcc \
        -DCMAKE_CXX_COMPILER=x86_64-w64-mingw32-g++ \
        -DCMAKE_RC_COMPILER=x86_64-w64-mingw32-windres \
        -DCMAKE_C_FLAGS=-DEPOXY_STATIC_LIB \
        '-DCMAKE_EXE_LINKER_FLAGS=-static -Wl,--no-insert-timestamp' \
        -DCMAKE_FIND_ROOT_PATH=/opt/win64 \
        -DLUA_INCLUDE_DIR=$lua/src \
        -DLUA_LIBRARY=$lua/src/liblua54.dll.a \
        -DBUILD_HEADLESS=OFF -DBUILD_QT=OFF -DBUILD_SDL=OFF \
        -DBUILD_SHARED=OFF -DBUILD_STATIC=ON \
        -DM_CORE_GBA=ON -DM_CORE_GB=ON \
        -DUSE_FFMPEG=OFF -DUSE_SQLITE3=OFF -DUSE_LIBZIP=OFF \
        -DUSE_LZMA=OFF -DUSE_FREETYPE=OFF -DUSE_ELF=OFF \
        -DUSE_JSON_C=OFF -DUSE_DISCORD_RPC=OFF -DENABLE_DEBUGGERS=OFF \
        -DUSE_MINIZIP=OFF -DUSE_PNG=ON -DUSE_ZLIB=ON \
        -DENABLE_SCRIPTING=ON -DUSE_LUA=ON > /out/configure$n.log 2>&1
    cmake --build /tmp/build$n --parallel 4 --target s23-managed-host > /out/build$n.log 2>&1
    mkdir -p /out/build$n
    cp /tmp/build$n/s23-managed-host.exe $lua/src/lua54.dll /out/build$n/
done
for f in s23-managed-host.exe lua54.dll; do
    cmp /out/build1/$f /out/build2/$f
    x86_64-w64-mingw32-objdump -p /out/build1/$f | awk '/DLL Name:/ {print tolower($3)}' | sort -u > /out/$f.imports
    while IFS= read -r dependency; do
        case "$dependency" in
            kernel32.dll|msvcrt.dll|ole32.dll|shell32.dll|shlwapi.dll|ws2_32.dll|lua54.dll) ;;
            *) echo "Unexpected PE dependency in $f: $dependency" >&2; exit 1 ;;
        esac
    done < /out/$f.imports
done
sed -n '/^\* Copyright (C) 1994/,/^\*\*\*\*/p' /tmp/lua1/src/lua.h > /out/LUA-LICENSE.txt
'@
$build = $build.Replace("`r`n", "`n")

& docker run --rm --network none `
    --mount "type=bind,source=$source,target=/source,readonly" `
    --mount "type=bind,source=$PSScriptRoot,target=/probe,readonly" `
    --mount "type=bind,source=$luaArchive,target=/lua.tar.gz,readonly" `
    --mount "type=bind,source=$output,target=/out" `
    $image sh -c $build
if ($LASTEXITCODE -ne 0) { throw "Host build failed; inspect retained logs in $output." }

$bundle = Join-Path $output 'bundle'
New-Item -ItemType Directory -Path $bundle | Out-Null
$hashes = [ordered]@{}
foreach ($name in 's23-managed-host.exe', 'lua54.dll') {
    Copy-Item -LiteralPath (Join-Path $output "build1\$name") -Destination $bundle
    $hashes[$name] = (Get-FileHash -LiteralPath (Join-Path $bundle $name) -Algorithm SHA256).Hash
    "$($hashes[$name]) $name"
}
Copy-Item -LiteralPath (Join-Path $source 'LICENSE') -Destination (Join-Path $bundle 'MGBA-LICENSE-MPL-2.0.txt')
Copy-Item -LiteralPath (Join-Path $output 'LUA-LICENSE.txt') -Destination (Join-Path $bundle 'LUA-LICENSE-MIT.txt')
if ((Get-Item -LiteralPath (Join-Path $bundle 'LUA-LICENSE-MIT.txt')).Length -lt 500) { throw 'Lua licence extraction failed.' }
@"
s23-managed-host.exe statically contains mGBA (Mozilla Public License 2.0, MGBA-LICENSE-MPL-2.0.txt),
commit $expectedCommit; its modified/added files are in the repository under tools/s23-native.
Source: https://github.com/mgba-emu/mgba/tree/$expectedCommit
lua54.dll is Lua 5.4.7 (MIT, LUA-LICENSE-MIT.txt) built from programs/lua-5.4.7.tar.gz.
This bundle is a local build and is not trusted for runtime evidence until independently qualified.
"@ | Set-Content -LiteralPath (Join-Path $bundle 'NOTICE.txt') -Encoding utf8
[ordered]@{
    mgbaCommit = $expectedCommit
    buildImageId = $imageId
    luaArchiveSha256 = (Get-FileHash -LiteralPath $luaArchive -Algorithm SHA256).Hash
    hostSourceCommit = (& git -C $root rev-parse HEAD)
    twoBuildsIdentical = $true
    files = $hashes
} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $bundle 'provenance.json') -Encoding utf8
Write-Output "Reproducible host bundle: $bundle"
