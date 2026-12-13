#define AppExe "Drop&Resize.exe"
#define AppVersion GetVersionNumbersString(Payload + "\" + AppExe)
#if Ver < EncodeVer(7, 1, 1)
  #error Inno Setup 7.1.1 or newer is required
#endif

[Setup]
; Permanent identity used by the app and WinGet (uninstall key ends in _is1).
AppId=Weegley.DropResize
AppName=Drop&Resize
AppVersion={#AppVersion}
AppPublisher=Weegley
AppPublisherURL=https://github.com/Weegley/Drop-Resize
AppUpdatesURL=https://github.com/Weegley/Drop-Resize/releases
AppSupportURL=https://github.com/Weegley/Drop-Resize/issues
VersionInfoVersion={#AppVersion}
VersionInfoTextVersion={#AppVersion}
VersionInfoProductVersion={#AppVersion}
VersionInfoProductTextVersion={#AppVersion}
VersionInfoCompany=Weegley
VersionInfoProductName=Drop&Resize
OutputBaseFilename=DropResize-Setup
SetupIconFile=..\DropResize_icon_multi.ico
InfoBeforeFile={#Payload}\LICENSE.txt
SetupArchitecture=x86
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\DropResize
DisableDirPage=no
DisableProgramGroupPage=yes
Uninstallable=not IsPortable
CreateUninstallRegKey=not IsPortable
ShowLanguageDialog=no
UninstallDisplayName=Drop&Resize
UninstallDisplayIcon={app}\{#AppExe}
WizardStyle=modern
Compression=lzma2
SolidCompression=yes
; Never discard a live batch for an unattended upgrade.
SetupMutex=Weegley.DropResize.Setup
CloseApplications=no
RestartApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"

[Messages]
en.InfoBeforeClickLabel=Click Next to continue.
ru.InfoBeforeClickLabel=Чтобы продолжить, нажмите «Далее».
en.HelpTextNote=/PORTABLE=1%nUnpack without installation. Use /DIR to choose the destination.
ru.HelpTextNote=/PORTABLE=1%nРаспаковать без установки. Папку можно задать через /DIR.

[CustomMessages]
en.ModeTitle=Installation mode
ru.ModeTitle=Режим установки
en.ModePrompt=How would you like to use Drop&Resize?
ru.ModePrompt=Как вы хотите использовать Drop&Resize?
en.ModeHint=Both options include the same application. Portable copies update via ZIP and have no shortcuts or uninstaller.
ru.ModeHint=Оба варианта содержат одну и ту же программу. У portable-версии нет ярлыков и деинсталлятора. Обновления загружаются в формате ZIP.
en.InstallMode=Install for the current user (recommended)
ru.InstallMode=Установить для текущего пользователя (рекомендуется)
en.PortableMode=Unpack portable
ru.PortableMode=Распаковать portable
en.Destination=Destination folder
ru.Destination=Папка для распаковки
en.InstallDir=Setup will install the application in this folder.
ru.InstallDir=Программа будет установлена в эту папку.
en.PortableReady=Only the application and MIT license will be copied.
ru.PortableReady=В папку будут скопированы только программа и лицензия MIT.
en.PortableConfirm=Click Unpack to continue or Back to choose another folder.
ru.PortableConfirm=Нажмите «Распаковать», чтобы продолжить, или «Назад», чтобы выбрать другую папку.
en.PortableDir=Choose a new or empty folder for the portable copy.
ru.PortableDir=Выберите новую или пустую папку для portable-версии.
en.Unpack=Unpack
ru.Unpack=Распаковать
en.PortableDone=Portable files unpacked. Run Drop&Resize.exe from the selected folder.
ru.PortableDone=Файлы распакованы. Запустите Drop&Resize.exe из выбранной папки.
en.Busy=Close Drop&Resize and try again.
ru.Busy=Закройте Drop&Resize и повторите попытку.
en.Move=Uninstall Drop&Resize before changing its installation folder.
ru.Move=Для смены папки установки сначала удалите установленную копию.
en.Newer=A newer version of Drop&Resize is already installed.
ru.Newer=Уже установлена более новая версия Drop&Resize.
en.Framework=Drop&Resize requires .NET Framework 4.8 or later. Install it from Microsoft and run Setup again.
ru.Framework=Для Drop&Resize требуется .NET Framework 4.8 или новее. Установите его с сайта Microsoft и повторите запуск.

[Tasks]
Name: desktopicon; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked; Check: not IsPortable

[Files]
Source: "{#Payload}\{#AppExe}"; DestDir: "{app}"; Flags: replacesameversion
Source: "{#Payload}\LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Drop&Resize"; Filename: "{app}\{#AppExe}"; Check: not IsPortable
Name: "{userdesktop}\Drop&Resize"; Filename: "{app}\{#AppExe}"; Tasks: desktopicon; Check: not IsPortable

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,Drop&&Resize}"; Flags: postinstall nowait skipifsilent unchecked

[Code]
const
  UninstallKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\Weegley.DropResize_is1';
var
  ModePage: TInputOptionWizardPage;
  InstallDir, PortableDir: String;
  Portable: Boolean;

function IsPortable(): Boolean;
begin
  Result := Portable;
end;

function AppBusy(): Boolean;
begin
  Result := CheckForMutexes('Weegley.DropResize.Installed');
end;

function InitializeUninstall(): Boolean;
begin
  Result := not AppBusy();
  if not Result then
    SuppressibleMsgBox(CustomMessage('Busy'), mbError, MB_OK, IDOK);
end;

function InitializeSetup(): Boolean;
begin
  Portable := ExpandConstant('{param:PORTABLE|0}') = '1';
  Result := IsDotNetInstalled(net48, 0);
  if not Result then
    SuppressibleMsgBox(CustomMessage('Framework'), mbError, MB_OK, IDOK);
end;

procedure InitializeWizard();
begin
  ModePage := CreateInputOptionPage(wpWelcome, CustomMessage('ModeTitle'),
    CustomMessage('ModePrompt'), CustomMessage('ModeHint'), True, False);
  ModePage.Add(CustomMessage('InstallMode'));
  ModePage.Add(CustomMessage('PortableMode'));
  ModePage.SelectedValueIndex := Ord(Portable);
  InstallDir := WizardForm.DirEdit.Text;
  PortableDir := ExpandConstant('{userdesktop}\DropResize Portable');
  if Portable and (ExpandConstant('{param:DIR|}') = '') then
    WizardForm.DirEdit.Text := PortableDir;
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  { Updater and WinGet request the installed mode explicitly. }
  Result := ((PageID = ModePage.ID) and (ExpandConstant('{param:PORTABLE|}') <> '')) or
    ((PageID = wpSelectDir) and not Portable and RegKeyExists(HKCU, UninstallKey)) or
    ((PageID = wpSelectTasks) and Portable);
end;

function NextButtonClick(PageID: Integer): Boolean;
begin
  Result := True;
  { Back and Next must never carry the installation path over to portable mode. }
  if (PageID = ModePage.ID) and (Portable <> (ModePage.SelectedValueIndex = 1)) then
  begin
    if Portable then
    begin
      PortableDir := WizardForm.DirEdit.Text;
      WizardForm.DirEdit.Text := InstallDir;
    end else
    begin
      InstallDir := WizardForm.DirEdit.Text;
      WizardForm.DirEdit.Text := PortableDir;
    end;
    Portable := not Portable;
  end;
end;

procedure CurPageChanged(PageID: Integer);
begin
  if not Portable then
  begin
    if PageID = wpSelectDir then
      WizardForm.SelectDirLabel.Caption := CustomMessage('InstallDir');
    exit;
  end;
  case PageID of
    wpSelectDir:
      begin
        WizardForm.PageNameLabel.Caption := CustomMessage('Destination');
        WizardForm.PageDescriptionLabel.Caption := CustomMessage('PortableReady');
        WizardForm.SelectDirLabel.Caption := CustomMessage('PortableDir');
      end;
    wpReady:
      begin
        WizardForm.PageNameLabel.Caption := CustomMessage('PortableMode');
        WizardForm.PageDescriptionLabel.Caption := CustomMessage('PortableReady');
        WizardForm.ReadyLabel.Caption := CustomMessage('PortableConfirm');
        WizardForm.ReadyMemo.Text := WizardDirValue();
        WizardForm.NextButton.Caption := CustomMessage('Unpack');
      end;
    wpInstalling:
      begin
        WizardForm.PageNameLabel.Caption := CustomMessage('PortableMode');
        WizardForm.PageDescriptionLabel.Caption := CustomMessage('PortableReady');
      end;
    wpFinished:
      begin
        WizardForm.FinishedHeadingLabel.Caption := CustomMessage('PortableMode');
        WizardForm.FinishedLabel.Caption := CustomMessage('PortableDone');
      end;
  end;
end;

function FolderHasFiles(const Folder: String): Boolean;
var
  Entry: TFindRec;
begin
  Result := False;
  if FindFirst(AddBackslash(Folder) + '*', Entry) then
  try
    repeat
      if (Entry.Name <> '.') and (Entry.Name <> '..') then
      begin
        Result := True;
        exit;
      end;
    until not FindNext(Entry);
  finally
    FindClose(Entry);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ExistingVersion, NewVersion: Int64;
  PreviousDir, Destination: String;
  Registered, SameDir: Boolean;
begin
  Result := '';
  Destination := RemoveBackslashUnlessRoot(ExpandConstant('{app}'));
  Registered := RegQueryStringValue(HKCU, UninstallKey, 'InstallLocation', PreviousDir);
  SameDir := Registered and PathSame(RemoveBackslashUnlessRoot(PreviousDir), Destination);
  if Portable then
  begin
    if SameDir or FolderHasFiles(Destination) then
      Result := CustomMessage('PortableDir');
    exit;
  end;
  { Keep the ARP record and the installed binary together, even with /DIR or a stale download. }
  if Registered and not SameDir then
    Result := CustomMessage('Move')
  else if AppBusy() then
    Result := CustomMessage('Busy')
  else if GetPackedVersion(ExpandConstant('{app}\{#AppExe}'), ExistingVersion) and
          StrToVersion('{#AppVersion}', NewVersion) and (ComparePackedVersion(ExistingVersion, NewVersion) > 0) then
    Result := CustomMessage('Newer');
end;
