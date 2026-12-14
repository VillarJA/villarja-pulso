# Instala (o actualiza) Villar JA Pulso para el usuario actual, sin permisos de administrador.
#   1. Comprueba lo que hace falta: .NET 11, Node, Claude Code y Codex (avisa; no instala nada).
#   2. Publica la app en %LOCALAPPDATA%\Programs\VillarJA Pulso (cierra la que este abierta).
#   3. Pone la linea de estado de Claude Code (con copia de ~/.claude/settings.json); si ya hay
#      otra, no la toca salvo con -ReemplazarLineaDeEstado.
#   4. Arranca el widget por el Explorador (no depende de esta terminal).
# Uso: & D:\VillarJA\corporate\villarja-pulso\scripts\instalar.ps1 [-ReemplazarLineaDeEstado] [-SinLineaDeEstado] [-IniciarConWindows]
param([switch]$ReemplazarLineaDeEstado, [switch]$SinLineaDeEstado, [switch]$IniciarConWindows)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$destino = Join-Path $env:LOCALAPPDATA 'Programs\VillarJA Pulso'

function Comprobar($nombre, $ok, $si, $no) {
  if ($ok) { Write-Host "  [ok] $nombre - $si" } else { Write-Warning "$nombre - $no" }
}
Write-Host 'Requisitos:'
$sdk = (& dotnet --list-sdks 2>$null) -match '^11\.'
Comprobar '.NET 11 SDK' $sdk 'para compilar' 'falta: winget install Microsoft.DotNet.SDK.11'
if (-not $sdk) { throw 'Sin .NET 11 SDK no se puede compilar.' }
$node = Get-Command node -ErrorAction SilentlyContinue
Comprobar 'Node' $node 'linea de estado de Claude Code' 'falta: sin Node no hay linea de estado (la sonda sigue funcionando)'
$claude = Get-Command claude.cmd, claude -ErrorAction SilentlyContinue | Select-Object -First 1
Comprobar 'Claude Code' $claude 'sonda y linea de estado' 'no esta en el PATH: Claude se quedara sin datos'
$codex = Get-Command codex.cmd, codex -ErrorAction SilentlyContinue | Select-Object -First 1
Comprobar 'Codex' $codex 'codex app-server' 'no esta en el PATH: Codex se quedara sin datos'

Get-Process Pulso -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
dotnet publish (Join-Path $repo 'app\Pulso\Pulso.csproj') -c Release -r win-x64 --self-contained false -o $destino -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish fallo' }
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
