# Proveedores — de dónde saca Pulso cada dato

Cada servicio es un proveedor (`nucleo/Pulso.Nucleo/Proveedores`). Se encienden, apagan y ordenan
desde el menú (clic derecho → Proveedores). **Uno apagado no lee nada**: ni procesos ni sondas.

## Claude Code

Dos vías; gana el dato más reciente.

| Vía | Cuándo | Coste |
|---|---|---|
| **Línea de estado** (`scripts/statusline.mjs` → `%LOCALAPPDATA%\VillarJA\Pulso\claude.json`) | Claude Code en **terminal**. Se pone con `scripts/instalar.ps1` | Ninguno |
| **Sonda** (`claude -p … --output-format stream-json` → `rate_limit_event`) | Cuando usas la **app de escritorio** de Claude: Pulso ve que alguna sesión escribe en `~/.claude/projects` y, si el dato tiene más de 5 min, lanza una sonda (máx. 1 cada 5 min) | ~0,004 USD equivalentes con caché; la primera de cada hora ~0,03. Se apunta en el historial |

La sonda corre en una carpeta temporal con `--setting-sources project` (no ejecuta tus hooks
globales), sin herramientas, sin MCP y sin guardar sesión. Se apaga en el menú («Sonda de Claude»).
Por qué hace falta: la app de escritorio no ejecuta la línea de estado y ningún hook recibe los
límites (comprobado el 13-dic-2026, `docs/diseno/investigacion.md`).

Requisito: Claude Code con sesión de la cuenta del plan (Team). Si la sesión es de otra cuenta, la
sonda trae los límites de esa otra cuenta.

## Dónde se busca cada programa

Quien usa solo la app de escritorio de Claude o de Codex no tiene `claude` ni `codex` en el PATH: las
apps traen su propio ejecutable en una carpeta con versión (idea del PR #1 de Alex Oller,
`Ejecutables.cs`). Pulso busca primero en el PATH y, si no está, en los sitios conocidos, y se queda
con el más reciente:

| Programa | Windows | Linux / macOS |
|---|---|---|
| `claude` | `~\.local\bin`, npm, `%LOCALAPPDATA%\Claude-Data\*\claude-code\<versión>\*\claude.exe` (app de escritorio), la app de la Tienda, la extensión del editor | `~/.local/bin`, `~/.claude/local`, npm, bun, Homebrew, `/usr/local/bin`, la app de macOS, la extensión del editor |
| `codex` | npm, `%LOCALAPPDATA%\OpenAI\Codex\bin\*\codex.exe` (app de Codex), la extensión del editor | npm, bun, Homebrew, `/usr/local/bin`, la app de macOS, la extensión del editor |
| `muse` | `%LOCALAPPDATA%\Programs\muse\muse.cmd`, `~\.local\bin` | `~/.local/bin` y los demás de arriba |
| `agy` | `~\.gemini\bin`, `%LOCALAPPDATA%\agy\bin` | `~/.gemini/bin`, `~/.local/bin`, `/usr/local/bin` |

La búsqueda se recuerda 10 minutos (también la que no encuentra nada) y se olvida si el programa
falla, para recoger una actualización de la app. Los programas se lanzan **sin intérprete de
órdenes**, cada argumento por separado; solo los `.cmd` de npm en Windows pasan por `cmd.exe`, con
todo entrecomillado. Si no hay ninguno, el proveedor lo dice («No encuentro Claude Code…», «Codex
no está instalado») y no lanza nada.

## Codex

`codex app-server` → `account/rateLimits/read` cada 3 min y unos segundos después de que Codex
escriba en `~/.codex/sessions`. Si no responde, el último `rate_limits` de esos registros. Sin
coste.

## Antigravity (Gemini)

Si está instalado `agy` (Antigravity, de Google), aparece el proveedor **Antigravity**: `agy usage
--output-format json` cada 5 min (si falla, espera el doble cada vez, hasta 60 min), en una carpeta
privada. Toma el grupo de cuotas de Gemini: la de 5 h como ventana corta y la semanal como larga
(`remaining_fraction`; si falta, la línea de texto de la respuesta). Sin coste: solo consulta la
cuota. Un proceso corto cada vez, nada se queda abierto. Formato tomado del PR #1 de Alex Oller.

## Muse Code (Meta)

Si está `muse`, aparece **Muse Code**: `muse usage --json` cada 5 min (mismo ritmo y misma espera
ante fallos que Antigravity), en una carpeta privada. No ejecuta el modelo, así que no gasta del
plan. `window` es la ventana de 5 h y `weekly` la semanal (`usedPercent`, `resetsAtMs`); `tier`
sale como plan. Si Muse responde con `reason` (por ejemplo, sin sesión), se enseña su `hint`. Se
busca en el PATH, en `%LOCALAPPDATA%\Programs\muse\muse.cmd` (instalador de Windows) y en
`~/.local/bin/muse`. Formato tomado de una captura real publicada por ClaudeBar (PR #715); sin
probar todavía con una cuenta de Muse. Muse Code no tiene mascota: usa los personajes de Pulso.

## Cualquier otro (por archivo): Gemini u otro servicio

Pulso vigila `%LOCALAPPDATA%\VillarJA\Pulso\proveedores\`. **Cada `<id>.json` es un proveedor** y
aparece solo, sin reiniciar. Lo puede escribir cualquier script:

```json
{
  "nombre": "Gemini",
  "corta": { "usado": 61, "reinicia": 1797236000, "ventana": "día" },
  "larga": { "usado": 20, "reinicia": 1797800000, "ventana": "semana" },
  "actualizado": 1797199000000,
  "plan": "Pro"
}
```

- `usado`: % gastado (0–100). Pulso muestra lo que **queda**.
- `reinicia`: segundos Unix en que vuelve a cero. `actualizado`: milisegundos Unix del dato.
- `ventana`: `5 h`, `hora`, `día` (por defecto), `semana` o `mes` (para la marca de ritmo).
- `larga` es opcional.

Escribirlo de forma atómica (a un `.tmp` y renombrar) para que Pulso no lea medio archivo.

### Gemini (pendiente)

Gemini CLI muestra el % restante en `/stats model`, pero **no lo da a otros programas**, y ese
número tiene fallos conocidos (google-gemini/gemini-cli #13843, #17006, #25741). Gemini CLI no está
instalado en el equipo. Cuando haga falta, la vía es un script que llame a la misma consulta de
cuota que `@google/gemini-cli-core` (`refreshUserQuota`) y escriba `proveedores/gemini.json` con el
formato de arriba.
