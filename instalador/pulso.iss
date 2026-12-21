; Instalador de Windows de Villar JA Pulso (Inno Setup 7). Diseño: docs/diseno/acerca-e-instalador.md.
; Por usuario y sin administrador; la app va con .NET dentro (self-contained), asi que no pide nada
; mas. Revisa lo que hay en el equipo (Claude Code, Codex, Node), lo cuenta y deja elegir; no
; instala nada de eso por su cuenta.
;
; Compilar (lo hace publicar.yml):
;   dotnet publish app/Pulso/Pulso.csproj -c Release -r win-x64 --self-contained true -o <publicado>
;   ISCC.exe /DVersion=0.14.0 /DPublicado=<publicado> /O<salida> instalador\pulso.iss
;
; Actualizar en silencio (lo hace el aviso de actualizacion, Actualizacion.ArgumentosSetup):
;   Pulso-vX.Y.Z-win-x64-setup.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /CLOSEAPPLICATIONS /TASKS=

#ifndef Version
  #error Falta /DVersion=X.Y.Z
#endif
#ifndef Publicado
  #error Falta /DPublicado=<carpeta de dotnet publish>
#endif

[Setup]
AppId={{8220856A-8BDE-4DE2-B574-4EDC533D28F0}
AppName=Villar JA Pulso
AppVersion={#Version}
AppVerName=Villar JA Pulso {#Version}
AppPublisher=Villar JA
AppPublisherURL=https://github.com/VillarJA/villarja-pulso
AppSupportURL=https://github.com/VillarJA/villarja-pulso/issues
AppUpdatesURL=https://github.com/VillarJA/villarja-pulso/releases
; La misma carpeta que instalar.ps1: instalar encima de una instalacion hecha con el zip la actualiza.
DefaultDirName={localappdata}\Programs\VillarJA Pulso
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
OutputBaseFilename=Pulso-v{#Version}-win-x64-setup
SetupIconFile=..\app\Pulso\Assets\pulso.ico
UninstallDisplayIcon={app}\Pulso.exe
UninstallDisplayName=Villar JA Pulso
Compression=lzma2/ultra64
SolidCompression=yes
; Oscuro, como las ventanas de Pulso (DESIGN.md).
WizardStyle=modern dark includetitlebar hidebevels
WizardImageFile=grande-164.bmp,grande-328.bmp
WizardSmallImageFile=pequena-55.bmp,pequena-110.bmp
; Cierra el Pulso abierto (solo el de esta carpeta: Restart Manager) y no lo reabre por su cuenta:
; lo abre la entrada de [Run].
CloseApplications=force
RestartApplications=no
UsePreviousTasks=yes
VersionInfoVersion={#Version}.0
VersionInfoProductVersion={#Version}
VersionInfoTextVersion={#Version}
VersionInfoProductName=Villar JA Pulso
VersionInfoCompany=Villar JA
VersionInfoDescription=Instalador de Villar JA Pulso
VersionInfoCopyright=(c) 2026 Villar JA - Licencia MIT

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Messages]
WelcomeLabel2=Se instalará [name/ver] solo para tu usuario, sin permisos de administrador.%n%nPulso muestra cuánto te queda de Claude Code, Codex y otros servicios, con un personaje que vive en tu escritorio.%n%nNo lee contraseñas ni credenciales.

[Tasks]
Name: "lineaestado"; Description: "Conectar con la línea de estado de Claude Code (si ya tienes otra, no se toca)"; Check: HayNode
Name: "inicio"; Description: "Iniciar Pulso con Windows"
Name: "escritorio"; Description: "Icono en el escritorio"; Flags: unchecked

[Files]
Source: "{#Publicado}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\scripts\statusline.mjs"; DestDir: "{app}\scripts"; Flags: ignoreversion
Source: "..\scripts\poner-statusline.mjs"; DestDir: "{app}\scripts"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\Villar JA Pulso"; Filename: "{app}\Pulso.exe"
Name: "{autodesktop}\Villar JA Pulso"; Filename: "{app}\Pulso.exe"; Tasks: escritorio

[Registry]
; El mismo valor que escribe Pulso al marcar «Iniciar con Windows» (Inicio.cs).
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "VillarJA Pulso"; ValueData: """{app}\Pulso.exe"""; Tasks: inicio

[Run]
; La linea de estado se pone con Node (PowerShell 5.1 estropea los acentos de settings.json).
Filename: "{code:RutaNode}"; Parameters: """{app}\scripts\poner-statusline.mjs"""; Tasks: lineaestado; Flags: runhidden; StatusMsg: "Conectando con Claude Code…"
Filename: "{app}\Pulso.exe"; Description: "Abrir Pulso"; Flags: nowait postinstall

[UninstallRun]
; Quita la linea de estado solo si es la de Pulso (poner-statusline.mjs --quitar no toca otra).
Filename: "{code:RutaNode}"; Parameters: """{app}\scripts\poner-statusline.mjs"" --quitar"; Flags: runhidden; RunOnceId: "QuitarLineaDeEstado"; Check: HayNode

[Code]
var
  Requisitos: TOutputMsgMemoWizardPage;

function EnPath(Nombre: String): String;
begin
  Result := FileSearch(Nombre, GetEnv('PATH'));
end;

function RutaNode(Param: String): String;
begin
  Result := EnPath('node.exe');
  if (Result = '') and FileExists(ExpandConstant('{commonpf64}\nodejs\node.exe')) then
    Result := ExpandConstant('{commonpf64}\nodejs\node.exe');
end;

function HayNode: Boolean;
begin
  Result := RutaNode('') <> '';
end;

// Hay alguna carpeta que case con el patron (comodines en el ultimo tramo).
function HayCarpeta(Patron: String): Boolean;
var
  F: TFindRec;
begin
  Result := False;
  if FindFirst(ExpandConstant(Patron), F) then
  try
    repeat
      if F.Attributes and FILE_ATTRIBUTE_DIRECTORY <> 0 then begin Result := True; Exit; end;
    until not FindNext(F);
  finally
    FindClose(F);
  end;
end;

// Los mismos sitios que busca Pulso (Ejecutables.cs), apps MSIX incluidas: la app de Codex de ahora
// no deja nada en %LOCALAPPDATA%\OpenAI y se daba por no instalada (Alex Oller, 21-dic-2026).
function HayClaude: Boolean;
begin
  Result := (EnPath('claude.exe') <> '') or (EnPath('claude.cmd') <> '')
    or FileExists(ExpandConstant('{%USERPROFILE}\.local\bin\claude.exe'))
    or FileExists(ExpandConstant('{userappdata}\npm\claude.cmd'))
    or DirExists(ExpandConstant('{localappdata}\Claude-Data'))
    or DirExists(ExpandConstant('{localappdata}\AnthropicClaude'))
    or DirExists(ExpandConstant('{userappdata}\Claude\claude-code'))
    or HayCarpeta('{localappdata}\Packages\Claude_*');
end;

function HayCodex: Boolean;
begin
  Result := (EnPath('codex.exe') <> '') or (EnPath('codex.cmd') <> '')
    or FileExists(ExpandConstant('{userappdata}\npm\codex.cmd'))
    or DirExists(ExpandConstant('{localappdata}\OpenAI\Codex'))
    or DirExists(ExpandConstant('{localappdata}\Programs\OpenAI\Codex'))
    or HayCarpeta('{localappdata}\Packages\OpenAI.Codex_*')
    or DirExists(ExpandConstant('{%USERPROFILE}\.codex\sessions'));
end;

function Linea(Encontrado: Boolean; Nombre, Si, No: String): String;
begin
  if Encontrado then Result := '[sí]  ' + Nombre + ': ' + Si
  else Result := '[no]  ' + Nombre + ': ' + No;
end;

procedure InitializeWizard;
var
  Texto: String;
begin
  Texto :=
    Linea(HayClaude, 'Claude Code (terminal o app de escritorio)', 'Pulso lo leerá.',
      'no lo encuentro. Pulso lo leerá en cuanto lo instales; no hace falta reinstalar.') + #13#10#13#10 +
    Linea(HayCodex, 'Codex (terminal o app)', 'Pulso lo leerá.',
      'no lo encuentro. Pulso lo leerá en cuanto lo instales.') + #13#10#13#10 +
    Linea(HayNode, 'Node', 'podrás conectar la línea de estado de Claude Code en el paso siguiente.',
      'no está. Solo hace falta para la línea de estado de Claude Code en la terminal; sin él, Pulso lee Claude con su sonda y funciona igual. Si lo instalas después (nodejs.org), actívala volviendo a abrir este instalador.') + #13#10#13#10 +
    'Antigravity y Muse Code también se leen solos si están instalados.' + #13#10#13#10 +
    'Pulso no necesita nada más: trae .NET dentro. Este instalador no instala ninguno de estos programas por su cuenta.';
  Requisitos := CreateOutputMsgMemoPage(wpWelcome, 'Lo que encontré en este equipo',
    'Pulso lee lo que estos programas dejan en tu carpeta de usuario.', 'Revisión de requisitos:', Texto);
end;

// Cierra el Pulso abierto desde {app} con «Pulso.exe --cerrar» (Cierre.cs: una señal por carpeta,
// sin comparar rutas ni tocar otro Pulso). Solo si ese Pulso.exe lo entiende (0.14 o posterior): uno
// anterior abriria el widget en vez de cerrarlo.
procedure CerrarPulso;
var
  Exe: String;
  Version: Int64;
  Codigo: Integer;
begin
  Exe := ExpandConstant('{app}\Pulso.exe');
  if not FileExists(Exe) then begin Log('CerrarPulso: no esta ' + Exe); Exit; end;
  if not GetPackedVersion(Exe, Version) then begin Log('CerrarPulso: sin version'); Exit; end;
  if ComparePackedVersion(Version, PackVersionComponents(0, 14, 0, 0)) < 0 then begin Log('CerrarPulso: version anterior a 0.14'); Exit; end;
  if Exec(Exe, '--cerrar', '', SW_HIDE, ewWaitUntilTerminated, Codigo) then
    Log('CerrarPulso: --cerrar termino con ' + IntToStr(Codigo))
  else
    Log('CerrarPulso: no se pudo ejecutar (' + IntToStr(Codigo) + ')');
end;

// La rama del PR #1 ponia «Iniciar con Windows» con vigilar.ps1, que apagaba Codex si no lo
// encontraba. Si la tarea «inicio» no se marca, [Registry] no lo pisa: aqui se pasa a Pulso.exe.
procedure QuitarVigilarDelInicio;
var
  Valor: String;
begin
  if RegQueryStringValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'VillarJA Pulso', Valor)
    and (Pos('vigilar.ps1', Lowercase(Valor)) > 0) then
  begin
    RegWriteStringValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'VillarJA Pulso',
      '"' + ExpandConstant('{app}\Pulso.exe') + '"');
    Log('QuitarVigilarDelInicio: el arranque lanzaba vigilar.ps1, ahora Pulso.exe');
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  if CurStep = ssPostInstall then QuitarVigilarDelInicio;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  CerrarPulso;
  Result := '';
end;

// Al desinstalar: cierra Pulso y quita el arranque con Windows (aunque se haya puesto desde los
// ajustes de Pulso). El historial y la configuracion se quedan.
function InitializeUninstall: Boolean;
begin
  CerrarPulso;
  Result := True;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usPostUninstall then
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'VillarJA Pulso');
end;
