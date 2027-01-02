$ErrorActionPreference = 'Stop'
$fixture = Join-Path ([IO.Path]::GetTempPath()) ("bmad-skills-test-" + [guid]::NewGuid().ToString('N'))
$sync = Join-Path $PSScriptRoot 'Sync-Skills.ps1'
$names = @(
    'start-flow', 'bmad-help', 'bmad-decompose', 'bmad-brainstorm',
    'bmad-plan', 'bmad-correct-course', 'bmad-test-design', 'bmad-ux',
    'bmad-architecture', 'bmad-build', 'bmad-review', 'bmad-code-review',
    'bmad-archive', 'bmad-commit', 'bmad-merge', 'bmad-pm-sync', 'bmad-retrospective', 'cartograph'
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
    'bmad-merge' = @('immediate parent', 'separate approval', 'never force-push', 'Documentation reconciliation', 'canonical record is under')
    'bmad-pm-sync' = @('explicitly user-approved PM planning checkpoint', 'exact PM slice', 'do not rename a host-assigned branch', 'source SHA', 'clean destination checkout', 'does not archive or complete', 'Keep the Initiative open', 'keep E1–E10 Planned', 'upstream to redirect this push')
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
$pmSync = [IO.File]::ReadAllText((Join-Path $root '.github/prompts/bmad-pm-sync.prompt.md'))
foreach ($required in @(
    'production code',
    'protected ROM/save/model data',
    'approval provenance',
    'git diff --cached --check',
    'destination-before SHA',
    'source-only commit range',
    'On any conflict, stop',
    'non-force'
)) {
    if (-not $pmSync.Contains($required)) { throw "Missing PM slice sync contract: $required" }
}
$normalMerge = [IO.File]::ReadAllText((Join-Path $root '.github/prompts/bmad-merge.prompt.md'))
if (-not $normalMerge.Contains('If the work is not archived under its configured path, stop')) {
    throw 'The PM synchronization path must not weaken the normal merge archive gate.'
}
$normalCommit = [IO.File]::ReadAllText((Join-Path $root '.github/prompts/bmad-commit.prompt.md'))
if (-not $normalCommit.Contains('Require `/bmad-archive` to have prepared the archive/status changes')) {
    throw 'The PM synchronization path must not weaken the normal commit archive gate.'
}
foreach ($entry in @(
    @('start-flow', '/bmad-pm-sync'),
    @('bmad-merge', '/bmad-pm-sync')
)) {
    $text = [IO.File]::ReadAllText((Join-Path $root ".github/prompts/$($entry[0]).prompt.md"))
    if (-not $text.Contains($entry[1])) { throw "Missing PM sync routing in $($entry[0])." }
}
$workflow = [IO.File]::ReadAllText((Join-Path $root 'docs/BMAD-WORKFLOW.md'))
foreach ($required in @('/bmad-pm-sync', 'PM planning-slice entry', 'does not bypass any normal archive/commit/merge gate')) {
    if (-not $workflow.Contains($required)) { throw "Missing PM sync documentation: $required" }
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
