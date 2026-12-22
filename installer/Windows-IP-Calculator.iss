[Setup]
AppId={{A8F24681-49F7-47D5-9C62-5E0C89B8D126}
AppName=Windows IP Calculator
AppVersion=1.0.0
AppPublisher=Forphyokhant
DefaultDirName={autopf}\Windows IP Calculator
DefaultGroupName=Windows IP Calculator
OutputDir=.
OutputBaseFilename=Windows-IP-Calculator-Setup
Compression=lzma
SolidCompression=yes
WizardStyle=modern
ArchitecturesInstallIn64BitMode=x64
UninstallDisplayIcon={app}\Windows IP Calculator.exe

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\Windows IP Calculator"; Filename: "{app}\Windows IP Calculator.exe"
Name: "{autodesktop}\Windows IP Calculator"; Filename: "{app}\Windows IP Calculator.exe"; Tasks: desktopicon

[Tasks]
Name: "desktopicon"; Description: "Create a &desktop shortcut"; GroupDescription: "Additional icons:"
