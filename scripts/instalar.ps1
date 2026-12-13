# Instala Villar JA Pulso para el usuario actual (sin permisos de administrador).
#   1. Publica la app en %LOCALAPPDATA%\Programs\VillarJA Pulso
#   2. Pone la linea de estado de Claude Code (de donde salen los limites de Claude), guardando
#      antes una copia de ~/.claude/settings.json. Si ya hay otra linea de estado, no la toca
#      salvo con -ReemplazarLineaDeEstado.
#   3. Arranca el widget. Para que arranque con Windows: menu del muñeco -> "Iniciar con Windows".
# Uso: & D:\VillarJA\corporate\villarja-pulso\scripts\instalar.ps1 [-ReemplazarLineaDeEstado] [-SinLineaDeEstado]
param([switch]$ReemplazarLineaDeEstado, [switch]$SinLineaDeEstado)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$destino = Join-Path $env:LOCALAPPDATA 'Programs\VillarJA Pulso'

Get-Process Pulso -ErrorAction SilentlyContinue | Stop-Process -Force
dotnet publish (Join-Path $repo 'app\Pulso\Pulso.csproj') -c Release -r win-x64 --self-contained false -o $destino -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish fallo' }
Write-Host "App en $destino"

if (-not $SinLineaDeEstado) {
  $settings = Join-Path $env:USERPROFILE '.claude\settings.json'
  $script = (Join-Path $repo 'scripts\statusline.mjs') -replace '\\', '/'
  $comando = "node `"$script`""
  $json = if (Test-Path $settings) { Get-Content $settings -Raw | ConvertFrom-Json } else { [pscustomobject]@{} }
  $actual = $json.statusLine
  if ($actual -and $actual.command -eq $comando) {
    Write-Host 'La linea de estado ya apunta a Pulso.'
  } elseif ($actual -and -not $ReemplazarLineaDeEstado) {
    Write-Warning "Ya hay otra linea de estado ($($actual.command)). No se toca; usa -ReemplazarLineaDeEstado."
  } else {
    Copy-Item $settings "$settings.antes-de-pulso" -Force -ErrorAction SilentlyContinue
    $json | Add-Member -NotePropertyName statusLine -NotePropertyValue ([pscustomobject]@{ type = 'command'; command = $comando; padding = 0 }) -Force
    $json | ConvertTo-Json -Depth 50 | Set-Content $settings -Encoding utf8
    Write-Host "Linea de estado puesta (copia en $settings.antes-de-pulso)."
  }
}

Start-Process (Join-Path $destino 'Pulso.exe')
Write-Host 'Pulso en marcha.'
