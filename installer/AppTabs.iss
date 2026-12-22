; 由 scripts/package.ps1 调用 ISCC 编译（变量 MyAppVersion / MySourceDir / MyOutputDir 由脚本传入）。
; 仅 win-x64（其它架构只出 zip）。按用户安装（无需管理员）；卸载不删用户数据（%LOCALAPPDATA%\AppTabs）。
; AppId 由 init.sh 为本项目生成，发布后不可再改（改了 = 升级时被当成另一个程序）；换新项目请重新生成，见 docs/02。
#ifndef MyAppVersion
  #error MyAppVersion is required (build with scripts/package.ps1)
#endif
#ifndef MySourceDir
  #define MySourceDir "..\.runtime\staging\app"
#endif
#ifndef MyOutputDir
  #define MyOutputDir "..\.runtime\staging\out"
#endif
#define MyAppName "AppTabs"
#define MyAppExeName "AppTabs.exe"

[Setup]
AppId={{3F4B0912-953A-41E9-9B1B-917EEFBE6967}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
UsePreviousAppDir=yes
OutputDir={#MyOutputDir}
OutputBaseFilename={#MyAppName}_{#MyAppVersion}_win-x64-setup
SetupIconFile=..\assets\app-tabs.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; 不替用户强关正在运行的程序：升级前请先正常退出（sh manager.sh stop）。
CloseApplications=no
RestartApplications=no
VersionInfoVersion={#MyAppVersion}
VersionInfoProductName={#MyAppName}

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#MySourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent

; 故意没有 [UninstallDelete]：%LOCALAPPDATA%\AppTabs 下的数据与日志在卸载后保留。
