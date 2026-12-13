param(
    [string]$Installer = (Join-Path $PSScriptRoot '..\output\DropResize-Setup.exe'),
    [string]$OutputFolder = (Join-Path $PSScriptRoot '..\output\winget')
)

$ErrorActionPreference = 'Stop'
$file = Get-Item -LiteralPath $Installer
$version = [Version]$file.VersionInfo.FileVersion.Trim()
if ($file.Name -ne 'DropResize-Setup.exe' -or $file.VersionInfo.ProductName.Trim() -ne 'Drop&Resize' -or $version.Revision -lt 0) {
    throw 'Expected the versioned DropResize-Setup.exe from PackageRelease.ps1.'
}
$hash = (Get-FileHash -LiteralPath $file.FullName -Algorithm SHA256).Hash
$folder = [IO.Directory]::CreateDirectory((Join-Path $OutputFolder "manifests\w\Weegley\DropResize\$version")).FullName
$repo = 'https://github.com/Weegley/Drop-Resize'
$id = 'Weegley.DropResize'
$header = "PackageIdentifier: $id" + [Environment]::NewLine + "PackageVersion: $version"

@"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.version.1.12.0.schema.json
$header
DefaultLocale: en-US
ManifestType: version
ManifestVersion: 1.12.0
"@ | Set-Content -LiteralPath (Join-Path $folder "$id.yaml") -Encoding UTF8

@"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.defaultLocale.1.12.0.schema.json
$header
PackageLocale: en-US
Publisher: Weegley
PublisherUrl: https://github.com/Weegley
PublisherSupportUrl: $repo/issues
PackageName: Drop&Resize
PackageUrl: https://weegley.github.io/Drop-Resize/
License: MIT
LicenseUrl: $repo/blob/v$version/LICENSE.txt
ShortDescription: Fast, free, open-source batch image resizer for Windows with drag and drop and reusable profiles.
Moniker: dropresize
Tags:
- image-resizer
- photo-resizer
- batch-processing
ReleaseNotesUrl: $repo/releases/tag/v$version
ManifestType: defaultLocale
ManifestVersion: 1.12.0
"@ | Set-Content -LiteralPath (Join-Path $folder "$id.locale.en-US.yaml") -Encoding UTF8

# WinGet reads the uninstall command from Inno's per-user ARP entry.
@"
# yaml-language-server: `$schema=https://aka.ms/winget-manifest.installer.1.12.0.schema.json
$header
InstallerType: inno
Scope: user
InstallModes:
- interactive
- silent
- silentWithProgress
InstallerSwitches:
  Custom: /PORTABLE=0
  Silent: /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-
  SilentWithProgress: /SILENT /SUPPRESSMSGBOXES /NORESTART /SP-
  InstallLocation: '/DIR="<INSTALLPATH>"'
UpgradeBehavior: install
ProductCode: Weegley.DropResize_is1
AppsAndFeaturesEntries:
- DisplayName: Drop&Resize
  Publisher: Weegley
  DisplayVersion: $version
  ProductCode: Weegley.DropResize_is1
Installers:
- Architecture: x86
  InstallerUrl: $repo/releases/download/v$version/DropResize-Setup.exe
  InstallerSha256: $hash
ManifestType: installer
ManifestVersion: 1.12.0
"@ | Set-Content -LiteralPath (Join-Path $folder "$id.installer.yaml") -Encoding UTF8
$folder
