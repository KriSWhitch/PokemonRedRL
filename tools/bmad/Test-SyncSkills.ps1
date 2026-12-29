$ErrorActionPreference = 'Stop'
$fixture = Join-Path ([IO.Path]::GetTempPath()) ("bmad-skills-test-" + [guid]::NewGuid().ToString('N'))
$sync = Join-Path $PSScriptRoot 'Sync-Skills.ps1'
$names = @(
    'start-flow', 'bmad-help', 'bmad-decompose', 'bmad-brainstorm',
    'bmad-plan', 'bmad-correct-course', 'bmad-test-design', 'bmad-ux',
    'bmad-architecture', 'bmad-build', 'bmad-review', 'bmad-code-review',
    'bmad-archive', 'bmad-commit', 'bmad-merge', 'bmad-retrospective', 'cartograph'
)

$root = Join-Path $PSScriptRoot '..\..'
$contracts = @{
    'start-flow' = @('Quick Flow (automated)', 'Full Flow (automated)', 'Quick Flow (manual)', 'Full Flow (manual)', 'Never bypass actual tool permissions', 'do not infer automated mode')
    'bmad-build' = @("exact item's recorded mode", '/bmad-review', 'delegated authority')
    'bmad-review' = @('actual evidence', 'rerun review', 'Stop on unresolved blockers')
    'bmad-archive' = @("exact work item's recorded mode", 'same prerequisites')
    'bmad-commit' = @('Never force-push', 'separate approval', 'recorded authority')
    'bmad-merge' = @('immediate parent', 'separate approval', 'never force-push')
}
foreach ($name in $contracts.Keys) {
    $text = [IO.File]::ReadAllText((Join-Path $root ".github/prompts/$name.prompt.md"))
    foreach ($required in $contracts[$name]) {
        if (-not $text.Contains($required)) {
            throw "Missing workflow contract in ${name}: $required"
        }
    }
}

try {
    $prompts = Join-Path $fixture '.github/prompts'
    [IO.Directory]::CreateDirectory($prompts) | Out-Null
    foreach ($name in $names) {
        [IO.File]::WriteAllText((Join-Path $prompts "$name.prompt.md"), "---`ndescription: 'Test $name'`n---`n`n# $name`nApproval required.`n")
    }
    & $sync -Root $fixture -Write
    if ($LASTEXITCODE -ne 0) { throw 'Generation failed.' }
    foreach ($name in $names) {
        $skillPath = Join-Path $fixture ".github/skills/$name/SKILL.md"
        $content = [IO.File]::ReadAllText($skillPath)
        if ($content -notmatch '(?m)^description: "Skill: Test ') {
            throw "Skill description does not identify its entry: $name"
        }
    }
    & $sync -Root $fixture
    if ($LASTEXITCODE -ne 0) { throw 'Unchanged skills did not pass.' }

    $skill = Join-Path $fixture '.github/skills/bmad-commit/SKILL.md'
    [IO.File]::AppendAllText($skill, 'Changed gate.')
    & $sync -Root $fixture 2>$null
    if ($LASTEXITCODE -eq 0) { throw 'Changed skill was not detected.' }
    & $sync -Root $fixture -Write
    if ($LASTEXITCODE -ne 0) { throw 'Regeneration failed.' }

    Remove-Item -LiteralPath $skill
    & $sync -Root $fixture 2>$null
    if ($LASTEXITCODE -eq 0) { throw 'Missing skill was not detected.' }
    & $sync -Root $fixture -Write
    $extra = Join-Path $fixture '.github/skills/bmad-extra'
    [IO.Directory]::CreateDirectory($extra) | Out-Null
    & $sync -Root $fixture 2>$null
    if ($LASTEXITCODE -eq 0) { throw 'Unregistered BMAD skill was not detected.' }
    Remove-Item -LiteralPath $extra
    Remove-Item -LiteralPath (Join-Path $prompts 'bmad-review.prompt.md')
    & $sync -Root $fixture -Write 2>$null
    if ($LASTEXITCODE -eq 0) { throw 'Missing prompt was not detected.' }
    Write-Output 'Skill synchronization checks passed.'
} finally {
    if (Test-Path -LiteralPath $fixture) {
        Remove-Item -LiteralPath $fixture -Recurse -Force
    }
}
exit 0
