# Desinstala Villar JA Pulso: cierra el widget, borra la app, quita el arranque con Windows y la
# linea de estado de Claude Code (solo si es la de Pulso). El historial y la configuracion se
# quedan, salvo con -BorrarDatos.
# Uso: & D:\VillarJA\corporate\villarja-pulso\scripts\desinstalar.ps1 [-BorrarDatos]
param([switch]$BorrarDatos)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot

Get-Process Pulso -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Milliseconds 500
$app = Join-Path $env:LOCALAPPDATA 'Programs\VillarJA Pulso'
if (Test-Path $app) { Remove-Item $app -Recurse -Force; Write-Host "Borrada $app" }
Remove-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' 'VillarJA Pulso' -ErrorAction SilentlyContinue

if (Get-Command node -ErrorAction SilentlyContinue) {
  $r = node (Join-Path $repo 'scripts\poner-statusline.mjs') --quitar
  Write-Host "Linea de estado: $r"
}

if ($BorrarDatos) {
  foreach ($d in @((Join-Path $env:LOCALAPPDATA 'VillarJA\Pulso'), (Join-Path $env:APPDATA 'VillarJA\Pulso'))) {
    if (Test-Path $d) { Remove-Item $d -Recurse -Force; Write-Host "Borrada $d" }
  }
} else {
  Write-Host 'Historial y configuracion conservados (usa -BorrarDatos para quitarlos).'
}
