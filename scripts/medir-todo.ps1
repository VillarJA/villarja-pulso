# Compara el consumo del widget en sus modos. Correr en la terminal real (no en el sandbox de
# Claude: alli WPF no tiene GPU y dibuja por software, con cifras infladas).
param([string[]]$Modos = @('', '--sin-cache', '--sin-respirar', '--sin-respirar --sin-parpadeo'))
$exe = Join-Path $PSScriptRoot '..\app\Pulso\bin\Release\net11.0-windows\Pulso.exe' | Resolve-Path
$salida = Join-Path $PSScriptRoot '..\arte\salida\consumo.txt'
New-Item -ItemType Directory -Force (Split-Path $salida) | Out-Null
$lineas = @()
foreach ($a in $Modos) {
  $lineas += & (Join-Path $PSScriptRoot 'medir.ps1') -Exe $exe -Argumentos $a -Segundos 25
  $lineas[-1]
}
$lineas | Set-Content $salida -Encoding utf8
