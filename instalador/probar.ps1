# Prueba el instalador de punta a punta en una carpeta aparte (lo usa ci.yml en Windows): instala
# en silencio sin tareas, comprueba archivos, version y la entrada de "Aplicaciones instaladas",
# deja que Pulso arranque (con datos aislados) y desinstala. Solo ASCII.
# Uso: & instalador\probar.ps1 -Setup <ruta al setup.exe> -Version X.Y.Z
param([Parameter(Mandatory)][string]$Setup, [Parameter(Mandatory)][string]$Version)
$ErrorActionPreference = 'Stop'
$base = Join-Path ([IO.Path]::GetTempPath()) ('pulso-prueba-setup-' + [guid]::NewGuid().ToString('N'))
$dir = Join-Path $base 'app'
$env:PULSO_DATOS = Join-Path $base 'datos'; $env:PULSO_CONFIG = Join-Path $base 'config'
# Inno rellena la version con espacios y nulos.
$v = [Diagnostics.FileVersionInfo]::GetVersionInfo($Setup).ProductVersion.Trim().Trim([char]0).Trim()
if ($v -ne $Version) { throw "El instalador dice la version $v, no la $Version" }

$p = Start-Process $Setup -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/SP-', '/TASKS=', "/DIR=`"$dir`"" -Wait -PassThru
if ($p.ExitCode -ne 0) { throw "El instalador fallo (codigo $($p.ExitCode))" }
$exe = Join-Path $dir 'Pulso.exe'
if (-not (Test-Path $exe)) { throw 'No se instalo Pulso.exe' }
if (-not (Test-Path (Join-Path $dir 'scripts\statusline.mjs'))) { throw 'Falta scripts\statusline.mjs' }
if (-not (Test-Path (Join-Path $dir 'System.Private.CoreLib.dll'))) { throw 'No trae .NET dentro' }
$ev = [Diagnostics.FileVersionInfo]::GetVersionInfo($exe).ProductVersion
if (-not $ev.StartsWith($Version)) { throw "Pulso.exe es la $ev, no la $Version" }
$clave = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\{8220856A-8BDE-4DE2-B574-4EDC533D28F0}_is1'
$u = Get-ItemProperty $clave
if ($u.DisplayVersion -ne $Version) { throw "Aplicaciones instaladas dice $($u.DisplayVersion)" }
if ((Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -ErrorAction SilentlyContinue).'VillarJA Pulso' -like "*$dir*") { throw 'Sin tareas no debia ponerse el arranque con Windows' }

# Lo abre el propio instalador al terminar.
$abierto = $null
foreach ($i in 1..20) { $abierto = Get-Process Pulso -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }; if ($abierto) { break }; Start-Sleep 1 }
if (-not $abierto) { throw 'El instalador no dejo Pulso abierto' }
"Instalado y abierto: $ev"

$uninst = Join-Path $dir 'unins000.exe'
$p = Start-Process $uninst -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART' -Wait -PassThru
if ($p.ExitCode -ne 0) { throw "El desinstalador fallo (codigo $($p.ExitCode))" }
foreach ($i in 1..20) { if (-not (Test-Path $exe)) { break }; Start-Sleep 1 }
if (Test-Path $exe) { throw 'Desinstalado, pero Pulso.exe sigue ahi' }
if (Get-Process Pulso -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) { throw 'Pulso sigue abierto tras desinstalar' }
if (Test-Path $clave) { throw 'Sigue en Aplicaciones instaladas' }
'Desinstalado y limpio'
Remove-Item $base -Recurse -Force -ErrorAction SilentlyContinue
