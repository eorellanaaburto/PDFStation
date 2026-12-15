; Instalador de PDFStation (Inno Setup 6).
; Compilar desde la raíz del proyecto:
;   "C:\Program Files (x86)\Inno Setup 6\ISCC.exe" installer\PDFStation.iss
; Requisito previo: publicar antes la versión instalada:
;   dotnet publish src\PDFStation.App\PDFStation.App.csproj -c Release -r win-x64 --self-contained false -o publish\instalado

#define MyAppName "PDFStation"
#define MyAppVersion "0.2.0"
#define MyAppExe "PDFStation.exe"

[Setup]
AppId={{B7E2C1A4-3F5D-4E8A-9C21-5D7A0F6B2E11}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppName}
DefaultDirName={localappdata}\Programs\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=output
OutputBaseFilename={#MyAppName}-{#MyAppVersion}-setup
SetupIconFile=..\src\PDFStation.App\Assets\pdfstation.ico
UninstallDisplayIcon={app}\{#MyAppExe}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Instalación por usuario: no requiere permisos de administrador.
PrivilegesRequired=lowest
MinVersion=10.0.19041

[Languages]
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "desktopicon"; Description: "Crear un acceso directo en el escritorio"; GroupDescription: "Accesos directos:"

[Files]
Source: "..\publish\instalado\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExe}"; Description: "Abrir {#MyAppName}"; Flags: nowait postinstall skipifsilent

[Code]
// Comprueba si está instalado el runtime de escritorio de .NET 10 (x64).
function NetDesktop10Installed(): Boolean;
var
  Names: TArrayOfString;
  I: Integer;
begin
  Result := False;
  if RegGetSubkeyNames(HKLM64, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App', Names) then
    for I := 0 to GetArrayLength(Names) - 1 do
      if Copy(Names[I], 1, 3) = '10.' then
        Result := True;
end;

function InitializeSetup(): Boolean;
begin
  Result := True;
  if not NetDesktop10Installed() then
    MsgBox('PDFStation necesita el runtime de escritorio de .NET 10 (x64).' + #13#10 +
      'Puede instalarlo desde https://dotnet.microsoft.com/download/dotnet/10.0 .' + #13#10 +
      'Puede continuar con la instalación, pero la aplicación no arrancará sin ese runtime.',
      mbInformation, MB_OK);
end;
