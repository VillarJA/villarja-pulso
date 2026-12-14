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

- **Clic derecho** en el widget o en el icono de la bandeja:
  - **Vista**: Dúo (una gota grande por servicio), Lista (filas), Tira (horizontal, con la gráfica de
    24 h), Compacta (solo barras) o Solo el muñeco.
  - **Cómo medir**: lo que queda (100 → 0), lo usado (0 → 100) o como cada servicio (Claude cuenta lo
    usado, como su `/usage`; Codex lo que queda). La etiqueta «queda» o «usado» va siempre junto a la
    cifra. La Gota siempre muestra con su líquido lo que queda.
  - Personaje de serie, proveedores, sonda de Claude, **Ajustes…**, **Historial de consumo…**,
    actualizar, siempre visible, iniciar con Windows, ocultar, salir.
- **Ajustes** (todo se aplica al momento): vista, cómo medir, **personaje de serie y uno por
  servicio** (p. ej. Gota para Claude y Bit para Codex), proveedores (encender, apagar, ordenar,
  añadir por archivo), avisos de Windows y su umbral (20/30/40 %, también donde la barra pasa a
  rojo), sonda de Claude y su frecuencia (5–30 min), transparencia (opaco, medio, vidrio), siempre
  visible, iniciar con Windows y borrar el historial.
- **Historial de consumo**: lo que quedaba de cada servicio en 24 h o 7 días, tabla por día (mínimo
  que quedó en 5 h y en la semana, sondas y su coste, agotados y errores), lo que gasta el propio
  widget, abrir carpeta y exportar CSV.
- **Avisos**: una notificación de Windows al bajar del umbral, al agotarse y al volver; una vez por
  cruce, nunca repetida.
- **Doble clic**: alterna entre la vista elegida y solo el muñeco.
- **Arrastrar**: lo mueve; recuerda la posición.

### Qué muestra

De serie, todo es **lo que queda**: la cifra («queda 58 %»), la barra gruesa (ventana de 5 h) y el
líquido de la Gota bajan juntos (se puede cambiar a «lo usado» en «Cómo medir»). La barra fina es la semana. La marca oscura sobre la barra es lo que
quedaría con un gasto uniforme: si la barra está por debajo, se está gastando más rápido de lo que
dura la ventana. Rojo solo cuando queda 30 % o menos.

**Con dos servicios no se reparte 50/50**: en Dúo, Lista y Tira **cada servicio tiene su propia
gota**, que se vacía con su propia ventana y se duerme si ese servicio se agota. En «Solo el muñeco»
hay una sola gota, la del servicio con menos margen, y un punto por servicio debajo.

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
& D:\VillarJA\corporate\villarja-pulso\scripts\estres-memoria.ps1  # fugas: 360 cambios de vista en 3 min
```

Medido (i5-1035G1): en reposo ~1,9 % de un núcleo (0,25 % del total) y ~55 MB privados; mientras
respira, ~8 % de un núcleo.

## Personajes

14, a elegir en Ajustes: uno de serie y, si se quiere, uno propio por servicio.

| Grupo | Personajes | Cómo cuentan lo que queda |
|---|---|---|
| Villar JA | **Gota**, **Vela**, **Reloj de arena**, Pulso, Bit | Líquido, cera y llama, arena; Pulso y Bit con la postura |
| Claude (Anthropic) | **Clawd** | En píxeles: se vacía de arriba abajo, se agacha al cansarse, brazos arriba mientras gasta |
| Codex (OpenAI) | **Codex**, Dewey, Fireball, Rocky, Seedy, Stacky, BSOD, Null Signal | Sus hojas oficiales: reposo, revisando, esperando, fallo; «trabajando» mientras gasta y salto al volver |

Clawd y las de Codex son de Anthropic y OpenAI: **uso interno**, nunca en nada publicado (regla en
la ficha). Las hojas de Codex se descargan del mismo sitio que Codex la primera vez que se eligen
(~0,5–1 MB cada una) a `%LOCALAPPDATA%\VillarJA\Pulso\mascotas`; no van al repo.

`docs/marca/personaje.md` (ficha aprobada). Los sprites salen de Blender (`arte/blender/sprites.py`,
Eevee en local, sin coste) **sin ojos**: el widget los dibuja en vector encima.

```bash
blender -b -P arte/blender/sprites.py -- app/Pulso/Assets/personajes 384 [gota|vela|reloj|pulso|bit]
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
Pulso.exe --captura salida.png [--vista duo|lista|tira|compacta|minima] [--medida queda|usado|servicio]
          [--personaje gota|pulso|bit] [--uso 85] [--menu] [--ventana ajustes|historial]
```
