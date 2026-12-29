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
    'start-flow' = @('standing project delegation', 'Explicit Manual', 'Never bypass actual tool permissions', 'select independent ready work', 'Coordinator decisions', 'Documentation Reconciliation', 'Intermediate Hierarchy Synchronization')
    'bmad-correct-course' = @('crosses an Epic or Initiative', 'never weaken success signals')
    'bmad-decompose' = @('standing project delegation', 'child delivery')
    'bmad-brainstorm' = @('independent ideation', 'continue `/start-flow` in Automated mode')
    'bmad-retrospective' = @('standing project delegation', 'in Manual mode wait for approval')
    'bmad-architecture' = @('In Automated mode select Fast', 'In Manual mode present architecture')
    'bmad-ux' = @('in Automated mode', 'in Manual mode')
    'bmad-build' = @("item's recorded mode", '/bmad-review', 'delegated authority', 'Reconcile documentation')
    'bmad-review' = @('actual evidence', 'rerun review', 'Stop on unresolved blockers', 'Documentation reconciliation')
    'bmad-archive' = @("exact work item's recorded mode", 'same prerequisites', 'Documentation reconciliation')
    'bmad-commit' = @('Never force-push', 'separate approval', 'recorded authority', 'Documentation reconciliation')
    'bmad-merge' = @('immediate parent', 'separate approval', 'never force-push', 'Documentation reconciliation')
}
$guide = [IO.File]::ReadAllText((Join-Path $root 'docs/BMAD-WORKFLOW.md'))
foreach ($required in @(
    '## Intermediate Hierarchy Synchronization',
    'operation-specific user authorization',
    'full immutable commit IDs',
    'unaccepted or dirty Story work',
    'parent status and acceptance',
    'stop on any conflict',
    'non-force merge commit',
    'remote heads equal',
    'branch protection',
    'Test-DocumentationLinks.ps1'
)) {
    if (-not $guide.Contains($required)) { throw "Missing intermediate synchronization contract: $required" }
}
foreach ($entry in @(
    @('start-flow', 'For the recorded item only'),
    @('start-flow', 'A completed child does not authorize'),
    @('bmad-correct-course', 'with the user rather than expanding'),
    @('bmad-decompose', 'does not authorize creating or delivering child branches'),
    @('bmad-build', 'Without a matching automated record')
)) {
    $text = [IO.File]::ReadAllText((Join-Path $root ".github/prompts/$($entry[0]).prompt.md"))
    if ($text.Contains($entry[1])) { throw "Obsolete workflow gate in $($entry[0]): $($entry[1])" }
}
foreach ($required in @('2026-12-29', 'standing project delegation', 'physical action', 'never force-push', 'ROMs or secrets')) {
    $text = [IO.File]::ReadAllText((Join-Path $root '.github/copilot-instructions.md'))
    if (-not $text.Contains($required)) { throw "Missing standing delegation contract: $required" }
}
foreach ($name in $contracts.Keys) {
    $text = [IO.File]::ReadAllText((Join-Path $root ".github/prompts/$name.prompt.md"))
    foreach ($required in $contracts[$name]) {
        if (-not $text.Contains($required)) {
            throw "Missing workflow contract in ${name}: $required"
        }
        $linkChecker = Join-Path $PSScriptRoot 'Test-DocumentationLinks.ps1'
        if (-not (Test-Path -LiteralPath $linkChecker -PathType Leaf)) {
            throw 'The Documentation reconciliation link checker is missing.'
        }
        $guide = [IO.File]::ReadAllText((Join-Path $root 'docs/BMAD-WORKFLOW.md'))
        if (-not $guide.Contains('Documentation Reconciliation') -or -not $guide.Contains('Test-DocumentationLinks.ps1')) {
            throw 'The BMAD workflow guide is missing the required documentation reconciliation gate.'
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
