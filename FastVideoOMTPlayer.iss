; Compile with Inno Setup 7, or run Build-Installer.ps1 to publish and compile.
#define PublishDir SourcePath + "artifacts\publish\win-x64"
#define AppVersion GetVersionNumbersString(PublishDir + "\fastvideo-omt-player.exe")
#define AppName "FastVideo OMT Player"
#define AppExe "fastvideo-omt-player.exe"

[Setup]
; same AppId as OMTplay: the setup updates an installed OMTplay (its folder stays, exe and shortcuts are replaced)
AppId={{38B96392-A52D-4EFE-86D3-B51F57F1E91C}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Peter Aellig
AppPublisherURL=https://www.tvcrew.ch
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExe}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
PrivilegesRequired=admin
OutputDir=artifacts\installer
OutputBaseFilename=FastVideoOMTPlayer-Setup-{#AppVersion}
SetupIconFile=OMTplay.ico
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
VersionInfoVersion={#AppVersion}

[Languages]
Name: "german"; MessagesFile: "compiler:Languages\German.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "OMTplay\third_party\omt\LICENSE.txt"; DestDir: "{app}\licenses"; DestName: "OMT-LICENSE.txt"; Flags: ignoreversion
Source: "installer\licenses\*.txt"; DestDir: "{app}\licenses"; Flags: ignoreversion

[InstallDelete]
; the program was called OMTplay until 1.1.0.9
Type: files; Name: "{app}\OMTplay.exe"
Type: files; Name: "{app}\OMTplay.dll.config"
Type: files; Name: "{autoprograms}\OMTplay.lnk"
Type: files; Name: "{autodesktop}\OMTplay.lnk"

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent
