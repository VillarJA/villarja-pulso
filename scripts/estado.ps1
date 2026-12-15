# Diagnostico rapido de Pulso: si corre, cuanto consume y de cuando es cada dato.
. (Join-Path $PSScriptRoot 'detectar.ps1')
$datos = Get-PulsoDatos
$h = Get-Herramientas
foreach ($id in $h.Keys) {
  $nota = if (Test-Apagado $id) { ' (apagado en Pulso)' } else { '' }
  '{0}: {1}{2}' -f $id, $(if ($h[$id]) { $h[$id] } else { 'no detectado' }), $nota
}
foreach ($f in Get-ChildItem (Join-Path $datos 'proveedores') -Filter 'antigravity*.json' -ErrorAction SilentlyContinue) {
  $j = Read-Json $f.FullName
  '{0}: 5 h {1}% - semana {2}% usados - leido {3:HH:mm:ss}' -f $j.nombre, $j.corta.usado, $j.larga.usado, $f.LastWriteTime
}
$p = Get-Process Pulso -ErrorAction SilentlyContinue
if ($p) { 'Pulso corre (pid {0}), {1:N0} MB privados' -f $p.Id, ($p.PrivateMemorySize64 / 1MB) } else { 'Pulso NO corre' }
$c = Join-Path $datos 'claude.json'
if (Test-Path $c) {
  $j = Get-Content $c -Raw -Encoding UTF8 | ConvertFrom-Json
  'Claude: 5 h {0}% - semana {1}% - escrito {2:HH:mm:ss} por la linea de estado' -f $j.rate_limits.five_hour.used_percentage, $j.rate_limits.seven_day.used_percentage, (Get-Item $c).LastWriteTime
} else { 'Claude: sin claude.json todavia (la linea de estado aun no ha corrido)' }
$sl = Join-Path $datos 'statusline.json'
if (Test-Path $sl) { 'Linea de estado: ' + (Get-Content $sl -Raw -Encoding UTF8) } else { 'Linea de estado: nunca ha corrido' }
$log = Join-Path $datos 'pulso.log'
if (Test-Path $log) { 'Ultimos errores:'; Get-Content $log -Tail 5 -Encoding UTF8 }
$hist = Join-Path $datos 'historial'
if (Test-Path $hist) { 'Ultimos puntos del historial:'; Get-ChildItem $hist -Filter *.jsonl | Sort-Object Name | Select-Object -Last 1 | Get-Content -Tail 6 -Encoding UTF8 }
$det = Join-Path $datos 'detector.log'
if (Test-Path $det) { 'Deteccion:'; Get-Content $det -Tail 5 -Encoding UTF8 }
