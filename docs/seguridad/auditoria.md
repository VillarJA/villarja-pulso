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
