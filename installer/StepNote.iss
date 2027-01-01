#ifndef AppVersion
  #define AppVersion "2.3.0"
#endif

[Setup]
AppId={{92351D1C-2A52-4877-8563-2745B23EBC47}
AppName=StepNote
AppVersion={#AppVersion}
AppVerName=StepNote {#AppVersion}
AppPublisher=shark6438
AppPublisherURL=https://github.com/shark6438/StepNote
AppSupportURL=https://github.com/shark6438/StepNote/issues
AppUpdatesURL=https://github.com/shark6438/StepNote/releases
DefaultDirName={localappdata}\Programs\StepNote
DefaultGroupName=StepNote
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\dist
OutputBaseFilename=StepNote-Setup
SetupIconFile=..\src\StepNote\StepNote.ico
UninstallDisplayIcon={app}\StepNote.exe
UninstallDisplayName=StepNote {#AppVersion}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
LicenseFile=..\LICENSE
AllowNoIcons=yes
SetupLogging=yes
VersionInfoVersion={#AppVersion}
VersionInfoProductName=StepNote
VersionInfoDescription=StepNote Setup
VersionInfoCompany=shark6438

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; GroupDescription: "Additional tasks:"; Flags: unchecked
Name: "autostart"; Description: "Start StepNote in the system tray when I sign in"; GroupDescription: "Additional tasks:"; Flags: unchecked checkedonce

[Files]
Source: "..\dist\StepNote.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\StepNote"; Filename: "{app}\StepNote.exe"
Name: "{autodesktop}\StepNote"; Filename: "{app}\StepNote.exe"; Tasks: desktopicon

[Run]
Filename: "{sys}\icacls.exe"; Parameters: """{app}\StepNote.exe"" /setintegritylevel Medium"; Flags: runhidden; StatusMsg: "Configuring StepNote..."; AfterInstall: ApplyStartupChoice
Filename: "{app}\StepNote.exe"; Description: "Launch StepNote"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{app}\StepNote.exe"; Parameters: "--remove-startup"; Flags: runhidden; RunOnceId: "StepNoteRemoveStartup"

[Code]
var
  StartupPath: String;
  StartupWasEnabled: Boolean;

function AlreadyEnabled(const ExePath: String): Boolean;
var
  Command, ShortcutPath, Target, Arguments: String;
  Shell, Shortcut: Variant;
begin
  Result := RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'StepNote', Command)
    and (CompareText(Trim(Command), '"' + ExePath + '" --tray') = 0);
  if Result then Exit;
  ShortcutPath := ExpandConstant('{userstartup}\StepNote.lnk');
  if not FileExists(ShortcutPath) then Exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    Shortcut := Shell.CreateShortcut(ShortcutPath);
    Target := Shortcut.TargetPath;
    Arguments := Shortcut.Arguments;
    Result := (CompareText(Target, ExePath) = 0)
      and (CompareText(Trim(Arguments), '--tray') = 0);
  except
    Log('Could not read legacy StepNote shortcut. Leaving it intact.');
  end;
end;

procedure CurPageChanged(CurPageID: Integer);
var
  NewPath, Arg: String;
  I: Integer;
begin
  if (CurPageID <> wpSelectTasks) or WizardSilent then Exit;
  NewPath := ExpandConstant('{app}\StepNote.exe');
  if CompareText(NewPath, StartupPath) = 0 then Exit;
  StartupPath := NewPath;
  StartupWasEnabled := AlreadyEnabled(NewPath);
  for I := 1 to ParamCount do begin
    Arg := Uppercase(ParamStr(I));
    if (Pos('/TASKS=', Arg) = 1) or (Pos('/MERGETASKS=', Arg) = 1) or
       (Pos('/LOADINF=', Arg) = 1) then Exit;
  end;
  if StartupWasEnabled then WizardSelectTasks('autostart')
  else WizardSelectTasks('!autostart');
end;

procedure ApplyStartupChoice;
var
  ExePath, Action: String;
  ResultCode: Integer;
begin
  ExePath := ExpandConstant('{app}\StepNote.exe');
  if WizardIsTaskSelected('autostart') then begin
    if AlreadyEnabled(ExePath) then Exit;
    Action := '--enable-startup';
  end else begin
    { Silent upgrades and fresh installs must not remove any existing registration. }
    if WizardSilent or not StartupWasEnabled or (CompareText(ExePath, StartupPath) <> 0) then Exit;
    Action := '--remove-startup';
  end;
  if not Exec(ExePath, Action, ExpandConstant('{app}'), SW_HIDE, ewWaitUntilTerminated, ResultCode)
     or (ResultCode <> 0) then begin
    Log('Could not update startup registration: ' + IntToStr(ResultCode));
    if not WizardSilent then
      MsgBox('StepNote was installed, but the sign-in setting could not be changed. Check for another copy of StepNote and use the tray menu to manage startup.', mbInformation, MB_OK);
  end;
end;
