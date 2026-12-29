param(
    [string] $Root = (Join-Path $PSScriptRoot '..\..'),
    [string[]] $Path = @()
)

$ErrorActionPreference = 'Stop'
$rootPath = [IO.Path]::GetFullPath($Root)
if (-not (Test-Path -LiteralPath $rootPath -PathType Container)) {
    throw "Repository root does not exist: $rootPath"
}
$linkErrors = [Collections.Generic.List[string]]::new()
$ignoredRunLinks = [Collections.Generic.List[string]]::new()

function Get-MarkdownAnchors([string] $FilePath) {
    $content = [IO.File]::ReadAllText($FilePath)
    $anchors = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    $counts = [Collections.Generic.Dictionary[string, int]]::new([StringComparer]::OrdinalIgnoreCase)

    foreach ($match in [regex]::Matches($content, '(?m)^#{1,6}\s+(.+?)\s*#*\s*$')) {
        $heading = $match.Groups[1].Value
        $heading = [regex]::Replace($heading, '\[([^\]]+)\]\([^)]+\)', '$1')
        $heading = [regex]::Replace($heading, '`([^`]*)`', '$1')
        $slug = $heading.ToLowerInvariant()
        $slug = [regex]::Replace($slug, '[^\p{L}\p{N}\s-]', '')
        $slug = [regex]::Replace($slug.Trim(), '\s+', '-')
        $slug = [regex]::Replace($slug, '-+', '-').Trim('-')
        if (-not $slug) { continue }

        $suffix = 0
        if ($counts.ContainsKey($slug)) {
            $suffix = $counts[$slug]
            $counts[$slug] = $suffix + 1
            $slug = "$slug-$suffix"
        } else {
            $counts[$slug] = 1
        }
        [void]$anchors.Add($slug)
    }

    foreach ($match in [regex]::Matches($content, '(?i)\b(?:id|name)\s*=\s*["'']([^"'']+)["'']')) {
        [void]$anchors.Add($match.Groups[1].Value)
    }
    return ,$anchors
}

function Get-LinkLine([string] $Content, [int] $Index) {
    return ([regex]::Matches($Content.Substring(0, $Index), "`n").Count + 1)
}

function Test-LinkTarget([string] $SourcePath, [int] $Line, [string] $Target, [Collections.Generic.List[string]] $ErrorList, [Collections.Generic.List[string]] $IgnoredRunLinks) {
    $destination = $Target.Trim()
    if ($destination.StartsWith('<') -and $destination.EndsWith('>')) {
        $destination = $destination.Substring(1, $destination.Length - 2)
    }
    if (-not $destination -or $destination -match '^(?i:[a-z][a-z0-9+.-]*:|//)') { return $true }

    $destination = [Uri]::UnescapeDataString($destination)
    $fragment = ''
    $hashIndex = $destination.IndexOf('#')
    if ($hashIndex -ge 0) {
        $fragment = $destination.Substring($hashIndex + 1)
        $destination = $destination.Substring(0, $hashIndex)
    }
    $queryIndex = $destination.IndexOf('?')
    if ($queryIndex -ge 0) { $destination = $destination.Substring(0, $queryIndex) }

    if ($destination) {
        $pathPart = $destination.Replace('/', [IO.Path]::DirectorySeparatorChar)
        if ($destination.StartsWith('/')) {
            $candidate = Join-Path $rootPath $destination.TrimStart('/', '\')
        } else {
            $candidate = Join-Path (Split-Path -Parent $SourcePath) $pathPart
        }
        $targetPath = [IO.Path]::GetFullPath($candidate)
    } else {
        $targetPath = $SourcePath
    }

    $relativeSource = [IO.Path]::GetRelativePath($rootPath, $SourcePath)
    if (-not (Test-Path -LiteralPath $targetPath)) {
        $runRoot = [IO.Path]::GetFullPath((Join-Path $rootPath 'runs'))
        $runPrefix = $runRoot + [IO.Path]::DirectorySeparatorChar
        if ($targetPath.Equals($runRoot, [StringComparison]::OrdinalIgnoreCase) -or
            $targetPath.StartsWith($runPrefix, [StringComparison]::OrdinalIgnoreCase)) {
            $IgnoredRunLinks.Add("$relativeSource`:$Line $Target")
            return $true
        }
        $ErrorList.Add("$relativeSource`:$Line link target does not exist: $Target")
        return $false
    }
    if (-not $fragment) { return $true }

    if (Test-Path -LiteralPath $targetPath -PathType Container) {
        $ErrorList.Add("$relativeSource`:$Line cannot verify fragment on a directory: $Target")
        return $false
    }

    if ($fragment -match '^L(?<start>\d+)(?:-L(?<end>\d+))?$') {
        $endLine = if ($Matches['end']) { [int]$Matches['end'] } else { [int]$Matches['start'] }
        $lineCount = [IO.File]::ReadAllLines($targetPath).Length
        if ([int]$Matches['start'] -le $lineCount -and $endLine -le $lineCount) { return $true }
        $ErrorList.Add("$relativeSource`:$Line line fragment is outside the target: $Target")
        return $false
    }

    $anchors = $anchorCache[$targetPath]
    if ($null -eq $anchors) {
        $anchors = Get-MarkdownAnchors $targetPath
        $anchorCache[$targetPath] = $anchors
    }
    if ([IO.Path]::GetExtension($targetPath) -notin @('.md', '.markdown', '.html', '.htm')) {
        $ErrorList.Add("$relativeSource`:$Line cannot verify fragment on a non-document target: $Target")
        return $false
    }
    if (-not $anchors.Contains($fragment)) {
        $ErrorList.Add("$relativeSource`:$Line heading or anchor does not exist: $Target")
        return $false
    }
    return $true
}

$files = [Collections.Generic.List[string]]::new()
if ($Path.Count -gt 0) {
    foreach ($item in $Path) {
        $candidate = if ([IO.Path]::IsPathRooted($item)) { $item } else { Join-Path $rootPath $item }
        $fullPath = [IO.Path]::GetFullPath($candidate)
        if (-not (Test-Path -LiteralPath $fullPath -PathType Leaf)) {
            throw "Markdown file does not exist: $item"
        }
        $files.Add($fullPath)
    }
} else {
    foreach ($directory in @('docs', '.github', '_bmad-output')) {
        $directoryPath = Join-Path $rootPath $directory
        if (Test-Path -LiteralPath $directoryPath -PathType Container) {
            foreach ($file in Get-ChildItem -LiteralPath $directoryPath -Recurse -File -Filter '*.md') {
                $files.Add($file.FullName)
            }
        }
    }
    foreach ($file in Get-ChildItem -LiteralPath $rootPath -File -Filter '*.md') {
        $files.Add($file.FullName)
    }
}

$files = @($files | Sort-Object -Unique)
$anchorCache = @{}
$errors = 0
foreach ($filePath in $files) {
    $content = [IO.File]::ReadAllText($filePath)
    $linkContent = [regex]::Replace($content, '(?ms)^(```|~~~).*?^\1\s*$', '')
    $targets = [Collections.Generic.List[object]]::new()
    foreach ($match in [regex]::Matches($linkContent, '!?\[[^\]]*\]\(\s*(?<target><[^>]+>|[^)\s]+)(?:\s+[^)]*)?\)')) {
        $targets.Add([pscustomobject]@{
            Line = Get-LinkLine $linkContent $match.Index
            Target = $match.Groups['target'].Value
        })
    }
    foreach ($match in [regex]::Matches($linkContent, '(?m)^\s{0,3}\[[^\]]+\]:\s*(?<target><[^>]+>|\S+)')) {
        $targets.Add([pscustomobject]@{
            Line = Get-LinkLine $linkContent $match.Index
            Target = $match.Groups['target'].Value
        })
    }
    foreach ($entry in $targets) {
        if (-not (Test-LinkTarget $filePath $entry.Line $entry.Target $linkErrors $ignoredRunLinks)) { $errors++ }
    }
}

if ($errors -gt 0) {
    foreach ($message in $linkErrors) { Write-Output $message }
    Write-Output "Found $errors broken local Markdown link(s) across $($files.Count) file(s)."
    exit 1
}
if ($ignoredRunLinks.Count -gt 0) {
    Write-Output "Skipped $($ignoredRunLinks.Count) unavailable link(s) under runs/; these ignored runtime artifacts are not repository files. Example: $($ignoredRunLinks[0])"
}
Write-Output "Validated local Markdown links in $($files.Count) file(s)."
exit 0
