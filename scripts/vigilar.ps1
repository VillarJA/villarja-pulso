# Arranca Pulso con las herramientas detectadas y lo acompana mientras este abierto: repasa que hay
# instalado cada minuto y la cuota de Antigravity cada 5. Termina cuando se cierra Pulso.
# Lo lanzan el acceso del menu Inicio, el inicio con Windows y el instalador.
param(
    [string]$Exe = (Join-Path (Split-Path -Parent $PSScriptRoot) 'Pulso.exe'),
    [int]$MinutosAntigravity = 5
)
$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'detectar.ps1')

# Uno solo por sesion. Se espera: al actualizar, el anterior puede estar aun consultando `agy` (45 s).
$unico = New-Object Threading.Mutex($false, 'Local\VillarJA.Pulso.Detector')
try { if (-not $unico.WaitOne(60000)) { exit 0 } } catch [Threading.AbandonedMutexException] { }

function Stop-Pulso {
    $sesion = (Get-Process -Id $PID).SessionId
    Get-Process -Name Pulso -ErrorAction SilentlyContinue | Where-Object { $_.SessionId -eq $sesion } | ForEach-Object {
        Stop-Process -Id $_.Id -Force -ErrorAction SilentlyContinue
        $null = $_.WaitForExit(5000)
    }
}
# 'Iniciar con Windows' desde el menu de Pulso apunta a Pulso.exe, que arrancaria sin deteccion.
function Update-InicioConWindows {
    $clave = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
    $v = (Get-ItemProperty -LiteralPath $clave -ErrorAction SilentlyContinue).'VillarJA Pulso'
    if (-not $v -or $v -like '*vigilar.ps1*') { return }
    $nuevo = Get-ComandoInicio $PSCommandPath
    if ($nuevo.Length -le 260) { Set-ItemProperty -LiteralPath $clave -Name 'VillarJA Pulso' -Value $nuevo }
}

try {
    New-Item -ItemType Directory -Path (Get-PulsoDatos) -Force | Out-Null
    # Al final del PATH: si hay un claude o codex del sistema, gana ese.
    $env:Path = $env:Path.TrimEnd(';') + ';' + (Get-PulsoBin)

    $seguir = $true
    $tocaAntigravity = [DateTime]::MinValue
    $fallos = 0
    while ($seguir) {
        # Con Pulso cerrado: es cuando se puede tocar su configuracion. Uno abierto por otra via no
        # tendria los accesos en el PATH, asi que se reinicia.
        Stop-Pulso
        $h = Get-Herramientas
        Update-Accesos $h
        $null = Sync-Proveedores $h
        if (-not $h.antigravity) { Remove-Antigravity }
        Write-Detector ('arranque: ' + (($h.Keys | ForEach-Object { "$_=" + $(if ($h[$_]) { $h[$_] } else { 'no' }) }) -join ' | '))
        $pulso = Start-Process -FilePath $Exe -WorkingDirectory (Split-Path -Parent $Exe) -PassThru
        $seguir = $false

        do {
            try {
                $h = Get-Herramientas
                Update-Accesos $h
                Update-InicioConWindows
                # Se instalo (o quito) algo: se reinicia el widget para encenderlo o apagarlo.
                if (Sync-Proveedores $h -SoloMirar) { $seguir = $true; break }
                if ($h.antigravity -and [DateTime]::UtcNow -ge $tocaAntigravity -and -not (Test-Apagado 'antigravity')) {
                    if (Update-Antigravity $h.antigravity) { $fallos = 0 } else { $fallos++ }
                    # Si falla se espacia (5, 10, 20... hasta 60 min).
                    $espera = [Math]::Min(60, $MinutosAntigravity * [Math]::Pow(2, $fallos))
                    $tocaAntigravity = [DateTime]::UtcNow.AddMinutes($espera)
                }
            } catch { Write-Detector "vigilar: $($_.Exception.Message)" }
        } until ($pulso.WaitForExit(60000))
    }
} catch {
    Write-Detector "vigilar: $($_.Exception.Message)"
    exit 1
} finally {
    $unico.ReleaseMutex()
    $unico.Dispose()
}
