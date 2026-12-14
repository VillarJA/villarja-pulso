# Relevo — Villar JA Pulso

> Última sesión: 13-dic-2026, 22:40 (Claude Code, Opus 5.5)

## Estado al 13-dic-2026, 22:40 (versión 0.5)

- **14 personajes**, uno de serie y uno propio por servicio (Ajustes):
  - Villar JA: Gota, **Vela** (cera y llama bajan), **Reloj de arena** (arena roja = lo que queda),
    Pulso, Bit. Vela y Reloj: Blender (`sprites.py`), 11 niveles, ojos en vector.
  - **Clawd** (Anthropic): dibujado en píxeles en código (`PersonajeClawd.cs`) con la forma y los
    colores del SVG de Clawd que trae Claude Code. Se vacía de arriba abajo, ojos por ánimo, se
    agacha, brazos arriba mientras gasta (3 fps).
  - **8 mascotas oficiales de Codex** (OpenAI): `PersonajeCodex.cs` lee su hoja v1 (1536×1872,
    celdas 192×208); pose por ánimo, «trabajando» en bucle mientras gasta (8 fps), salto al volver.
    Se descargan de `persistent.oaistatic.com/codex/pets/v1` al elegirlas (Edwin aprobó descargar
    las 8, ~6,5 MB); copia local en `arte/salida/mascotas-codex` (no versionada),
    `scripts/copiar-mascotas.ps1`.
  - **Uso interno** para Clawd y Codex (regla en `docs/marca/personaje.md`).
- Comprobado con capturas: Clawd, Codex, Dewey, Vela y Reloj en Dúo y Lista, a 58 % y a 4 %.

## Estado al 13-dic-2026, 22:00 (versión 0.4 instalada)

- **Ventana de Ajustes** (`app/Pulso/Ventanas/Ajustes.cs`): todo al momento, controles propios
  (segmentos e interruptores de `Estilos.xaml`, barra de título oscura). Vista, cómo medir,
  **personaje de serie y uno por servicio** (`Config.Personajes`), proveedores (encender, apagar,
  ordenar, por archivo), **avisos de Windows** en los cruces y **umbral** (20/30/40 %, también el
  rojo), sonda y su frecuencia, **transparencia**, siempre visible, inicio con Windows, borrar historial.
- **Ventana de Historial** (`Ventanas/HistorialVentana.cs`): gráfica 24 h / 7 días, tabla por día
  (mínimo que quedó, sondas y su coste, agotados, errores), lo que gasta el widget, CSV.
- El historial apunta ahora las **incidencias** (proveedor que deja de responder).
- **Memoria**: estrés de vistas (`scripts/estres-memoria.ps1`, 348 cambios en 3 min): gestionada
  3–9 MB, privada plana en 66–74 MB → **sin fugas en la interfaz**. En la 0.3 instalada se vio
  70,7 → 80,2 MB en 15 min con la sonda y Codex activos: **pendiente** confirmar si se estabiliza
  (`scripts/consumo.ps1 -Dias 1` mañana; el widget se mide solo cada 15 min). La prueba aislada de
  proveedores (`scripts/estres-proveedores.ps1`, con `PULSO_DATOS`/`PULSO_CONFIG`) no pudo
  terminar: el equipo estaba al 100 % de CPU por OneDrive, Enlace Móvil y un emulador de Android.
- Comprobado: los `claude.exe` sueltos que aparecen son de la app de escritorio de Claude, no de la
  sonda.
- 38 pruebas. Propuestas de personajes y ajustes: `docs/diseno/propuestas.md`.

## Estado al 13-dic-2026, 21:40 (versión 0.3 instalada)

- **Vistas, todas a elegir** (clic derecho → Vista): Dúo, Lista, Tira (con gráfica de 24 h),
  Compacta y Solo el muñeco. En Dúo, Lista y Tira **cada servicio tiene su gota**. Doble clic
  alterna con «solo el muñeco». Edwin pidió las tres variantes seleccionables (no eligió una).
- **Cómo medir** (clic derecho): lo que queda, lo usado o como cada servicio (Claude usado como su
  `/usage`, Codex queda). La etiqueta «queda»/«usado» va siempre junto a la cifra; la Gota siempre
  muestra lo que queda; el rojo, siempre cuando queda ≤ 30 %.
- **Menú oscuro propio** (plantillas de ContextMenu, MenuItem y Separator en `App.xaml`): Edwin vio
  la columna clara y el check azul de Windows. Validado con `Pulso.exe --captura x.png --menu`.
- **Arreglos**: la sonda no saltaba mientras se trabajaba (esperaba 10 s de calma que nunca
  llegaban: ahora decide como mucho cada 10 s; igual en Codex). El aviso de dato viejo iba en rojo
  de error; ahora en gris. Al arrancar respiraba 2 min en falso (cambio de fuente terminal → sonda);
  ahora solo cuenta la subida dentro de la misma fuente.
- **Consumo (0.3, terminal real, 25 s)**: reposo **0,94 % de un núcleo**, 57 MB privados; respirando
  dos muñecos ~6 %.
- 31 pruebas. Capturas de validación en `arte/salida/v03/` (no versionadas).
- **Sonda verificada en real**: sin actividad de Claude entre 21:03 y 21:08 no hubo ninguna; al
  volver a trabajar saltó a las 21:08:26 (6 min 46 s después de la anterior), 0,00074 USD.

## Estado al 13-dic-2026, 20:40 (versión 0.2 instalada)

- **Funciona sin terminal**: la sonda de Claude lee el uso cuando se trabaja en la app de escritorio
  (probado: 6 % / 8 % con un coste de 0,002 USD). Codex en vivo. Proveedores por archivo para
  Gemini u otro (`docs/proveedores.md`).
- **Todo muestra lo que queda** (cifra, barra y Gota coinciden). Con dos servicios no se reparte:
  cada uno su fila; el muñeco sigue al más apretado.
- **Menú**: proveedores (encender/apagar/añadir por archivo), sonda, vista (completa, compacta,
  solo muñeco), personaje, siempre visible, iniciar con Windows, historial (CSV), actualizar.
- **Historial** JSONL (90 días): uso por proveedor, sondas y su coste, CPU y memoria del widget
  cada 15 min. `scripts/consumo.ps1` y `scripts/estado.ps1`.
- **Consumo medido (instalado, 90 s)**: 1,44 % de un núcleo (0,18 % del total), 55 MB privados.
- Repo: núcleo `net11.0` + app WPF + 25 pruebas (xUnit v3) + CI en Linux solo en PR + Dependabot
  agrupado. `instalar.ps1` (comprueba requisitos), `desinstalar.ps1`.
- Diseño (`/estudio` → `arquitecto-diseno`): descubrimiento, marca, investigación, brief y **tres
  variantes** (A Dúo, B Lista, C Tira) revisadas por `auditor-visual` (1 crítico + 7 altos
  corregidos). **Falta que Edwin apruebe el brief y elija variante**; después: `DESIGN.md`,
  ventanas de Historial y Ajustes, y una gota por servicio si elige A o C.

## Pendiente (siguiente sesión)

1. Edwin elige personajes nuevos y ajustes de `docs/diseno/propuestas.md`; `DESIGN.md`.
2. `npm.cmd config set allow-scripts=@anthropic-ai/claude-code --location=user` (pendiente del sí
   de Edwin) para que la actualización automática de Claude Code no lo vuelva a romper.
3. Medir la memoria tras un día (`scripts/consumo.ps1 -Dias 1`): en la 0.1 subió de 46 a 69 MB.
4. Gemini: no instalado y sin fuente para programas (ver `docs/proveedores.md`).
5. Android: segunda fase.

## Historia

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

## Instalado (13-dic-2026)

- `scripts/instalar.ps1` corrido con el sí de Edwin: app en `%LOCALAPPDATA%\Programs\VillarJA Pulso`,
  línea de estado en `~/.claude/settings.json` (copia en `settings.json.antes-de-pulso`), widget en
  marcha (46 MB privados).
- **Error y arreglo:** la primera versión editaba `settings.json` con PowerShell 5.1, que lo leyó
  como ANSI y estropeó los «—» de `autoMode`. Se restauró desde la copia (idéntico salvo
  `statusLine`) y ahora lo hace `scripts/poner-statusline.mjs` en Node, sin tocar nada más.
- **Error y arreglo:** el widget lanzado con `Start-Process` moría al cerrar la terminal; ahora se
  lanza por `explorer.exe`.
- `scripts/estado.ps1`: si corre, memoria y de cuándo es el dato de Claude.

## Pendiente

0. **Dato de Claude funcionando (13-dic-2026, 19:55).** Tras `/login` con la cuenta del Team en
   Claude Code de terminal, la línea de estado trae `rate_limits` y el widget lee 42 % / 7 %, igual
   que el uso que da la app de escritorio (43 % / 7 %). Se renueva cada vez que se usa Claude Code
   en terminal; falta ver si una sesión nueva de la pestaña Code de la app también la ejecuta.
   **Vigilar la memoria:** 46 → 69 MB privados en una hora; si sigue subiendo, buscar la fuga
   (candidatos: objetos `Process` de cada consulta a Codex, `BitmapImage`).
1. **Dato de Claude: por qué no llegaba (13-dic-2026, 19:40).**
   - Claude Code de **terminal** está con sesión en una cuenta **Claude Max** personal que responde
     «Claude Code can't use your Claude subscription… payment is past due». La app de escritorio
     usa la cuenta del **plan Team**. Sin respuesta del modelo no hay `rate_limits` en la línea de
     estado (confirmado con `statusline.json`: corre, pero `limites: null`).
   - Arreglo: en la terminal, `claude` → `/login` con la cuenta del Team (lo hace Edwin).
   - Falta saber si la pestaña Code de la app de escritorio ejecuta la línea de estado en una
     sesión nueva (esta sesión empezó antes de ponerla). `scripts/estado.ps1` dice cuándo corrió.
   - De paso: npm 11 bloquea el `postinstall` de `@anthropic-ai/claude-code`, que es el que baja el
     ejecutable; la actualización automática dejó Claude Code de terminal sin `claude`. Se
     reinstaló con `npm.cmd install -g --allow-scripts=@anthropic-ai/claude-code
     @anthropic-ai/claude-code@latest` (2.1.346). Para que no se repita:
     `npm.cmd config set allow-scripts=@anthropic-ai/claude-code --location=user` (pendiente del sí
     de Edwin).
   - Antes: **Dato de Claude sin verificar en real.** La pestaña Code de la app de escritorio no ejecutó
   la línea de estado en esta sesión (no apareció `claude.json`). Comprobar abriendo `claude` en
   una terminal y lanzando un mensaje; después `scripts/estado.ps1`. Si la app de escritorio
   nunca la ejecuta, el dato de Claude solo se renueva al usar Claude Code en terminal.
2. Revisar el widget en el escritorio real (sombra de DWM, «solo el muñeco», menú de la bandeja).
3. Cuando se fusione villarja-skills#82: pasar la elección (Gota de serie, las tres disponibles) a
   `docs/marca/personaje.md` con estado aprobado, para que `/estudio` la vea como canon.
4. Android: segunda fase (el PC tendría que publicar el dato para un widget del teléfono).

## Siguiente paso

Abrir una sesión nueva en la pestaña Code de la app, mandar un mensaje y mirar en `scripts/estado.ps1` si `Linea de estado: corrio` cambia. Medir la memoria mañana.
