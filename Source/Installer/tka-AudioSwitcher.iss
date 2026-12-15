; x64 installer for tka-AudioSwitcher (tka Build & Release Spec 1.2, 5.6), built with Inno Setup 7 by Release/Publish-GitHub.ps1:
;   ISCC.exe /DAppVersion=<version> /DPortableDir=<Portable folder of the release> /DOutputDir=<folder> /DOutputName=<file name> tka-AudioSwitcher.iss
; - installs by default for all users to C:\Program Files\tka-AudioSwitcher (Windows asks once for administrator rights); the folder
;   can be changed on the folder page. Setup's language can be chosen among the seven languages of the app (default: Windows language).
; - only program files: EXE, native runtime DLLs, factory settings, licenses and the manual (Manual\), plus the marker
;   tka-AudioSwitcher.installed. With the marker the app keeps settings and log in %LOCALAPPDATA%\tka-AudioSwitcher (AppPaths.cs);
;   Setup and the uninstaller never touch that folder.
; - a newer Setup replaces the program files and removes stale ones (old DLLs, manual).
; - a running AudioSwitcher is never closed or killed: Setup asks the user to exit it (AppMutex, see App.xaml.cs).
; - the in-app update of an installed copy runs this Setup silently after the app has ended (Updates.ApplySetup).
; - an older per-user installation (0.3.16/0.3.17, %LOCALAPPDATA%\Programs\tka-AudioSwitcher) is uninstalled first; the app copies its
;   settings once into the data folder on its next start.
#ifndef AppVersion
  #error Pass /DAppVersion=<version>
#endif
#ifndef PortableDir
  #error Pass /DPortableDir=<Portable folder>
#endif
#ifndef OutputDir
  #define OutputDir "."
#endif
#ifndef OutputName
  #define OutputName "tka-AudioSwitcher-Setup-x64"
#endif

[Setup]
AppId=tka-AudioSwitcher
AppName=tka-AudioSwitcher
AppVersion={#AppVersion}
AppVerName=tka-AudioSwitcher v{#AppVersion}
AppPublisher=tka
AppPublisherURL=https://github.com/7081k472/tka-AudioSwitcher
AppSupportURL=https://github.com/7081k472/tka-AudioSwitcher/issues
AppUpdatesURL=https://github.com/7081k472/tka-AudioSwitcher/releases
VersionInfoVersion={#AppVersion}
VersionInfoDescription=tka-AudioSwitcher Setup
DefaultDirName={autopf}\tka-AudioSwitcher
DefaultGroupName=tka-AudioSwitcher
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=admin
PrivilegesRequiredOverridesAllowed=dialog commandline
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
AppMutex=Local\tka.AudioSwitcher.Running
CloseApplications=no
RestartApplications=no
SetupIconFile=..\AudioSwitcher\Assets\App-classic.ico
UninstallDisplayIcon={app}\tka-AudioSwitcher.exe
UninstallDisplayName=tka-AudioSwitcher
LicenseFile=..\LICENSE.txt
OutputDir={#OutputDir}
OutputBaseFilename={#OutputName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ShowLanguageDialog=yes
LanguageDetectionMethod=uilanguage
UsePreviousLanguage=no

[Languages]
; exactly the program languages of the app (Loc.Languages)
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"
Name: "pt"; MessagesFile: "compiler:Languages\Portuguese.isl"
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"
Name: "zh"; MessagesFile: "compiler:Languages\ChineseSimplified.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
; Program files only - exactly the Portable folder of the verified release (EXE, DLLs, factory settings, licenses, Manual\).
Source: "{#PortableDir}\*"; DestDir: "{app}"; Excludes: "tka-AudioSwitcher.json,*.log,*.log.1,.diagnostics,startup-checkpoints.log,.update-previous,tka-AudioSwitcher.installed"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\tka-AudioSwitcher"; Filename: "{app}\tka-AudioSwitcher.exe"; WorkingDir: "{app}"
Name: "{autodesktop}\tka-AudioSwitcher"; Filename: "{app}\tka-AudioSwitcher.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
; started as the signed-in user, not with the administrator rights of Setup
Filename: "{app}\tka-AudioSwitcher.exe"; Description: "{cm:LaunchProgram,tka-AudioSwitcher}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent runasoriginaluser

[UninstallDelete]
Type: files; Name: "{app}\tka-AudioSwitcher.installed"
Type: filesandordirs; Name: "{app}\.update-previous"

[Code]
const
  PerUserKey = 'Software\Microsoft\Windows\CurrentVersion\Uninstall\tka-AudioSwitcher_is1';

// Program files of the previous version (everything Setup itself installs); anything else in the folder stays.
function IsProgramFile(const Name: String): Boolean;
var Ext: String;
begin
  Ext := Lowercase(ExtractFileExt(Name));
  Result := (Ext = '.exe') or (Ext = '.dll') or (CompareText(Name, 'tka-AudioSwitcher.default.json') = 0);
end;

procedure ClearProgram(const Folder: String);
var Found: TFindRec;
begin
  if FindFirst(Folder + '\*', Found) then
  try
    repeat
      if (Found.Attributes and FILE_ATTRIBUTE_DIRECTORY = 0) and IsProgramFile(Found.Name) and (CompareText(Found.Name, 'unins000.exe') <> 0) then
        DeleteFile(Folder + '\' + Found.Name);
    until not FindNext(Found);
  finally
    FindClose(Found);
  end;
  DelTree(Folder + '\Manual', True, True, True);
  DelTree(Folder + '\Licenses', True, True, True);
end;

// The former per-user installer (0.3.16/0.3.17) registered in HKCU; with an all-users installation it is removed first.
procedure RemovePerUserInstallation;
var Uninstaller: String; Code: Integer;
begin
  if not IsAdminInstallMode then exit;
  if not RegQueryStringValue(HKCU, PerUserKey, 'UninstallString', Uninstaller) then exit;
  Uninstaller := RemoveQuotes(Uninstaller);
  if FileExists(Uninstaller) then
    Exec(Uninstaller, '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART', '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssInstall then
  begin
    RemovePerUserInstallation;
    if DirExists(ExpandConstant('{app}')) then ClearProgram(ExpandConstant('{app}'));
  end;
  // the marker switches the app to the installed layout (settings and log in %LOCALAPPDATA%\tka-AudioSwitcher)
  if CurStep = ssPostInstall then
    SaveStringToFile(ExpandConstant('{app}\tka-AudioSwitcher.installed'), 'Installed by Setup v{#AppVersion}. User data: %LOCALAPPDATA%\tka-AudioSwitcher' + #13#10, False);
end;

// Remove the autostart shortcut of the app's settings only if it starts THIS installed copy (a portable copy elsewhere keeps its own).
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var Link, Target: String; Shell: Variant;
begin
  if CurUninstallStep <> usUninstall then exit;
  Link := ExpandConstant('{userstartup}\tka-AudioSwitcher.lnk');
  if not FileExists(Link) then exit;
  try
    Shell := CreateOleObject('WScript.Shell');
    Target := Shell.CreateShortcut(Link).TargetPath;
    if CompareText(Target, ExpandConstant('{app}\tka-AudioSwitcher.exe')) = 0 then DeleteFile(Link);
  except
  end;
end;
