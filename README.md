<!-- CLASIFICACION:INICIO -- generado segun la seccion 17 de VillarJA_SPEC_Arquitectura_v1.1.md -->
> **Clasificación:** Corporate · **Dominio:** `villarja-pulso` · **Estado:** `incubation`  
> **Propietario:** Villar JA Data y Tecnología  
> **Repositorio:** `github.com/VillarJA/villarja-pulso` (público, MIT) · **Rama de producción:** `main`

Widget de escritorio con un personaje que muestra cuánto queda de los límites del plan de Claude Code, Codex y otros servicios. Código abierto.

| | |
|---|---|
| **Despliegue** | Local: instalador `Setup.exe` de Releases (o el zip con `scripts/instalar.ps1`) en `%LOCALAPPDATA%\Programs\VillarJA Pulso`, sin servidor ni nube |
| **Secretos** | Ninguno. No lee credenciales: Claude por la línea de estado y una sonda de Claude Code, Codex por su propio `app-server` |
| **Sensibilidad** | Baja: porcentajes de uso del plan, guardados solo en el equipo |

<!-- CLASIFICACION:FIN -->

# Villar JA Pulso

**Cuánto te queda de Claude Code y Codex, de un vistazo.** Un widget de escritorio con un personaje
que se vacía con lo que te queda de la ventana de 5 h y de la semana de tu plan, te avisa antes de
agotarlo y te dice a qué hora te quedarás sin margen a este ritmo. También Antigravity (Gemini) y
Muse Code si los tienes. Consume ~1 % de un núcleo y ~60 MB en reposo. No lee tus credenciales.

**[⬇ Descargar para Windows](../../releases/latest)** — el archivo `Pulso-vX.Y.Z-win-x64-setup.exe`:
doble clic, sin permisos de administrador y sin instalar nada más.

*A desktop widget with a character that shows how much of your Claude Code and Codex plan limits
(5-hour and weekly windows) you have left. Windows today; Linux and macOS experimental. UI in Spanish.
[English quick start ↓](#english)*

![Vistas](docs/diseno/vistas-v03.png)

| Sistema | Estado |
|---|---|
| Windows 10/11 (x64) | ✅ Funciona — instalador `Setup.exe` desde la 0.14 |
| Linux x64 | 🧪 Experimental (interfaz Avalonia): paquete `.tar.gz` en Releases desde la 0.11; se prueba en la CI sin pantalla — [cómo](#linux-experimental) |
| macOS 12+ (Apple Silicon e Intel) | 🧪 Experimental (interfaz Avalonia): `.app` en Releases desde la 0.11, sin firma de Apple; se prueba en la CI de macOS — [cómo](#macos-experimental) |

## Índice

1. [Instalar](#instalar) · 2. [Primer uso](#primer-uso) · 3. [Uso diario](#uso-diario) ·
4. [Ajustes](#ajustes) · 5. [Personajes](#personajes) · 6. [De dónde salen los datos](#de-dónde-salen-los-datos) ·
7. [Privacidad y seguridad](#privacidad-y-seguridad) · 8. [Historial y consumo](#historial-y-consumo) ·
9. [Problemas frecuentes](#problemas-frecuentes) · 10. [Desarrollo](#desarrollo) · 11. [Contribuir](#contribuir) ·
12. [Licencia](#licencia)

## Instalar

### Requisitos

Con el instalador, solo **Windows 10/11 x64** y al menos uno de estos servicios con sesión iniciada:

| Servicio | Vale con | Para empezar |
|---|---|---|
| Claude Code (Pro, Max o Team) | La terminal **o** la app de escritorio de Claude | `claude` → `/login` |
| Codex | La terminal **o** la app de Codex | `codex` e iniciar sesión |
| Antigravity / Muse Code | Si están instalados, se leen solos | — |

Opcional: **Node 20+** (`winget install OpenJS.NodeJS`) para la línea de estado de Claude Code en
la terminal; sin Node, Claude se lee con la sonda igual. Un servicio que no uses sale como «sin
datos» y se apaga en Ajustes. Con el zip o desde el código hace falta además .NET 11
(`winget install Microsoft.DotNet.DesktopRuntime.11`; el SDK para compilar).

### Opción A — instalador (recomendada, desde la 0.14)

1. Descarga `Pulso-vX.Y.Z-win-x64-setup.exe` de [Releases](../../releases/latest) y ábrelo.
2. El instalador te dice qué encontró (Claude Code, Codex, Node) y para qué sirve cada cosa, y te
   deja elegir: conectar la línea de estado de Claude Code, iniciar con Windows, icono en el
   escritorio. No pide permisos de administrador ni instala nada más: trae .NET dentro.
3. Al terminar, Pulso se abre. Se desinstala desde Configuración → Aplicaciones (conserva tu
   historial y tus ajustes).

Aún no va firmado: si SmartScreen avisa «Windows protegió su PC», «Más información» → «Ejecutar de
todas formas». Para comprobarlo: `Get-FileHash .\Pulso-vX.Y.Z-win-x64-setup.exe -Algorithm SHA256`
contra el `.sha256` publicado.

### Opción B — zip (sin instalador)

1. Descarga `Pulso-vX.Y.Z-win-x64.zip` de [Releases](../../releases/latest) y descomprímelo.
2. (Opcional) comprueba el zip con el `.sha256` publicado:
   `Get-FileHash .\Pulso-vX.Y.Z-win-x64.zip -Algorithm SHA256`.
3. En PowerShell, dentro de la carpeta descomprimida:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\instalar.ps1 -IniciarConWindows
```

El zip no va firmado: si SmartScreen avisa, «Más información» → «Ejecutar de todas formas».

### Opción C — desde el código

```powershell
git clone https://github.com/VillarJA/villarja-pulso.git
cd villarja-pulso
powershell -ExecutionPolicy Bypass -File .\scripts\instalar.ps1 -IniciarConWindows
```

### Qué hace `instalar.ps1` (zip y código)

- Pone la app en `%LOCALAPPDATA%\Programs\VillarJA Pulso` (sin permisos de administrador).
- Pone la **línea de estado** de Claude Code en `~/.claude/settings.json` con copia previa
  (`settings.json.antes-de-pulso`). Si ya tienes otra, **no la toca** salvo con
  `-ReemplazarLineaDeEstado`; con `-SinLineaDeEstado` no la pone.
- Con `-IniciarConWindows`, arranca al iniciar sesión.
- Arranca el widget.

### Versión, actualizar y desinstalar

- **Versión**: clic derecho → **«Acerca de Pulso…»**: la versión instalada y si hay otra.
- **Actualizar**: Pulso mira una vez al día si hay versión nueva y te avisa; al aceptar (el aviso,
  «Actualizar a la X» arriba del menú o «Actualizar ahora» en «Acerca de») la descarga, comprueba
  su SHA-256 y la instala él solo, sin tocar tus ajustes. Desde la 0.14 lo hace con el instalador.
  También `Pulso.exe --actualizar`. Detalle: [`docs/diseno/actualizar.md`](docs/diseno/actualizar.md).
- **Desinstalar**: si usaste el instalador, Configuración → Aplicaciones → Villar JA Pulso. Con el
  zip: `powershell -ExecutionPolicy Bypass -File .\scripts\desinstalar.ps1` (`-BorrarDatos` quita
  también historial y ajustes). Los dos quitan la línea de estado solo si es la de Pulso.

### Linux (experimental)

La interfaz de Linux es la de Avalonia (`app/Pulso.Avalonia`): las mismas vistas, personajes,
Ajustes e Historial que en Windows. Todavía sin atajo global ni «ocultar en pantalla completa»;
el icono de la bandeja necesita un escritorio con StatusNotifierItem (KDE, o GNOME con la extensión
AppIndicator). Desde la 0.12 se actualiza sola, como en Windows (clic derecho → «Actualizar a la X»).

Requisitos: el **.NET 11 Runtime** (`Microsoft.NETCore.App 11`), Node (opcional) y Claude Code y/o
Codex con sesión.

```bash
tar -xzf Pulso-vX.Y.Z-linux-x64.tar.gz
sha256sum -c Pulso-vX.Y.Z-linux-x64.tar.gz.sha256   # opcional
./Pulso/scripts/instalar.sh
```

Queda en `~/.local/opt/villarja-pulso`, con el comando `pulso` y un lanzador en el menú de
aplicaciones. Instalar encima de otra versión es recuperable (si algo falla, se queda la anterior).
Desinstalar: `~/.local/opt/villarja-pulso/scripts/desinstalar.sh [--borrar-datos]`.

**Probarlo sin un Linux**: abre el repo en GitHub Codespaces (trae un escritorio,
`.devcontainer/devcontainer.json`), abre el puerto 6080 en el navegador (contraseña `vscode`) y en la
terminal: `DISPLAY=:1 dotnet run --project app/Pulso.Avalonia -c Release`. Codespaces gasta horas de
tu cuenta de GitHub.

### macOS (experimental)

La misma interfaz Avalonia que en Linux, como `Villar JA Pulso.app`: vive en la barra de menús (sin
icono en el Dock). Sin atajo global ni «ocultar en pantalla completa» por ahora; desde la 0.12 se
actualiza sola, como en Windows.

Requisitos: el **.NET 11 Runtime** (`Microsoft.NETCore.App 11`, el instalador de
[dotnet.microsoft.com](https://dotnet.microsoft.com/download) para tu Mac), Node (opcional) y Claude
Code y/o Codex con sesión. Descarga `osx-arm64` (Apple Silicon: M1 y posteriores) u `osx-x64` (Intel).

```bash
tar -xzf Pulso-vX.Y.Z-osx-arm64.tar.gz
shasum -a 256 -c Pulso-vX.Y.Z-osx-arm64.tar.gz.sha256   # opcional
./Pulso/scripts/instalar-mac.sh
```

**No va firmada por Apple** (no hay certificado de desarrollador): el instalador le quita la marca de
«descargado de internet» y la firma ad hoc en tu Mac, así que se abre sin el aviso de Gatekeeper.
Si abres la `.app` directamente desde Descargas sin el instalador, macOS dirá que no puede
comprobarla: clic derecho → Abrir, o usa el instalador. Queda en `~/Applications`; abrir al iniciar
sesión, en sus Ajustes. Desinstalar: `./Pulso/scripts/desinstalar-mac.sh [--borrar-datos]`.

## Primer uso

1. El widget aparece abajo a la derecha. Arrástralo donde quieras; recuerda la posición.
2. Codex se lee solo en unos segundos. Claude, con la **sonda** (al arrancar y luego cuando lo usas)
   o con la línea de estado si usas Claude Code en una terminal.
3. Si Claude sale «sin datos»: comprueba que Claude Code (terminal o app de escritorio) tiene
   sesión con la cuenta de tu plan (`claude` → `/login`).

## Uso diario

- **Qué muestra**: por servicio, la cifra con su etiqueta («queda 58 %» o «usado 42 %»), la barra de
  la ventana de 5 h con la **marca de ritmo** (dónde estarías gastando de forma uniforme: si la barra
  queda por debajo, vas rápido), la barra fina de la semana y cuándo se renueva.
- **El personaje** se vacía con lo que queda, cambia de ánimo (fresco, concentrado, cansado,
  agotado, dormido) y **solo se mueve mientras ese servicio está gastando**.
- **Con varios servicios no se reparte**: cada uno su personaje y su ventana, también en «Solo el
  muñeco» (un personaje por servicio con su punto de estado).
- **Avisos** de Windows: al bajar del umbral, al agotarse, al volver y si a este ritmo se agotará
  antes de renovarse. Una vez por cruce.
- **Ratón**: arrastrar mueve; **doble clic** alterna con «Solo el muñeco»; **clic derecho** abre el
  menú (vista, cómo medir, personaje, proveedores, sonda, Ajustes…, Historial…, Acerca de…,
  posición, iniciar con Windows, actualizar ahora, ocultar, salir). El icono de la bandeja abre lo mismo.
- **Actualizar ahora** vuelve a leer los datos: los personajes respiran mientras tanto y el estado
  dice «actualizando…».
- **No tapa tu trabajo**: de serie vive **detrás de las ventanas** (se ve en el escritorio y en los
  huecos). Se asoma delante con `Ctrl+Alt+P`, el icono de la bandeja o cuando salta un aviso, y
  vuelve atrás al usar otra ventana. Si lo prefieres encima de todo: clic derecho → Posición.
- **Teclado**: `Ctrl+Alt+P` lo trae delante (o lo oculta si ya está delante) desde cualquier app.

## Ajustes

Clic derecho → **Ajustes…** Todo se aplica al momento.

| Sección | Ajuste | De serie |
|---|---|---|
| Vista | Dúo, Lista, Tira, Compacta, Solo el muñeco | Dúo |
| Cómo medir | Lo que queda (100 → 0), lo usado (0 → 100), como cada servicio (Claude usado, Codex queda) | Lo que queda |
| Personajes | Uno de serie y uno propio por servicio (14, ver abajo) | Gota |
| Proveedores | Encender, apagar, ordenar (↑ ↓), añadir por archivo | Claude Code y Codex (y Antigravity y Muse Code si están) |
| Avisos | Notificaciones; umbral 20/30/40 % (también donde la barra pasa a rojo); proyección de agotamiento | Sí · 30 % · Sí |
| Sonda de Claude | Encendida; como mucho una cada 5/10/15/30 min | Sí · 5 min |
| Comodidad | Tamaño 80/100/125/150 %; ocultar en pantalla completa; atajo Ctrl+Alt+P | 100 % · Sí · Sí |
| Panel | Transparencia (opaco, medio, vidrio); posición (detrás de las ventanas, encima de todo o **acoplado** en una franja abajo o arriba que Windows reserva, como la barra de tareas); apartarse al pasar el ratón; iniciar con Windows | Opaco · Detrás · No · No |
| Historial | Borrar (pide confirmación en el mismo botón) | 90 días |

La configuración vive en `%APPDATA%\VillarJA\Pulso\config.json`.

## Personajes

| Grupo | Personajes | Cómo cuentan lo que queda |
|---|---|---|
| Villar JA | **Gota**, **Vela**, **Reloj de arena**, Pulso, Bit | Líquido; cera y llama; arena; Pulso y Bit con la postura |
| Claude (Anthropic) | **Clawd** | En píxeles: se vacía de arriba abajo, se agacha al cansarse, brazos arriba mientras gasta |
| Codex (OpenAI) | **Codex**, Dewey, Fireball, Rocky, Seedy, Stacky, BSOD, Null Signal | Sus hojas oficiales: reposo, revisando, esperando, fallo; «trabajando» mientras gasta; salto al volver |

![Personajes](docs/diseno/personajes-v05.png)

Clawd y las mascotas de Codex son marcas de Anthropic y OpenAI: un homenaje no oficial, **fuera de
la licencia MIT** (ver [`NOTICE.md`](NOTICE.md)). Las hojas de Codex no están en el repo: se
descargan del mismo sitio que Codex la primera vez que se eligen (0,5–1 MB cada una) a
`%LOCALAPPDATA%\VillarJA\Pulso\mascotas`.

## De dónde salen los datos

`docs/proveedores.md`. En corto (`claude`, `codex` y `agy` se buscan en el PATH y, si no están, en
las carpetas de las apps de escritorio: basta con tener la app de Claude o la de Codex):

| Servicio | Fuente | Coste |
|---|---|---|
| Claude Code (terminal) | Línea de estado (`scripts/statusline.mjs` → `claude.json`) | Ninguno |
| Claude Code (app de escritorio) | **Sonda**: `claude -p` mínimo → `rate_limit_event`; solo con actividad y como mucho 1 cada 5 min | ~0,001–0,004 USD equivalentes por sonda, dentro de tu plan (un día de uso intenso: ~30 sondas, 0,03 USD) |
| Codex | `codex app-server` → `account/rateLimits/read`; respaldo: `~/.codex/sessions` | Ninguno |
| Antigravity (Gemini), si está `agy` | `agy usage --output-format json` cada 5 min | Ninguno |
| Muse Code (Meta), si está `muse` | `muse usage --json` cada 5 min | Ninguno |
| Otro | Un JSON en `%LOCALAPPDATA%\VillarJA\Pulso\proveedores\<id>.json` | — |

**No se leen credenciales** (ni `~/.claude/.credentials.json` ni `~/.codex/auth.json`). Por eso no
se usa la API de uso de Claude que leen otras apps con tu token (además responde 403 con cuentas
de Team).

## Privacidad y seguridad

- **No lee credenciales** ni tokens; no tiene servidor ni telemetría. Todo se queda en tu equipo.
- Red: solo descarga las hojas de las mascotas de Codex si eliges una (HTTPS, sitio de Codex) y,
  una vez al día, pregunta a GitHub por la última versión (se apaga en Ajustes → «Buscar
  actualizaciones»; GitHub ve tu IP y la hora, nada más).
- Lanza `claude -p` (la sonda: sin herramientas, sin MCP, sin tus hooks, sin guardar sesión),
  `codex app-server` y, si están, `agy usage` y `muse usage`, en una carpeta privada y sin
  intérprete de órdenes.
- El instalador no pide administrador ni toca nada fuera de tu usuario; aún no va firmado
  (SmartScreen avisa la primera vez).
- Auditoría: [`docs/seguridad/auditoria.md`](docs/seguridad/auditoria.md). Para reportar una
  vulnerabilidad: [`SECURITY.md`](SECURITY.md).

## Historial y consumo

`%LOCALAPPDATA%\VillarJA\Pulso\historial\aaaa-mm.jsonl` (90 días, en UTC): cada cambio de uso por
servicio, cada sonda con su coste, incidencias (un servicio que deja de responder) y, cada 15 min,
la CPU y la memoria del propio widget. Clic derecho → **Historial de consumo…** (gráfica de 24 h o
7 días, tabla por día, CSV).

```powershell
& .\scripts\consumo.ps1        # ahora + resumen por día
& .\scripts\estado.ps1         # diagnóstico rápido
```

Medido (i5-1035G1): reposo **~1 % de un núcleo (0,12 % del total), ~60 MB**; mientras un personaje
gasta, ~6 %. Estrés de 348 cambios de vista: sin fugas.

## Problemas frecuentes

| Síntoma | Causa | Arreglo |
|---|---|---|
| Claude «sin datos» o «La sonda no trajo límites» | Claude Code de terminal sin sesión de la cuenta de tu plan, o esa suscripción no responde | `claude` → `/login` con la cuenta de tu plan; `scripts\estado.ps1` |
| `claude` no se reconoce tras actualizarse | npm 11 bloquea el `postinstall` que baja el ejecutable | `npm.cmd install -g --allow-scripts=@anthropic-ai/claude-code @anthropic-ai/claude-code@latest` (y `npm.cmd config set allow-scripts=@anthropic-ai/claude-code --location=user` para que no se repita) |
| «Windows protegió su PC» al abrir el instalador | El instalador aún no va firmado | «Más información» → «Ejecutar de todas formas» (comprueba antes el `.sha256` si quieres) |
| ¿Qué versión tengo? | — | Clic derecho → «Acerca de Pulso…» |
| «Codex no responde» | Codex sin sesión o fuera del PATH | `codex` → iniciar sesión; el widget usa el último dato del registro mientras tanto |
| El widget se cierra al cerrar la terminal | Arrancado con `Start-Process` | Arrancar con `scripts\instalar.ps1` (usa el Explorador) |
| Ctrl+Alt+P no hace nada | Otra app usa ese atajo | Se anota en `%LOCALAPPDATA%\VillarJA\Pulso\pulso.log`; apagarlo en Ajustes |
| Una mascota de Codex sale como Gota | Se está descargando (o no hay red) | Espera unos segundos; error en `pulso.log` |
| Acentos raros en `settings.json` | Editado con PowerShell 5.1 | Restaurar `settings.json.antes-de-pulso`; Pulso lo edita con Node |

## Desarrollo

| Carpeta | Qué |
|---|---|
| `nucleo/Pulso.Nucleo` | Proveedores, análisis, historial, proyección, configuración (`net11.0`, sin WPF, multiplataforma) |
| `app/Pulso` | Widget WPF (`net11.0-windows`): vistas, `Muneco`, `Medidor`, personajes, Ajustes, Historial |
| `app/Pulso.Avalonia` | La misma interfaz en Avalonia (`net11.0`), **experimental**, para Linux y macOS ([plan](docs/multiplataforma.md)) |
| `tests/Pulso.Pruebas` | 177 pruebas (xUnit v3): `dotnet test --project tests/Pulso.Pruebas` |
| `tests/Pulso.Interfaz.Pruebas` | 16 pruebas de la interfaz Avalonia sin pantalla, con capturas |
| `instalador` | `pulso.iss` (Inno Setup 7), `compilar.ps1` y `probar.ps1` |
| `arte/blender` | `sprites.py`: `blender -b -P arte/blender/sprites.py -- app/Pulso/Assets/personajes 384 [gota\|vela\|reloj\|pulso\|bit]` |
| `scripts` | Instalar, desinstalar, línea de estado, estado, consumo, mediciones, estrés |
| `docs` | Diseño, proveedores, personajes, seguridad, multiplataforma, relevo |

```powershell
dotnet build app/Pulso/Pulso.csproj -c Release
dotnet test --project tests/Pulso.Pruebas
```

- Reglas para agentes (Claude Code, Codex): `AGENTS.md`. Diseño: `DESIGN.md`. Cambios: `CHANGELOG.md`.
- **CI**: pruebas en Linux en cada PR; a mano (Actions → *ci* → *Run workflow*) en el sistema que
  elijas o en los tres; en Windows compila el instalador, lo instala en silencio y lo desinstala.
  Al subir una etiqueta `vX.Y.Z`, `publicar.yml` adjunta a la Release el instalador, el zip y los
  paquetes de Linux y macOS, cada uno con su `.sha256`.
- **Revisar el diseño sin capturar el escritorio** (no arranca proveedores ni toca la configuración):

```powershell
Pulso.exe --captura salida.png [--vista duo|lista|tira|compacta|minima] [--medida queda|usado|servicio]
          [--personaje gota|vela|reloj|pulso|bit|clawd|codex-dewey…] [--tamano 80|100|125|150] [--uso 85]
          [--menu] [--ventana ajustes|historial|acerca]
```

- Medir: `scripts\medir-todo.ps1` (por modo), `scripts\estres-memoria.ps1` (fugas de la interfaz),
  `scripts\estres-proveedores.ps1` (instancia aislada con `PULSO_DATOS`/`PULSO_CONFIG`). En una
  terminal normal (no en un sandbox sin GPU), con el equipo sin carga.

## Contribuir

Issues y pull requests bienvenidos. Antes de un PR: `dotnet test` en verde, y si tocas la interfaz,
capturas con `--captura` y el consumo medido (meta: reposo ≤ 1 % de un núcleo; **nada se anima en
reposo**). Las reglas del proyecto están en [`AGENTS.md`](AGENTS.md). La ayuda más útil ahora:
probar Pulso en Linux y macOS de verdad ([`docs/multiplataforma.md`](docs/multiplataforma.md)) y
sitios de instalación de Claude, Codex, Antigravity o Muse que Pulso no encuentre.

## Licencia

[MIT](LICENSE) © 2026 Villar JA. Clawd, Claude y Claude Code son marcas de Anthropic; Codex y sus
mascotas, de OpenAI: no están cubiertos por la licencia y Pulso no está afiliado a ellos
([`NOTICE.md`](NOTICE.md)).

## English

**Pulso** shows how much of your **Claude Code** and **Codex** plan limits you have left (5-hour and
weekly windows), plus Antigravity (Gemini) and Muse Code if installed, with a character that drains
as you use them, a pace marker, a projection of when you'll run out, and notifications. ~1 % of one
CPU core and ~60 MB idle. It never reads your credentials: Claude usage comes from Claude Code's
status line and a tiny `claude -p` probe; Codex usage from `codex app-server`. **Windows; Linux and
macOS experimental** (`.tar.gz` + `scripts/instalar.sh` / `instalar-mac.sh`; the macOS app is not
Apple-signed). The UI is in Spanish.

1. Sign in to Claude Code and/or Codex (terminal or desktop app).
2. Download `Pulso-vX.Y.Z-win-x64-setup.exe` from [Releases](../../releases/latest) and run it: no
   admin rights, .NET included. It is not code-signed yet, so SmartScreen may warn: *More info →
   Run anyway*.
3. Right-click the character for settings; *Acerca de Pulso…* shows your version. Uninstall from
   Settings → Apps.
4. Pulso checks GitHub once a day for a new version and, if you accept, downloads it, verifies its
   SHA-256 and installs it.

Security reports: [`SECURITY.md`](SECURITY.md). License: MIT (third-party marks excluded, see
[`NOTICE.md`](NOTICE.md)).
