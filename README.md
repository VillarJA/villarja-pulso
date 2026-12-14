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

Widget de escritorio para Windows: un muñeco que muestra, de un vistazo, **cuánto queda** de los
límites del plan de **Claude Code**, **Codex** y de cualquier otro servicio que se le enchufe
(ventana corta y semanal). Herramienta interna de Villar JA (`corporate/`), con la marca corporativa.

## Instalar, actualizar, desinstalar

Requisitos: Windows 10/11, .NET 11 SDK, Node, Claude Code y Codex en el PATH con sesión iniciada
(Claude Code con la cuenta del plan Team). El instalador comprueba todo y avisa de lo que falte.

```powershell
& D:\VillarJA\corporate\villarja-pulso\scripts\instalar.ps1 [-IniciarConWindows]
```

Publica la app en `%LOCALAPPDATA%\Programs\VillarJA Pulso`, pone la línea de estado de Claude Code
(con copia de `~/.claude/settings.json`; si ya hay otra, no la toca) y arranca el widget. Para
actualizar, el mismo comando. Para quitarlo: `scripts\desinstalar.ps1 [-BorrarDatos]`.

## Uso

- **Clic derecho** en el muñeco o en el icono de la bandeja: proveedores (encender, apagar, añadir
  por archivo), sonda de Claude, vista (completa, compacta, solo el muñeco), personaje (Gota, Pulso,
  Bit), siempre visible, iniciar con Windows, historial (exportar CSV), actualizar, ocultar, salir.
- **Doble clic** en el muñeco: alterna entre la vista completa y solo el muñeco.
- **Arrastrar**: lo mueve; recuerda la posición.

### Qué muestra

Todo es **lo que queda**: la cifra («queda 58 %»), la barra gruesa (ventana de 5 h) y el líquido
de la Gota bajan juntos. La barra fina es la semana. La marca oscura sobre la barra es lo que
quedaría con un gasto uniforme: si la barra está por debajo, se está gastando más rápido de lo que
dura la ventana. Rojo solo cuando queda 30 % o menos.

**Con dos servicios no se reparte 50/50**: cada uno tiene su propia fila y su propia ventana. El
muñeco sigue al que **menos** margen tiene (el más apretado de los dos, contando también la
semana); si cualquiera se agota, se duerme hasta que vuelva. En las variantes de diseño A y C cada
servicio tiene su propia gota (pendiente de elegir, `docs/diseno/brief.md`).

Ánimos: fresco (queda > 60 %), concentrado (30–60 %), cansado (10–30 %), agotado (< 10 %) y
dormido (0 %). Solo respira mientras el uso sube (está trabajando); en reposo, quieto y parpadeando.

## De dónde salen los datos

`docs/proveedores.md`. En corto: Claude por la línea de estado (terminal) o por una **sonda** mínima
cuando se usa la app de escritorio (~0,004 USD equivalentes, como mucho 1 cada 5 min y solo con
actividad); Codex por `codex app-server`; cualquier otro (Gemini…) dejando un JSON en
`%LOCALAPPDATA%\VillarJA\Pulso\proveedores\`. No se leen credenciales.

**Por qué no se usa la API de uso de Claude** (`api.anthropic.com/api/oauth/usage`, la de otras
apps de bandeja): con la cuenta del Team responde 403 «OAuth authentication is currently not
allowed for this organization» (13-dic-2026), y obligaría a leer el token de
`~/.claude/.credentials.json`.

## Historial y consumo

`%LOCALAPPDATA%\VillarJA\Pulso\historial\aaaa-mm.jsonl` (90 días): cada cambio de uso por
proveedor, cada sonda de Claude con su coste, y cada 15 min la CPU y la memoria del propio widget.

```powershell
& D:\VillarJA\corporate\villarja-pulso\scripts\consumo.ps1     # ahora + resumen por día
& D:\VillarJA\corporate\villarja-pulso\scripts\estado.ps1      # diagnóstico rápido
```

Medido (i5-1035G1): en reposo ~1,9 % de un núcleo (0,25 % del total) y ~55 MB privados; mientras
respira, ~8 % de un núcleo.

## Personajes

`docs/marca/personaje.md` (ficha aprobada). Los sprites salen de Blender (`arte/blender/sprites.py`,
Eevee en local, sin coste) **sin ojos**: el widget los dibuja en vector encima.

```bash
blender -b -P arte/blender/sprites.py -- app/Pulso/Assets/personajes 384 [gota|pulso|bit]
```

## Desarrollo

| Carpeta | Qué |
|---|---|
| `nucleo/Pulso.Nucleo` | Proveedores, análisis, historial y configuración (`net11.0`, sin WPF) |
| `app/Pulso` | Widget WPF (`net11.0-windows`) |
| `tests/Pulso.Pruebas` | Pruebas del núcleo (xUnit v3): `dotnet test --project tests/Pulso.Pruebas` |
| `scripts` | Instalar, desinstalar, línea de estado, consumo, diagnóstico |
| `docs/diseno` | Descubrimiento, brief, variantes (`variantes/generar.mjs`) |

La CI (`.github/workflows/ci.yml`) corre las pruebas en Linux, solo en PR.

Revisar el diseño sin capturar el escritorio (no arranca proveedores ni toca la configuración):

```powershell
Pulso.exe --captura salida.png [--vista completa|compacta|minima] [--personaje gota|pulso|bit] [--uso 85]
```
