#define MyAppName "CursorGlow"
#define MyAppVersion "1.2.0"
#define MyAppExeName "CursorGlow.exe"

[Setup]
AppId={{7C4E9A2B-5D1F-4A83-9C6E-2B8D0F3A6154}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName}
UninstallDisplayName={#MyAppName}
AppPublisher=CursorGlow
AppPublisherURL=
DefaultDirName={autopf}\CursorGlow
DisableDirPage=no
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=admin
ShowLanguageDialog=yes
LanguageDetectionMethod=none
OutputDir=.
OutputBaseFilename=CursorGlow-Setup
SetupIconFile=CursorGlow.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no

[Messages]
english.UninstallDisplayNameMark=%1
chinesesimplified.UninstallDisplayNameMark=%1

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"

[CustomMessages]
english.DesktopIcon=Create a &desktop shortcut
english.DesktopGroup=Additional shortcuts:
chinesesimplified.DesktopIcon=创建桌面快捷方式(&D)
chinesesimplified.DesktopGroup=附加快捷方式：

[Tasks]
Name: "desktopicon"; Description: "{cm:DesktopIcon}"; GroupDescription: "{cm:DesktopGroup}"

[InstallDelete]
Type: files; Name: "{app}\CursorGlow.exe.new"

[Files]
Source: "CursorGlow.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\CursorGlow"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\CursorGlow"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Launch CursorGlow"; Flags: nowait postinstall skipifsilent

[Code]
procedure CurStepChanged(CurStep: TSetupStep);
var
  ConfigDir: String;
begin
  if CurStep = ssPostInstall then
  begin
    ConfigDir := ExpandConstant('{localappdata}\CursorGlow');
    ForceDirectories(ConfigDir);
    if CompareText(ActiveLanguage, 'chinesesimplified') = 0 then
      SaveStringToFile(ConfigDir + '\ui-language.txt', 'zh', False)
    else
      SaveStringToFile(ConfigDir + '\ui-language.txt', 'en', False);
  end;
end;
