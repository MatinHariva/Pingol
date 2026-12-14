#define AppExe "Pingol.exe"
#define Url "https://github.com/MatinHariva/Pingol"
[Setup]
AppId={{4123AB49-D04C-4EBA-BFBF-245533F80604}
AppName=Pingol
AppVerName=Pingol 01
AppVersion=0.1.0
AppPublisher=MatinHariva
AppPublisherURL={#Url}
AppSupportURL={#Url}/issues
AppUpdatesURL={#Url}/releases
AppCopyright=Created by MatinHariva and mekabiz (Mahdi). PingoMeter (c) 2017 EFLFE
VersionInfoCompany=MatinHariva
VersionInfoDescription=Pingol 01 Setup
VersionInfoProductName=Pingol
VersionInfoVersion=0.1.0.0
VersionInfoProductVersion=0.1.0.0
DefaultDirName={localappdata}\Programs\Pingol
DefaultGroupName=Pingol
DisableProgramGroupPage=yes
DisableDirPage=no
PrivilegesRequired=lowest
MinVersion=10.0
OutputDir=..\dist
OutputBaseFilename=Pingol-01-Setup
SetupIconFile=..\Resources\Pingol.ico
WizardStyle=modern dynamic
WizardSmallImageFile=..\Resources\Pingol.png
WizardSmallImageFileDynamicDark=..\Resources\Pingol.png
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName=Pingol 01
LicenseFile=..\LICENSE
Compression=lzma2
SolidCompression=yes
AppMutex=Local\Pingol-01-Instance
UsePreviousTasks=no
CloseApplications=no

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Shortcuts"; Flags: unchecked
Name: "startup"; Description: "Start Pingol automatically with &Windows"; GroupDescription: "At sign-in"; Flags: unchecked

[Dirs]
Name: "{localappdata}\Pingol\Fonts"; Flags: uninsneveruninstall

[Files]
Source: "..\Fonts\*-OFL.txt"; DestDir: "{app}\Licenses"; Flags: ignoreversion
Source: "..\NOTICE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\Release\Pingol.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\bin\Release\Pingol.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\Pingol"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{userdesktop}\Pingol"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "Pingol"; ValueData: """{app}\{#AppExe}"" --startup"; Tasks: startup

[Run]
Filename: "{app}\{#AppExe}"; Description: "Open Pingol"; Flags: nowait postinstall skipifsilent

[Code]
function InitializeSetup(): Boolean;
begin
  Result := IsDotNetInstalled(net48, 0);
  if not Result then
    MsgBox('Pingol needs Microsoft .NET Framework 4.8. Install it through Windows Update and run Setup again.', mbInformation, MB_OK);
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  Value: String;
begin
  if (Step = usUninstall) and RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Pingol', Value) then
    if CompareText(Value, '"' + ExpandConstant('{app}\Pingol.exe') + '" --startup') = 0 then
      RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'Pingol');
end;
