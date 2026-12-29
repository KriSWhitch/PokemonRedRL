$ErrorActionPreference = 'Stop'
$fixture = Join-Path ([IO.Path]::GetTempPath()) ("bmad-doc-links-" + [guid]::NewGuid().ToString('N'))
$checker = Join-Path $PSScriptRoot 'Test-DocumentationLinks.ps1'
$pwsh = (Get-Command pwsh).Source
$source = Join-Path $fixture 'docs\source.md'
$target = Join-Path $fixture 'target.md'
$lineTarget = Join-Path $fixture 'target.txt'

try {
    [IO.Directory]::CreateDirectory((Split-Path -Parent $source)) | Out-Null
    [IO.File]::WriteAllText($source, "# Source`n`n[valid](../target.md#target-heading)`n[same page](#source)`n[line](../target.txt#L2)`n")
    [IO.File]::WriteAllText($target, "# Target Heading`n")
    [IO.File]::WriteAllText($lineTarget, "first`nsecond`n")

    & $pwsh -NoProfile -File $checker -Root $fixture -Path 'docs\source.md' *> $null
    if ($LASTEXITCODE -ne 0) { throw 'Valid file and heading links were rejected.' }

    [IO.File]::WriteAllText($source, "# Source`n`n[missing file](../missing.md)`n")
    & $pwsh -NoProfile -File $checker -Root $fixture -Path 'docs\source.md' *> $null
    if ($LASTEXITCODE -eq 0) { throw 'A missing file target was accepted.' }

    [IO.File]::WriteAllText($source, "# Source`n`n[missing heading](../target.md#missing-heading)`n")
    & $pwsh -NoProfile -File $checker -Root $fixture -Path 'docs\source.md' *> $null
    if ($LASTEXITCODE -eq 0) { throw 'A missing heading fragment was accepted.' }

    [IO.File]::WriteAllText($source, "# Source`n`n[out-of-range line](../target.txt#L3)`n")
    & $pwsh -NoProfile -File $checker -Root $fixture -Path 'docs\source.md' *> $null
    if ($LASTEXITCODE -eq 0) { throw 'An out-of-range line fragment was accepted.' }

    [IO.File]::WriteAllText($source, "# Source`n`n[local run artifact](../runs/not-in-repository.json)`n")
    $output = & $pwsh -NoProfile -File $checker -Root $fixture -Path 'docs\source.md' 2>&1
    if ($LASTEXITCODE -ne 0 -or ($output -join "`n") -notmatch 'Skipped 1 unavailable link') {
        throw 'An absent ignored runs/ artifact was not reported as skipped.'
    }

    Write-Output 'Documentation link checks passed: valid file/heading/line targets and missing file/heading/line targets.'
} finally {
    if (Test-Path -LiteralPath $fixture) {
        Remove-Item -LiteralPath $fixture -Recurse -Force
    }
}
