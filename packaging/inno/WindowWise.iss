#ifndef MyAppVersion
  #define MyAppVersion "0.1.0"
#endif

#ifndef SourceDir
  #define SourceDir "..\..\artifacts\publish\win-x64"
#endif

#ifndef OutputDir
  #define OutputDir "..\..\artifacts\release"
#endif

#ifndef RepoRoot
  #define RepoRoot "..\.."
#endif

[Setup]
AppId={{7B6E8C2F-9F13-4E2A-B87C-6F8B1D7C49E2}
AppName=WindowWise
AppVersion={#MyAppVersion}
AppVerName=WindowWise {#MyAppVersion}
AppPublisher=WindowWise
AppPublisherURL=https://github.com/algoriminseo/WindowWise
AppSupportURL=https://github.com/algoriminseo/WindowWise/issues
AppUpdatesURL=https://github.com/algoriminseo/WindowWise/releases
DefaultDirName={autopf}\WindowWise
DefaultGroupName=WindowWise
DisableProgramGroupPage=yes
LicenseFile={#RepoRoot}\LICENSE
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir={#OutputDir}
OutputBaseFilename=WindowWise-Setup-v{#MyAppVersion}-win-x64
SetupIconFile={#RepoRoot}\src\WindowWise.App\Assets\WindowWiseIcon.ico
UninstallDisplayIcon={app}\WindowWise.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
#if FileExists(AddBackslash(CompilerPath) + "Languages\Korean.isl")
Name: "korean"; MessagesFile: "compiler:Languages\Korean.isl"
#endif

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\WindowWise"; Filename: "{app}\WindowWise.exe"
Name: "{autodesktop}\WindowWise"; Filename: "{app}\WindowWise.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\WindowWise.exe"; Description: "{cm:LaunchProgram,WindowWise}"; Flags: nowait postinstall skipifsilent
