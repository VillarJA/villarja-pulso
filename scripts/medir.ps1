# Mide CPU y memoria del widget durante N segundos. Uso: medir.ps1 -Exe <ruta> [-Args '...'] [-Segundos 30]
param([string]$Exe, [string]$Argumentos = '', [int]$Segundos = 30)
Get-Process Pulso -ErrorAction SilentlyContinue | Stop-Process -Force
$p = if ($Argumentos) { Start-Process $Exe -ArgumentList $Argumentos -PassThru } else { Start-Process $Exe -PassThru }
Start-Sleep 15
$p.Refresh(); $c1 = $p.TotalProcessorTime.TotalMilliseconds
Start-Sleep $Segundos
$p.Refresh(); $c2 = $p.TotalProcessorTime.TotalMilliseconds
'{0,-28} CPU {1,6:N2} % de un nucleo · privada {2,4:N0} MB · trabajo {3,4:N0} MB' -f "[$Argumentos]", (($c2 - $c1) / ($Segundos * 10)), ($p.PrivateMemorySize64 / 1MB), ($p.WorkingSet64 / 1MB)
Stop-Process $p -Force
