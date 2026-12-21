# Prueba el instalador de punta a punta en una carpeta aparte (lo usa ci.yml en Windows): instala
# en silencio sin tareas, comprueba archivos, version y la entrada de "Aplicaciones instaladas",
# deja que Pulso arranque (con datos aislados) y desinstala. Solo ASCII.
# Uso: & instalador\probar.ps1 -Setup <ruta al setup.exe> -Version X.Y.Z
param([Parameter(Mandatory)][string]$Setup, [Parameter(Mandatory)][string]$Version)
$ErrorActionPreference = 'Stop'
# Ruta larga: en el runner la temporal es C:\Users\RUNNER~1\... (8.3) y el proceso se ve con la larga,
# asi que el desinstalador no lo reconoceria. En un equipo real la carpeta es la de LOCALAPPDATA, larga.
$tmp = if ($env:RUNNER_TEMP) { $env:RUNNER_TEMP } else { [IO.Path]::GetTempPath() }
$base = Join-Path $tmp ('pulso-prueba-setup-' + [guid]::NewGuid().ToString('N'))
$dir = Join-Path $base 'app'
$env:PULSO_DATOS = Join-Path $base 'datos'; $env:PULSO_CONFIG = Join-Path $base 'config'
# El arranque con Windows del usuario se guarda y se deja como estaba (la prueba lo toca).
$run = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$runAntes = (Get-ItemProperty $run -ErrorAction SilentlyContinue).'VillarJA Pulso'
try {
# Inno rellena la version con espacios y nulos.
$v = [Diagnostics.FileVersionInfo]::GetVersionInfo($Setup).ProductVersion.Trim().Trim([char]0).Trim()
if ($v -ne $Version) { throw "El instalador dice la version $v, no la $Version" }

# WaitForExit y no -Wait: -Wait espera tambien a los hijos, y el instalador deja Pulso abierto.
$p = Start-Process $Setup -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/SP-', '/TASKS=', "/DIR=`"$dir`"" -PassThru
if (-not $p.WaitForExit(300000)) { throw 'El instalador no termino en 5 min' }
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
Start-Sleep 5  # que termine de arrancar, como cuando alguien actualiza o desinstala

# Actualizar: el mismo instalador con Pulso abierto (lo que hace el aviso de actualizacion) lo
# cierra con --cerrar y lo vuelve a abrir. Antes, un arranque con Windows como el que dejaba
# vigilar.ps1 (rama del PR #1): el instalador debe pasarlo a Pulso.exe aunque no se marque la tarea.
New-Item $run -Force -ErrorAction SilentlyContinue | Out-Null
Set-ItemProperty $run 'VillarJA Pulso' "powershell.exe -WindowStyle Hidden -File `"$dir\scripts\vigilar.ps1`""
$antes = $abierto.Id
$p = Start-Process $Setup -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/SP-', '/CLOSEAPPLICATIONS', '/TASKS=', "/DIR=`"$dir`"" -PassThru
if (-not $p.WaitForExit(300000)) { throw 'El instalador (actualizar) no termino en 5 min' }
if ($p.ExitCode -ne 0) { throw "El instalador (actualizar) fallo (codigo $($p.ExitCode))" }
$abierto = $null
foreach ($i in 1..20) { $abierto = Get-Process Pulso -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe -and $_.Id -ne $antes }; if ($abierto) { break }; Start-Sleep 1 }
if (-not $abierto) { throw 'Al actualizar no se reabrio Pulso' }
if (Get-Process -Id $antes -ErrorAction SilentlyContinue) { throw 'Al actualizar quedo abierto el Pulso anterior' }
'Actualizado encima: cerro el anterior y abrio el nuevo'
$ahora = (Get-ItemProperty $run -ErrorAction SilentlyContinue).'VillarJA Pulso'
if ($ahora -ne "`"$exe`"") { throw "El arranque con Windows sigue lanzando vigilar.ps1: $ahora" }
'Arranque con Windows de vigilar.ps1 cambiado a Pulso.exe'
Start-Sleep 5

# Codex apagado por vigilar.ps1 (detectados.json) vuelve a encenderse al abrir Pulso; lo que apago el
# usuario sigue apagado.
& $exe --cerrar
foreach ($i in 1..20) { if (-not (Get-Process Pulso -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe })) { break }; Start-Sleep 1 }
New-Item -ItemType Directory $env:PULSO_DATOS, $env:PULSO_CONFIG -Force | Out-Null
$cfg = Join-Path $env:PULSO_CONFIG 'config.json'
$c = if (Test-Path $cfg) { Get-Content $cfg -Raw | ConvertFrom-Json } else { [pscustomobject]@{} }
$c | Add-Member -NotePropertyName Apagados -NotePropertyValue @('codex', 'muse') -Force
[IO.File]::WriteAllText($cfg, ($c | ConvertTo-Json -Depth 10))
$det = Join-Path $env:PULSO_DATOS 'detectados.json'
[IO.File]::WriteAllText($det, '{ "Automaticos": ["codex"] }')
$abierto = Start-Process $exe -PassThru
foreach ($i in 1..20) { if (-not (Test-Path $det)) { break }; Start-Sleep 1 }
if (Test-Path $det) { throw 'Pulso no retiro detectados.json' }
$apagados = @((Get-Content $cfg -Raw | ConvertFrom-Json).Apagados)
if ($apagados -contains 'codex') { throw 'Codex sigue apagado tras abrir Pulso' }
if ($apagados -notcontains 'muse') { throw 'Se encendio algo que apago el usuario' }
'Codex apagado por vigilar.ps1: encendido de nuevo'
Start-Sleep 3

$uninst = Join-Path $dir 'unins000.exe'
$log = Join-Path $base 'desinstalar.log'
$p = Start-Process $uninst -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', "/LOG=`"$log`"" -PassThru
if (-not $p.WaitForExit(120000)) { throw 'El desinstalador no termino en 2 min' }
if ($p.ExitCode -ne 0) { throw "El desinstalador fallo (codigo $($p.ExitCode))" }
foreach ($i in 1..20) { if (-not (Test-Path $exe)) { break }; Start-Sleep 1 }
if (Test-Path $exe) {
  'Pulso abierto: ' + [bool](Get-Process Pulso -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe })
  Get-Process Pulso -ErrorAction SilentlyContinue | ForEach-Object { 'Proceso: ' + $_.Path }
  if (Test-Path $log) { Get-Content $log | Where-Object { $_ -notmatch 'Deleting file|Failed to delete the file' } | Select-Object -First 40 }
  throw 'Desinstalado, pero Pulso.exe sigue ahi'
}
if (Get-Process Pulso -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }) { throw 'Pulso sigue abierto tras desinstalar' }
# El desinstalador se copia a la carpeta temporal y sigue alli: se espera a que acabe.
foreach ($i in 1..20) { if (-not (Test-Path $clave)) { break }; Start-Sleep 1 }
if (Test-Path $clave) { throw 'Sigue en Aplicaciones instaladas' }
'Desinstalado y limpio'
Remove-Item $base -Recurse -Force -ErrorAction SilentlyContinue
} finally {
  if ($null -ne $runAntes) { Set-ItemProperty $run 'VillarJA Pulso' $runAntes }
  else { Remove-ItemProperty $run 'VillarJA Pulso' -ErrorAction SilentlyContinue }
}
