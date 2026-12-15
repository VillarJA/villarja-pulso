# Instala (o actualiza) Villar JA Pulso para el usuario actual, sin permisos de administrador.
#   1. Comprueba lo que hace falta: .NET 11, Node, Claude Code y Codex (avisa; no instala nada).
#   2. Pone la app en %LOCALAPPDATA%\Programs\VillarJA Pulso (cierra la que este abierta):
#      desde el codigo (clon del repo: compila con el SDK) o desde el zip de una Release (copia).
#   3. Pone la linea de estado de Claude Code (con copia de ~/.claude/settings.json); si ya hay
#      otra, no la toca salvo con -ReemplazarLineaDeEstado.
#   4. Arranca el widget por el Explorador (no depende de esta terminal).
# Uso: & .\scripts\instalar.ps1 [-ReemplazarLineaDeEstado] [-SinLineaDeEstado] [-IniciarConWindows]
param([switch]$ReemplazarLineaDeEstado, [switch]$SinLineaDeEstado, [switch]$IniciarConWindows)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$destino = Join-Path $env:LOCALAPPDATA 'Programs\VillarJA Pulso'

function Comprobar($nombre, $ok, $si, $no) {
  if ($ok) { Write-Host "  [ok] $nombre - $si" } else { Write-Warning "$nombre - $no" }
}
Write-Host 'Requisitos:'
# Zip de una Release: Pulso.exe ya compilado junto a la carpeta scripts.
$desdeZip = Test-Path (Join-Path $repo 'Pulso.exe')
$falta = if ($desdeZip) { 'winget install Microsoft.DotNet.DesktopRuntime.11' } else { 'winget install Microsoft.DotNet.SDK.11' }
# dotnet puede no estar en el PATH (recien instalado, terminal abierta antes): con 'Stop', llamarlo
# sin comprobar lanza CommandNotFoundException en vez del aviso.
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
  $dotnetDir = @($env:DOTNET_ROOT, (Join-Path $env:ProgramFiles 'dotnet')) |
    Where-Object { $_ -and (Test-Path (Join-Path $_ 'dotnet.exe')) } | Select-Object -First 1
  if ($dotnetDir) { $env:Path = "$dotnetDir;$env:Path" }
  else {
    Write-Host "  [falta] .NET 11 - no esta instalado: $falta (o https://dotnet.microsoft.com/download)" -ForegroundColor Red
    exit 1
  }
}
if ($desdeZip) {
  $rt = (& dotnet --list-runtimes 2>$null) -match '^Microsoft\.WindowsDesktop\.App 11\.'
  Comprobar '.NET 11 Desktop Runtime' $rt 'para ejecutar' "falta: $falta"
  if (-not $rt) { throw 'Sin .NET 11 Desktop Runtime Pulso no arranca.' }
} else {
  $sdk = (& dotnet --list-sdks 2>$null) -match '^11\.'
  Comprobar '.NET 11 SDK' $sdk 'para compilar' "falta: $falta"
  if (-not $sdk) { throw 'Sin .NET 11 SDK no se puede compilar.' }
}
$node = Get-Command node -ErrorAction SilentlyContinue
Comprobar 'Node' $node 'linea de estado de Claude Code' 'falta: sin Node no hay linea de estado (la sonda sigue funcionando)'
$claude = Get-Command claude.cmd, claude -ErrorAction SilentlyContinue | Select-Object -First 1
Comprobar 'Claude Code' $claude 'sonda y linea de estado' 'no esta en el PATH: Claude se quedara sin datos'
$codex = Get-Command codex.cmd, codex -ErrorAction SilentlyContinue | Select-Object -First 1
Comprobar 'Codex' $codex 'codex app-server' 'no esta en el PATH: Codex se quedara sin datos'

function CerrarPulso {
  Get-Process Pulso -ErrorAction SilentlyContinue | Stop-Process -Force
  Start-Sleep -Milliseconds 800
}
# Renombra una carpeta con reintentos (un archivo recien cerrado puede tardar en soltarse).
function Renombrar($de, $a) {
  foreach ($i in 1..10) {
    try { Rename-Item -LiteralPath $de -NewName (Split-Path $a -Leaf) -ErrorAction Stop; return }
    catch { if ($i -eq 10) { throw }; Start-Sleep -Milliseconds 500 }
  }
}
if ($desdeZip) {
  # Recuperable: la version nueva se prepara al lado y solo al final reemplaza a la instalada. Si algo
  # falla antes, la instalada sigue intacta; si falla al cambiar, se devuelve la anterior y se abre.
  $nuevo = "$destino.nuevo"; $anterior = "$destino.anterior"
  Remove-Item -LiteralPath $nuevo, $anterior -Recurse -Force -ErrorAction SilentlyContinue
  New-Item -ItemType Directory -Force $nuevo | Out-Null
  Get-ChildItem $repo -Exclude scripts | Copy-Item -Destination $nuevo -Recurse -Force
  New-Item -ItemType Directory -Force (Join-Path $nuevo 'scripts') | Out-Null
  Copy-Item (Join-Path $repo 'scripts\*.mjs') (Join-Path $nuevo 'scripts') -Force
  CerrarPulso
  try {
    if (Test-Path -LiteralPath $destino) { Renombrar $destino $anterior }
    Renombrar $nuevo $destino
  } catch {
    if (-not (Test-Path -LiteralPath $destino) -and (Test-Path -LiteralPath $anterior)) { Renombrar $anterior $destino }
    if (Test-Path (Join-Path $destino 'Pulso.exe')) { Start-Process explorer.exe -ArgumentList "`"$(Join-Path $destino 'Pulso.exe')`"" }
    Remove-Item -LiteralPath $nuevo -Recurse -Force -ErrorAction SilentlyContinue
    throw "No se pudo reemplazar la version instalada (se dejo la anterior): $_"
  }
  Remove-Item -LiteralPath $anterior -Recurse -Force -ErrorAction SilentlyContinue
  $repo = $destino  # la linea de estado apunta a la copia instalada, no a Descargas
} else {
  CerrarPulso
  dotnet publish (Join-Path $repo 'app\Pulso\Pulso.csproj') -c Release -r win-x64 --self-contained false -o $destino -nologo -v q
  if ($LASTEXITCODE -ne 0) { throw 'dotnet publish fallo' }
}
Write-Host "App en $destino"

if (-not $SinLineaDeEstado -and $node) {
  # En Node: PowerShell 5.1 estropea los caracteres no ASCII de settings.json al reescribirlo.
  $argumentos = @((Join-Path $repo 'scripts\poner-statusline.mjs'))
  if ($ReemplazarLineaDeEstado) { $argumentos += '--reemplazar' }
  $r = node @argumentos
  if ($LASTEXITCODE -ne 0) { throw 'No se pudo poner la linea de estado' }
  switch -Wildcard ($r) {
    'ya' { Write-Host 'La linea de estado ya apunta a Pulso.' }
    'otra:*' { Write-Warning "Ya hay otra linea de estado ($($r.Substring(5))). No se toca; usa -ReemplazarLineaDeEstado." }
    default { Write-Host 'Linea de estado puesta (copia en ~/.claude/settings.json.antes-de-pulso).' }
  }
}

if ($IniciarConWindows) {
  Set-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' 'VillarJA Pulso' "`"$(Join-Path $destino 'Pulso.exe')`""
  Write-Host 'Arrancara con Windows.'
}

# Por el Explorador: asi el widget no depende de esta terminal y sigue vivo al cerrarla.
Start-Process explorer.exe -ArgumentList "`"$(Join-Path $destino 'Pulso.exe')`""
Write-Host 'Pulso en marcha. Clic derecho en el muneco para los ajustes.'
