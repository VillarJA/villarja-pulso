# Relevo — Villar JA Pulso

> Última sesión: 13-dic-2026 (Claude Code, Opus 5.5)

## Objetivo

Widget de escritorio para Windows con un muñeco que muestra en tiempo real el uso de los límites
del plan de Claude Code y Codex (5 h y semanal). Premium y de consumo mínimo. Ver `README.md`.

## Hecho

- Alta: `corporate/villarja-pulso`, repo privado `VillarJA/villarja-pulso`, registrado en
  `proyectos.json` (commit `b971c81` en villarja-skills).
- Personaje: tres direcciones (`docs/diseno/personaje/direcciones.md`). Edwin eligió **Gota** de
  serie y pidió que las tres se puedan elegir desde el widget. Sprites en
  `app/Pulso/Assets/personajes/` (Blender, `arte/blender/sprites.py`); ojos en vector desde el widget.
- App WPF en .NET 11 (`app/Pulso`): panel con Claude Code y Codex, menú (personaje, siempre
  visible, solo el muñeco, iniciar con Windows), bandeja, posición recordada, `--captura` para
  revisar el diseño sin capturar el escritorio.
- Datos:
  - Codex: `codex app-server` → `account/rateLimits/read` (probado: plan Plus, 0 % / 4 %); si
    falla, último `rate_limits` de `~/.codex/sessions`.
  - Claude: `scripts/statusline.mjs` como línea de estado de Claude Code → `claude.json`.
    Probado con datos de entrada simulados (21 % / 4 %, los reales del momento).
- `scripts/instalar.ps1`: publica en `%LOCALAPPDATA%\Programs\VillarJA Pulso`, pone la línea de
  estado (con copia de `settings.json`) y arranca.

## Lo que funcionó y lo que no

- **API de uso de Claude** (`api.anthropic.com/api/oauth/usage`): 403 «OAuth authentication is
  currently not allowed for this organization» con la cuenta Team. Descartada; además el
  clasificador de permisos bloquea leer el token para eso. Se usa la línea de estado.
- **Consumo** (medido en la terminal real; en el sandbox de Claude WPF no tiene GPU y las cifras
  salen infladas). Portátil i5-1035G1, % de un núcleo:
  - Quieto, sin parpadeo: 0,44 %. Respiración continua a 20 fps: 8,4 % con `BitmapCache`
    (11,9 % sin él). El parpadeo con `FillBehavior` por defecto mantenía vivo el reloj: +2 %.
  - Cambiar a transparencia por DWM (`Vidrio.cs`) en vez de ventana en capas no bajó el consumo;
    se queda porque no empeora (`--capas` vuelve al modo anterior para comparar).
  - Decisión: respira solo mientras el uso sube (últimos 2 min), a 15 fps; en reposo, quieto y
    parpadeando. Medición final: **en reposo 1,9 % de un núcleo (~0,25 % del total) y 52 MB privados; respirando, ~8 %**.
  - El primer dato de cada servicio contaba como «subida» y lo ponía a respirar 2 min al arrancar: corregido (`Subio`).
- Blender en este equipo no tiene Vulkan: renderiza Eevee en CPU (~20 s por sprite de 384 px).

## Pendiente

1. **Poner la línea de estado** en `~/.claude/settings.json` (`instalar.ps1` lo hace, con copia):
   necesita el visto bueno de Edwin porque cambia su configuración de Claude Code.
2. Comprobar si la pestaña Code de la app de escritorio de Claude ejecuta la línea de estado. Si
   no, el dato de Claude solo se renueva cuando se usa Claude Code en terminal.
3. Revisar el widget en el escritorio real (sombra de DWM, modo «solo el muñeco», clic derecho en
   la bandeja).
4. Android: segunda fase (el PC tendría que publicar el dato para un widget del teléfono).

## Siguiente paso

Edwin aprueba la línea de estado → `scripts/instalar.ps1` → usar un día y ajustar.
