param(
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Release',
    [Nullable[int]]$ExpectedRevision,
    [string]$OutputFolder,
    [string]$IsccPath = 'ISCC.exe',
    [switch]$PortableOnly
)

$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$applicationPath = Join-Path $projectRoot ("bin\$Configuration\Drop&Resize.exe")
$version = [Version][Diagnostics.FileVersionInfo]::GetVersionInfo($applicationPath).FileVersion
[xml]$project = Get-Content -LiteralPath (Join-Path $projectRoot 'Drop&Resize.csproj') -Raw
$baseVersion = $project.SelectSingleNode('//*[local-name()="BaseVersion"]').InnerText
if ($null -eq $ExpectedRevision) { $ExpectedRevision = $version.Revision }
if ($version.ToString() -ne "$baseVersion.$ExpectedRevision") {
    throw "Binary version $version does not match expected release $baseVersion.$ExpectedRevision."
}

if (-not $OutputFolder) { $OutputFolder = Join-Path $projectRoot 'output' }
$outputRoot = [IO.Path]::GetFullPath($OutputFolder)
[IO.Directory]::CreateDirectory($outputRoot) | Out-Null
$stagingFolder = Join-Path $outputRoot ('package-' + [Guid]::NewGuid().ToString('N'))
$packageFolder = Join-Path $stagingFolder 'DropResize'
[IO.Directory]::CreateDirectory($packageFolder) | Out-Null
$archivePath = Join-Path $outputRoot 'DropResize-Windows.zip'
$installerPath = $null
try {
    # Package an explicit allowlist: profiles, caches, test tools and local settings must stay local.
    Copy-Item -LiteralPath $applicationPath -Destination $packageFolder
    Copy-Item -LiteralPath (Join-Path $projectRoot 'LICENSE.txt') -Destination $packageFolder
    # Both packages consume the same immutable pair of files. Never accept a stale Setup.
    if (-not $PortableOnly) {
        & $IsccPath --quiet "--define=Payload=$packageFolder" "--output-dir=$stagingFolder" (Join-Path $PSScriptRoot 'DropResize.iss') | Out-Host
        if ($LASTEXITCODE -ne 0) { throw "Inno Setup failed with exit code $LASTEXITCODE." }
        $setup = Get-Item -LiteralPath (Join-Path $stagingFolder 'DropResize-Setup.exe')
        if ($setup.VersionInfo.FileVersion.Trim() -ne $version.ToString() -or $setup.VersionInfo.ProductVersion.Trim() -ne $version.ToString()) {
            throw "Setup version does not match $version."
        }
        $installerPath = Join-Path $outputRoot $setup.Name
        Copy-Item -LiteralPath $setup.FullName -Destination $installerPath -Force
    }
    Compress-Archive -LiteralPath $packageFolder -DestinationPath $archivePath -Force
}
finally {
    $resolvedStaging = [IO.Path]::GetFullPath($stagingFolder)
    if (-not $resolvedStaging.StartsWith($outputRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw 'Package cleanup target is outside the output directory.'
    }
    Remove-Item -LiteralPath $resolvedStaging -Recurse -Force
}

$notes = & (Join-Path $PSScriptRoot 'Get-ReleaseNotes.ps1') -BaseVersion $baseVersion
$notesPath = Join-Path $outputRoot 'release-notes.md'
[IO.File]::WriteAllText($notesPath, $notes, (New-Object Text.UTF8Encoding($false)))
[pscustomobject]@{ Version = $version.ToString(); ArchivePath = $archivePath; InstallerPath = $installerPath; NotesPath = $notesPath }
