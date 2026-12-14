# Prueba de memoria de los proveedores: un Pulso aislado (sus propias carpetas, no toca el instalado)
# con sonda y Codex cada minuto y actividad de Claude simulada cada 2 s. La sonda corre de verdad
# pero contra una carpeta de Claude vacia (falla sin coste); Codex usa su sesion real (sin coste).
# Mide la memoria privada cada 30 s.
# Uso: & D:\VillarJA\corporate\villarja-pulso\scripts\estres-proveedores.ps1 [-Minutos 8]
param([int]$Minutos = 8)
$repo = Split-Path -Parent $PSScriptRoot
$exe = Join-Path $repo 'app\Pulso\bin\Release\net11.0-windows\Pulso.exe'
$base = Join-Path $env:TEMP 'pulso-estres'
Remove-Item $base -Recurse -Force -ErrorAction SilentlyContinue
$cfg = Join-Path $base 'config'; $datos = Join-Path $base 'datos'; $claude = Join-Path $base 'claude'
New-Item -ItemType Directory -Force $cfg, $datos, (Join-Path $claude 'projects\p') | Out-Null
'{"Vista":"duo","SondaClaude":true,"MinutosSonda":1,"MinutosCodex":1,"Avisos":false}' | Set-Content (Join-Path $cfg 'config.json')
$env:PULSO_CONFIG = $cfg; $env:PULSO_DATOS = $datos; $env:CLAUDE_CONFIG_DIR = $claude
$p = Start-Process $exe -PassThru
$transcripcion = Join-Path $claude 'projects\p\s.jsonl'
$fin = (Get-Date).AddMinutes($Minutos); $proxima = Get-Date
'minuto;privada_mb;trabajo_mb'
while ((Get-Date) -lt $fin -and -not $p.HasExited) {
  Add-Content $transcripcion '{"type":"user"}'
  if ((Get-Date) -ge $proxima) {
    $p.Refresh()
    '{0:N1};{1:N1};{2:N1}' -f ((Get-Date) - $p.StartTime).TotalMinutes, ($p.PrivateMemorySize64 / 1MB), ($p.WorkingSet64 / 1MB)
    $proxima = (Get-Date).AddSeconds(30)
  }
  Start-Sleep 2
}
Stop-Process $p -Force -ErrorAction SilentlyContinue
'Sondas registradas: ' + @(Get-ChildItem (Join-Path $datos 'historial') -Filter *.jsonl -ErrorAction SilentlyContinue | Get-Content | Select-String '"sonda"').Count
'Errores: ' + @(Get-ChildItem (Join-Path $datos 'historial') -Filter *.jsonl -ErrorAction SilentlyContinue | Get-Content | Select-String '"error"').Count
