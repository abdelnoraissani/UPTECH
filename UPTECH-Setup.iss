[Setup]
AppId={{E1D8D1E8-8B1E-4B86-9B31-2F5F9B18C201}
AppName=UPTECH
AppVersion=1.0.0
AppPublisher=UPTECH
AppPublisherURL=https://uptech.local
DefaultDirName={autopf}\UPTECH
DefaultGroupName=UPTECH
OutputDir=dist
OutputBaseFilename=UPTECH-Setup
Compression=lzma2
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64
WizardStyle=modern
PrivilegesRequired=admin
UninstallDisplayName=إزالة UPTECH

[Files]
Source: "dist\UPTECH.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "dist\styles.css"; DestDir: "{app}"; Flags: ignoreversion
Source: "dist\app.js"; DestDir: "{app}"; Flags: ignoreversion
Source: "dist\assets\*"; DestDir: "{app}\assets"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\UPTECH"; Filename: "{app}\UPTECH.exe"
Name: "{commondesktop}\UPTECH"; Filename: "{app}\UPTECH.exe"
