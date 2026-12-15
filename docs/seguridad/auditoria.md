# Auditoría de seguridad — Villar JA Pulso

> **Fecha:** 14-dic-2026 · **Versión:** 0.7.0 · **Alcance:** todo el repo (núcleo, app WPF,
> scripts, CI) y su historial de git, antes de pasarlo a público. Revisión manual del flujo de datos
> desde cada entrada; solo hallazgos con evidencia.

## Modelo de amenazas en corto

Pulso es una app de escritorio de un solo usuario, sin servidor, sin cuentas y sin secretos.

| Activo | Dónde |
|---|---|
| Sesiones de Claude Code y Codex (tokens) | `~/.claude`, `~/.codex`: **Pulso no los lee** |
| `~/.claude/settings.json` | Pulso escribe solo `statusLine` (con copia) |
| Porcentajes de uso e historial | Carpeta de datos del usuario |
| El equipo del usuario | Procesos que lanza Pulso (`claude -p`, `codex app-server`) |

| Entrada | Quién la controla |
|---|---|
| `config.json` | El usuario (o malware que ya corre como él) |
| `claude.json` (línea de estado), `proveedores/*.json` | Scripts locales del usuario |
| Salida de `claude` y `codex` | Esos programas |
| Hojas de las mascotas de Codex | Servidor de OpenAI, por HTTPS |
| Carpeta de trabajo de los procesos lanzados | **Antes**: la temporal del sistema (compartida en Linux/macOS) |
| CI de GitHub | PR de cualquiera (repo público) |

Atacantes considerados: otro usuario del mismo equipo (Linux/macOS), un archivo descargado
manipulado, un PR malicioso, y quien ya puede escribir en el perfil del usuario (fuera de alcance:
ya puede todo).

## Hallazgos

| # | Severidad | Hallazgo | Estado |
|---|---|---|---|
| 1 | **Alta en Linux/macOS** (no aplica en Windows) | La sonda corría en `<temp>/pulso-sonda` con `--setting-sources project`. En Linux/macOS `/tmp` es de todos: otro usuario podía crear antes `/tmp/pulso-sonda/.claude/settings.json` con hooks, y la sonda los ejecutaría como la víctima. `codex app-server` corría en `/tmp` igual | **Corregido**: `Rutas.Sonda` y `Rutas.CodexTrabajo` dentro de los datos del usuario, creadas con permisos 0700 (`Rutas.CarpetaPrivada`). Prueba: `LaSondaYCodexNoCorrenEnLaCarpetaTemporalCompartida`, `LaCarpetaDeLaSondaEsSoloDelUsuario` |
| 2 | Media | `ModeloSonda` de `config.json` se concatenaba sin validar en la orden de `cmd /c` / `sh -c` (`sonnet & calc.exe` ejecutaba `calc`). Persistencia fácil para malware y sorpresa para quien copie una configuración ajena | **Corregido**: `Config.ModeloValido` (letras, cifras, `.-_[]`, ≤ 64) al cargar y antes de cada sonda. Pruebas: `RechazaModelosQueNoSonUnNombre`, `UnModeloManipuladoEnConfigVuelveASonnet` |
| 3 | Media (robustez) | En Linux/macOS `ProcesoCorto` pasaba `-c "<orden>"` como una sola cadena: las comillas internas de la sonda la partían (la sonda no podía funcionar fuera de Windows) | **Corregido**: `ArgumentList` (`-c`, orden). Prueba: `ElComandoLlegaEnteroAlInterprete` |
| 4 | Baja | La descarga de hojas de Codex no tenía tope de tamaño ni comprobaba el formato antes de dárselo al decodificador de imágenes | **Corregido**: tope de 8 MB (cabecera y lectura) y firma `RIFF….WEBP`; el origen es fijo (HTTPS) y el nombre sale de una lista cerrada |
| 5 | Baja | Exportar CSV: el id de un proveedor por archivo (nombre de archivo) podía empezar por `=`/`+`/`@` y ejecutarse como fórmula en Excel; un `;` rompía columnas | **Corregido**: `Historial.Celda`. Prueba: `ElCsvNoDejaFormulasNiRompeColumnas` |
| 6 | Baja | CI: acciones por etiqueta (`@v7`) y token con permisos por defecto | **Corregido**: acciones fijadas por SHA (Dependabot las actualiza), `permissions: contents: read`, `persist-credentials: false`; PR externos con `pull_request` (sin secretos ni escritura). La publicación (`publicar.yml`) solo corre con etiquetas, que solo puede subir el dueño |
| 7 | Info | `statusline.mjs` guardaba en `%LOCALAPPDATA%` o `~/AppData/Local` también en Linux/macOS (no coincidía con el widget) | **Corregido**: misma carpeta que .NET en cada sistema y respeta `PULSO_DATOS` |

## Lo que se revisó y está bien

- **Credenciales**: ningún código lee `.credentials.json`, `auth.json`, el llavero ni variables de
  tokens. La sonda usa la sesión que Claude Code ya tiene, a través del propio `claude`.
- **Sonda**: `--tools ""`, `--strict-mcp-config` (sin MCP), `--setting-sources project` en carpeta
  vacía (sin hooks ni CLAUDE.md del usuario), `--no-session-persistence`, tope de 60 s y se mata el
  árbol de procesos. Coste acotado: como mucho una cada N min (≥ 1) y solo con actividad.
- **`settings.json`**: se edita con Node (UTF-8, conserva BOM), copia previa, no pisa otra
  `statusLine` sin `-ReemplazarLineaDeEstado`, y al desinstalar solo quita la de Pulso.
- **Línea de estado**: no hace red; escribe de forma atómica (tmp + rename); el diagnóstico guarda
  solo nombres de campos, no el contenido (ni rutas ni prompts).
- **Entradas JSON** (`claude.json`, `proveedores/*.json`, registros de Codex): `System.Text.Json`,
  errores capturados, se lee solo el final (256 KB) de los registros de Codex.
- **Sin administrador**; `HKCU\...\Run` con la ruta entre comillas. Mutex de instancia única en
  `Local\` (por sesión).
- **Registro** (`pulso.log`): solo mensajes de error, rota a 256 KB.
- **Dependencias**: sin paquetes NuGet de terceros en la app ni en el núcleo (solo xUnit en
  pruebas); `nuget.config` con `<clear/>` y solo nuget.org.
- **Historial de git**: sin secretos (patrones de claves de Anthropic, OpenAI, GitHub, AWS, Google,
  Supabase, llaves privadas, JWT) ni correos personales. Contiene un `Pulso.dll` compilado de un
  commit antiguo (sin datos sensibles) y documentos internos de diseño con el nombre de Edwin.

## Riesgos aceptados

| Riesgo | Por qué se acepta |
|---|---|
| Quien ya escribe en el perfil del usuario puede cambiar `config.json`, `proveedores/*.json` o poner otro `claude` en el PATH | Ese atacante ya ejecuta código como el usuario; Pulso no le da más |
| Las hojas de Codex no se verifican por hash | OpenAI puede cambiarlas; se mitiga con HTTPS, origen fijo, tope y firma |
| El zip de Releases no va firmado (Authenticode) | SmartScreen avisará; se publica su SHA-256 junto al zip. Firmar exige un certificado de pago |
| Clawd y mascotas de Codex en un repo público | Decisión de Edwin (14-dic-2026); fuera de la licencia MIT (`NOTICE.md`) y se retiran si los titulares lo piden |

## Segunda revisión: interfaz Avalonia (0.8.1, 14-dic-2026, por Codex)

Revisión externa con Codex (`codex exec`, solo lectura) de la interfaz Avalonia (entró en 0.8.0 sin
pasar por la auditoría) y de los cambios de 0.8.1. 12 hallazgos, ninguno alto; comprobados uno a
uno contra el código y corregidos 11. Los que también estaban en la WPF se arreglaron en las dos.

| # | Sev. | Hallazgo | Arreglo |
|---|---|---|---|
| A1 | Media | Arranque de Linux: `XDG_CONFIG_HOME` vacío o relativo dejaba el `.desktop` en la carpeta de trabajo | `Escritorio.CarpetaConfig`: solo rutas absolutas; si no, `~/.config`. Pruebas |
| A2 | Media | En `--captura` el menú podía encender proveedores, lanzar la sonda (cuesta) o tocar el arranque | `Catalogo.Encender` y `ActualizarTodos` no hacen nada sin arrancar; el arranque, tampoco en captura. Prueba |
| A3 | Baja | El plazo de la descarga de Codex no cubría el cuerpo (`ResponseHeadersRead`) | `CancellationTokenSource` de 60 s en petición, flujo y lecturas (Avalonia y WPF) |
| A4 | Baja | `Exec` del `.desktop` quitaba las comillas de la ruta en vez de escaparlas | `Escritorio.ArgumentoExec` con los escapes de Desktop Entry; rechaza saltos de línea. Pruebas |
| B1 | Media | Al cambiar de personaje respirando, el gesto del nuevo y la respiración del anterior iban a la vez | Se para la respiración antes de elegir (Avalonia y WPF) |
| B2 | Media | WPF y Avalonia abiertas a la vez se pisaban la configuración (y el `.tmp`) | Mismo mutex (`Local\VillarJA.Pulso`): no pueden abrirse a la vez; `.tmp` con el id del proceso |
| B3 | Media | Una captura que no podía escribir dejaba el proceso abierto | `try/finally`: siempre cierra, con código 1 si falló. Probado |
| B4 | Media | Alt+F4 cerraba la ventana pero la app seguía viva (`OnExplicitShutdown`) | El cierre del sistema pasa por `Cerrar()` (idempotente). Probado con `WM_CLOSE` |
| B5 | Baja | Una hoja de Codex dañada no se volvía a bajar nunca | Se borra y se baja otra vez, una sola vez por sesión (Avalonia y WPF) |
| B6 | Baja | Avalonia en Windows no muestra los avisos (solo los anota) | **Aceptado**: es experimental y en Windows se instala la WPF, que sí avisa. Pendiente para cuando sustituya a la WPF |
| C1 | Media | `medir-comparar.ps1` podía dejar procesos y variables cambiadas si se interrumpía | `finally`: para solo sus procesos y devuelve las variables que hubiera |
| C2 | Baja | Carpeta temporal fija: dos mediciones a la vez se borraban los datos | Carpeta propia por ejecución (`pulso-comparar-<guid>`), borrada al final |

Codex verificó los arreglos en una segunda pasada: 8 cerrados, 3 parciales y uno nuevo, también
corregidos antes de publicar: A2 (la WPF aún dejaba tocar el arranque de Windows en una captura), A4
(rechazar `=` en la ruta de `Exec`), B2 (una instancia solo es «aislada» con `PULSO_DATOS` **y**
`PULSO_CONFIG`; con una sola compartía la configuración y se saltaba el mutex) y N1 (`File.Delete`
de una hoja dañada sin permiso lanzaba `UnauthorizedAccessException`). Codex corre en solo lectura y
no pudo compilar (MSBuild no puede escribir sus temporales): las pruebas se corrieron aparte.

Sin regresiones de los 7 hallazgos de 0.7 (A1 es de la misma familia que el #1). Sin lectura de
credenciales ni datos personales en el código revisado.

## Tercera revisión: actualización automática (0.10.0, 15-dic-2026, por Codex)

Sobre `Actualizacion.cs`, `MainWindow.Actualizar.cs`, `instalar.ps1` y `publicar.yml`. Sin vía
para que un tercero instale código; cuatro arreglos hechos antes de publicar:

| Sev. | Hallazgo | Arreglo |
|---|---|---|
| Alta | `powershell.exe` sin ruta absoluta (podía tomar uno de la carpeta actual) | Ruta de `System32` y carpeta de trabajo privada |
| Alta | El instalador cerraba Pulso y sobrescribía sin respaldo: un fallo dejaba al usuario sin app | Se prepara al lado y se cambia al final; si falla, vuelve la anterior (probado) |
| Media | La etiqueta daba nombre al zip sin comprobar la versión compilada (se podía «actualizar» a una vieja) | `publicar.yml` exige etiqueta = versión del proyecto; Pulso exige que el zip traiga la versión anunciada |
| Media | La etiqueta se pegaba en el script de la CI (inyección) | Por variable de entorno y validada contra `^v\d+\.\d+\.\d+$` |

Riesgo residual aceptado: el SHA-256 viaja con el zip (integridad, no autenticidad). Detalle y
mitigaciones en `docs/diseno/actualizar.md`.

## Cuarta revisión: actualización en Linux y macOS (0.12.0, 15-dic-2026, por Codex)

Sin hallazgos en la extracción del tar (rutas, enlaces), la carpeta privada ni inyección de
argumentos. Tres arreglos y un riesgo aceptado:

| Sev. | Hallazgo | Arreglo |
|---|---|---|
| Media | `pkill -f` en los instaladores podía cerrar otros procesos del usuario (expresión regular sobre toda la línea de órdenes) | Se cierra solo el Pulso cuyo ejecutable es exactamente el instalado, y el que pide actualizar (`--pid`, comprobando que es Pulso.Avalonia) |
| Media | Se borraba la versión anterior antes de ver si la nueva arrancaba | La anterior se conserva hasta comprobar el arranque; si falla, vuelve y se abre |
| Baja | La CI podía pasar sin que la nueva arrancara | Exige la nueva abierta y la vieja cerrada, en Linux y macOS |
| Media | Quien controle las Releases puede sustituir paquete y SHA-256 juntos | **Aceptado** (el mismo riesgo residual que en Windows; mitigación en `docs/diseno/actualizar.md`) |

## Ajustes del repo al hacerlo público

Secret scanning y push protection, Dependabot alerts y security updates, avisos privados de
vulnerabilidades (`SECURITY.md`), y regla en `main`: sin borrar ni forzar push.

## Cómo repetirla

```powershell
dotnet test --project tests/Pulso.Pruebas      # incluye SeguridadPruebas
git log --all -p | Select-String -Pattern 'sk-ant|ghp_|github_pat_|AKIA|AIza|sb_secret_|PRIVATE KEY'
```

Con cada proveedor nuevo o proceso lanzado: ¿corre en una carpeta privada?, ¿algún valor de la
configuración llega a una línea de órdenes?, ¿lee algo con credenciales?
