# Deteccion de Claude Code, Codex y Antigravity para Pulso. Solo define funciones (se carga con
# '. detectar.ps1' desde vigilar.ps1, estado.ps1 e instalar.ps1). Solo ASCII: lo lee PowerShell 5.1.
#
# Por que existe: Pulso lanza `claude` y `codex` por su nombre y solo funcionan si estan en el PATH.
# La app de escritorio de Claude trae su propio claude.exe fuera del PATH, y Antigravity no lo
# conoce. No se lee ninguna credencial: se buscan ejecutables y se les pregunta a ellos.

$script:Utf8 = New-Object System.Text.UTF8Encoding($false)

function Get-PulsoDatos { if ($env:PULSO_DATOS) { $env:PULSO_DATOS } else { Join-Path $env:LOCALAPPDATA 'VillarJA\Pulso' } }
function Get-PulsoConfig {
    $c = if ($env:PULSO_CONFIG) { $env:PULSO_CONFIG } else { Join-Path $env:APPDATA 'VillarJA\Pulso' }
    Join-Path $c 'config.json'
}
# Carpeta con los accesos claude.cmd / codex.cmd que solo ve Pulso.
function Get-PulsoBin { Join-Path (Get-PulsoDatos) 'bin' }

function Write-Detector([string]$mensaje) {
    try {
        $log = Join-Path (Get-PulsoDatos) 'detector.log'
        if ((Test-Path -LiteralPath $log) -and (Get-Item -LiteralPath $log).Length -gt 256KB) { Remove-Item -LiteralPath $log -Force }
        [IO.File]::AppendAllText($log, ('{0:yyyy-MM-dd HH:mm:ss} {1}{2}' -f (Get-Date), $mensaje, [Environment]::NewLine), $script:Utf8)
    } catch { }
}

# Como se arranca Pulso con deteccion: el programa y sus argumentos (acceso directo) o en una linea (Run).
function Get-PowerShellExe { "$env:SystemRoot\System32\WindowsPowerShell\v1.0\powershell.exe" }
function Get-ArgumentosInicio([string]$vigilar) { '-NoLogo -NoProfile -NonInteractive -WindowStyle Hidden -ExecutionPolicy RemoteSigned -File "' + $vigilar + '"' }
function Get-ComandoInicio([string]$vigilar) { '"' + (Get-PowerShellExe) + '" ' + (Get-ArgumentosInicio $vigilar) }

# ---------- buscar ejecutables ----------

# El primero que exista en el PATH (el del proceso y el del registro: lo recien instalado solo esta
# en el segundo), sin contar nuestra propia carpeta de accesos.
function Find-EnPath([string[]]$nombres, [switch]$SoloProceso) {
    $rutas = @($env:Path)
    if (-not $SoloProceso) { $rutas += [Environment]::GetEnvironmentVariable('Path', 'User'), [Environment]::GetEnvironmentVariable('Path', 'Machine') }
    $bin = (Get-PulsoBin).TrimEnd('\')
    foreach ($d in (($rutas -join ';') -split ';')) {
        $d = [Environment]::ExpandEnvironmentVariables($d.Trim().Trim('"')).TrimEnd('\')
        if (-not $d -or $d -eq $bin) { continue }
        foreach ($n in $nombres) {
            try { $f = [IO.Path]::Combine($d, $n); if ([IO.File]::Exists($f)) { return $f } } catch { }
        }
    }
    return $null
}
# El mas reciente de los que casan con los patrones (las carpetas llevan la version y cambian).
function Find-Reciente([string[]]$patrones) {
    foreach ($p in $patrones) {
        $f = Get-ChildItem -Path $p -File -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1
        if ($f) { return $f.FullName }
    }
    return $null
}

function Find-Claude {
    $f = Find-EnPath @('claude.exe', 'claude.cmd')
    if ($f) { return $f }
    Find-Reciente @(
        "$env:USERPROFILE\.local\bin\claude.exe",
        "$env:APPDATA\npm\claude.cmd",
        # App de escritorio de Claude (Microsoft Store / MSIX y el instalador clasico).
        "$env:LOCALAPPDATA\Claude-Data\*\claude-code\*\*\claude.exe",
        "$env:LOCALAPPDATA\Claude-Data\*\claude-code\*\claude.exe",
        "$env:LOCALAPPDATA\Packages\Claude_*\LocalCache\Roaming\Claude\claude-code\*\claude.exe",
        "$env:APPDATA\Claude\claude-code\*\claude.exe",
        # Extension de VS Code y derivados.
        "$env:USERPROFILE\.vscode\extensions\anthropic.claude-code-*\resources\native-binary\claude.exe",
        "$env:USERPROFILE\.antigravity-ide\extensions\anthropic.claude-code-*\resources\native-binary\claude.exe",
        "$env:USERPROFILE\.cursor\extensions\anthropic.claude-code-*\resources\native-binary\claude.exe"
    )
}
function Find-Codex {
    $f = Find-EnPath @('codex.exe', 'codex.cmd')
    if ($f) { return $f }
    Find-Reciente @(
        "$env:APPDATA\npm\codex.cmd",
        "$env:LOCALAPPDATA\Programs\OpenAI\Codex\bin\codex.exe",
        # App de escritorio de Codex.
        "$env:LOCALAPPDATA\OpenAI\Codex\bin\codex.exe",
        "$env:LOCALAPPDATA\OpenAI\Codex\bin\*\codex.exe",
        "$env:USERPROFILE\.vscode\extensions\openai.chatgpt-*\bin\windows-*\codex.exe",
        "$env:USERPROFILE\.antigravity-ide\extensions\openai.chatgpt-*\bin\windows-*\codex.exe",
        "$env:USERPROFILE\.cursor\extensions\openai.chatgpt-*\bin\windows-*\codex.exe"
    )
}
function Find-Antigravity {
    $f = Find-EnPath @('agy.exe')
    if ($f) { return $f }
    Find-Reciente @("$env:USERPROFILE\.gemini\bin\agy.exe", "$env:LOCALAPPDATA\agy\bin\agy.exe")
}

# Que hay en este equipo: id -> ruta (o $null).
function Get-Herramientas {
    [ordered]@{ claude = Find-Claude; codex = Find-Codex; antigravity = Find-Antigravity }
}

# ---------- accesos para Pulso ----------

# Deja bin\claude.cmd y bin\codex.cmd apuntando a lo encontrado, salvo que el PATH de Pulso ya los
# resuelva. Se repasa a menudo: la app de Claude cambia de carpeta en cada actualizacion.
function Update-Accesos($herramientas) {
    $bin = Get-PulsoBin
    New-Item -ItemType Directory -Path $bin -Force | Out-Null
    foreach ($id in 'claude', 'codex') {
        $acceso = Join-Path $bin "$id.cmd"
        $exe = $herramientas[$id]
        if (-not $exe -or (Find-EnPath @("$id.exe", "$id.cmd") -SoloProceso)) {
            if (Test-Path -LiteralPath $acceso) { Remove-Item -LiteralPath $acceso -Force }
            continue
        }
        # Con variables y no con la ruta literal: un usuario con acentos romperia el .cmd (codigo de pagina).
        $ruta = $exe
        foreach ($v in 'LOCALAPPDATA', 'APPDATA', 'USERPROFILE') {
            $base = [Environment]::GetEnvironmentVariable($v)
            if ($base -and $ruta.StartsWith("$base\", [StringComparison]::OrdinalIgnoreCase)) { $ruta = "%$v%" + $ruta.Substring($base.Length); break }
        }
        $llamar = if ($exe -like '*.cmd') { 'call ' } else { '' }
        $texto = "@echo off`r`n$llamar`"$ruta`" %*`r`n"
        if (-not (Test-Path -LiteralPath $acceso) -or [IO.File]::ReadAllText($acceso) -ne $texto) {
            [IO.File]::WriteAllText($acceso, $texto, $script:Utf8)
            Write-Detector "$id -> $exe"
        }
    }
}

# ---------- proveedores encendidos ----------

function Read-Json([string]$ruta) {
    try { if (Test-Path -LiteralPath $ruta) { return [IO.File]::ReadAllText($ruta) | ConvertFrom-Json } } catch { Write-Detector "No se pudo leer ${ruta}: $($_.Exception.Message)" }
    return $null
}
function Write-Json([string]$ruta, $objeto) {
    New-Item -ItemType Directory -Path (Split-Path -Parent $ruta) -Force | Out-Null
    [IO.File]::WriteAllText($ruta, ($objeto | ConvertTo-Json -Depth 10), $script:Utf8)
}
function Set-Campo($objeto, [string]$nombre, $valor) { $objeto | Add-Member -NotePropertyName $nombre -NotePropertyValue $valor -Force }

function Test-Apagado([string]$id) {
    $c = Read-Json (Get-PulsoConfig)
    return [bool]($c -and (@($c.Apagados) -contains $id))
}

# Apaga los servicios que no estan instalados y vuelve a encender, cuando aparecen, SOLO los que se
# apagaron aqui (detectados.json). Lo que el usuario elige en el menu manda siempre.
# Pulso guarda su configuracion desde memoria: llamar sin -SoloMirar unicamente con Pulso cerrado.
function Sync-Proveedores($herramientas, [switch]$SoloMirar) {
    $datos = Get-PulsoDatos
    $rutaConfig = Get-PulsoConfig
    $rutaEstado = Join-Path $datos 'detectados.json'
    $config = Read-Json $rutaConfig
    if (-not $config) {
        if (Test-Path -LiteralPath $rutaConfig) { return $false } # ilegible: no se pisa
        $config = [pscustomobject]@{}
    }
    $estado = Read-Json $rutaEstado
    $apagados = @($config.Apagados | Where-Object { $_ })
    $auto = @($estado.Automaticos | Where-Object { $_ })
    # Tambien cuentan los datos que Pulso sabe leer sin ejecutable.
    $casaCodex = if ($env:CODEX_HOME) { $env:CODEX_HOME } else { Join-Path $env:USERPROFILE '.codex' }
    $hay = @{
        claude = [bool]$herramientas.claude -or (Test-Path -LiteralPath (Join-Path $datos 'claude.json'))
        codex  = [bool]$herramientas.codex -or (Test-Path -LiteralPath (Join-Path $casaCodex 'sessions'))
    }
    $cambios = @()
    foreach ($id in 'claude', 'codex') {
        if ($hay[$id]) {
            if ($auto -contains $id) {
                $cambios += "$id detectado: se enciende"
                $auto = @($auto | Where-Object { $_ -ne $id }); $apagados = @($apagados | Where-Object { $_ -ne $id })
            }
        } elseif ($auto -notcontains $id -and $apagados -notcontains $id) {
            $cambios += "$id no esta instalado: se apaga"
            $auto += $id; $apagados += $id
        }
    }
    # Sin esto Antigravity saldria con el personaje de serie, que puede ser el de Codex o Claude.
    if ($herramientas.antigravity -and -not $config.Personajes.antigravity) {
        $cambios += 'personaje de Antigravity: gota'
        if (-not $config.Personajes) { Set-Campo $config 'Personajes' ([pscustomobject]@{}) }
        Set-Campo $config.Personajes 'antigravity' 'gota'
    }
    if (-not $cambios.Count) { return $false }
    if (-not $SoloMirar) {
        Set-Campo $config 'Apagados' ([string[]]$apagados)
        Write-Json $rutaConfig $config
        Write-Json $rutaEstado ([pscustomobject]@{ Automaticos = [string[]]$auto })
        $cambios | ForEach-Object { Write-Detector $_ }
    }
    return $true
}

# ---------- Antigravity ----------

# Lanza un programa sin ventana y devuelve su salida; $null si tarda demasiado.
function Invoke-Corto([string]$exe, [string]$argumentos, [int]$segundos) {
    $carpeta = Join-Path (Get-PulsoDatos) 'antigravity'
    New-Item -ItemType Directory -Path $carpeta -Force | Out-Null
    $i = New-Object Diagnostics.ProcessStartInfo $exe, $argumentos
    $i.UseShellExecute = $false; $i.CreateNoWindow = $true; $i.WorkingDirectory = $carpeta
    $i.RedirectStandardInput = $true; $i.RedirectStandardOutput = $true; $i.RedirectStandardError = $true
    $i.StandardOutputEncoding = $script:Utf8
    $p = [Diagnostics.Process]::Start($i)
    try {
        $p.StandardInput.Close()
        $salida = $p.StandardOutput.ReadToEndAsync(); $null = $p.StandardError.ReadToEndAsync()
        if (-not $p.WaitForExit($segundos * 1000)) {
            & "$env:SystemRoot\System32\taskkill.exe" /PID $p.Id /T /F 2>&1 | Out-Null
            return $null
        }
        return $salida.Result
    } finally { $p.Dispose() }
}

# De un 'bucket' de `agy usage` a la ventana que entiende Pulso.
function ConvertTo-Ventana($grupo, $bucket, [string]$texto) {
    if (-not $bucket) { return $null }
    $queda = $bucket.remaining_fraction
    if ($null -eq $queda) {
        # Agotado puede venir sin el campo (0 omitido): se mira la linea de texto, que siempre lo trae.
        $m = [regex]::Match($texto, '(?m)^' + [regex]::Escape($grupo.name) + '\t' + [regex]::Escape($bucket.name) + '\t([\d.]+)%')
        if (-not $m.Success) { return $null }
        $queda = [double]::Parse($m.Groups[1].Value, [Globalization.CultureInfo]::InvariantCulture) / 100
    }
    $v = [ordered]@{ usado = [Math]::Round(100 * (1 - [double]$queda), 1) }
    if ($bucket.reset_time) {
        $r = if ($bucket.reset_time -is [datetime]) { [DateTimeOffset]$bucket.reset_time } else { [DateTimeOffset]::Parse($bucket.reset_time, [Globalization.CultureInfo]::InvariantCulture) }
        # 1970 = esa cuota no se ha estrenado: no hay hora de renovacion.
        if ($r.ToUnixTimeSeconds() -gt 0) { $v.reinicia = $r.ToUnixTimeSeconds() }
    }
    $v.ventana = if ($bucket.window -eq 'weekly') { 'semana' } else { '5 h' }
    return $v
}

# De la salida de `agy usage --output-format json` a { id -> contenido del archivo de Pulso }.
# Antigravity tiene dos cuotas separadas: la de Gemini siempre sale; la de Claude/GPT, al usarla.
function ConvertFrom-UsoAntigravity([string]$json) {
    $r = $json | ConvertFrom-Json
    $archivos = [ordered]@{}
    foreach ($g in $r.command.data.groups) {
        $b = @($g.buckets)
        $corta = ConvertTo-Ventana $g ($b | Where-Object { $_.window -eq '5h' } | Select-Object -First 1) $r.response
        $larga = ConvertTo-Ventana $g ($b | Where-Object { $_.window -eq 'weekly' } | Select-Object -First 1) $r.response
        if (-not $corta -and -not $larga) { continue }
        $gemini = "$($b[0].id)" -like 'gemini*'
        $archivo = [ordered]@{ nombre = $(if ($gemini) { 'Antigravity' } else { 'Antigravity (Claude/GPT)' }) }
        if ($corta) { $archivo.corta = $corta }
        if ($larga) { $archivo.larga = $larga }
        $archivo.actualizado = [DateTimeOffset]::UtcNow.ToUnixTimeMilliseconds()
        $usada = ($corta -and ($corta.usado -gt 0 -or $corta.reinicia)) -or ($larga -and ($larga.usado -gt 0 -or $larga.reinicia))
        if ($gemini) { $archivos['antigravity'] = $archivo }
        else { $archivos['antigravity-otros'] = $(if ($usada) { $archivo } else { $null }) }
    }
    return $archivos
}

# El temporal va FUERA de la carpeta que vigila Pulso: un archivo nuevo tiene que llegar como
# 'creado'; renombrado dentro de ella, Pulso 0.7 no lo ve hasta reiniciar.
function Write-Proveedor([string]$id, $contenido) {
    $datos = Get-PulsoDatos
    $carpeta = Join-Path $datos 'proveedores'
    New-Item -ItemType Directory -Path $carpeta -Force | Out-Null
    $destino = Join-Path $carpeta "$id.json"
    $tmp = Join-Path $datos "$id.$PID.tmp"
    [IO.File]::WriteAllText($tmp, ($contenido | ConvertTo-Json -Depth 5), $script:Utf8)
    if ([IO.File]::Exists($destino)) { [IO.File]::Replace($tmp, $destino, [NullString]::Value) } else { [IO.File]::Move($tmp, $destino) }
}

# Pregunta la cuota a Antigravity y la deja para Pulso. Devuelve si hubo dato.
function Update-Antigravity([string]$exe) {
    $carpeta = Join-Path (Get-PulsoDatos) 'proveedores'
    try {
        $salida = Invoke-Corto $exe 'usage --output-format json' 45
        if (-not $salida) { throw 'agy usage no respondio' }
        $archivos = ConvertFrom-UsoAntigravity $salida
        if (-not $archivos['antigravity']) { throw 'agy usage no trajo cuotas (sesion de Antigravity sin iniciar?)' }
        foreach ($id in $archivos.Keys) {
            # Una cuota sin estrenar no se anade, pero si ya se mostraba se pone al dia.
            $yaEsta = Test-Path -LiteralPath (Join-Path $carpeta "$id.json")
            if ($archivos[$id]) { Write-Proveedor $id $archivos[$id] }
            elseif ($yaEsta) { Write-Proveedor $id ([ordered]@{ nombre = 'Antigravity (Claude/GPT)'; corta = @{ usado = 0; ventana = '5 h' }; larga = @{ usado = 0; ventana = 'semana' } }) }
        }
        return $true
    } catch {
        Write-Detector "antigravity: $($_.Exception.Message)"
        # Instalado pero sin ningun dato todavia: que salga en el widget como error, no que falte.
        if (-not (Test-Path -LiteralPath (Join-Path $carpeta 'antigravity.json'))) { Write-Proveedor 'antigravity' ([ordered]@{ nombre = 'Antigravity' }) }
        return $false
    }
}
function Remove-Antigravity {
    Remove-Item -Path (Join-Path (Get-PulsoDatos) 'proveedores\antigravity.json'), (Join-Path (Get-PulsoDatos) 'proveedores\antigravity-otros.json') -Force -ErrorAction SilentlyContinue
}
