param(
    [string] $Root = (Join-Path $PSScriptRoot '..\..'),
    [switch] $Write
)

$ErrorActionPreference = 'Stop'
$names = @(
    'start-flow', 'bmad-help', 'bmad-decompose', 'bmad-brainstorm',
    'bmad-plan', 'bmad-correct-course', 'bmad-test-design', 'bmad-ux',
    'bmad-architecture', 'bmad-build', 'bmad-review', 'bmad-code-review',
    'bmad-archive', 'bmad-commit', 'bmad-merge', 'bmad-pm-sync', 'bmad-retrospective', 'cartograph'
)
$generated = @{}
$errorsFound = @()

$promptDirectory = Join-Path $Root '.github/prompts'
$skillDirectory = Join-Path $Root '.github/skills'
if (Test-Path -LiteralPath $promptDirectory -PathType Container) {
    foreach ($file in Get-ChildItem -LiteralPath $promptDirectory -File -Filter '*.prompt.md') {
        $stem = $file.Name.Substring(0, $file.Name.Length - '.prompt.md'.Length)
        if (($stem -like 'bmad-*' -or $stem -in @('start-flow', 'cartograph')) -and $stem -notin $names) {
            $errorsFound += "Unregistered BMAD prompt: $($file.FullName)"
        }
    }
}
if (Test-Path -LiteralPath $skillDirectory -PathType Container) {
    foreach ($directory in Get-ChildItem -LiteralPath $skillDirectory -Directory) {
        if (($directory.Name -like 'bmad-*' -or $directory.Name -in @('start-flow', 'cartograph')) -and $directory.Name -notin $names) {
            $errorsFound += "Unregistered BMAD skill: $($directory.FullName)"
        }
    }
}

foreach ($name in $names) {
    $prompt = Join-Path $Root ".github/prompts/$name.prompt.md"
    if (-not (Test-Path -LiteralPath $prompt -PathType Leaf)) {
        $errorsFound += "Missing prompt: $prompt"
        continue
    }

    $content = [IO.File]::ReadAllText($prompt).Replace("`r`n", "`n")
    $match = [regex]::Match($content, '(?s)\A---\n(.*?)\n---\n(.*)\z')
    if (-not $match.Success) {
        $errorsFound += "Invalid frontmatter: $prompt"
        continue
    }

    $descriptions = [regex]::Matches($match.Groups[1].Value, '(?m)^description:\s*(.+)$')
    if ($descriptions.Count -ne 1) {
        $errorsFound += "Expected one description: $prompt"
        continue
    }
    $description = $descriptions[0].Groups[1].Value.Trim()
    if ($description.Length -ge 2 -and $description[0] -eq "'" -and $description[$description.Length - 1] -eq "'") {
        $description = $description.Substring(1, $description.Length - 2).Replace("''", "'")
    } elseif ($description.StartsWith('"')) {
        try {
            $description = ConvertFrom-Json -InputObject $description
        } catch {
            $errorsFound += "Invalid quoted description: $prompt"
            continue
        }
    }
    if ([string]::IsNullOrWhiteSpace($description)) {
        $errorsFound += "Empty description: $prompt"
        continue
    }
    $quoted = ConvertTo-Json -InputObject "Skill: $description" -Compress
    $generated[$name] = "---`nname: $name`ndescription: $quoted`n---`n" + $match.Groups[2].Value
}

if ($errorsFound.Count -gt 0) {
    $errorsFound | ForEach-Object { [Console]::Error.WriteLine($_) }
    exit 1
}

$encoding = [Text.UTF8Encoding]::new($false)
foreach ($name in $names) {
    $skill = Join-Path $Root ".github/skills/$name/SKILL.md"
    if ($Write) {
        $directory = Split-Path -Parent $skill
        [IO.Directory]::CreateDirectory($directory) | Out-Null
        [IO.File]::WriteAllText($skill, $generated[$name], $encoding)
    } elseif (-not (Test-Path -LiteralPath $skill -PathType Leaf)) {
        $errorsFound += "Missing skill: $skill"
    } elseif ([IO.File]::ReadAllText($skill).Replace("`r`n", "`n") -cne $generated[$name]) {
        $errorsFound += "Skill differs from prompt: $skill"
    }
}

if ($errorsFound.Count -gt 0) {
    $errorsFound | ForEach-Object { [Console]::Error.WriteLine($_) }
    exit 1
}
Write-Output "$(if ($Write) { 'Generated' } else { 'Verified' }) $($names.Count) prompt/skill pairs."
exit 0
