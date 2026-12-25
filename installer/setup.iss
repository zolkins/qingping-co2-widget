; Per-user installer: no administrator rights. Built by build.ps1.
#define Exe "QingpingWidget.exe"
#define Version GetVersionNumbersString("..\dist\app\" + Exe)

[Setup]
AppId=QingpingWidget
AppName=Qingping CO2 Widget
AppVersion={#Version}
AppPublisher=zolkins
AppPublisherURL=https://github.com/zolkins/qingping-co2-widget
DefaultDirName={localappdata}\Programs\QingpingWidget
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19041
SetupIconFile=..\src\app.ico
UninstallDisplayIcon={app}\{#Exe}
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
OutputDir=..\dist
OutputBaseFilename=QingpingWidget-Setup
; English first and preselected, whatever language Windows uses
ShowLanguageDialog=yes
LanguageDetectionMethod=none
CloseApplications=no

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "zh"; MessagesFile: "ChineseSimplified.isl"
Name: "vi"; MessagesFile: "Vietnamese.isl"
Name: "uk"; MessagesFile: "compiler:Languages\Ukrainian.isl"
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"

[LangOptions]
ru.LanguageName=руцкий

[Tasks]
Name: "desktop"; Description: "{cm:CreateDesktopIcon}"
Name: "autostart"; Description: "{cm:AutoStartProgram,Qingping CO2 Widget}"

[Files]
Source: "..\dist\app\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{autoprograms}\Qingping CO2"; Filename: "{app}\{#Exe}"
Name: "{autodesktop}\Qingping CO2"; Filename: "{app}\{#Exe}"; Tasks: desktop

[Registry]
; the same value the widget's own "Start with Windows" item uses
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "QingpingWidget"; ValueData: """{app}\{#Exe}"""; Tasks: autostart
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "QingpingWidget"; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{app}\{#Exe}"; Parameters: "--lang {language}"; Flags: nowait

[Code]
procedure StopWidget;
var Code: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im {#Exe}', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Sleep(500);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopWidget;
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
begin
  if Step = usUninstall then StopWidget;
end;
