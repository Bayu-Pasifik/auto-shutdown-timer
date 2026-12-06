; Inno Setup 6. Dipanggil oleh build-release.ps1.
#ifndef AppVersion
  #define AppVersion "1.1.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\dist\app"
#endif

[Setup]
AppId={{8C2E5A4B-3F1D-4C6E-9B7A-5D1E2F3A4B6C}
AppName=Auto Shutdown Timer
AppVersion={#AppVersion}
AppPublisher=Bayu Pasifik
DefaultDirName={autopf}\Auto Shutdown Timer
DefaultGroupName=Auto Shutdown Timer
OutputBaseFilename=AutoShutdownTimer-{#AppVersion}-setup
SetupIconFile=..\src\AutoShutdownTimer.App\Assets\app.ico
UninstallDisplayIcon={app}\AutoShutdownTimer.exe
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=lowest
ArchitecturesInstallIn64BitMode=x64compatible
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "indonesian"; MessagesFile: "compiler:Languages\Indonesian.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; Flags: unchecked
Name: "autostart"; Description: "Start with Windows / Mulai bersama Windows"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\Auto Shutdown Timer"; Filename: "{app}\AutoShutdownTimer.exe"
Name: "{autodesktop}\Auto Shutdown Timer"; Filename: "{app}\AutoShutdownTimer.exe"; Tasks: desktopicon

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "AutoShutdownTimer"; ValueData: """{app}\AutoShutdownTimer.exe"" --tray"; Tasks: autostart; Flags: uninsdeletevalue

[Run]
Filename: "{app}\AutoShutdownTimer.exe"; Description: "{cm:LaunchProgram,Auto Shutdown Timer}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "{cmd}"; Parameters: "/C reg delete HKCU\Software\Microsoft\Windows\CurrentVersion\Run /v AutoShutdownTimer /f"; Flags: runhidden
