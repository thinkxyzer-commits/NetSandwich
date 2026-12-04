[Setup]
AppId=NetSandwich
AppName=NetSandwich
AppVersion=0.1.0
AppPublisher=NetSandwich contributors
DefaultDirName={localappdata}\Programs\NetSandwich
DefaultGroupName=NetSandwich
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
MinVersion=10.0.22000
ArchitecturesAllowed=x64compatible
AppMutex=Local\NetSandwich
OutputDir=dist
OutputBaseFilename=NetSandwich-Setup
SetupIconFile=assets\logo.ico
UninstallDisplayIcon={app}\NetSandwich.exe
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "dist\NetSandwich.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "LICENSE"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{userprograms}\NetSandwich"; Filename: "{app}\NetSandwich.exe"

[Run]
Filename: "{app}\NetSandwich.exe"; Description: "{cm:LaunchProgram,NetSandwich}"; Flags: nowait postinstall skipifsilent

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "NetSandwich"; Flags: uninsdeletevalue

