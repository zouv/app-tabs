; AppTabs per-user installer (Inno Setup 6).
; Build with: ISCC.exe /DMyVersion=<x.y.z> /DSourceDir=<unpack dir> /DOutputDir=<release dir> installer\AppTabs.iss

#ifndef MyVersion
  #define MyVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\dist\release\unpack"
#endif
#ifndef OutputDir
  #define OutputDir "..\dist\release"
#endif

[Setup]
AppId={{3F4B0912-953A-41E9-9B1B-917EEFBE6967}
AppName=AppTabs
AppVersion={#MyVersion}
AppVerName=AppTabs {#MyVersion}
AppPublisher=AppTabs
DefaultDirName={localappdata}\Programs\AppTabs
DefaultGroupName=AppTabs
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
OutputDir={#OutputDir}
OutputBaseFilename=AppTabs_{#MyVersion}_x64-setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
UninstallDisplayIcon={app}\AppTabs.exe
SetupIconFile=..\assets\app-tabs.ico
VersionInfoVersion={#MyVersion}.0

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "创建桌面快捷方式"; GroupDescription: "附加任务："; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\AppTabs"; Filename: "{app}\AppTabs.exe"
Name: "{group}\卸载 AppTabs"; Filename: "{uninstallexe}"
Name: "{userdesktop}\AppTabs"; Filename: "{app}\AppTabs.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\AppTabs.exe"; Description: "启动 AppTabs"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; User data lives in %LOCALAPPDATA%\AppTabs and is intentionally kept.
