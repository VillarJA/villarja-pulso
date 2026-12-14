<!-- CLASIFICACION:INICIO -- generado segun la seccion 17 de VillarJA_SPEC_Arquitectura_v1.1.md -->
# Villar JA Pulso

> **Clasificación:** Corporate · **Dominio:** `villarja-pulso` · **Estado:** `incubation`  
> **Propietario:** Villar JA Data y Tecnología  
> **Repositorio:** `github.com/VillarJA/villarja-pulso` (privado) · **Rama de producción:** `main`

Widget de escritorio para Windows con un muñeco animado que muestra en tiempo real el uso de los límites del plan de Claude Code y Codex. Herramienta interna.

| | |
|---|---|
| **Despliegue** | Local: `scripts/instalar.ps1` publica en `%LOCALAPPDATA%\Programs\VillarJA Pulso` (sin servidor ni nube) |
| **Secretos** | Ninguno. No lee credenciales: Claude por la línea de estado y una sonda de Claude Code, Codex por su propio `app-server` |
| **Sensibilidad** | Baja: porcentajes de uso del plan, guardados solo en el equipo |

<!-- CLASIFICACION:FIN -->

Widget de escritorio para Windows: un personaje que muestra, de un vistazo, **cuánto queda** de los
límites del plan de **Claude Code**, **Codex** y de cualquier otro servicio que se le enchufe
(ventana de 5 h y semanal), con aviso cuando se acaba y proyección de cuándo se agotará a este
ritmo. Herramienta interna de Villar JA. Consumo: **~1 % de un núcleo y ~60 MB** en reposo.

![Vistas](docs/diseno/vistas-v03.png)

## Índice

1. [Instalar](#instalar) · 2. [Primer uso](#primer-uso) · 3. [Uso diario](#uso-diario) ·
4. [Ajustes](#ajustes) · 5. [Personajes](#personajes) · 6. [De dónde salen los datos](#de-dónde-salen-los-datos) ·
7. [Historial y consumo](#historial-y-consumo) · 8. [Problemas frecuentes](#problemas-frecuentes) ·
9. [Desarrollo](#desarrollo) · 10. [Documentos](#documentos)

## Instalar

Requisitos (el instalador los comprueba y avisa):

| Qué | Para qué | Cómo |
|---|---|---|
| Windows 10/11 | — | — |
| .NET 11 SDK | Compilar e instalar | `winget install Microsoft.DotNet.SDK.11` |
| Node | Línea de estado de Claude Code | `winget install OpenJS.NodeJS` |
| Claude Code, con sesión de la cuenta del plan (Team) | Datos de Claude | `npm.cmd install -g --allow-scripts=@anthropic-ai/claude-code @anthropic-ai/claude-code@latest` y `claude` → `/login` |
| Codex, con sesión | Datos de Codex | `npm.cmd install -g @openai/codex` y `codex` |

```powershell
& D:\VillarJA\corporate\villarja-pulso\scripts\instalar.ps1 -IniciarConWindows
```

Publica la app en `%LOCALAPPDATA%\Programs\VillarJA Pulso`, pone la línea de estado de Claude Code
(con copia de `~/.claude/settings.json`; si ya hay otra, no la toca salvo con
`-ReemplazarLineaDeEstado`) y arranca el widget. **Actualizar**: el mismo comando.
**Desinstalar**: `scripts\desinstalar.ps1` (añadir `-BorrarDatos` para quitar historial y ajustes).

## Primer uso

1. El widget aparece abajo a la derecha. Arrástralo donde quieras; recuerda la posición.
2. Codex se lee solo en unos segundos. Claude, con la **sonda** (al arrancar y luego cuando lo usas)
   o con la línea de estado si usas Claude Code en una terminal.
3. Si Claude sale «sin datos»: comprueba que Claude Code de terminal tiene la sesión del Team
   (`claude` → `/login`) y corre `scripts\estado.ps1`.

## Uso diario

- **Qué muestra**: por servicio, la cifra con su etiqueta («queda 58 %» o «usado 42 %»), la barra de
  la ventana de 5 h con la **marca de ritmo** (dónde estarías gastando de forma uniforme: si la barra
  queda por debajo, vas rápido), la barra fina de la semana y cuándo se renueva.
- **El personaje** se vacía con lo que queda, cambia de ánimo (fresco, concentrado, cansado,
  agotado, dormido) y **solo se mueve mientras ese servicio está gastando**.
- **Con dos servicios no se reparte 50/50**: cada uno su personaje y su ventana. En «Solo el
  muñeco» manda el más apretado.
- **Avisos** de Windows: al bajar del umbral, al agotarse, al volver y si a este ritmo se agotará
  antes de renovarse. Una vez por cruce.
- **Ratón**: arrastrar mueve; **doble clic** alterna con «Solo el muñeco»; **clic derecho** abre el
  menú (vista, cómo medir, personaje, proveedores, sonda, Ajustes…, Historial…, actualizar, siempre
  visible, iniciar con Windows, ocultar, salir). El icono de la bandeja abre lo mismo.
- **Teclado**: `Ctrl+Alt+P` muestra u oculta el widget desde cualquier app.

## Ajustes

Clic derecho → **Ajustes…** Todo se aplica al momento.

| Sección | Ajuste | De serie |
|---|---|---|
| Vista | Dúo, Lista, Tira, Compacta, Solo el muñeco | Dúo |
| Cómo medir | Lo que queda (100 → 0), lo usado (0 → 100), como cada servicio (Claude usado, Codex queda) | Lo que queda |
| Personajes | Uno de serie y uno propio por servicio (14, ver abajo) | Gota |
| Proveedores | Encender, apagar, ordenar (↑ ↓), añadir por archivo | Claude Code y Codex |
| Avisos | Notificaciones; umbral 20/30/40 % (también donde la barra pasa a rojo); proyección de agotamiento | Sí · 30 % · Sí |
| Sonda de Claude | Encendida; como mucho una cada 5/10/15/30 min | Sí · 5 min |
| Comodidad | Tamaño 80/100/125/150 %; ocultar en pantalla completa; atajo Ctrl+Alt+P | 100 % · Sí · Sí |
| Panel | Transparencia (opaco, medio, vidrio); siempre visible; iniciar con Windows | Opaco · Sí · No |
| Historial | Borrar (pide confirmación en el mismo botón) | 90 días |

La configuración vive en `%APPDATA%\VillarJA\Pulso\config.json`.

## Personajes

| Grupo | Personajes | Cómo cuentan lo que queda |
|---|---|---|
| Villar JA | **Gota**, **Vela**, **Reloj de arena**, Pulso, Bit | Líquido; cera y llama; arena; Pulso y Bit con la postura |
| Claude (Anthropic) | **Clawd** | En píxeles: se vacía de arriba abajo, se agacha al cansarse, brazos arriba mientras gasta |
| Codex (OpenAI) | **Codex**, Dewey, Fireball, Rocky, Seedy, Stacky, BSOD, Null Signal | Sus hojas oficiales: reposo, revisando, esperando, fallo; «trabajando» mientras gasta; salto al volver |

![Personajes](docs/diseno/personajes-v05.png)

Clawd y las de Codex son de Anthropic y OpenAI: **uso interno**, nunca en nada publicado (regla en
`docs/marca/personaje.md`). Las hojas de Codex se descargan del mismo sitio que Codex la primera vez
que se eligen (0,5–1 MB cada una) a `%LOCALAPPDATA%\VillarJA\Pulso\mascotas`; no van al repo.

## De dónde salen los datos

`docs/proveedores.md`. En corto:

| Servicio | Fuente | Coste |
|---|---|---|
| Claude Code (terminal) | Línea de estado (`scripts/statusline.mjs` → `claude.json`) | Ninguno |
| Claude Code (app de escritorio) | **Sonda**: `claude -p` mínimo → `rate_limit_event`; solo con actividad y como mucho 1 cada 5 min | ~0,001 USD equivalentes por sonda (hoy: 25 sondas, 0,02 USD) |
| Codex | `codex app-server` → `account/rateLimits/read`; respaldo: `~/.codex/sessions` | Ninguno |
| Otro (Gemini…) | Un JSON en `%LOCALAPPDATA%\VillarJA\Pulso\proveedores\<id>.json` | — |

No se leen credenciales. La API de uso de Claude que usan otras apps
(`api.anthropic.com/api/oauth/usage`) responde 403 con la cuenta del Team.

## Historial y consumo

`%LOCALAPPDATA%\VillarJA\Pulso\historial\aaaa-mm.jsonl` (90 días, en UTC): cada cambio de uso por
servicio, cada sonda con su coste, incidencias (un servicio que deja de responder) y, cada 15 min,
la CPU y la memoria del propio widget. Clic derecho → **Historial de consumo…** (gráfica de 24 h o
7 días, tabla por día, CSV).

```powershell
& D:\VillarJA\corporate\villarja-pulso\scripts\consumo.ps1        # ahora + resumen por día
& D:\VillarJA\corporate\villarja-pulso\scripts\estado.ps1         # diagnóstico rápido
```

Medido (i5-1035G1): reposo **~1 % de un núcleo (0,12 % del total), ~60 MB**; mientras un personaje
gasta, ~6 %. Estrés de 348 cambios de vista: sin fugas.

## Problemas frecuentes

| Síntoma | Causa | Arreglo |
|---|---|---|
| Claude «sin datos» o «La sonda no trajo límites» | Claude Code de terminal sin sesión del Team, o la suscripción de esa cuenta no responde | `claude` → `/login` con la cuenta del Team; `scripts\estado.ps1` |
| `claude` no se reconoce tras actualizarse | npm 11 bloquea el `postinstall` que baja el ejecutable | `npm.cmd install -g --allow-scripts=@anthropic-ai/claude-code @anthropic-ai/claude-code@latest` (y `npm.cmd config set allow-scripts=@anthropic-ai/claude-code --location=user` para que no se repita) |
| «Codex no responde» | Codex sin sesión o fuera del PATH | `codex` → iniciar sesión; el widget usa el último dato del registro mientras tanto |
| El widget se cierra al cerrar la terminal | Arrancado con `Start-Process` | Arrancar con `scripts\instalar.ps1` (usa el Explorador) |
| Ctrl+Alt+P no hace nada | Otra app usa ese atajo | Se anota en `%LOCALAPPDATA%\VillarJA\Pulso\pulso.log`; apagarlo en Ajustes |
| Una mascota de Codex sale como Gota | Se está descargando (o no hay red) | Espera unos segundos; error en `pulso.log` |
| Acentos raros en `settings.json` | Editado con PowerShell 5.1 | Restaurar `settings.json.antes-de-pulso`; Pulso lo edita con Node |

## Desarrollo

| Carpeta | Qué |
|---|---|
| `nucleo/Pulso.Nucleo` | Proveedores, análisis, historial, proyección, configuración (`net11.0`, sin WPF) |
| `app/Pulso` | Widget WPF (`net11.0-windows`): vistas, `Muneco`, `Medidor`, personajes, Ajustes, Historial |
| `tests/Pulso.Pruebas` | 42 pruebas (xUnit v3): `dotnet test --project tests/Pulso.Pruebas` |
| `arte/blender` | `sprites.py`: `blender -b -P arte/blender/sprites.py -- app/Pulso/Assets/personajes 384 [gota\|vela\|reloj\|pulso\|bit]` |
| `scripts` | Instalar, desinstalar, línea de estado, estado, consumo, mediciones, estrés |
| `docs` | Diseño, proveedores, personajes, propuestas, inventario, relevo |

- Reglas para agentes (Claude Code, Codex): `AGENTS.md`. Diseño: `DESIGN.md`. Cambios: `CHANGELOG.md`.
- **CI**: `.github/workflows/ci.yml`, pruebas en Linux, solo en PR, sin docs. Dependabot semanal agrupado.
- **Revisar el diseño sin capturar el escritorio** (no arranca proveedores ni toca la configuración):

```powershell
Pulso.exe --captura salida.png [--vista duo|lista|tira|compacta|minima] [--medida queda|usado|servicio]
          [--personaje gota|vela|reloj|pulso|bit|clawd|codex-dewey…] [--tamano 80|100|125|150] [--uso 85]
          [--menu] [--ventana ajustes|historial]
```

- Medir: `scripts\medir-todo.ps1` (por modo), `scripts\estres-memoria.ps1` (fugas de la interfaz),
  `scripts\estres-proveedores.ps1` (instancia aislada con `PULSO_DATOS`/`PULSO_CONFIG`). En la
  terminal real, con el equipo sin carga.

## Documentos

| Documento | Qué |
|---|---|
| `DESIGN.md` | Sistema de diseño del widget |
| `docs/diseno/` | Descubrimiento, marca, investigación, brief, variantes, propuestas |
| `docs/marca/personaje.md` | Ficha de los personajes y regla de uso interno |
| `docs/proveedores.md` | Fuentes de datos y formato de los proveedores por archivo |
| `docs/inventario.md` | Qué tiene y qué no tiene el proyecto |
| `docs/relevo.md` | Estado y siguiente paso (se actualiza al terminar cada tarea) |
| `CHANGELOG.md` | Versiones |
