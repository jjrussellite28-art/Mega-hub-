; Mega Hub + installer (built by GitHub Actions with Inno Setup)
#define AppName "Mega Hub +"
#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif

[Setup]
SetupIconFile=..\src\Assets\app\megahubplus.ico
AppId={{6C1F2A52-5B1E-4D77-9C0B-0A1B2C3D4E5F}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=Mega Hub +
DefaultDirName={localappdata}\Programs\MegaHubPlus
DefaultGroupName={#AppName}
PrivilegesRequired=lowest
OutputDir=..\installer-out
OutputBaseFilename=MegaHubPlus-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
WizardImageFile=wizard-side-1x.bmp,wizard-side-2x.bmp
WizardSmallImageFile=wizard-small-1x.bmp,wizard-small-2x.bmp
WizardImageStretch=no
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\MegaHubPlus.exe
DisableProgramGroupPage=yes

[Files]
Source: "..\out\MegaHubPlus.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\THIRD-PARTY.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\vendor\openvr_api.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\vendor\OPENVR-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\out-mpv\mpv\*"; DestDir: "{app}\mpv"; Flags: ignoreversion recursesubdirs skipifsourcedoesntexist

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\MegaHubPlus.exe"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\MegaHubPlus.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a desktop shortcut"; Flags: unchecked

[Run]
Filename: "{app}\MegaHubPlus.exe"; Description: "Start {#AppName}"; Flags: nowait postinstall

[UninstallDelete]
; remove everything Mega Hub + saved, so no trace is left
Type: filesandordirs; Name: "{userappdata}\MegaHubPlus"

[UninstallRun]
; make sure the normal Windows desktop is restored if Shell mode was on
Filename: "{sys}\reg.exe"; Parameters: "delete ""HKCU\Software\Microsoft\Windows NT\CurrentVersion\Winlogon"" /v Shell /f"; Flags: runhidden; RunOnceId: "RestoreShell"
Filename: "{sys}\WindowsPowerShell\v1.0\powershell.exe"; Parameters: "-NoProfile -WindowStyle Hidden -Command ""Start-Process reg.exe -ArgumentList 'delete HKLM\SOFTWARE\Microsoft\Input\Settings\ControllerProcessor\ControllerToVKMapping /v Enabled /f' -Verb RunAs -Wait"""; Flags: runhidden; Check: BorderFixOn; RunOnceId: "RestoreBorderFix"

[Code]
// "Stop Windows' white button box" was switched on in Mega Hub +: put Windows back to normal when the app is removed
function BorderFixOn: Boolean;
begin
  Result := FileExists(ExpandConstant('{userappdata}\MegaHubPlus\border-fix.flag'));
end;
