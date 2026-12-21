# Cambios — Villar JA Pulso

Versión en `app/Pulso/Pulso.csproj`. Fechas de 2026.

## 0.14.2 — 21-dic

- **Codex se detecta con la app MSIX** (aviso de **Alex Oller**, gracias): la app de escritorio de
  Codex de ahora es un paquete MSIX y su `codex.exe` va dentro de `C:\Program Files\WindowsApps`,
  que no se deja listar, sin copia en `%LOCALAPPDATA%\OpenAI`. Pulso no lo encontraba sin el `codex`
  de npm en el PATH. Ahora toma la carpeta del paquete del registro (`PackageRootFolder`, la versión
  más alta) y lanza su `codex.exe` (comprobado con `account/rateLimits/read`). Va por delante de una
  copia vieja en `%LOCALAPPDATA%` de la instalación anterior.
- **Codex apagado por `vigilar.ps1`**: los scripts de la rama del PR #1 apagaban Codex en
  `config.json` si al arrancar no lo encontraban, y solo ellos lo volvían a encender; sin ellos se
  quedaba apagado para siempre. Al arrancar, Pulso vuelve a encender lo que ese script apagó por su
  cuenta (su `detectados.json`), nunca lo que apagó el usuario, y si «Iniciar con Windows» aún
  lanzaba `vigilar.ps1`, lo cambia a `Pulso.exe`.
- **Instalador**: la revisión de requisitos ya reconoce Codex y Claude instalados como apps MSIX
  (antes decía «[no] Codex»), npm y `~/.codex/sessions`; y cambia a `Pulso.exe` un arranque con
  Windows que lanzaba `vigilar.ps1`, aunque no se marque la tarea. `probar.ps1` lo comprueba en la CI.

## 0.14.1 — 21-dic

- **Un servicio, una tarjeta** (issue #2 de **Alex Oller**, @leggin2020, gracias): con `agy`
  instalado y un `antigravity.json` que dejó el `vigilar.ps1` del PR #1 en la carpeta de proveedores
  por archivo, salían dos Antigravity en el widget (uno con el dato viejo del archivo) y dos filas
  en Ajustes, que se encendían y se apagaban juntas. Ahora un proveedor por archivo con el id de uno
  integrado (`claude`, `codex`, `antigravity`, `muse`) se ignora: gana el integrado. El archivo
  sobrante se puede borrar.
- Ajustes dice de dónde lee Antigravity y Muse Code (`agy usage --output-format json, cada 5 min.`)
  en vez de «Por archivo.».

## 0.14.0 — 17-dic

- **Instalador de Windows** (`Pulso-vX.Y.Z-win-x64-setup.exe`, Inno Setup 7): doble clic, sin
  comandos ni permisos de administrador, con .NET dentro (no hay que instalar nada más). Revisa lo
  que hay en el equipo (Claude Code, Codex, Node), explica para qué sirve cada cosa y deja elegir
  la línea de estado de Claude Code, el arranque con Windows y el icono del escritorio. Se
  desinstala desde Configuración → Aplicaciones y conserva historial y ajustes. Se instala en la
  misma carpeta que el zip, así que sirve también para actualizar una instalación anterior.
- **El aviso de actualización usa el instalador** cuando la Release lo trae: lo baja, comprueba su
  SHA-256 y su versión y lo ejecuta en silencio (sin tocar el arranque con Windows ni la línea de
  estado); Pulso se cierra y el instalador lo vuelve a abrir. Sin instalador, el zip como antes.
- **«Acerca de Pulso…»** en el menú (Windows, Linux y macOS): versión y compilación, si hay una
  nueva (con «Actualizar ahora»), al día o sin conexión, y enlaces a novedades, código, licencia y
  carpeta de datos.
- La CI de Windows compila el instalador, lo instala en silencio, comprueba que abre Pulso y lo
  desinstala limpio (`instalador/probar.ps1`); la publicación hace lo mismo antes de subirlo.

## 0.13.0 — 15-dic

- **Proveedor Muse Code** (Meta): si está `muse`, la cuota de 5 h y la semanal, y el plan, con
  `muse usage --json` cada 5 min (no gasta del plan: no ejecuta el modelo). Lo busca en el PATH, en
  `%LOCALAPPDATA%\Programs\muse` (instalador de Windows) y en `~/.local/bin`. Sin sesión iniciada,
  enseña la pista de Muse. Muse Code no trae mascota propia: usa los personajes de Pulso.
- **«Actualizar ahora» se ve**: mientras los servicios leen, los muñecos respiran y el estado dice
  «actualizando…»; al terminar, «al día» unos segundos. El menú enseña «Actualizando…» y no lanza
  una segunda lectura. Es la misma animación por pasos de cuando un servicio gasta: en reposo no se
  anima nada. En las dos interfaces.
- Antigravity y Muse comparten un solo proveedor por comando (`PorComando`).

## 0.12.0 — 15-dic

- **Encuentra Claude Code y Codex sin el PATH** (idea y PR #1 de **Alex Oller**, @leggin2020,
  gracias): quien usa solo la app de escritorio de Claude o la de Codex tiene el ejecutable en una
  carpeta con versión, fuera del PATH, y Pulso no leía nada. Ahora busca en el PATH y, si no, en las
  carpetas de las apps, la extensión del editor, npm, bun y Homebrew, y toma la versión más reciente
  (`Ejecutables.cs`). Se recuerda 10 min. Los programas se lanzan sin intérprete de órdenes. Integrado
  en el núcleo, sin el vigilante en segundo plano del PR, para no sumar un proceso permanente.
- **Proveedor Antigravity (Gemini)**, también del PR #1: si está `agy`, la cuota de Gemini de 5 h y
  la semanal con `agy usage --output-format json` cada 5 min.

- **Aviso de actualización en Linux y macOS**: como en Windows, Pulso mira una vez al día la última
  Release, avisa una vez y pone «Actualizar a la X» en el menú; al aceptar baja el paquete de su
  sistema (`linux-x64.tar.gz`, `osx-arm64/x64.tar.gz`), comprueba SHA-256 y versión, lanza
  `instalar.sh` / `instalar-mac.sh` y se cierra; el instalador deja la nueva abierta.
  `--actualizar` desde una terminal. La CI lo prueba de punta a punta contra la Release publicada.
- Instaladores de Linux y macOS (revisión de Codex): cierran solo el Pulso instalado, por la ruta
  exacta de su ejecutable (antes `pkill -f`, que podía cerrar otros procesos), y conservan la
  versión anterior hasta comprobar que la nueva arranca. 152 pruebas.

## 0.11.1 — 15-dic

- **«Solo el muñeco» enseña un personaje por servicio**, cada uno con su punto de estado debajo. Antes
  salía solo el del servicio más apretado y los puntos de abajo parecían los ojos de otro (lo vio
  Edwin); además rompía «una gota por servicio». En las dos interfaces.

## 0.11.0 — 15-dic

- **Linux, experimental** (paso 4 del plan): la Release trae `Pulso-vX.Y.Z-linux-x64.tar.gz` (la
  interfaz Avalonia) con su SHA-256, y `scripts/instalar.sh` / `desinstalar.sh`: instala en
  `~/.local/opt/villarja-pulso` de forma recuperable, con el comando `pulso`, lanzador en el menú y
  la línea de estado de Claude Code. `scripts/empaquetar-linux.sh` lo usan la CI y la publicación.
- **Pruebas de interfaz sin pantalla** (`tests/Pulso.Interfaz.Pruebas`, 14): cada vista, cada
  personaje propio, Ajustes e Historial se dibujan con Avalonia.Headless y Skia y dejan capturas.
  Corren en la CI de los tres sistemas; en Linux, además, se instala, actualiza y desinstala el paquete.
- `.devcontainer`: GitHub Codespaces con escritorio para probar la interfaz en Linux.
- **Acoplado a un borde** (Windows, paso 7): Posición → «Acoplado abajo» (sobre la barra de tareas)
  o «arriba». Una franja de 44 px de lado a lado que Windows reserva como la barra de tareas: las
  ventanas maximizadas se paran antes y nada la tapa. Personaje a 28 px, cifra y barra por
  servicio, y el aviso de proyección. Se aparta con apps a pantalla completa y devuelve el espacio
  al salir.
- **Horario sin avisos** (opcional, apagado de serie: avisa siempre): en esas horas no salen
  notificaciones ni se asoma (Ajustes → Avisos). **Anclar a una esquina** (Ajustes → Panel →
  Lugar): vuelve a su esquina al cambiar de monitor, resolución o vista; al arrastrarlo se ancla a
  la más cercana. En la WPF y en Avalonia. 146 pruebas.
- **Luciérnaga**, personaje nuevo de Villar JA: el farol del abdomen se llena de luz ámbar con lo
  que queda y se apaga al agotarse (11 niveles, Blender). Edwin eligió la luz cálida entre dos
  direcciones. En las dos interfaces.
- WPF: Alt+F4 sobre el widget dejaba la app viva sin ventana (solo el icono de la bandeja); ahora
  sale como «Salir».
- **macOS, experimental** (paso 5): la Release trae `Pulso-vX.Y.Z-osx-arm64.tar.gz` y `osx-x64` con
  `Villar JA Pulso.app` (en la barra de menús, sin Dock; icono `.icns`), empaquetados desde Linux
  (`scripts/empaquetar-mac.sh`). `instalar-mac.sh` la instala en `~/Applications` de forma
  recuperable, le quita la cuarentena y la firma ad hoc (sin certificado de Apple); `desinstalar-mac.sh`.
- La CI abre la app instalada de verdad y guarda una captura: en Linux con una pantalla virtual
  (Xvfb) y en macOS en la sesión gráfica del runner.

## 0.10.1 — 15-dic

- **Ajustes e Historial en Avalonia** (paso 3 del plan): las dos ventanas, iguales a las de la WPF
  (comparadas con `--captura … --ventana ajustes|historial`), con los segmentos, interruptores y
  botones del tema oscuro en `App.axaml`. Lo que el sistema no sabe hacer (atajo, pantalla
  completa, apartarse) no aparece. «Ajustes…» e «Historial de consumo…» en el menú. La WPF no cambia.

## 0.10.0 — 15-dic

- **Aviso de actualización**: una vez al día mira la última Release en GitHub; si hay una versión
  nueva avisa una vez y pone «Actualizar a la X» en el menú. Al aceptar la descarga, comprueba su
  SHA-256 y la versión, y la instala sola (cierra, instala y vuelve a abrir), sin tocar los ajustes.
  `Pulso.exe --actualizar` desde una terminal. Se apaga en Ajustes. `docs/diseno/actualizar.md`.
- **Instalación recuperable** desde el zip: la versión nueva se prepara al lado y solo al final
  reemplaza a la instalada; si falla, vuelve la anterior y se abre.
- `publicar.yml`: la etiqueta debe ser `vX.Y.Z`, coincidir con la versión del proyecto y llegar al
  script por variable.
- Revisión de seguridad de Codex sobre la actualización, con sus cuatro arreglos. 118 pruebas.

## 0.9.1 — 14-dic

- **Avalonia igualada con la WPF en Windows** (paso 2 del plan): los avisos salen como notificación
  de Windows (globo de un icono propio que se quita a los 10 s; el icono de bandeja de Avalonia no
  tiene globos), y tiene «Apartarse al pasar el ratón». En Linux y macOS la opción no aparece.
- Apartarse: al volver se queda a opacidad total en vez de quitar el modo transparente (quitarlo
  dejaba la ventana atenuada en Avalonia).
- `--probar-aviso` en las dos interfaces: un aviso de muestra a los 3 s.

## 0.9.0 — 14-dic

- **Ya no tapa el trabajo**: nuevo ajuste **Posición**. De serie, **detrás de las ventanas** (como
  los widgets de macOS y el «On desktop» de Rainmeter): nunca tapa una ventana, y se asoma delante
  con Ctrl+Alt+P, el icono de la bandeja o un aviso, sin robar el foco; vuelve atrás al usar otra
  ventana o a los 10 s. «Encima de todo» queda como opción. Sustituye a «Siempre visible».
- **Apartarse al pasar el ratón** (opcional): cuando está delante, casi transparente y los clics
  pasan a la ventana de abajo; con Ctrl se usa.
- Al abrirse ya no toma el foco. Decisión y fuentes en `docs/diseno/posicion.md`. 93 pruebas.

## 0.8.2 — 14-dic

- **La WPF respira con un tercio del coste**: el mismo dibujo por medio píxel que Avalonia (un tic a
  15 fps que solo mueve la gota cuando avanza medio píxel de pantalla) en vez del reloj de animación
  que redibujaba 15 veces por segundo. Respirando: **3,1 % de un núcleo** (antes 8,6 %); en reposo,
  igual. Avalonia, en la misma medición: 6,0 %.

## 0.8.1 — 14-dic

- **Avalonia respira a la mitad de coste que la WPF**: la gota solo se redibuja cuando avanza medio
  píxel de pantalla (unos 2 dibujos por segundo en vez de 15), igual de suave a la vista. Medido con
  el equipo en calma: 4,5 % de un núcleo respirando (WPF: 8,6 %; antes, Avalonia 16,2 %). Una
  animación del compositor de Avalonia salió peor (26,2 %: dibuja a la frecuencia de la pantalla).
- `instalar.ps1`: si `dotnet` no está en el PATH lo busca en `DOTNET_ROOT` y en `Program Files`, y
  si no está instalado avisa con el comando de `winget` en vez de fallar con un error de PowerShell.
- `medir-comparar.ps1 -Control`: mide también Avalonia activo sin respirar; carpeta propia por
  ejecución y limpieza aunque se interrumpa.
- **Revisión de seguridad y de código de la interfaz Avalonia, hecha por Codex**
  (`docs/seguridad/auditoria.md`): 12 hallazgos, ninguno alto; 11 corregidos (arranque en Linux con
  `XDG_CONFIG_HOME` relativo y `Exec` mal escapado, la captura podía encender proveedores o la sonda,
  plazo de descarga, hoja de Codex dañada, respiración y gesto a la vez, WPF y Avalonia pisándose la
  configuración, captura fallida colgada, Alt+F4 dejaba la app viva). Los que estaban también en la
  WPF, arreglados en las dos; Codex verificó los arreglos en una segunda pasada. 88 pruebas.

## 0.8.0 — 14-dic

- **Interfaz en Avalonia, experimental** (`app/Pulso.Avalonia`, fase 1 de
  `docs/multiplataforma.md`): las cinco vistas, los 14 personajes, medidor, proyección, menú,
  bandeja y `--captura` con los mismos argumentos que la WPF; capturas iguales. Lo propio de cada
  sistema en `Sistema.cs` (Windows, Linux, macOS). Compila en los tres en la CI. **Windows sigue
  con la WPF**: Avalonia gasta ~40 % más de CPU y ~18 MB más en la primera medición.
- Datos de ejemplo de las capturas y `Textos.Falta` pasan al núcleo (`Ejemplos.cs`), compartidos.
- `scripts/medir-comparar.ps1`: consumo de las dos interfaces en las mismas condiciones.
- 69 pruebas.

## 0.7.0 — 14-dic

- **Repo público** con licencia **MIT** (`LICENSE`); Clawd y las mascotas de Codex, fuera de la
  licencia (`NOTICE.md`). `SECURITY.md` para reportar vulnerabilidades.
- **Auditoría de seguridad** (`docs/seguridad/auditoria.md`), con sus arreglos y pruebas:
  - La sonda de Claude y `codex app-server` corren en una carpeta privada del usuario (0700), no en
    la temporal compartida (en Linux/macOS otro usuario podía plantar hooks).
  - El modelo de la sonda se valida: un valor manipulado en `config.json` ya no ejecuta órdenes.
  - Descarga de hojas de Codex con tope de 8 MB y firma WebP comprobada.
  - CSV exportado sin fórmulas ni columnas rotas.
  - CI con acciones fijadas por SHA y permisos de solo lectura.
- **Multiplataforma (núcleo)**: los procesos se lanzan bien en Linux/macOS (`sh -c` con
  `ArgumentList`) y la línea de estado escribe en la misma carpeta que el widget en cada sistema.
  CI: Linux en cada PR; Linux, Windows y macOS a mano. Plan de la interfaz: `docs/multiplataforma.md`.
- **Releases**: al subir una etiqueta `vX.Y.Z` se publica el zip para Windows con su SHA-256;
  `instalar.ps1` instala desde el zip (sin SDK, con el Desktop Runtime) o desde el código.
- README para cualquiera (instalación, privacidad, contribuir, resumen en inglés).
- 62 pruebas (antes 42).

## 0.6.0 — 13-dic

- **Proyección de agotamiento**: «a este ritmo, sin margen a las HH:mm» con el ritmo de la última
  hora, si se agotaría antes de renovarse; una notificación por ventana.
- **Ocultar en pantalla completa** (vídeo, juego, presentación); vuelve solo.
- **Tamaño** del widget: 80, 100, 125 o 150 %.
- **Atajo global Ctrl+Alt+P** para mostrar u ocultar.
- Instrucciones completas: `README.md`, `AGENTS.md`, `DESIGN.md`, `docs/inventario.md`.

## 0.5.0 — 13-dic

- Personajes **Vela** y **Reloj de arena** (Blender, vivos).
- **Clawd** (Claude Code) en píxeles dibujado en código; **8 mascotas oficiales de Codex** leídas de
  su hoja de sprites (descarga al elegirlas). Uso interno.
- Gestos: «trabajando» mientras gasta, reposo, salto al volver.

## 0.4.0 — 13-dic

- Ventanas de **Ajustes** e **Historial** (gráfica 24 h / 7 días, tabla por día, CSV).
- **Personaje por servicio**, avisos de Windows con umbral, transparencia, incidencias en el historial.
- Estrés de memoria: sin fugas en la interfaz.

## 0.3.0 — 13-dic

- Vistas **Dúo, Lista, Tira, Compacta y Solo el muñeco**; una gota por servicio.
- **Cómo medir**: lo que queda, lo usado o como cada servicio.
- Menú oscuro propio. La sonda ya salta mientras se trabaja (límite de frecuencia en vez de calma).

## 0.2.0 — 13-dic

- Núcleo con proveedores enchufables: Claude (línea de estado + **sonda** para la app de escritorio),
  Codex (`codex app-server`) y proveedores por archivo.
- Historial de consumo (JSONL, 90 días); todo muestra lo que queda; pruebas y CI.

## 0.1.0 — 13-dic

- Primer widget WPF con la Gota, Pulso y Bit; Claude por la línea de estado, Codex por su servidor.
