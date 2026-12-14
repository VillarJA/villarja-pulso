# Compara el consumo de la interfaz WPF y la de Avalonia en las mismas condiciones (fase 1 de
# docs/multiplataforma.md). Cada una en una instancia aislada (PULSO_DATOS/PULSO_CONFIG, no toca la
# instalada), sin sonda de Claude (no gasta) y con Codex en vivo. Mide en reposo y respirando
# (--activo). Correr en la terminal real, con el equipo sin carga.
# Con -Control se mide tambien Avalonia activo sin respirar (--sin-respirar): separa lo que cuesta
# la respiracion de lo demas.
# Uso: & .\scripts\medir-comparar.ps1 [-Calentar 30] [-Segundos 60] [-Control]
param([int]$Calentar = 30, [int]$Segundos = 60, [switch]$Control)
$ErrorActionPreference = 'Stop'
$repo = Split-Path -Parent $PSScriptRoot
$wpf = Join-Path $repo 'app\Pulso\bin\Release\net11.0-windows\Pulso.exe'
$ava = Join-Path $repo 'app\Pulso.Avalonia\bin\Release\net11.0\Pulso.Avalonia.exe'
foreach ($e in @($wpf, $ava)) { if (-not (Test-Path $e)) { throw "Falta $e (dotnet build -c Release)" } }

# Carpeta propia de esta ejecucion: dos mediciones a la vez no se borran los datos.
$base = Join-Path $env:TEMP ('pulso-comparar-' + [guid]::NewGuid().ToString('N'))
$datos = Join-Path $base 'datos'; $config = Join-Path $base 'config'
New-Item -ItemType Directory -Force $datos, $config | Out-Null
$real = Join-Path $env:LOCALAPPDATA 'VillarJA\Pulso\claude.json'
if (Test-Path $real) { Copy-Item $real $datos }
'{"SondaClaude":false,"Vista":"duo","X":200,"Y":200}' | Set-Content (Join-Path $config 'config.json') -Encoding ascii
# Se guardan las variables que hubiera y se devuelven al final, aunque se interrumpa (Ctrl+C).
$antesDatos = $env:PULSO_DATOS; $antesConfig = $env:PULSO_CONFIG
$env:PULSO_DATOS = $datos; $env:PULSO_CONFIG = $config
try {
  $carga = (Get-CimInstance Win32_Processor | Measure-Object LoadPercentage -Average).Average
  "Carga del equipo al empezar: $carga %" + $(if ($carga -gt 50) { '  (ALTA: las cifras pueden salir infladas)' } else { '' })
  $nucleos = [Environment]::ProcessorCount
  $salida = @()
  $casos = @()
  $casos += , @('WPF', $wpf, @(), 'reposo')
  $casos += , @('Avalonia', $ava, @(), 'reposo')
  $casos += , @('WPF', $wpf, @('--activo'), 'activo')
  $casos += , @('Avalonia', $ava, @('--activo'), 'activo')
  if ($Control) { $casos += , @('Avalonia', $ava, @('--activo', '--sin-respirar'), 'activo sin respirar') }
  foreach ($par in $casos) {
    $p = $null
    try {
      $p = if ($par[2].Count) { Start-Process $par[1] -ArgumentList $par[2] -PassThru } else { Start-Process $par[1] -PassThru }
      Start-Sleep $Calentar
      $p.Refresh(); $c1 = $p.TotalProcessorTime.TotalMilliseconds
      Start-Sleep $Segundos
      $p.Refresh(); $c2 = $p.TotalProcessorTime.TotalMilliseconds
      $cpu = ($c2 - $c1) / ($Segundos * 10)
      $l = '{0,-9} {1,-20} CPU {2,6:N2} % de un nucleo ({3:N2} % del total) - privada {4,4:N0} MB - trabajo {5,4:N0} MB' -f $par[0], $par[3], $cpu, ($cpu / $nucleos), ($p.PrivateMemorySize64 / 1MB), ($p.WorkingSet64 / 1MB)
      $l; $salida += $l
    } finally {
      # Solo la instancia que arranco esta medicion.
      if ($p -and -not $p.HasExited) { Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue }
    }
    Start-Sleep 2
  }
  $carga = (Get-CimInstance Win32_Processor | Measure-Object LoadPercentage -Average).Average
  "Carga del equipo al terminar: $carga %"
  $dest = Join-Path $repo 'arte\salida\comparar\consumo.txt'
  New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null
  $salida | Set-Content $dest -Encoding ascii
} finally {
  $env:PULSO_DATOS = $antesDatos; $env:PULSO_CONFIG = $antesConfig
  Remove-Item $base -Recurse -Force -ErrorAction SilentlyContinue
}
