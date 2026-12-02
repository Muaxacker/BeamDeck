#ifndef AppVersion
  #define AppVersion "1.0.1"
#endif

[Setup]
AppId={{8D6B2A1E-7E4A-4C9C-9D31-5B9C0B6C1234}
AppName=BeamDeck
AppVersion={#AppVersion}
AppPublisher=BeamDeck Contributors
AppPublisherURL=https://github.com/Muaxacker/BeamDeck
DefaultDirName={autopf}\BeamDeck
DefaultGroupName=BeamDeck
AllowNoIcons=yes
CloseApplications=yes
LicenseFile=..\LICENSE
OutputDir=..\release
OutputBaseFilename=BeamDeck-Setup
SetupIconFile=..\desktop\Assets\beamdeck.ico
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\release\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\BeamDeck"; Filename: "{app}\BeamDeck.Desktop.exe"; IconFilename: "{app}\Assets\beamdeck.ico"
Name: "{group}\{cm:UninstallProgram,BeamDeck}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\BeamDeck"; Filename: "{app}\BeamDeck.Desktop.exe"; IconFilename: "{app}\Assets\beamdeck.ico"; Tasks: desktopicon

[Run]
Filename: "netsh"; Parameters: "advfirewall firewall delete rule name=""BeamDeck Desktop"""; Flags: runhidden waituntilterminated
Filename: "netsh"; Parameters: "advfirewall firewall add rule name=""BeamDeck Desktop"" dir=in action=allow protocol=TCP localport=5177-5178 profile=any"; Flags: runhidden waituntilterminated
Filename: "netsh"; Parameters: "advfirewall firewall add rule name=""BeamDeck Desktop"" dir=in action=allow program=""{app}\BeamDeck.Desktop.exe"" profile=any"; Flags: runhidden waituntilterminated
Filename: "{app}\BeamDeck.Desktop.exe"; Description: "{cm:LaunchProgram,BeamDeck}"; Flags: nowait postinstall skipifsilent

[UninstallRun]
Filename: "netsh"; Parameters: "advfirewall firewall delete rule name=""BeamDeck Desktop"""; Flags: runhidden waituntilterminated
