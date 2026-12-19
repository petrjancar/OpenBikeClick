; Inno Setup script of the OpenBikeClick installer. Build it with build-installer.ps1, which passes:
;   AppVersion   the version, X.Y.Z or a pre-release such as X.Y.Z-dev.57
;   FileVersion  X.Y.Z, because Windows version fields take only numbers
;   PublishDir   the published app, with its licence texts
;   LicencePage  the text the user has to accept

#define AppName "OpenBikeClick"
#define AppUrl "https://github.com/petrjancar/OpenBikeClick"

[Setup]
; The id makes a later installer an upgrade of the installed app. Never change it.
AppId={{6492245F-253E-42A7-A46B-B949CAACF4AB}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=petrjancar
AppPublisherURL={#AppUrl}
AppSupportURL={#AppUrl}/issues
AppUpdatesURL={#AppUrl}/releases
VersionInfoVersion={#FileVersion}
OutputBaseFilename={#AppName}-{#AppVersion}-setup

; For the current user only, without admin rights, on Windows 11 x64.
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\{#AppName}
MinVersion=10.0.22000
ArchitecturesAllowed=x64os
ArchitecturesInstallIn64BitMode=x64os

; Ask the user to close the running app (Program.RunningMutexName) and never close it for them: they may be riding.
AppMutex=OpenBikeClick.Running
CloseApplications=no

LicenseFile={#LicencePage}
DisableDirPage=yes
DisableProgramGroupPage=yes
WizardStyle=modern
SetupIconFile=..\src\OpenBikeClick.App\Assets\AppIcon.ico
UninstallDisplayIcon={app}\{#AppName}.exe
Compression=lzma2/max
SolidCompression=yes

[Messages]
; The app may run with its window closed (Settings, "Keep running when the window is closed"), so say how to quit it.
SetupAppRunningError=%1 is running. Close its window. If only its icon is left next to the clock, right-click the icon and choose Quit.%n%nThen click OK to continue, or Cancel to exit.
UninstallAppRunningError=%1 is running. Close its window. If only its icon is left next to the clock, right-click the icon and choose Quit.%n%nThen click OK to continue, or Cancel to exit.

[Files]
; ignoreversion: an older version must replace all files of a newer one, not only the files with a lower version.
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{userprograms}\{#AppName}"; Filename: "{app}\{#AppName}.exe"

[Registry]
; "Start with Windows" (RegistryStartupEntry in the app): installing changes nothing, uninstalling removes both values.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "{#AppName}"; Flags: uninsdeletevalue dontcreatekey
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run"; ValueType: none; ValueName: "{#AppName}"; Flags: uninsdeletevalue dontcreatekey

[Run]
Filename: "{app}\{#AppName}.exe"; Description: "Start {#AppName}"; Flags: nowait postinstall skipifsilent
