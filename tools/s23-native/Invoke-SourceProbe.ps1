param(
    [Parameter(Mandatory = $true)]
    [string] $OutputDirectory
)

$ErrorActionPreference = 'Stop'
$root = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..'))
$source = Join-Path $root 'external\mgba'
$output = [System.IO.Path]::GetFullPath($OutputDirectory)
$expectedCommit = 'c65e8a3d4666b0ea68a01578232452f31b185332'
$image = 'mgba/windows:w64'
$expectedImage = 'sha256:9f81265f4ce30c8e09e3cdf73fab19715bc60990e584e92a834510e7ad166fe4'

if (Test-Path -LiteralPath $output) {
    throw "Output path already exists: $output"
}
$rootPrefix = $root.TrimEnd('\') + '\'
if ($output.Equals($root, [StringComparison]::OrdinalIgnoreCase) -or
    $output.StartsWith($rootPrefix, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Output must be outside the repository.'
}
$parentPath = [System.IO.Path]::GetDirectoryName($output)
if (-not [System.IO.Directory]::Exists($parentPath)) {
    throw "Output parent directory does not exist: $parentPath"
}
$parent = Get-Item -LiteralPath $parentPath -Force
while ($null -ne $parent) {
    if (($parent.Attributes -band [System.IO.FileAttributes]::ReparsePoint) -ne 0) {
        throw "Output path has a reparse-point ancestor: $($parent.FullName)"
    }
    $parent = $parent.Parent
}

$commit = & git -C $source rev-parse HEAD
if ($LASTEXITCODE -ne 0 -or $commit -ne $expectedCommit) {
    throw "The mGBA submodule must be initialized at $expectedCommit."
}
$changes = & git -C $source status --porcelain --untracked-files=all
if ($LASTEXITCODE -ne 0 -or $changes) {
    throw 'The mGBA source tree must be clean.'
}
$imageId = & docker image inspect $image --format '{{.Id}}'
if ($LASTEXITCODE -ne 0 -or $imageId -ne $expectedImage) {
    throw "The local build image must have ID $expectedImage."
}

New-Item -ItemType Directory -Path $output -ErrorAction Stop | Out-Null
$build = @'
set -eu
export PKG_CONFIG_LIBDIR=/opt/win64/lib/pkgconfig SOURCE_DATE_EPOCH=1700000000
for n in 1 2; do
    cmake -S /probe -B /tmp/build$n \
        -DCMAKE_SYSTEM_NAME=Windows \
        -DCMAKE_C_COMPILER=x86_64-w64-mingw32-gcc \
        -DCMAKE_CXX_COMPILER=x86_64-w64-mingw32-g++ \
        -DCMAKE_C_FLAGS=-DEPOXY_STATIC_LIB \
        '-DCMAKE_EXE_LINKER_FLAGS=-static -Wl,--no-insert-timestamp' \
        -DCMAKE_FIND_ROOT_PATH=/opt/win64 \
        -DLUA_INCLUDE_DIR=/opt/win64/include \
        -DLUA_LIBRARY=/opt/win64/lib/liblua.a \
        -DBUILD_HEADLESS=ON -DBUILD_QT=OFF -DBUILD_SDL=OFF \
        -DBUILD_SHARED=OFF -DBUILD_STATIC=ON \
        -DM_CORE_GBA=ON -DM_CORE_GB=ON \
        -DUSE_FFMPEG=OFF -DUSE_SQLITE3=OFF -DUSE_LIBZIP=OFF \
        -DUSE_LZMA=OFF -DUSE_FREETYPE=OFF -DUSE_ELF=OFF \
        -DUSE_JSON_C=OFF -DUSE_DISCORD_RPC=OFF -DENABLE_DEBUGGERS=OFF \
        -DUSE_MINIZIP=OFF -DUSE_PNG=ON -DUSE_ZLIB=ON \
        -DENABLE_SCRIPTING=ON -DUSE_LUA=ON > /out/configure$n.log 2>&1
    cmake --build /tmp/build$n --parallel 4 > /out/build$n.log 2>&1
    cp /tmp/build$n/mgba/mgba-headless.exe /out/mgba-headless$n.exe
    cp /tmp/build$n/s23-owner-frame-probe.exe /out/s23-owner-frame-probe$n.exe
done
sha256sum /out/mgba-headless1.exe /out/mgba-headless2.exe
cmp /out/mgba-headless1.exe /out/mgba-headless2.exe
sha256sum /out/s23-owner-frame-probe1.exe /out/s23-owner-frame-probe2.exe
cmp /out/s23-owner-frame-probe1.exe /out/s23-owner-frame-probe2.exe
for f in /out/mgba-headless1.exe /out/s23-owner-frame-probe1.exe; do
    imports="$(x86_64-w64-mingw32-objdump -p "$f" | awk '/DLL Name:/ {print tolower($3)}' | sort -u)"
    test -n "$imports"
    printf '%s\n' "$imports" > "$f.imports"
    printf '%s\n' "$imports" | while IFS= read -r dependency; do
        case "$dependency" in
            kernel32.dll|msvcrt.dll|ole32.dll|shell32.dll|shlwapi.dll|ws2_32.dll) ;;
            *) echo "Unexpected PE dependency: $dependency" >&2; exit 1 ;;
        esac
    done
done
'@
$build = $build.Replace("`r`n", "`n")

& docker run --rm --network none `
    --mount "type=bind,source=$source,target=/source,readonly" `
    --mount "type=bind,source=$PSScriptRoot,target=/probe,readonly" `
    --mount "type=bind,source=$output,target=/out" `
    $image sh -c $build
if ($LASTEXITCODE -ne 0) {
    throw "Source probe failed; inspect retained logs in $output."
}

Add-Type -TypeDefinition @'
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
public static class S23ProbeWindows {
    private delegate bool WindowCallback(IntPtr window, IntPtr context);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnumWindows(WindowCallback callback, IntPtr context);
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);
    public static int Count(int expectedProcessId) {
        int count = 0;
        WindowCallback callback = (window, context) => {
            uint owner;
            GetWindowThreadProcessId(window, out owner);
            if (owner == (uint)expectedProcessId) ++count;
            return true;
        };
        bool ok = EnumWindows(callback, IntPtr.Zero);
        GC.KeepAlive(callback);
        if (!ok) throw new Win32Exception(Marshal.GetLastWin32Error());
        return count;
    }
}
'@

$start = [System.Diagnostics.ProcessStartInfo]::new((Join-Path $output 's23-owner-frame-probe1.exe'))
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.RedirectStandardOutput = $true
$start.RedirectStandardError = $true
$pipe = [System.IO.Pipes.AnonymousPipeServerStream]::new(
    [System.IO.Pipes.PipeDirection]::In, [System.IO.HandleInheritability]::Inheritable)
$start.ArgumentList.Add($pipe.GetClientHandleAsString())
$process = $null
try {
    $process = [System.Diagnostics.Process]::Start($start)
    $pipe.DisposeLocalCopyOfClientHandle()
    $frame = [byte[]]::new(160 * 144 * 3)
    $frameRead = $pipe.ReadExactlyAsync([Memory[byte]]::new($frame)).AsTask()
    $stdout = $process.StandardOutput.ReadToEndAsync()
    $stderr = $process.StandardError.ReadToEndAsync()
    $clock = [System.Diagnostics.Stopwatch]::StartNew()
    $samples = 0
    $windowsSeen = 0
    while (-not $process.WaitForExit(25) -and $clock.ElapsedMilliseconds -lt 15000) {
        $windowsSeen += [S23ProbeWindows]::Count($process.Id)
        ++$samples
        if ($windowsSeen -gt 0) { break }
    }
    $timedOut = $clock.ElapsedMilliseconds -ge 15000
    if (-not $process.HasExited) {
        $process.Kill()
        $process.WaitForExit()
    }
    $stdout.GetAwaiter().GetResult() | Set-Content -LiteralPath (Join-Path $output 'fixture-stdout.log')
    $stderr.GetAwaiter().GetResult() | Set-Content -LiteralPath (Join-Path $output 'fixture-stderr.log')
    "window_samples=$samples observed_windows=$windowsSeen timed_out=$timedOut exit_code=$($process.ExitCode)" |
        Set-Content -LiteralPath (Join-Path $output 'fixture-windows.log')
    if ($timedOut -or $windowsSeen -ne 0 -or $samples -eq 0 -or $process.ExitCode -ne 0) {
        throw "Owner/frame fixture failed or timed out; inspect retained logs in $output."
    }
    $remaining = 15000 - $clock.ElapsedMilliseconds
    if ($remaining -le 0 -or -not $frameRead.Wait([int]$remaining)) {
        throw "Synthetic framebuffer read exceeded the fixture deadline."
    }
    $frameRead.GetAwaiter().GetResult()
    $extra = [byte[]]::new(1)
    $endRead = $pipe.ReadAsync([Memory[byte]]::new($extra)).AsTask()
    $remaining = 15000 - $clock.ElapsedMilliseconds
    if ($remaining -le 0 -or -not $endRead.Wait([int]$remaining)) {
        throw "Synthetic framebuffer did not close within the fixture deadline."
    }
    if ($endRead.GetAwaiter().GetResult() -ne 0) {
        throw "Synthetic framebuffer exceeded the expected size."
    }
    $colors = [System.Collections.Generic.HashSet[int]]::new()
    for ($i = 0; $i -lt $frame.Length; $i += 3) {
        $color = ([int]$frame[$i] -shl 16) -bor ([int]$frame[$i + 1] -shl 8) -bor [int]$frame[$i + 2]
        [void]$colors.Add($color)
    }
    if ($colors.Count -lt 2) {
        throw "The synthetic frame contains no visible variation."
    }
    $frameHash = [Convert]::ToHexString([System.Security.Cryptography.SHA256]::HashData($frame))
    if ($frameHash -ne '8A7D89B87C1A2002AA3B7EADDA42C6E0ADF9B221AB1778F426CF2297864C79D0') {
        throw "The synthetic framebuffer differs from the verified fixture."
    }
    "frame_bytes=$($frame.Length) distinct_colors=$($colors.Count) sha256=$frameHash" |
        Set-Content -LiteralPath (Join-Path $output 'fixture-frame.log')
    $frameFile = [System.IO.FileStream]::new(
        (Join-Path $output 'fixture-frame.rgb'), [System.IO.FileMode]::CreateNew,
        [System.IO.FileAccess]::Write, [System.IO.FileShare]::None)
    try {
        $frameFile.Write($frame, 0, $frame.Length)
        $frameFile.Flush($true)
    }
    finally { $frameFile.Dispose() }
    Get-Content -LiteralPath (Join-Path $output 'fixture-stdout.log')
    Get-Content -LiteralPath (Join-Path $output 'fixture-windows.log')
    Get-Content -LiteralPath (Join-Path $output 'fixture-frame.log')
}
finally {
    if ($null -ne $process -and -not $process.HasExited) {
        $process.Kill()
        $process.WaitForExit()
    }
    if ($null -ne $process) { $process.Dispose() }
    $pipe.Dispose()
}
Write-Output 'Source and synthetic fixture probes passed. Neither executable is a managed S23 host.'
