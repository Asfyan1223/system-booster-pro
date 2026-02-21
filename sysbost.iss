; --- SYSTEM BOOSTER PRO: FINAL OPTIMIZED INSTALLER ---

#define MyAppName "System Booster Pro"
#define MyAppVersion "1.0"
#define MyAppPublisher "Muhammad Asfyan Zafar"
#define MyAppURL "asfyanzafar@gmail.com"
#define MyAppExeName "SystemBoosterWPF.exe"

[Setup]
AppId={{6FCEE92D-77C8-4425-A77C-AE3FC6962488}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}

; Forces the uninstaller and Windows Settings to use your custom logo
UninstallDisplayIcon={app}\assest\logo.ico

; Architecture settings
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

; Clean UI and Admin requirements (Crucial for System Boosters)
DisableProgramGroupPage=yes
PrivilegesRequired=admin
OutputBaseFilename=System Booster Pro Setup
SetupIconFile=C:\Users\Asfyan\Documents\New folder\SystemBoosterWPF\assest\logo.ico
SolidCompression=yes
WizardStyle=modern dynamic

; Documents (License and Readme)
LicenseFile=C:\Users\Asfyan\Documents\New folder\SystemBoosterWPF\license.txt
InfoAfterFile=C:\Users\Asfyan\Documents\New folder\SystemBoosterWPF\readme.txt

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; 1. Grabs the .exe AND all hidden framework files needed to run the app
Source: "C:\Users\Asfyan\Documents\New folder\SystemBoosterWPF\bin\Release\net10.0-windows\win-x64\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

; 2. Grabs the entire 'assest' folder so the app finds the click.wav audio and the logo
Source: "C:\Users\Asfyan\Documents\New folder\SystemBoosterWPF\assest\*"; DestDir: "{app}\assest"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
; Start Menu Shortcut
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\assest\logo.ico"
; Desktop Shortcut
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\assest\logo.ico"; Tasks: desktopicon

[Run]
; Launches the app automatically after the install finishes
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent runascurrentuser