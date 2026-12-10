; Inno Setup 6.3+ script for AutoAudioSwitch.
; Build: ISCC.exe /DAppVersion=0.2.0 /DSourceDir=..\artifacts\app installer\AutoAudioSwitch.iss
; (tools\build-installer.ps1 does this). Saved as UTF-8 with BOM so the Turkish text is read correctly.

#ifndef AppVersion
  #define AppVersion "0.2.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\artifacts\app"
#endif

#define AppName "AutoAudioSwitch"
#define AppExe "AutoAudioSwitch.exe"

[Setup]
; AppId must never change: it identifies the installation for upgrades and uninstall.
AppId={{7D6EFDA9-2ED2-45D8-AC7D-0DCE48D04AA6}
AppName={#AppName}
AppVersion={#AppVersion}
AppPublisher=droltr
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\AutoAudioSwitch
DisableProgramGroupPage=yes
DisableDirPage=auto
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=..\artifacts\installer
OutputBaseFilename=AutoAudioSwitch-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\src\AutoAudioSwitch.App\app.ico
UninstallDisplayIcon={app}\{#AppExe}
CloseApplications=force
RestartApplications=no
#if FileExists(AddBackslash(SourcePath) + "..\LICENSE")
LicenseFile=..\LICENSE
#endif

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[CustomMessages]
english.StartWithWindows=Start AutoAudioSwitch with Windows
turkish.StartWithWindows=AutoAudioSwitch Windows ile birlikte başlasın

[Tasks]
; Not "unchecked", so it is selected by default.
Name: "autostart"; Description: "{cm:StartWithWindows}"

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "AutoAudioSwitch"; ValueData: """{app}\{#AppExe}"""; Tasks: autostart; Flags: uninsdeletevalue
; Clean-up of the pre-release name GameAudioSwitcher: remove its old autostart value on install.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "GameAudioSwitcher"; Flags: deletevalue

[UninstallDelete]
Type: files; Name: "{app}\installed.marker"

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
// The app has no main window. A running copy is first asked to exit cleanly (it removes its tray icon);
// taskkill is only the fallback. Note: the fallback stops every process named AutoAudioSwitch.exe of the current user.
procedure StopRunningApp;
var
  ResultCode: Integer;
  AppPath: String;
begin
  AppPath := ExpandConstant('{app}\{#AppExe}');
  if FileExists(AppPath) then
  begin
    Exec(AppPath, '--exit', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    Sleep(1500);
  end;
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im {#AppExe}', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
begin
  StopRunningApp;
  // Pre-release builds were named GameAudioSwitcher.exe; stop a running copy of the old name too.
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im GameAudioSwitcher.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  Result := '';
end;

// The marker tells the app that the installer owns the "start with Windows" choice (see the autostart task).
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then
    SaveStringToFile(ExpandConstant('{app}\installed.marker'), 'installed by setup', False);
end;

// Uninstall keeps %AppData%\AutoAudioSwitch (settings.json and log.txt) on purpose,
// so the user's settings survive a reinstall.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    StopRunningApp
  else if CurUninstallStep = usPostUninstall then
    // The app can write this value itself (tray menu), so remove it even if the installer did not create it.
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'AutoAudioSwitch');
end;
