# Track del consumo: lo que gasta el widget ahora (muestra de N segundos) y el resumen de su
# historial (uso por proveedor, sondas de Claude y su coste, CPU y memoria del widget por dia).
# Uso: & D:\VillarJA\corporate\villarja-pulso\scripts\consumo.ps1 [-Segundos 60] [-Dias 7]
param([int]$Segundos = 60, [int]$Dias = 7)
$p = Get-Process Pulso -ErrorAction SilentlyContinue | Select-Object -First 1
if ($p) {
  $c1 = $p.TotalProcessorTime.TotalMilliseconds; Start-Sleep $Segundos; $p.Refresh()
  $cpu = ($p.TotalProcessorTime.TotalMilliseconds - $c1) / ($Segundos * 10)
  'Ahora ({0} s): CPU {1:N2} % de un nucleo ({2:N2} % del total) - memoria privada {3:N0} MB' -f $Segundos, $cpu, ($cpu / [Environment]::ProcessorCount), ($p.PrivateMemorySize64 / 1MB)
} else { 'Pulso no esta corriendo.' }

$dir = Join-Path $env:LOCALAPPDATA 'VillarJA\Pulso\historial'
if (-not (Test-Path $dir)) { 'Sin historial todavia.'; return }
$desde = [DateTimeOffset]::Now.AddDays(-$Dias).ToUnixTimeMilliseconds()
$puntos = Get-ChildItem $dir -Filter *.jsonl | Sort-Object Name | ForEach-Object { Get-Content $_.FullName -Encoding UTF8 } |
  Where-Object { $_ } | ForEach-Object { $_ | ConvertFrom-Json } | Where-Object { $_.t -ge $desde }
$puntos | Group-Object { [DateTimeOffset]::FromUnixTimeMilliseconds($_.t).ToLocalTime().ToString('yyyy-MM-dd') } | Sort-Object Name | ForEach-Object {
  $g = $_.Group
  $usos = $g | Where-Object k -eq 'uso' | Group-Object p | ForEach-Object {
    '{0}: queda min {1}% (5 h), {2}% (sem)' -f $_.Name, (100 - ($_.Group.c | Measure-Object -Maximum).Maximum), (100 - ($_.Group.l | Measure-Object -Maximum).Maximum)
  }
  $sondas = @($g | Where-Object k -eq 'sonda')
  $w = @($g | Where-Object k -eq 'widget')
  $widget = if ($w.Count) { 'widget CPU media {0:N2} % de un nucleo, max {1:N0} MB' -f ($w.cpu | Measure-Object -Average).Average, ($w.mb | Measure-Object -Maximum).Maximum } else { 'widget sin medidas' }
  '{0}  {1} | sondas {2} ({3:N3} USD) | {4}' -f $_.Name, ($usos -join ' | '), $sondas.Count, ($sondas.usd | Measure-Object -Sum).Sum, $widget
}
