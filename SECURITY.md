# Seguridad / Security

## Reportar una vulnerabilidad

Usa **[Report a vulnerability](../../security/advisories/new)** (aviso privado de GitHub) o escribe
a ti@villarja.com. No abras un issue público. Respondemos en 5 días hábiles.

Please report vulnerabilities privately via GitHub's *Report a vulnerability* button or
ti@villarja.com — not in a public issue.

## Qué hace Pulso con tu equipo

| Qué | Detalle |
|---|---|
| Credenciales | **No las lee.** Ni `~/.claude/.credentials.json` ni `~/.codex/auth.json` |
| Red | Solo descarga, si las eliges, las hojas de las mascotas de Codex de `persistent.oaistatic.com` (HTTPS, máx. 8 MB, firma WebP comprobada). Claude Code y Codex hablan con sus servicios como siempre |
| Procesos | `claude -p` (sonda, sin herramientas, sin MCP, sin hooks del usuario, sin guardar sesión), `codex app-server` y, si están instalados, `agy usage` y `muse usage`, en una carpeta privada del usuario. Se lanzan sin intérprete de órdenes (los `.cmd` de npm, por `cmd.exe` con todo entrecomillado), desde el PATH o las carpetas de las apps de escritorio (`docs/proveedores.md`) |
| Archivos que escribe | Sus datos (`%LOCALAPPDATA%\VillarJA\Pulso`), su configuración (`%APPDATA%\VillarJA\Pulso`) y, al instalar, `statusLine` en `~/.claude/settings.json` (con copia `settings.json.antes-de-pulso`) |
| Permisos | Sin administrador. «Iniciar con Windows» usa `HKCU\...\Run` |

Auditoría completa: [`docs/seguridad/auditoria.md`](docs/seguridad/auditoria.md).

## Versiones con soporte

Solo la última versión publicada en [Releases](../../releases).
