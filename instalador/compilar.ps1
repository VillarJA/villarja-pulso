# Compila el instalador de Windows (Inno Setup 7): publica Pulso con .NET dentro y genera
# Pulso-vX.Y.Z-win-x64-setup.exe y su .sha256. Lo usan publicar.yml y ci.yml.
# Uso: & instalador\compilar.ps1 -Version 0.14.0 [-Salida publicado] [-Iscc <ruta a ISCC.exe>]
# Sin -Iscc baja Inno Setup 7.1.1 de su Release oficial y comprueba su SHA-256 antes de ejecutarlo
# (no depende de lo que traiga la maquina de GitHub). Solo ASCII (PowerShell 5.1).
param([Parameter(Mandatory)][string]$Version, [string]$Salida = 'publicado', [string]$Iscc)
$ErrorActionPreference = 'Stop'
$raiz = Split-Path -Parent $PSScriptRoot
if ($Version -notmatch '^\d+\.\d+\.\d+$') { throw "Version no valida: $Version" }

if (-not $Iscc) {
  $url = 'https://github.com/jrsoftware/issrc/releases/download/is-7_1_1/innosetup-7.1.1-x64.exe'
  $sha = '8a5a6711c3766a6e5fb74f280ba0e3551e719ce94538d901fdbd1f8f9920b3f0'
  $tmp = Join-Path ([IO.Path]::GetTempPath()) ('pulso-inno-' + [guid]::NewGuid().ToString('N'))
  New-Item -ItemType Directory $tmp | Out-Null
  $exe = Join-Path $tmp 'innosetup-7.1.1-x64.exe'
  Invoke-WebRequest $url -OutFile $exe -UseBasicParsing
  if ((Get-FileHash $exe -Algorithm SHA256).Hash.ToLower() -ne $sha) { throw 'El SHA-256 de Inno Setup no coincide: no se ejecuta' }
  $dir = Join-Path $tmp 'inno'
  $p = Start-Process $exe -ArgumentList '/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/SP-', '/CURRENTUSER', '/NOICONS', "/DIR=`"$dir`"" -PassThru
  if (-not $p.WaitForExit(300000)) { throw 'Inno Setup no termino de instalarse en 5 min' }
  if ($p.ExitCode -ne 0) { throw "Inno Setup no se instalo (codigo $($p.ExitCode))" }
  $Iscc = Join-Path $dir 'ISCC.exe'
}
if (-not (Test-Path $Iscc)) { throw "No esta ISCC.exe en $Iscc" }

$out = Join-Path $raiz $Salida
$app = Join-Path $out 'setup-app'
Remove-Item $app -Recurse -Force -ErrorAction SilentlyContinue
dotnet publish (Join-Path $raiz 'app\Pulso\Pulso.csproj') -c Release -r win-x64 --self-contained true -o $app -nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish fallo' }

& $Iscc /Q "/DVersion=$Version" "/DPublicado=$app" "/O$out" (Join-Path $PSScriptRoot 'pulso.iss')
if ($LASTEXITCODE -ne 0) { throw "ISCC fallo (codigo $LASTEXITCODE)" }
$nombre = "Pulso-v$Version-win-x64-setup.exe"
$setup = Join-Path $out $nombre
$h = (Get-FileHash $setup -Algorithm SHA256).Hash.ToLower()
[IO.File]::WriteAllText("$setup.sha256", "$h  $nombre`n")  # LF: sha256sum -c
Remove-Item $app -Recurse -Force
'{0} ({1:N1} MB)' -f $setup, ((Get-Item $setup).Length / 1MB)
