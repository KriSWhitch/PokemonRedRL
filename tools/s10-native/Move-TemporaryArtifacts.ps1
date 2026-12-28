param(
    [Parameter(Mandatory)][ValidateSet('reference', 'lua')][string]$Kind,
    [ValidateSet('Copy', 'Verify', 'DeleteSource')][string]$Mode = 'Copy'
)

$ErrorActionPreference = 'Stop'
$repo = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../..'))
$names = @{
    reference = 'PokemonRedRL-S10-reference-44bd7cba43224a46826ea3a1d222c414'
    lua = 'PokemonRedRL-S10-lua-841e9817d3d343a98aa6cb61d0035844'
}
$source = Join-Path ([IO.Path]::GetTempPath()) $names[$Kind]
$relativeDestination = "runs/s10-native/archive/$Kind"
$destination = Join-Path $repo $relativeDestination
$manifestPath = Join-Path $repo "runs/s10-native/transfer-$Kind.json"

function Get-Inventory([string]$Root) {
    $rootItem = Get-Item -LiteralPath $Root
    $entries = @(Get-ChildItem -LiteralPath $Root -Recurse -Force)
    foreach ($entry in @($rootItem) + $entries) {
        if ($entry.Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "Refusing reparse point: $($entry.FullName)"
        }
    }
    foreach ($entry in $entries | Where-Object { -not $_.PSIsContainer } | Sort-Object FullName) {
        [pscustomobject]@{
            Path = [IO.Path]::GetRelativePath($Root, $entry.FullName).Replace('\', '/')
            Bytes = [long]$entry.Length
            SHA256 = (Get-FileHash -LiteralPath $entry.FullName -Algorithm SHA256).Hash
        }
    }
}

function Assert-Inventory([object[]]$Expected, [object[]]$Actual) {
    if ($Expected.Count -ne $Actual.Count) { throw 'File count changed; source will not be deleted' }
    $index = @{}
    foreach ($entry in $Actual) { $index[$entry.Path] = $entry }
    foreach ($entry in $Expected) {
        $found = $index[$entry.Path]
        if (-not $found -or $found.Bytes -ne $entry.Bytes -or $found.SHA256 -ne $entry.SHA256) {
            throw "Transfer mismatch: $($entry.Path); source will not be deleted"
        }
    }
}

if ($Mode -eq 'Copy') {
    if ((Test-Path -LiteralPath $destination) -or (Test-Path -LiteralPath $manifestPath)) {
        throw 'Refusing to overwrite an existing archive or manifest'
    }
    $before = @(Get-Inventory $source)
    if (-not $before.Count) { throw 'Refusing empty source archive' }
    New-Item -ItemType Directory -Path (Split-Path $destination) -Force | Out-Null
    Copy-Item -LiteralPath $source -Destination $destination -Recurse -Force
    Assert-Inventory $before @(Get-Inventory $destination)
    Assert-Inventory $before @(Get-Inventory $source)
    $manifest = [ordered]@{
        Schema = 1
        Kind = $Kind
        Source = [IO.Path]::GetFullPath($source)
        Destination = $relativeDestination
        CopiedUtc = [DateTime]::UtcNow.ToString('o')
        Count = $before.Count
        Bytes = [long](($before | Measure-Object Bytes -Sum).Sum)
        Files = $before
    }
    [IO.File]::WriteAllText($manifestPath, ($manifest | ConvertTo-Json -Depth 5), [Text.UTF8Encoding]::new($false))
} else {
    $manifest = [IO.File]::ReadAllText($manifestPath) | ConvertFrom-Json
    if ($manifest.Schema -ne 1 -or $manifest.Kind -ne $Kind -or
        $manifest.Source -ne [IO.Path]::GetFullPath($source) -or
        $manifest.Destination -ne $relativeDestination -or
        $manifest.Count -ne @($manifest.Files).Count) {
        throw 'Unexpected transfer manifest; refusing operation'
    }
    Assert-Inventory @($manifest.Files) @(Get-Inventory $destination)
    if ($Mode -eq 'DeleteSource') {
        Assert-Inventory @($manifest.Files) @(Get-Inventory $source)
        Remove-Item -LiteralPath $source -Recurse -Force
        if (Test-Path -LiteralPath $source) { throw 'Source removal incomplete; destination remains preserved' }
    }
}
Write-Output "PASS: $Mode $Kind; $($manifest.Count) files, $($manifest.Bytes) bytes; $relativeDestination"