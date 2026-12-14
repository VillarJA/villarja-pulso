# Investigación — Villar JA Pulso

> **Estado:** borrador (13-dic-2026)

## Lo que ya existe (13-dic-2026)

Apps de bandeja para Windows que muestran límites de Claude Code y Codex: AI Usage
(github.com/Ahmadelmacho/ai-usage), RateTray (github.com/nowrap/rate-tray), claude-codex-usage-tray,
AI Usage Widget (morfidon), UsageTray (MosrednA, con **marca de ritmo**: dónde estarías con uso
uniforme), CC Meter (ritmo de gasto), AI Limits (widget de Windows 11). Todas usan
`api.anthropic.com/api/oauth/usage` con el token de `~/.claude/.credentials.json`, que con la cuenta
Team responde 403. Ninguna tiene personaje.

**Lo que se toma:** la marca de ritmo (UsageTray) y el ritmo de gasto (CC Meter) responden a la
tarea 3 sin texto extra. **Lo que no:** un icono por límite en la bandeja (RateTray) satura la
bandeja con 4+ iconos.

## Fuentes de datos verificadas

| Servicio | Fuente | Probado |
|---|---|---|
| Claude Code (terminal) | `rate_limits` en la entrada de la línea de estado | Sí: 42 % / 7 % |
| Claude Code (app de escritorio) | Sonda `claude -p … --output-format stream-json` → `rate_limit_event.unifiedWindows` (`utilization` 0–1) | Sí: 1,9 s; 7 339 tokens la 1.ª, luego ~6 500 de caché (0,004 USD) |
| Codex | `codex app-server` → `account/rateLimits/read` | Sí: plan Plus, 0 % / 4 % |
| Codex (respaldo) | último `rate_limits` en `~/.codex/sessions/**.jsonl` | Sí |
| Gemini CLI | `/stats model` muestra % y reinicio, pero **sin salida para programas**; el % tiene fallos conocidos (gemini-cli #13843, #17006, #25741) | No instalado |

Descartado: leer los archivos internos de la app de Claude (`%LOCALAPPDATA%\Claude-Data`): guardan
la sesión iniciada, cambian sin aviso. `--bare` no usa la sesión del Team (responde sintético).
Los hooks (`Stop`, `UserPromptSubmit`) no reciben límites.

## Consumo de un widget WPF (medido en este portátil, i5-1035G1, GPU integrada)

- Quieto: 0,44 % de un núcleo. Cualquier animación continua: 8–12 % (WPF recompone a cada
  fotograma). Parpadeo con `FillBehavior` por defecto: +2 % (el reloj queda vivo).
- `BitmapCache` en el personaje: 12 → 8,4 %. Transparencia DWM frente a ventana en capas: igual.
- Conclusión de diseño: **nada se anima en reposo**; el movimiento es una señal (está gastando),
  no decoración.
