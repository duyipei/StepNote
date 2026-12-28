#ifndef AppVersion
  #define AppVersion "2.0.0"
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

[Files]
Source: "..\dist\StepNote.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\StepNote"; Filename: "{app}\StepNote.exe"
Name: "{autodesktop}\StepNote"; Filename: "{app}\StepNote.exe"; Tasks: desktopicon

[Run]
Filename: "{sys}\icacls.exe"; Parameters: """{app}\StepNote.exe"" /setintegritylevel Medium"; Flags: runhidden; StatusMsg: "Configuring StepNote..."
Filename: "{app}\StepNote.exe"; Description: "Launch StepNote"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{app}\StepNote.exe"; Parameters: "--remove-startup"; Flags: runhidden; RunOnceId: "StepNoteRemoveStartup"
