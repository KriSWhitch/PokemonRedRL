$ErrorActionPreference = 'Stop'
$root = git rev-parse --show-toplevel
if ($LASTEXITCODE -ne 0) { throw 'Not inside a Git repository.' }
Set-Location $root

$sourceRef = '6c843d646170e2bb29813ee3cf0a142bf99db7d8'
$parentRef = 'b41a34cc791fd32f87a8fecb7774f41a1b4e6852'
$baselineRef = 'a35ae70633c85f639f0efedd634adc171a27a879'
$archive = 'historical-archives/s10-20261228'

function Get-Tree([string] $Ref) {
    $tree = [System.Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    $entries = git -c core.quotepath=false ls-tree -r --full-tree $Ref
    if ($LASTEXITCODE -ne 0) { throw "Cannot read tree $Ref." }
    foreach ($entry in $entries) {
        $parts = $entry -split "`t", 2
        if ($parts.Count -ne 2) { throw "Unexpected tree entry in $Ref." }
        $tree.Add($parts[1], $parts[0])
    }
    return ,$tree
}

$baseline = Get-Tree $baselineRef
$sourceAvailable = $false
git cat-file -e "${sourceRef}^{commit}" 2>$null
if ($LASTEXITCODE -eq 0) {
    $sourceAvailable = $true
    $source = Get-Tree $sourceRef
    $parent = Get-Tree $parentRef
}

$rows = @(Import-Csv "$archive/inventory.csv")
$seen = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
$archived = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($row in $rows) {
    $p = $row.source_path
    if (-not $seen.Add($p)) { throw "Duplicate source path: $p" }
    if ($row.changed_in_source_commit -notin @('true', 'false')) { throw "Invalid change flag: $p" }
    if ($sourceAvailable) {
        if (-not $source.ContainsKey($p)) { throw "Unknown source path: $p" }
        $meta = $source[$p]
        $changed = -not $parent.ContainsKey($p) -or $parent[$p] -cne $meta
        if ($changed.ToString().ToLowerInvariant() -cne $row.changed_in_source_commit) {
            throw "Incorrect source-change flag: $p"
        }
        $same = $baseline.ContainsKey($p) -and $baseline[$p] -ceq $meta
        $elsewhere = @($baseline.GetEnumerator() | Where-Object { $_.Value -ceq $meta })
        $expected = if ($same) { 'same' } elseif ($elsewhere.Count) { 'moved' } elseif ($baseline.ContainsKey($p)) { 'different' } else { 'absent' }
        if ($row.comparison -cne $expected) { throw "Incorrect comparison: $p" }
        if ($row.source_blob -and ($meta -split ' ')[2] -cne $row.source_blob) {
            throw "Incorrect source blob: $p"
        }
    }
    if ($row.comparison -notin @('same', 'moved', 'different', 'absent')) { throw "Invalid comparison: $p" }
    switch ($row.disposition) {
        'existing' {
            if ($row.comparison -cne 'same' -or $row.baseline_path -cne $p) { throw "Incorrect existing path: $p" }
        }
        'moved' {
            if ($row.comparison -cne 'moved' -or -not $row.baseline_path) { throw "Incorrect moved path: $p" }
        }
        'archived' {
            $expectedPath = "$archive/snapshot/$p.historical.txt"
            if ($row.comparison -notin @('different', 'absent') -or $row.archive_path -cne $expectedPath) {
                throw "Incorrect archive path: $p"
            }
            if (-not (Test-Path -LiteralPath $expectedPath -PathType Leaf)) { throw "Missing archive file: $p" }
            $actual = git hash-object --no-filters -- $expectedPath
            if ($LASTEXITCODE -ne 0 -or $actual -cne $row.source_blob) { throw "Archive blob mismatch: $p" }
            if (-not $archived.Add($expectedPath)) { throw "Duplicate archive path: $p" }
        }
        'excluded' {
            if (-not $row.reason -or $row.archive_path -or $row.source_blob) { throw "Invalid exclusion: $p" }
        }
        default { throw "Invalid disposition: $p" }
    }
    if ($row.disposition -in @('existing', 'moved')) {
        if (-not $baseline.ContainsKey($row.baseline_path)) { throw "Missing baseline path: $p" }
        if (($baseline[$row.baseline_path] -split ' ')[2] -cne $row.source_blob) { throw "Baseline blob mismatch: $p" }
    }
}
if ($sourceAvailable -and $seen.Count -ne $source.Count) { throw 'Source-tree coverage mismatch.' }

$snapshot = Join-Path $root "$archive/snapshot"
$files = @(Get-ChildItem -LiteralPath $snapshot -File -Recurse -Force)
foreach ($file in $files) {
    $relative = [IO.Path]::GetRelativePath($root, $file.FullName).Replace('\', '/')
    if (-not $archived.Contains($relative)) { throw "Unindexed archive file: $relative" }
}
if ($files.Count -ne $archived.Count) { throw 'Archive file count mismatch.' }

if ($sourceAvailable) {
    Write-Output "Verified $($rows.Count) source entries and $($files.Count) archived blobs against both trees."
} else {
    Write-Output "Verified baseline and $($files.Count) archived blobs; source commit unavailable, so source-tree coverage and change flags were not rechecked."
}
