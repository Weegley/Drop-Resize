# Fetch the same stable compiler locally and on the Windows runner, without installing it globally.
$ErrorActionPreference = 'Stop'
$version = '7.1.1'
$sha256 = '8A5A6711C3766A6E5FB74F280BA0E3551E719CE94538D901FDBD1F8F9920B3F0'
$tools = Join-Path (Split-Path $PSScriptRoot -Parent) 'tmp\inno'
$folder = Join-Path $tools $version
$compiler = Join-Path $folder 'ISCC.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    [IO.Directory]::CreateDirectory($tools) | Out-Null
    $download = Join-Path $tools "innosetup-$version-x64.exe"
    $tag = 'is-' + $version.Replace('.', '_')
    Invoke-WebRequest "https://github.com/jrsoftware/issrc/releases/download/$tag/innosetup-$version-x64.exe" -OutFile $download -UseBasicParsing
    if ((Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash -ne $sha256) { throw 'Inno Setup checksum mismatch.' }
    $arguments = '/PORTABLE=1 /CURRENTUSER /VERYSILENT /NORESTART /SUPPRESSMSGBOXES /SP- /NOICONS /DIR="' + $folder + '"'
    $process = Start-Process -FilePath $download -ArgumentList $arguments -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0) { throw "Inno Setup extraction failed ($($process.ExitCode))." }
}
if ((& $compiler --version) -ne $version) { throw "Expected ISCC $version." }
$compiler
