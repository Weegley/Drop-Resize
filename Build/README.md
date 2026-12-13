# Building Drop&Resize for Windows

Use a Visual Studio Developer PowerShell with MSBuild, the .NET Framework 4.8 targeting pack and PowerShell 7 on x64 Windows. Run these commands from the repository root. Local revision 1 is a test value.

```powershell
$ErrorActionPreference = 'Stop'
msbuild 'Drop&Resize.sln' /p:Configuration=Release '/p:Platform=Any CPU' /p:BuildRevision=1 /m:1 /nologo
if ($LASTEXITCODE) { throw 'Build failed' }
.\Tests\RunTests.ps1 -Configuration Release -SkipBuild
$compiler = .\Build\Get-InnoSetup.ps1
$package = .\Build\PackageRelease.ps1 -ExpectedRevision 1 -IsccPath $compiler
$package
```

`Get-InnoSetup.ps1` downloads the [official compiler](https://github.com/jrsoftware/issrc/releases/tag/is-7_1_1), checks its SHA-256 and extracts Inno Setup 7.1.1 under `tmp\inno`. For an offline build, pass an existing `ISCC.exe` path instead. Supply `-PortableOnly` to skip Setup when testing just the ZIP.

The worker and updater are embedded in the main AnyCPU application. Packaging stages only `Drop&Resize.exe` and `LICENSE.txt` once. The ZIP retains its `DropResize\` folder. Inno reads the EXE version, uses the project icon and builds Setup from the same files. Packaging checks the EXE against `BaseVersion.BuildRevision` and checks both Setup version strings. Look under `output` for both downloads and the release notes.

## Installation modes

The wizard defaults to installation for the current user, with a Start menu shortcut and an optional desktop shortcut. Setup checks for .NET Framework 4.8 and stops if it is missing. It never installs the framework or starts the app silently. The installer uses the Windows language where supported. Use `/LANG=en` or `/LANG=ru` to override it.

```powershell
# Install or upgrade silently. Omit /DIR on upgrades to reuse the registered path.
.\output\DropResize-Setup.exe /PORTABLE=0 /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-

# Extract to a new or empty folder without registering or changing an installation.
.\output\DropResize-Setup.exe /PORTABLE=1 /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /DIR="D:\Apps\DropResize Portable"

# Silent removal for the default installation path.
& "$env:LOCALAPPDATA\Programs\DropResize\unins000.exe" /VERYSILENT /SUPPRESSMSGBOXES /NORESTART
```

**Unpack portable** defaults to a separate `DropResize Portable` folder on the desktop. Setup skips shortcuts, [uninstaller generation](https://jrsoftware.org/inno-setup/documentation/topic_setup_uninstallable.htm) and [Windows registration](https://jrsoftware.org/inno-setup/documentation/topic_setup_createuninstallregkey.htm). Delete that folder to remove the portable files. Both modes still use `%APPDATA%\Drop&Resize` for shared profiles and settings. Windows Forms stores window preferences per user and executable path. Both modes migrate these preferences on the first run of a new version in the same folder. Uninstall leaves user data intact.

## Updates and identity

Keep `AppId=Weegley.DropResize` stable. Inno records `InstallLocation` and `DisplayVersion` under `HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\Weegley.DropResize_is1`. The application and updater compare that registered path plus the file name with the running EXE. A custom install folder works and other copies remain portable. A missing entry or a manually moved EXE is treated as portable. Use Setup to repair registration. Keep the ZIP outside the installed folder.

Both modes read the latest GitHub Release. Each waits for its own asset. Portable updates retain the ZIP copy and restart flow. Installed updates verify the release URL, SHA-256 and file version, wait for the application to exit, then run Setup with `/PORTABLE=0 /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-`. The in-app helper checks the exit code, installation path and updated EXE version before relaunching. Direct silent installs do not launch the app. A missing or incorrect digest prevents installation. The digest checks integrity. Setup has no publisher signature.

Setup serializes runs with a mutex, checks the installed app's mutex before replacing or removing files, and rejects downgrades or moves during upgrades. Close the application and retry if an unattended upgrade reports it is busy. Running portable copies do not hold this mutex.

## Verification and release

Run the [installer tests](../Tests/README.md) under a clean Windows account. The test temporarily registers the application, creates shortcuts and uninstalls it.

```powershell
.\Tests\TestInstaller.ps1 -Installer $package.InstallerPath
# With an earlier locally built Setup, also check upgrade and downgrade behavior.
.\Tests\TestInstaller.ps1 -Installer $package.InstallerPath -PreviousInstaller 'D:\Test\previous.exe'
```

For a manual check, switch modes with Back, check both paths, unpack portable and launch it. Install in a separate folder, resize an image, change a profile and close the app. Upgrade and verify the profile, window settings, Windows version entry and shortcuts. Remove the installation and confirm that portable still runs.

The release workflow uses the exact commit and `github.run_number` for the fourth version component. It tests the build and both packages, checks an existing tag against that commit and publishes both files in one release on `master`. Documentation changes are excluded. Keep generated files out of Git.

## Preparing a future WinGet submission

```powershell
$folder = .\Build\New-WinGetManifest.ps1 -Installer $package.InstallerPath
winget validate --manifest $folder --disable-interactivity
```

This generates version, locale and installer YAML under `output\winget\manifests\w\Weegley\DropResize\<version>`. The candidate ID is `Weegley.DropResize` and the moniker is `dropresize`. The [installer architecture](https://jrsoftware.org/inno-setup/documentation/topic_setup_setuparchitecture.htm) is x86. The application runs as AnyCPU. WinGet uses the per-user Inno product code and registered uninstall commands. Use `InstallLocation` to find the uninstaller for a custom folder.

Local manifests are examples. After an approved release, download the published Setup and regenerate the manifests from those exact bytes. Verify the versioned URL, hash and registry version, run validation, then test local-manifest installation, upgrade and removal in a clean VM. Review Microsoft's [manifest guidance](https://learn.microsoft.com/en-us/windows/package-manager/package/manifest) and [submission process](https://learn.microsoft.com/en-us/windows/package-manager/package/repository) before requesting approval for a separate pull request. The release workflow does not submit to WinGet.
