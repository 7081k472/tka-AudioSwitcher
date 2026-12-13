; x64 installer for tka-AudioSwitcher (user request 2026-12-13), built with Inno Setup 7 by Release/Publish-GitHub.ps1:
;   ISCC.exe /DAppVersion=<version> /DPortableDir=<Portable folder of the release> /DOutputDir=<folder> /DOutputName=<file name> tka-AudioSwitcher.iss
; - per user, no administrator rights: %LOCALAPPDATA%\Programs\tka-AudioSwitcher. The folder stays writable, so the
;   portable settings beside the EXE and the in-app update keep working exactly as in the ZIP version.
; - installs only program files; personal settings and logs beside the EXE are never shipped, overwritten or removed.
; - a running AudioSwitcher is never closed or killed: Setup asks the user to exit it (AppMutex, see App.xaml.cs).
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
AppVerName=tka-AudioSwitcher {#AppVersion}
AppPublisher=tka
AppPublisherURL=https://github.com/7081k472/tka-AudioSwitcher
AppSupportURL=https://github.com/7081k472/tka-AudioSwitcher/issues
AppUpdatesURL=https://github.com/7081k472/tka-AudioSwitcher/releases
VersionInfoVersion={#AppVersion}
VersionInfoDescription=tka-AudioSwitcher Setup
DefaultDirName={localappdata}\Programs\tka-AudioSwitcher
DefaultGroupName=tka-AudioSwitcher
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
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
ShowLanguageDialog=auto
UsePreviousLanguage=no

[Languages]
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
; Program files only (EXE, native runtime DLLs, default settings, licenses) - exactly the Portable folder of the verified release.
Source: "{#PortableDir}\*"; DestDir: "{app}"; Excludes: "tka-AudioSwitcher.json,*.log,*.log.1,.diagnostics,.update-previous"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\tka-AudioSwitcher"; Filename: "{app}\tka-AudioSwitcher.exe"; WorkingDir: "{app}"
Name: "{userdesktop}\tka-AudioSwitcher"; Filename: "{app}\tka-AudioSwitcher.exe"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\tka-AudioSwitcher.exe"; Description: "{cm:LaunchProgram,tka-AudioSwitcher}"; WorkingDir: "{app}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
; Leftovers of an in-app update (old program files); personal settings and logs stay.
Type: filesandordirs; Name: "{app}\.update-previous"

[Code]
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
