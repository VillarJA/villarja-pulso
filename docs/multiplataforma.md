# Pulso en Windows, Linux y macOS

> **Estado:** plan (14-dic-2026). Hoy Pulso funciona solo en **Windows**. El núcleo ya es
> multiplataforma y sus pruebas pasan en los tres sistemas; falta la interfaz.

## Fase 1 — estado (14-dic-2026, 0.8)

Decidido por Edwin: sin Mac ni equipo para una máquina virtual de Linux. **Windows sigue con WPF**;
Avalonia se construye al lado (`app/Pulso.Avalonia`, `net11.0`) y se compara aquí mismo. Si en
reposo gasta ≤ 1 % de un núcleo y se ve igual, se retira WPF y queda una sola interfaz; si no,
WPF se queda en Windows y Avalonia solo se usa para Linux y macOS.

| Pieza | Estado |
|---|---|
| Vistas (Dúo, Lista, Tira, Compacta, Solo el muñeco), tamaño, transparencia | Hecho. Capturas iguales a la WPF (`--captura`, mismos argumentos) |
| Personajes (5 de Villar JA, Clawd, 8 de Codex), ojos, parpadeo, respiración, gestos | Hecho. Mismos PNG y JSON que la WPF (enlazados, no copiados) |
| Medidor, marca de ritmo, proyección, minigráfica, avisos | Hecho (avisos: `notify-send` en Linux, `osascript` en macOS, notificación de Windows desde 0.9.1) |
| Menú contextual, bandeja, arrastrar, doble clic, posición | Hecho (menú con el tema Fluent oscuro, sin la plantilla propia de la WPF) |
| `ISistema` (`Sistema.cs`): inicio con el sistema, pantalla completa, atajo, abrir carpeta | Windows completo; Linux y macOS: inicio, avisos y carpeta; sin atajo ni pantalla completa |
| Ajustes e Historial (ventanas) | Hecho (0.10.1). Capturas iguales a la WPF; solo cambia la barra de desplazamiento (la fina de Avalonia) |
| CI | Compila y **se dibuja sin pantalla** en Linux, Windows y macOS: 14 pruebas de interfaz (`tests/Pulso.Interfaz.Pruebas`, 0.11) con capturas como artefacto; en Linux además empaqueta, instala, actualiza y desinstala con `instalar.sh` |
| macOS: paquete e instalador | Hecho (0.11): `.app` (arm64 y x64) en la Release, empaquetada desde Linux; `instalar-mac.sh` (recuperable, quita la cuarentena y firma ad hoc) y `desinstalar-mac.sh`; la CI de macOS la instala, la firma, la abre de verdad (captura) y la desinstala. Sin certificado de Apple. Falta que alguien con Mac la pruebe (barra de menús, avisos, inicio de sesión) |
| Linux: paquete e instalador | Hecho (0.11): `Pulso-vX.Y.Z-linux-x64.tar.gz` en la Release, `scripts/instalar.sh` (recuperable) y `desinstalar.sh`; Codespaces con escritorio (`.devcontainer`). Falta probarlo a mano en un escritorio real |

**Consumo, primera comparación** (`scripts\medir-comparar.ps1`, 14-dic 09:42, con el equipo al
100 % por MemPalace indexando: cifras infladas, vale la proporción):

| | CPU en reposo | CPU respirando | Memoria privada |
|---|---|---|---|
| WPF | 2,27 % de un núcleo | 13,3 % | 59–63 MB |
| Avalonia | 3,26 % | 17,9 % | 77–80 MB |

Avalonia gasta ~40 % más de CPU y ~18 MB más.

**Segunda comparación** (14-dic 11:55, sin MemPalace; carga del equipo 79 % al empezar y 100 % al
terminar por las apps abiertas, así que tampoco es una medición en calma). Antes se comprobó que el
personaje respira de verdad en `--activo` en las dos (grabación de 4 s de la zona del widget: la
gota sube y baja 1–2 px):

| | CPU en reposo | CPU respirando | Memoria privada |
|---|---|---|---|
| WPF | 5,10 % de un núcleo | 11,8 % | 64–65 MB |
| Avalonia | 2,99 % | 14,6 % | 72–82 MB |

Respirando, Avalonia gasta ~23 % más de CPU (antes ~40 %); en reposo las dos medidas son ruido de
una sola muestra (la WPF salió por encima). Avalonia pesa 8–18 MB más. Conclusión: la diferencia
está en la animación (un `DispatcherTimer` a 15 fps que mueve la gota en el hilo de la interfaz).

**Tercera comparación, con el equipo en calma** (14-dic 12:30, carga 7 % al empezar; 0.8.1). Se
probaron tres formas de respirar en Avalonia, y un control activo sin respirar:

| | CPU | Memoria privada |
|---|---|---|
| WPF en reposo | 1,67 % de un núcleo | 60 MB |
| Avalonia en reposo | 2,32 % | 81 MB |
| WPF respirando (reloj de animación a 15 fps) | 8,57 % | 64 MB |
| Avalonia activo **sin** respirar (control) | 1,88 % | 74 MB |
| Avalonia respirando, **dibujo por medio píxel** (0.8.1) | **4,53 %** | 75 MB |
| Avalonia respirando, redibujo a 15 fps (0.8.0) | 16,20 % | 78 MB |
| Avalonia respirando, animación del compositor | 26,17 % | 86 MB |

**0.8.2, la WPF con el mismo dibujo por medio píxel** (14-dic 13:10, carga 25 % → 5 %):

| | En reposo | Respirando | Memoria privada |
|---|---|---|---|
| WPF | 2,19 % | **3,07 %** (antes 8,57 %) | 59–63 MB |
| Avalonia | 1,46 % | 5,96 % | 78–80 MB |

Todo el gasto de más al respirar era redibujar: la ventana es transparente y cada dibujo la
compone entera. Con el dibujo por medio píxel (unos 2 por segundo) Avalonia respirando gasta la
mitad que la WPF. En reposo queda ~0,6 puntos por encima y pesa 10–20 MB más. Ajustes e Historial ya están (0.10.1): queda probarla en Linux y macOS (pasos 4 y 5) para decidir si sustituye a la WPF en Windows.

## Qué ya es multiplataforma (0.7)

| Pieza | Estado |
|---|---|
| `nucleo/Pulso.Nucleo` (`net11.0`): proveedores, análisis, historial, configuración | Sí. Pruebas en Linux en cada PR; en Windows y macOS a mano (Actions → ci → *Run workflow*) |
| Rutas de datos | `Environment.SpecialFolder`: `%LOCALAPPDATA%` / `~/.local/share` (o `XDG_DATA_HOME`) / `~/Library/Application Support` |
| Procesos lanzados (`claude`, `codex`) | `cmd /c` en Windows, `sh -c` con `ArgumentList` en Linux/macOS, en una carpeta privada 0700 |
| `scripts/statusline.mjs` y `poner-statusline.mjs` | Node: misma carpeta que el widget en cada sistema |

## Qué falta

| Pieza de Windows | Linux | macOS |
|---|---|---|
| Interfaz WPF (`app/Pulso`) | **Avalonia 12** (una sola interfaz para los tres; WPF se retira) | Avalonia 12 |
| Ventana sin bordes, transparente, siempre encima | Avalonia (`TransparencyLevelHint`, `Topmost`); en Wayland la posición la decide el compositor | Avalonia |
| Bandeja (`NotifyIcon` de WinForms) | `TrayIcon` de Avalonia (StatusNotifierItem; en GNOME hace falta la extensión AppIndicator) | `TrayIcon` → barra de menús |
| Avisos (globo de la bandeja) | `notify-send` / D-Bus `org.freedesktop.Notifications` | `UNUserNotificationCenter` (pide permiso) o `osascript` |
| Iniciar con el sistema (`HKCU\...\Run`) | `~/.config/autostart/villarja-pulso.desktop` | LaunchAgent `~/Library/LaunchAgents/com.villarja.pulso.plist` |
| Atajo global Ctrl+Alt+P (`RegisterHotKey`) | X11: `XGrabKey`. **Wayland: no hay**; se documenta el atajo del escritorio que lance `pulso --alternar` | `RegisterEventHotKey` (Carbon); puede pedir Accesibilidad |
| Ocultar en pantalla completa (`SHQueryUserNotificationState`) | X11: `_NET_WM_STATE_FULLSCREEN` de la ventana activa. Wayland: no hay; opción apagada | `CGWindowListCopyWindowInfo` |
| Vidrio (DWM) | Sin desenfoque; opacidad simple | `NSVisualEffectView` vía `TransparencyLevel.AcrylicBlur` |
| Imágenes WebP de Codex (WIC) | Avalonia usa Skia: lee WebP | Igual |
| Abrir carpeta (`explorer.exe`) | `xdg-open` | `open` |
| CPU y memoria propias (historial) | `Process` de .NET (funciona) | Igual |
| Instalador (`instalar.ps1`) | `instalar.sh`: `dotnet publish -r linux-x64` → `~/.local/share/villarja-pulso`, `.desktop`, línea de estado | `instalar.sh` → `~/Applications/Pulso.app`; sin firma, el usuario la abre con clic derecho → Abrir |
| Release | zip `linux-x64` (luego AppImage o Flatpak) | `.app` en zip `osx-arm64`/`osx-x64`; **firma y notarización** necesitan cuenta de Apple Developer (99 USD/año) |

Lo que no cambia: Claude se lee con la línea de estado y la sonda (`claude -p`), Codex con
`codex app-server`; ambos existen en los tres sistemas.

## Orden de trabajo (≈ 3 sesiones)

1. **Interfaz en Avalonia** (Windows primero, para comparar con la WPF): `app/Pulso.Avalonia`,
   mismas vistas, `Muneco`, `Medidor`, personajes, Ajustes e Historial. Lo que dependa del sistema
   va detrás de una interfaz `ISistema` (bandeja, avisos, inicio, atajo, pantalla completa, abrir
   carpeta) con una clase por sistema. Medir el consumo: la meta sigue siendo ≤ 1 % de un núcleo
   en reposo (Skia puede costar más que WPF; si no se cumple, no se sustituye WPF en Windows).
2. **Linux**: `ISistema` para X11 y Wayland, `instalar.sh`, `.desktop`, zip en la Release.
3. **macOS**: `ISistema`, `.app` con `Info.plist` (`LSUIElement` para no salir en el Dock), Release
   sin firmar; firma y notarización cuando haya cuenta de Apple Developer.

## Cómo se prueba

| Nivel | Qué | Dónde | Coste |
|---|---|---|---|
| 1. Núcleo | `dotnet test --project tests/Pulso.Pruebas` (152 pruebas, incluidas las de seguridad y procesos) | Linux en cada PR; **los tres** con *Run workflow* en Actions | Linux ×1; Windows ×2 y macOS ×10 solo a mano |
| 2. Interfaz sin pantalla | `tests/Pulso.Interfaz.Pruebas` con `Avalonia.Headless` + Skia (hecho en 0.11): cada vista, cada personaje propio, Ajustes (elegir aplica y guarda) e Historial (24 h, 7 días, vacío), con capturas. Se usa la sesión de `Avalonia.Headless` directamente: `Avalonia.Headless.XUnit` 12.2.1 está hecho para xUnit v3 3.x y falla con la 4.x | Los tres sistemas en CI; capturas como artefacto `capturas-<sistema>` | Igual que el 1 |
| 3. Capturas comparadas | `Pulso --captura x.png --vista … --personaje …` en cada sistema y comparación con las de referencia (diferencia de píxeles con tolerancia por las fuentes) | CI, como artefacto del job | Igual |
| 4. Integración del sistema | Bandeja, avisos, inicio con el sistema, atajo, pantalla completa, línea de estado real | **A mano**, con la lista de abajo | — |
| 5. Consumo | `medir-todo` (CPU y memoria por modo) y `estres-memoria` portados a `pwsh` (corre en los tres) | Equipo real, sin carga | — |

Dónde probar a mano:

- **Linux, sin máquina virtual (decidido con Edwin)**: GitHub Codespaces con escritorio
  (`.devcontainer/devcontainer.json`, `desktop-lite`; puerto 6080 en el navegador). Las opciones de
  abajo quedan por si hay un equipo con recursos.
- **Linux**: en este equipo, **WSL 2 con WSLg** (`wsl --install -d Ubuntu-24.04`) para una primera
  vuelta (Wayland a través de WSLg; sin bandeja real). Para la de verdad, una máquina virtual de
  Hyper-V o VirtualBox con **Ubuntu 24.04 (GNOME, Wayland)** y otra sesión **X11** (Xubuntu o
  «Ubuntu en Xorg»), porque el atajo global y la pantalla completa solo existen en X11.
- **macOS**: no se puede virtualizar en un PC (la licencia de Apple solo lo permite en hardware de
  Apple). Opciones: un Mac prestado o propio (cualquier Mac con Apple Silicon), un Mac en la nube
  por horas (MacinCloud, AWS EC2 Mac, mínimo 24 h), o pedírselo a alguien de la comunidad cuando
  el repo sea público. El CI de macOS sirve para los niveles 1–3.

Lista de prueba a mano por sistema:

1. Instalar con el script; el widget aparece y recuerda la posición tras reiniciarlo.
2. Claude: dato por la línea de estado (terminal) y por la sonda; Codex: dato en < 10 s.
3. Cada vista y cada personaje; doble clic; menú contextual; Ajustes e Historial.
4. Bandeja: icono, menú, ocultar y mostrar.
5. Aviso al cruzar el umbral (forzar con un `proveedores/prueba.json` a 90 % usado).
6. Iniciar con el sistema: cerrar sesión y volver a entrar.
7. Atajo y ocultar en pantalla completa (X11, macOS, Windows).
8. Desinstalar: no queda nada salvo los datos (y con la opción de borrar datos, nada).
9. Consumo en reposo ≤ 1 % de un núcleo tras 90 s.

## Decisiones que hay que tomar antes de empezar

- ¿Hay un Mac para probar? Sin él, macOS sale como «experimental» (solo CI).
- ¿Linux con GNOME/Wayland (lo más común) o X11? Determina si el atajo y la pantalla completa
  entran en la primera versión.
- ¿Avalonia también en Windows (una sola interfaz) o WPF se queda en Windows? Recomendado: una sola,
  si el consumo medido lo permite.
