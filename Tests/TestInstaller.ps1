# Opt-in only. This creates and removes the actual per-user registration and shortcuts.
param(
    [Parameter(Mandatory=$true)][string]$Installer,
    [string]$PreviousInstaller,
    [string]$InstallDirectory,
    [ValidateSet('Debug','Release')][string]$Configuration = 'Release'
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$setup = Get-Item -LiteralPath $Installer
$version = [Version]$setup.VersionInfo.FileVersion.Trim()
$registry = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\Weegley.DropResize_is1'
$start = Join-Path ([Environment]::GetFolderPath('Programs')) 'Drop&Resize.lnk'
$desktop = Join-Path ([Environment]::GetFolderPath('DesktopDirectory')) 'Drop&Resize.lnk'
$work = Join-Path $root ('tmp\is-' + [Guid]::NewGuid().ToString('N').Substring(0,8))
[IO.Directory]::CreateDirectory($work) | Out-Null
if (!$InstallDirectory) { $InstallDirectory = Join-Path $work 'Test Application' }
$directory = [IO.Path]::GetFullPath($InstallDirectory)
$application = Join-Path $directory 'Drop&Resize.exe'
foreach ($path in @($registry, $start, $desktop, $directory)) {
    if (Test-Path -LiteralPath $path) { throw "Refusing to replace an existing installation or shortcut at $path" }
}

function Invoke-Installer([string]$File, [string]$Options, [string]$LogName, [switch]$Reject) {
    $arguments = '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /LOG="' + $work + '\' + $LogName + '.log" ' + $Options
    $process = Start-Process -FilePath $File -ArgumentList $arguments -WindowStyle Hidden -PassThru
    if (!$process.WaitForExit(60000)) { throw "$LogName timed out. Check $work." }
    if (($process.ExitCode -eq 0) -eq [bool]$Reject) { throw "$LogName returned unexpected code $($process.ExitCode). Check $work." }
}

function Assert-Registration([Version]$Expected) {
    $record = Get-ItemProperty -LiteralPath $registry
    if ($record.DisplayName -ne 'Drop&Resize' -or $record.Publisher -ne 'Weegley' -or
        $record.DisplayVersion -ne $Expected.ToString() -or $record.InstallLocation.TrimEnd('\') -ne $directory -or
        !$record.QuietUninstallString -or (Get-Item -LiteralPath $application).VersionInfo.FileVersion -ne $Expected.ToString()) {
        throw 'Incorrect installer registration or version.'
    }
    if (Get-Process -Name 'Drop&Resize' -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $application }) {
        throw 'Silent installation started the application.'
    }
}

function Test-Portable([string]$Name) {
    $destination = Join-Path $work $Name
    Invoke-Installer $setup.FullName ('/PORTABLE=1 /TASKS=desktopicon /DIR="' + $destination + '"') $Name
    $files = @(Get-ChildItem -LiteralPath $destination -Force)
    if ($files.Count -ne 2) { throw 'Unexpected portable payload.' }
    foreach ($file in $files) {
        $original = Join-Path $work ('ZIP\DropResize\' + $file.Name)
        if ((Get-FileHash -LiteralPath $original).Hash -ne (Get-FileHash -LiteralPath $file.FullName).Hash) {
            throw "Portable file differs from ZIP: $file"
        }
    }
    $portable = Join-Path $destination 'Drop&Resize.exe'
    & $probe --portable $portable $setup.FullName
    if ($LASTEXITCODE) { throw 'Portable image processing failed.' }
}

$first = if ($PreviousInstaller) { Get-Item -LiteralPath $PreviousInstaller } else { $setup }
$initialVersion = [Version]$first.VersionInfo.FileVersion.Trim()
if ($PreviousInstaller -and $initialVersion -ge $version) { throw 'Previous installer must have a lower version.' }
# Keep the probe away from the build DLL/EXE search path.
$probe = Join-Path $work 'DropResize.Tests.exe'
Copy-Item -LiteralPath (Join-Path $root "bin\Tests\$Configuration\DropResize.Tests.exe") -Destination $probe
Expand-Archive -LiteralPath (Join-Path $setup.DirectoryName 'DropResize-Windows.zip') -DestinationPath (Join-Path $work 'ZIP')
Test-Portable 'Portable only'
foreach ($path in @($registry, $start, $desktop)) {
    if (Test-Path -LiteralPath $path) { throw "Portable extraction created $path" }
}
Invoke-Installer $setup.FullName ('/PORTABLE=1 /DIR="' + $work + '\Portable only"') 'nonempty' -Reject
try {
    Invoke-Installer $first.FullName ('/DIR="' + $directory + '"') 'install'
    Assert-Registration $initialVersion
    if (!(Test-Path -LiteralPath $start) -or (Test-Path -LiteralPath $desktop)) { throw 'Unexpected default shortcuts.' }

    $running = [Threading.Mutex]::new($false, 'Weegley.DropResize.Installed')
    try {
        Invoke-Installer $setup.FullName '' 'busy' -Reject
        Test-Portable 'Portable alongside'
    }
    finally { $running.Dispose() }
    Invoke-Installer $setup.FullName ('/PORTABLE=1 /DIR="' + $directory + '"') 'collision' -Reject
    if (Test-Path -LiteralPath $desktop) { throw 'Portable extraction created a desktop shortcut.' }
    Assert-Registration $initialVersion
    Invoke-Installer $setup.FullName '/PORTABLE=0 /TASKS=desktopicon' 'upgrade'
    Assert-Registration $version
    if ($PreviousInstaller) {
        Invoke-Installer $first.FullName '' 'downgrade' -Reject
        Assert-Registration $version
    }
    $shell = New-Object -ComObject WScript.Shell
    foreach ($link in @($start, $desktop)) {
        if ($shell.CreateShortcut($link).TargetPath -ne $application) { throw "Incorrect shortcut $link" }
    }
    foreach ($source in @("bin\$Configuration\Drop&Resize.exe",'LICENSE.txt')) {
        $destination = Join-Path $directory (Split-Path $source -Leaf)
        if ((Get-FileHash -LiteralPath (Join-Path $root $source)).Hash -ne (Get-FileHash -LiteralPath $destination).Hash) {
            throw "Installed file differs from build: $source"
        }
    }
    $running = [Threading.Mutex]::new($false, 'Weegley.DropResize.Installed')
    try { Invoke-Installer (Join-Path $directory 'unins000.exe') '' 'busy-uninstall' -Reject }
    finally { $running.Dispose() }
    Assert-Registration $version
    & $probe --installed $application $setup.FullName
    if ($LASTEXITCODE) { throw 'Installed image processing failed.' }
}
finally {
    $uninstaller = Join-Path $directory 'unins000.exe'
    if ((Test-Path -LiteralPath $uninstaller) -and (Test-Path -LiteralPath $registry) -and
        (Get-ItemProperty -LiteralPath $registry).InstallLocation.TrimEnd('\') -eq $directory) {
        Invoke-Installer $uninstaller '' 'uninstall'
    }
}
# Inno finishes deleting its own EXE from a separate process after the first one exits.
$deadline = [DateTime]::UtcNow.AddSeconds(10)
while ((Test-Path -LiteralPath $uninstaller) -and [DateTime]::UtcNow -lt $deadline) { Start-Sleep -Milliseconds 100 }
foreach ($path in @($registry, $start, $desktop, $application, $uninstaller, (Join-Path $directory 'LICENSE.txt'))) {
    if (Test-Path -LiteralPath $path) { throw "Left behind after uninstall: $path" }
}
Write-Host "PASS portable ZIP parity and isolation, silent install, busy rejection, upgrade ($initialVersion -> $version), shortcuts, registration, file hashes and uninstall"
