# Relevo — Villar JA Pulso

> Última sesión: 13-dic-2026, 23:10 (Claude Code, Opus 5.5) · versión **0.6.0 instalada**

## Objetivo

Widget de escritorio para Windows con un personaje que muestra cuánto queda de los límites de
Claude Code, Codex y otros servicios. Premium y de consumo mínimo. Uso: `README.md`; reglas:
`AGENTS.md`; diseño: `DESIGN.md`; cambios: `CHANGELOG.md`.

## Estado

- **Funciona instalado** en el equipo de Edwin (`%LOCALAPPDATA%\Programs\VillarJA Pulso`), con la
  línea de estado de Claude Code puesta. Lee Claude aunque se use la app de escritorio (sonda) y
  Codex en vivo.
- **Vistas**: Dúo, Lista, Tira, Compacta, Solo el muñeco. **Cómo medir**: queda / usado / como
  cada servicio. **14 personajes** (Gota, Vela, Reloj, Pulso, Bit, Clawd, 8 de Codex), uno por
  servicio. **Ajustes** e **Historial** en ventanas. Avisos con umbral, **proyección de
  agotamiento**, **ocultar en pantalla completa**, **tamaño**, **atajo Ctrl+Alt+P**, transparencia.
- **Consumo (0.6, terminal real, 90 s tras arrancar)**: 0,97 % de un núcleo (0,12 % del total),
  59 MB. Hoy, 25 sondas de Claude: 0,020 USD equivalentes en total.
- **Memoria**: sin fugas en la interfaz (estrés de 348 cambios, privada plana en 66–74 MB). En uso
  real se vio 70 → 80 MB en 15 min con proveedores activos; el máximo del día fue 80 MB. Sin
  confirmar si se estabiliza: mirar `scripts\consumo.ps1 -Dias 1` mañana.
- 42 pruebas (xUnit v3); CI en Linux solo en PR.

## Decisiones (con su porqué)

| Decisión | Por qué |
|---|---|
| Sonda de Claude con `claude -p` | La app de escritorio no ejecuta la línea de estado, los hooks no reciben límites y `api/oauth/usage` da 403 con la cuenta del Team |
| Nada se anima en reposo | Una animación continua en WPF cuesta 8–12 % de un núcleo |
| Límite de frecuencia, no «esperar calma» | Mientras se trabaja la calma no llega y la sonda no saltaba |
| Todo muestra lo que queda (o lo usado, a elegir) con etiqueta | Auditoría de variantes: cifra y Gota se contradecían |
| Clawd dibujado en código; hojas de Codex descargadas, no versionadas | Son de Anthropic y OpenAI: uso interno (Edwin decidió incluirlos) |
| `settings.json` con Node; widget arrancado por `explorer.exe`; `.ps1` en ASCII | Errores reales del 13-dic (ver `AGENTS.md`) |

## Pendiente

1. **Memoria con proveedores activos**: confirmar mañana con `scripts\consumo.ps1 -Dias 1` (el
   widget se mide solo cada 15 min). Si sube sin parar, buscar en la sonda o en `codex app-server`.
2. ~~Permiso de npm para Claude Code~~: hecho el 13-dic-2026 con el sí de Edwin
   (`npm config get allow-scripts --location=user` → `@anthropic-ai/claude-code`).
3. Revisar `docs/inventario.md` (borrador) y, si se aprueba, `estado.mjs --escribir`.
4. Seguridad ligera (`/seguridad`): descarga de hojas de Codex y procesos que se lanzan.
5. Ajustes propuestos no hechos (`docs/diseno/propuestas.md`): clic a través, anclar a esquina,
   horario sin avisos.
6. Gemini (sin fuente para programas) y Android (segunda fase).
8. **Mac y Linux (aplazado por Edwin el 13-dic-2026)**: el núcleo ya es multiplataforma; falta
   pasar la interfaz de WPF a **Avalonia** (una sola interfaz también para Windows) y sustituir lo
   propio de Windows: bandeja, avisos, inicio con el sistema (LaunchAgent / `.desktop`), atajo
   global (Accesibilidad en Mac; no hay en Wayland), pantalla completa (no en Wayland), WebP,
   `statusline.mjs` (ruta sin `LOCALAPPDATA`), `explorer.exe`/`cmd` → `open`/`xdg-open`/`sh`,
   `instalar.sh`. Mac: firma y notarización (cuenta de Apple Developer) o permitirla a mano.
   Antes de empezar: ¿hay un Mac para probar? ¿Linux con X11 o Wayland? ~2-3 sesiones.
7. ~~PR VillarJA/villarja-skills#82~~ (ruta de mascotas en el estudio): fusionado el 13-dic-2026
   (`dcbda2c`), junto con #66; ramas viejas borradas.

## Siguiente paso

Usar Pulso un día y revisar consumo y memoria con `scripts\consumo.ps1 -Dias 1`.

## Historia corta

- 0.1: widget WPF, Claude por línea de estado, Codex por `app-server`. Error: `instalar.ps1`
  estropeó `settings.json` (PS 5.1) → restaurado, ahora con Node.
- 0.2: núcleo de proveedores, sonda, historial, pruebas, CI. Descubierto: Claude Code de terminal
  estaba con otra cuenta (Max con pago pendiente) → `/login` con el Team.
- 0.3: vistas y medida elegibles, menú oscuro; sonda arreglada (calma que no llegaba).
- 0.4: Ajustes, Historial, personaje por servicio, avisos; estrés de memoria.
- 0.5: Vela, Reloj, Clawd, mascotas de Codex.
- 0.6: proyección, pantalla completa, tamaño, atajo; instrucciones del repo.
