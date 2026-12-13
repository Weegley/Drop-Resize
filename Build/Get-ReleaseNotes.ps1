param(
    [Parameter(Mandatory=$true)][string]$BaseVersion,
    [string]$Changelog = (Join-Path $PSScriptRoot '..\CHANGELOG.md')
)
$ErrorActionPreference = 'Stop'
$text = Get-Content -LiteralPath $Changelog -Raw -Encoding UTF8
# Keep non-application sections out of the public changelog, including nested site updates.
foreach ($heading in [regex]::Matches($text, '(?m)^#{2,6}[ \t]+[^\r\n]+')) {
    $title = $heading.Value.TrimEnd()
    if (($title -match '^##\s' -and $title -notmatch '^## v\d+\.\d+\.\d+(\.\d+)?$') -or
        $title -match '^#+\s+(Web(site)?|GitHub Pages|SEO|Site|\u0421\u0430\u0439\u0442)\b') {
        throw "Unexpected section '$title'. Keep CHANGELOG.md for app versions and website history under docs/."
    }
}
$pattern = '(?ms)^## v' + [Regex]::Escape($BaseVersion) + '[ \t]*\r?\n.*?(?=^##[ \t]|\z)'
$section = [Regex]::Match($text, $pattern).Value.Trim()
if (!$section) { throw "CHANGELOG.md has no section for v$BaseVersion." }
$section
