<!-- CLASIFICACION:INICIO -- generado segun la seccion 17 de VillarJA_SPEC_Arquitectura_v1.1.md -->
# Villar JA Pulso

> **Clasificación:** Corporate · **Dominio:** `villarja-pulso` · **Estado:** `incubation`  
> **Propietario:** Villar JA Data y Tecnología  
> **Repositorio:** `github.com/VillarJA/villarja-pulso` (privado) · **Rama de producción:** `main`

Widget de escritorio para Windows con un muñeco animado que muestra en tiempo real el uso de los límites del plan de Claude Code y Codex. Herramienta interna.

| | |
|---|---|
| **Despliegue** | Local: `scripts/instalar.ps1` publica en `%LOCALAPPDATA%\Programs\VillarJA Pulso` (sin servidor ni nube) |
| **Secretos** | Ninguno. No lee credenciales: Claude por la línea de estado de Claude Code, Codex por su propio `app-server` |
| **Sensibilidad** | Baja: porcentajes de uso del plan, guardados solo en el equipo |

<!-- CLASIFICACION:FIN -->

Widget de escritorio para Windows: un muñeco que muestra, de un vistazo, cuánto queda de los
límites del plan de **Claude Code** y de **Codex** (ventana de 5 horas y semanal). Herramienta
interna de Villar JA (`corporate/`), con la marca corporativa.

## Instalar

Requisitos: Windows 10/11, .NET 11 (Desktop Runtime o SDK), Node (para la línea de estado de
Claude Code) y Codex CLI con sesión iniciada.

```powershell
& D:\VillarJA\corporate\villarja-pulso\scripts\instalar.ps1
```

Publica la app en `%LOCALAPPDATA%\Programs\VillarJA Pulso`, pone la línea de estado de Claude Code
(con copia de `~/.claude/settings.json`) y la arranca. Clic derecho en el muñeco o en el icono de la
bandeja: personaje, siempre visible, solo el muñeco, iniciar con Windows, salir. Doble clic en el
muñeco: muestra u oculta el panel.

## De dónde salen los datos

No hay que iniciar sesión en nada: se usa lo que Claude Code y Codex ya tienen.

| Servicio | Fuente | Cuándo se renueva |
|---|---|---|
| Claude Code | `rate_limits` que Claude Code pasa a su línea de estado → `scripts/statusline.mjs` → `%LOCALAPPDATA%\VillarJA\Pulso\claude.json` | Cada vez que Claude Code redibuja la línea de estado (mientras se usa) |
| Codex | `codex app-server` → `account/rateLimits/read` (el proceso vive solo lo que dura la consulta); si falla, el último `rate_limits` de `~/.codex/sessions` | Cada 3 min y unos segundos después de que Codex escriba en una sesión |

**Por qué no se usa la API de uso de Claude** (`api.anthropic.com/api/oauth/usage`, la que usan
otras apps de bandeja): con la cuenta del plan Team de Villar JA responde 403 «OAuth
authentication is currently not allowed for this organization» (13-dic-2026). Además obligaría a
leer el token de `~/.claude/.credentials.json`. La línea de estado es la vía documentada y no toca
credenciales.

Si el dato de un servicio tiene más de 10 minutos, su punto pasa de rojo a gris. Si la ventana ya
se reinició, el uso cuenta como 0 aunque el dato sea viejo.

## Personajes

Tres, a elegir en el menú (`docs/diseno/personaje/direcciones.md`):

- **Gota** (de serie): una gota de vidrio carbón llena de energía roja; el nivel del líquido es lo
  que queda del servicio más apretado. 11 niveles.
- **Pulso**: asistente de arcilla con visera; se encorva y se duerme. 5 ánimos.
- **Bit**: cubo carbón con la diagonal de la marca. 5 ánimos.

Los sprites salen de Blender (`arte/blender/sprites.py`, render local en Eevee, sin coste) **sin
ojos**: el widget los dibuja en vector encima, para parpadear y cambiar de gesto sin fotogramas.
`personaje.json` de cada uno dice dónde van los ojos.

```bash
blender -b -P arte/blender/sprites.py -- app/Pulso/Assets/personajes 384 [gota|pulso|bit]
```

Ánimo según el uso del servicio más apretado: fresco (<40 %), concentrado (<70 %), cansado
(<90 %), agotado (<100 %), dormido (agotado, esperando el reinicio).

## Consumo

WPF nativo, sin navegador embebido. Respiración a 20 fps y parpadeo cada 3-7 s; el resto del
tiempo no se redibuja nada. Ver `docs/relevo.md` para la medición.

## Revisar el diseño sin capturar el escritorio

```powershell
Pulso.exe --captura salida.png [--personaje gota|pulso|bit] [--uso 85]
```
