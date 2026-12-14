# Prueba de estres de memoria: cambia de vista y de personajes cada 0,5 s durante N segundos (sin
# proveedores ni sondas, datos de ejemplo) y apunta la memoria cada 10 s. Si al final, tras una
# recoleccion, no vuelve cerca del principio, hay una fuga.
# Uso: & D:\VillarJA\corporate\villarja-pulso\scripts\estres-memoria.ps1 [-Segundos 180]
param([int]$Segundos = 180)
$repo = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $repo 'app\Pulso\bin\Release\net11.0-windows\Pulso.exe'
$csv = Join-Path $repo 'arte\salida\estres-memoria.csv'
New-Item -ItemType Directory -Force (Split-Path $csv) | Out-Null
Start-Process $exe -ArgumentList '--captura', "`"$csv`"", '--estres', $Segundos -Wait
Get-Content $csv
