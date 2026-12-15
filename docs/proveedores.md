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

Requisito: Claude Code de terminal con sesión de la cuenta del plan (Team). Si la sesión es de otra
cuenta, la sonda trae los límites de esa otra cuenta.

## Codex

`codex app-server` → `account/rateLimits/read` cada 3 min y unos segundos después de que Codex
escriba en `~/.codex/sessions`. Si no responde, el último `rate_limits` de esos registros. Sin
coste.

## Detección en Windows (`scripts/detectar.ps1`, `scripts/vigilar.ps1`)

Pulso lanza `claude` y `codex` por su nombre, así que solo los encuentra en el PATH. `vigilar.ps1`
arranca el widget y, mientras está abierto, repasa cada minuto qué hay instalado:

- **Fuera del PATH** (app de escritorio de Claude o de Codex, extensiones de VS Code y derivados, npm):
  deja un acceso `claude.cmd`/`codex.cmd` en `%LOCALAPPDATA%\VillarJA\Pulso\bin`, que va al final del
  PATH **solo de Pulso**. Si el sistema ya tiene uno en el PATH, gana ese.
- **No instalado**: lo apaga en `config.json` y lo apunta en `detectados.json`; al aparecer, lo
  enciende (reinicia el widget). Lo que el usuario cambie en el menú no se toca.

No lee credenciales. Lo que detecta queda en `detector.log`; `scripts\estado.ps1` lo resume.

## Antigravity (Windows)

`agy usage --output-format json` cada 5 min → `proveedores/antigravity.json`. Sin coste. Antigravity
tiene dos cuotas separadas: la de Gemini sale siempre; la de Claude/GPT, como proveedor aparte
(`antigravity-otros`) desde que se usa. Si falla, se espacia hasta 60 min.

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
