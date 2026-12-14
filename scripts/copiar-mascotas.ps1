# Copia a la carpeta de Pulso las hojas de Codex ya descargadas en arte/salida/mascotas-codex
# (para no volver a descargarlas). Si no estan, Pulso las descarga solo al elegirlas.
$repo = Split-Path -Parent $PSScriptRoot
$origen = Join-Path $repo 'arte\salida\mascotas-codex'
$destino = Join-Path $env:LOCALAPPDATA 'VillarJA\Pulso\mascotas'
New-Item -ItemType Directory -Force $destino | Out-Null
Get-ChildItem $origen -Filter *.webp | ForEach-Object { Copy-Item $_.FullName (Join-Path $destino "$($_.BaseName)-spritesheet-v4.webp") -Force }
(Get-ChildItem $destino -Filter *.webp).Count.ToString() + ' hojas en ' + $destino
