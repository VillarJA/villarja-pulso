# Relevo — Villar JA Pulso

> Última sesión: 21-dic-2026 (Claude Code, Opus 5.5) · versión **0.14.2** (publicada el 21-dic) (instalada: 0.11.1, WPF) · **repo público, MIT**

## Objetivo

Widget de escritorio para Windows con un personaje que muestra cuánto queda de los límites de
Claude Code, Codex y otros servicios. Premium y de consumo mínimo. Público desde el 14-dic-2026
para que otros lo usen. Uso: `README.md`; reglas:
`AGENTS.md`; diseño: `DESIGN.md`; cambios: `CHANGELOG.md`.

## Estado

- **Funciona instalado** en el equipo de Edwin (`%LOCALAPPDATA%\Programs\VillarJA Pulso`), con la
  línea de estado de Claude Code puesta. Lee Claude aunque se use la app de escritorio (sonda) y
  Codex en vivo.
- **Vistas**: Dúo, Lista, Tira, Compacta, Solo el muñeco. **Cómo medir**: queda / usado / como
  cada servicio. **14 personajes** (Gota, Vela, Reloj, Pulso, Bit, Clawd, 8 de Codex), uno por
  servicio. **Ajustes** e **Historial** en ventanas. Avisos con umbral, **proyección de
  agotamiento**, **ocultar en pantalla completa**, **tamaño**, **atajo Ctrl+Alt+P**, transparencia.
- **Consumo (0.7, terminal real, 14-dic 09:09, 90 s tras 4 min de arrancar)**: 0,75 % de un
  núcleo (0,09 % del total), 61 MB. La carga del equipo subió al 100 % durante la muestra
  (Defender, OneDrive, ffmpeg): la cifra puede ir algo alta. Sonda desde `Datos\sonda` y Codex desde
  `Datos\codex`: funcionan (sonda ok, 0,0021 USD; Codex en vivo).
- **Consumo (0.6, terminal real, 90 s tras arrancar)**: 0,97 % de un núcleo (0,12 % del total),
  59 MB. Hoy, 25 sondas de Claude: 0,020 USD equivalentes en total.
- **Memoria**: sin fugas en la interfaz (estrés de 348 cambios, privada plana en 66–74 MB). En uso
  real se vio 70 → 80 MB en 15 min con proveedores activos; el máximo del día fue 80 MB. Sin
  confirmar si se estabiliza: mirar `scripts\consumo.ps1 -Dias 1` mañana.
- 187 pruebas (xUnit v3) y 16 de interfaz; CI en Linux en PR, los tres sistemas a mano; Release con etiqueta.

## Decisiones (con su porqué)

| Decisión | Por qué |
|---|---|
| Sonda de Claude con `claude -p` | La app de escritorio no ejecuta la línea de estado, los hooks no reciben límites y `api/oauth/usage` da 403 con la cuenta del Team |
| Nada se anima en reposo | Una animación continua en WPF cuesta 8–12 % de un núcleo |
| Límite de frecuencia, no «esperar calma» | Mientras se trabaja la calma no llega y la sonda no saltaba |
| Todo muestra lo que queda (o lo usado, a elegir) con etiqueta | Auditoría de variantes: cifra y Gota se contradecían |
| Clawd dibujado en código; hojas de Codex descargadas, no versionadas | Son de Anthropic y OpenAI; al publicar el repo Edwin decidió mantenerlos, fuera de la licencia (`NOTICE.md`) |
| Repo público con MIT | Para que otros lo usen (Edwin, 14-dic-2026) |
| Procesos lanzados en carpeta privada, modelo validado | Auditoría del 14-dic-2026 |
| `settings.json` con Node; widget arrancado por `explorer.exe`; `.ps1` en ASCII | Errores reales del 13-dic (ver `AGENTS.md`) |

## Hecho el 14-dic-2026 (0.7)

- **Memoria validada**: máximo 80 MB el 13-dic y 81 MB el 14-dic; CPU media 0,34 % de un núcleo.
  Estable: cerrado.
- **Auditoría de seguridad** (`docs/seguridad/auditoria.md`): 7 hallazgos corregidos con pruebas
  (lo grave: la sonda corría en la temporal compartida, en Linux/macOS otro usuario podía plantar
  hooks; y el modelo de `config.json` iba sin validar a `cmd /c`). Historial de git sin secretos.
- **Público**: `LICENSE` (MIT), `NOTICE.md` (Clawd y Codex fuera de la licencia; Edwin decidió
  mantenerlos), `SECURITY.md`, README para cualquiera, `publicar.yml` (Release con zip al subir
  etiqueta), `instalar.ps1` también desde el zip.
- **Multiplataforma**: núcleo listo (procesos y rutas en Linux/macOS); plan de la interfaz y de las
  pruebas en `docs/multiplataforma.md`.

Publicado el 14-dic-2026: repo **público**
(<https://github.com/VillarJA/villarja-pulso>), Release
[v0.7.0](https://github.com/VillarJA/villarja-pulso/releases/tag/v0.7.0) con zip y SHA-256; CI
manual en Linux, Windows y macOS en verde; secret scanning con push protection, Dependabot, avisos
privados y regla en `main` (sin borrar ni forzar push). **leggin2020** (Alex Oller) invitado como
colaborador: con permiso de escritura, porque en un repo de cuenta personal no hay otro.

## Hecho el 14-dic-2026 (0.8): fase 1 de Avalonia

- Plan acordado con Edwin (sin Mac ni equipo para máquina virtual): **Windows sigue con WPF**;
  Avalonia al lado, probada y medida en esta PC; Linux por CI y GitHub Codespaces con escritorio;
  macOS por CI y por quien tenga Mac. WPF se retira solo si Avalonia gasta ≤ 1 % en reposo y se ve
  igual.
- `app/Pulso.Avalonia`: vistas, personajes, medidor, menú, bandeja y `--captura` con capturas
  iguales a la WPF (comparadas en `arte/salida/comparar`, no versionado). `Sistema.cs` por sistema.
- Primera medición (`scripts\medir-comparar.ps1`) con el equipo al 100 % por MemPalace: Avalonia
  ~40 % más CPU y ~18 MB más (detalle en `docs/multiplataforma.md`).
- Segunda medición (11:55, sin MemPalace pero con la carga al 79–100 % por las apps abiertas), tras
  comprobar con una grabación que el personaje respira en `--activo` en las dos: respirando, WPF
  11,8 % y Avalonia 14,6 % de un núcleo (~23 % más); en reposo, ruido (WPF 5,1 %, Avalonia 3,0 %).
  Avalonia, 8–18 MB más. La diferencia está en la animación.
- **0.8.1**: Avalonia respira redibujando solo cada medio píxel de pantalla. Con el equipo en calma:
  4,5 % de un núcleo respirando (WPF 8,6 %; Avalonia antes 16,2 %; compositor 26,2 %, descartado).
  Control activo sin respirar: 1,9 %. Tabla en `docs/multiplataforma.md`.
- `instalar.ps1` ya no revienta si `dotnet` no está en el PATH (lo busca en `DOTNET_ROOT` y
  `Program Files`; si falta, avisa con el comando de `winget`). Probado en los tres casos.
- **0.9.0**: Posición. De serie **detrás de las ventanas** (no tapa el trabajo; se asoma con
  Ctrl+Alt+P, la bandeja o un aviso y vuelve atrás solo), «Encima de todo» como opción, y
  «Apartarse al pasar el ratón» opcional (solo WPF). Investigación y decisión con Edwin en
  `docs/diseno/posicion.md`; probado en el escritorio con una instancia aislada. Pendiente:
  «Acoplado a un borde» (appbar) y apartarse en Avalonia.
- **0.8.2**: la WPF respira con el mismo dibujo por medio píxel: 3,1 % de un núcleo respirando
  (antes 8,6 %); Avalonia, en la misma medición, 6,0 %. Comprobado con una grabación que respira.
- Auditoría de seguridad y revisión de código de la interfaz Avalonia, hechas por Codex
  (`codex exec -s read-only`): 12 hallazgos, ninguno alto, 11 corregidos y probados; el de los avisos
  de Avalonia en Windows, aceptado (tabla en `docs/seguridad/auditoria.md`). WPF y Avalonia ya no
  pueden abrirse a la vez (mismo mutex). Segunda pasada de Codex: 3 parciales y 1 nuevo, corregidos. 88 pruebas.

## Hecho el 15-dic-2026: PR #1 integrado (0.12.0)

- PR #1 de Alex Oller (leggin2020): el fallo era real (con solo la app de escritorio, `claude.exe`
  está en `%LOCALAPPDATA%\Claude-Data\…\claude-code\<versión>\…` y Pulso no lo encontraba). Se
  integró la idea en el núcleo (`Ejecutables.cs`, proveedor Antigravity), no el PR tal cual: traía un
  vigilante en PowerShell que quedaba vivo (~90 MB) y reiniciaba Pulso. Comprobado en este equipo
  sin PATH ni npm: encuentra el `claude.exe` 2.1.345 y el `codex.exe` de la app y los ejecuta.
  Medido (terminal real, instancia aislada): 2,6 % de un núcleo el primer minuto, 59 MB, ningún
  proceso hijo vivo. 162 pruebas.
- `.github/CODEOWNERS` (`* @VillarJA`): los PR de fuera piden revisión y avisan. Si aun así no llega
  correo, revisar en GitHub → Settings → Notifications el correo de la cuenta y «Watch» del repo.

## Hecho el 15-dic-2026: Muse Code y «Actualizar ahora» visible (0.13.0, publicada)

- Proveedor Muse Code (`muse usage --json`), con el formato de la captura real que publicó ClaudeBar.
  Muse no está instalado en el equipo de Edwin: **sin probar con una cuenta real**. Muse no trae
  mascota. Antigravity y Muse comparten `PorComando`.
- «Actualizar ahora» (clic derecho) refresca los datos, no busca versiones: ahora los muñecos
  respiran mientras lee y el estado dice «actualizando…» / «al día». Compila y pasa pruebas en las
  dos interfaces; **no visto aún en pantalla**. El consumo en reposo no cambia (no hay animación
  nueva fuera de la lectura). 172 pruebas.

## Hecho el 17-dic-2026: instalador de Windows y «Acerca de» (0.14.0, publicada)

- **Instalador** `Pulso-v0.14.0-win-x64-setup.exe` (Inno Setup 7.1.1, `instalador/`): por usuario,
  sin administrador, con .NET dentro (55 MB; 168 MB instalado). Revisa Claude Code, Codex y Node y
  deja elegir línea de estado, arranque con Windows e icono. Decidido con Edwin («¿qué
  recomiendas?», sin administrador): `docs/diseno/acerca-e-instalador.md`.
- **Aviso de actualización**: desde la 0.14 prefiere el instalador (silencioso, `/TASKS=`); las
  0.10–0.13 siguen actualizando con el zip (el de Edwin, 0.13, lo hará así).
- **`Pulso.exe --cerrar`** (`Cierre.cs`): señal con nombre por carpeta; la usan instalador y
  desinstalador. La CI lo destapó: matar por ruta con PowerShell no funcionaba y Pulso solo
  escuchaba tras construir la ventana; ahora escucha desde `App.OnStartup`.
- **«Acerca de Pulso…»** en WPF y Avalonia (versión, compilación, si hay otra, enlaces).
- CI manual por sistema (`sistemas`: todos/windows/linux/macos). La de Windows compila el
  instalador, instala, actualiza con Pulso abierto y desinstala limpio (`instalador/probar.ps1`).
- Consumo con .NET dentro: igual que la normal dentro del ruido (3,0/4,2 % contra 2,7/6,0 %; 57 MB
  contra 51–62 MB; equipo al 100 % por otras apps). El primer arranque tras instalar sube (Windows
  revisa los archivos nuevos).
- README revisado para publicar: descarga del instalador arriba, requisitos sin .NET, versión,
  actualizar, desinstalar, SmartScreen.
- **Sin ver aún**: las páginas del asistente de instalación en pantalla (solo se probó en silencio
  en la CI).

## Hecho el 21-dic-2026: issue #2 (0.14.1, publicada)

- **Issue #2 de Alex Oller**: dos Antigravity en el widget y en Ajustes. Causa: el `vigilar.ps1`
  de su PR #1 dejó `proveedores\antigravity.json`, y desde la 0.12 también está el proveedor
  integrado con el mismo id; `Catalogo` añadía los dos. Ahora `Catalogo.Agregar` descarta un id
  repetido (gana el integrado). Prueba `CatalogoPruebas` (falla sin el arreglo). Ajustes ya no dice
  «Por archivo.» de Antigravity y Muse: `PorComando.Fuente`. Capturas revisadas (Ajustes y Lista con
  un `codex.json` sobrante). Sin medir consumo: no cambia nada que se dibuje en reposo.
- Respuesta en el issue con la causa y que puede borrar el `antigravity.json` sobrante.
- Release [v0.14.1](https://github.com/VillarJA/villarja-pulso/releases/tag/v0.14.1) con instalador, zip,
  Linux y macOS (`publicar.yml` en verde). Las instaladas se actualizan solas con el aviso diario.

## Hecho el 21-dic-2026: Codex sin detectar (0.14.2, publicada)

- Aviso de Alex Oller (fuera de GitHub): Codex no se detecta. Dos causas, las dos corregidas:
  1. **App de Codex MSIX**: `codex.exe` va en `C:\Program Files\WindowsApps\OpenAI.Codex_*\app\resources`
     (no se deja listar) y una instalación nueva no deja copia en `%LOCALAPPDATA%\OpenAI\Codex\bin`
     (la de este equipo es del 7-nov, de la instalación anterior). `Entorno.Paquetes` lee
     `PackageRootFolder` del registro; comprobado aquí: sin PATH ni npm encuentra la MSIX y su
     `app-server` responde a `account/rateLimits/read`.
  2. **`vigilar.ps1` de la rama del PR #1** apagaba Codex en `Apagados` y solo él lo encendía.
     `RestosVigilar`: al arrancar enciende sus `Automaticos` de `detectados.json` y lo retira; la WPF
     cambia a `Pulso.exe` un `Run` que lance `vigilar.ps1`.
- **Instalador** (pedido de Edwin: que no tenga los mismos errores): `HayCodex`/`HayClaude` miran las
  apps MSIX (`Packages\OpenAI.Codex_*`, `Packages\Claude_*`), npm y `~/.codex/sessions`; al terminar
  cambia a `Pulso.exe` un arranque con `vigilar.ps1`. `probar.ps1` siembra los dos casos y lo comprueba
  (restaura el `Run` del equipo al final). Compilado en local (Inno 7.1.1); la prueba de punta a
  punta, en la CI de Windows.
- CI de Windows en verde con los dos casos; Release
  [v0.14.2](https://github.com/VillarJA/villarja-pulso/releases/tag/v0.14.2) publicada y aviso a Alex en
  el issue #2 (le pedimos la línea `[codex]` de `pulso.log` si sigue sin leer).
- Visto de paso: el Pulso instalado de Edwin (0.11.1) dice hoy «Codex no responde: último dato de su
  registro»; se actualiza con el aviso diario. Mirar si sigue tras actualizar.

## Hecho el 28-dic-2026: PR #3 de Dependabot

`softprops/action-gh-release` 3.0.6 → 3.1.0 en `publicar.yml` (solo la publicación; la app no cambia).
La CI del PR no ejecuta ese paso: **se estrena con la próxima etiqueta**. La 3.1.0 falla si dos
archivos se llaman igual o si no puede confirmar una subida; si pasa, mirar los archivos de la Release
antes de relanzar.

## Pendiente

Orden acordado con Edwin (14-dic-2026): 1 CI en los tres sistemas · 2 igualar Avalonia con la WPF
en Windows (avisos visibles, apartarse) · 3 Ajustes e Historial en Avalonia · 4 Linux · 5 macOS ·
6 decidir si Avalonia sustituye a la WPF · 7 acoplado a un borde · 8 inventario y propuestas ·
9 firma del zip. En paralelo, Edwin usa «Detrás» en el día a día.

- **Paso 2 hecho** (14-dic, 0.9.1): Avalonia avisa con una notificación de Windows y tiene
  «Apartarse». Probado en el escritorio con instancias aisladas. **Sin verificar a la vista**: en el
  equipo de Edwin no sale ninguna notificación, tampoco la de la WPF (probablemente «No molestar» o
  las notificaciones de Pulso silenciadas); `Pulso.exe --probar-aviso` lanza una de muestra.
- **15-dic, tarde**: Edwin vio que «Solo el muñeco» enseñaba un solo personaje y los puntos parecían
  ojos. Corregido en 0.11.1: un personaje por servicio con su punto (comprobado también con tres
  proveedores). Publicada con su visto bueno y su Pulso actualizado solo de 0.11.0 a 0.11.1. Dijo también que la Luciérnaga no salía en las opciones; en Ajustes y en el menú sí está.
- **15-dic, 12:20**: Release [v0.11.0](https://github.com/VillarJA/villarja-pulso/releases/tag/v0.11.0)
  publicada (Windows, Linux, macOS arm64 y x64; los 4 SHA-256 verificados). El Pulso de Edwin se
  actualizó **solo** de 0.10.0 a 0.11.0 con `--actualizar`: primera prueba real del aviso de
  actualización sobre la instalación de verdad.
- **Paso 9 (investigado)**: `docs/firma.md`. Gratis: SignPath Foundation (código abierto; el editor
  sale como «SignPath Foundation»; pide página de política de firma, MFA y aprobación manual).
  Azure Artifact Signing no admite República Dominicana. Plan B: Certum Open Source (€25–69/año).
  Pendiente la decisión de Edwin.
- **Paso 8 (15-dic)**: inventario aprobado por Edwin (`docs/estado.md` generado; señala que faltan
  el modelo de amenazas y el dictamen de `/seguridad`). De las propuestas, hechos el horario sin
  avisos (opcional, apagado de serie) y anclar a una esquina, en las dos interfaces y probado en el
  escritorio. Luciérnaga hecha (luz cálida, elegida por Edwin entre dos direcciones), en las dos
  interfaces; probada en el widget.
- **Paso 7 hecho** (15-dic, en 0.11.0, sin publicar): «Acoplado a un borde» en la WPF (abajo de
  serie, con personaje; decidido con Edwin). Appbar de Windows: probada en el escritorio real (el
  área de trabajo baja 44 px y vuelve al cerrar). De paso: Alt+F4 en la WPF dejaba la app viva sin
  ventana; corregido. No instalada aún en el equipo de Edwin (tiene la 0.10.0).
- **Paso 6**: Edwin aceptó mantener la WPF en Windows (15-dic).
- **Paso 5 hecho** (15-dic, en 0.11.0, sin publicar): macOS experimental. `.app` arm64/x64
  empaquetada desde Linux en la publicación; `instalar-mac.sh` (recuperable, quita cuarentena, firma
  ad hoc) y `desinstalar-mac.sh`. La CI de macOS la instala, la abre de verdad y la desinstala; la
  de Linux, igual con Xvfb. CI [49553713313](https://github.com/VillarJA/villarja-pulso/actions/runs/49553713313)
  en verde en los tres (macOS hubo que relanzarlo: el primer intento no consiguió máquina en 15 min);
  las capturas de la app real en Linux y macOS son iguales a Windows. **Falta**: alguien con Mac
  que la pruebe a mano, y publicar v0.11.0 (Edwin prefirió dejarla para después).
- **Paso 6 (en curso)**: propuesta a Edwin, mantener la WPF en Windows. Con la medición en calma
  de las 13:10, Avalonia respirando 6,0 % contra 3,1 % y 18 MB más; además le faltan el aviso de
  actualización y el menú completo en la bandeja. No se pudo volver a medir (equipo al 100 % por
  otros procesos). Pendiente su respuesta.
- **Paso 4 hecho** (15-dic, 0.11.0): Linux experimental. Pruebas de interfaz sin pantalla (14, con
  capturas) en la CI de los tres sistemas; paquete `linux-x64.tar.gz` en la Release con
  `instalar.sh`/`desinstalar.sh` (recuperable), probado de punta a punta en la CI de Linux;
  `.devcontainer` para Codespaces con escritorio. CI manual [49550823718](https://github.com/VillarJA/villarja-pulso/actions/runs/49550823718)
  en verde en los tres sistemas (14/14 de interfaz en cada uno; instalar, actualizar y desinstalar
  en Linux); capturas de Linux y macOS revisadas: iguales, con Inter en vez de Segoe UI. **Falta**: probarlo a mano en un escritorio
  Linux real (Codespaces o un equipo) y publicar la Release v0.11.0.
- **Paso 3 hecho** (15-dic, 0.10.1): Ajustes e Historial en Avalonia, iguales a la WPF (capturas
  lado a lado). Compila en Windows; Linux y macOS se comprueban en el paso 4.
- **Aviso de actualización hecho** (15-dic, 0.10.0, pedido por Edwin): una vez al día mira la
  última Release; al aceptar descarga, verifica SHA-256 y versión, e instala de forma recuperable.
  Revisión de seguridad de Codex con cuatro arreglos. Probado contra la Release real y con un fallo
  forzado. Instalada en el equipo de Edwin. Release [v0.10.0](https://github.com/VillarJA/villarja-pulso/releases/tag/v0.10.0)
  publicada el 15-dic (zip 3,4 MB, SHA-256 verificado; una 0.9.1 la detecta y la verifica). Las
  0.9.x no tienen el aviso: se actualiza una vez a mano.
- **Paso 1 hecho** (14-dic): CI manual [49360786871](https://github.com/VillarJA/villarja-pulso/actions/runs/49360786871)
  sobre `ebef18f` (0.9.0): Linux, Windows y macOS en verde, 93/93 pruebas en cada uno y Avalonia
  compila en los tres.


### Lista al día (17-dic-2026)

1. **Firma del instalador** (SignPath Foundation, gratis para código abierto; `docs/firma.md`): sin
   ella SmartScreen avisa «Editor desconocido» al bajarlo. Es lo que más frena a quien lo instala.
2. Ver el asistente de instalación en pantalla (Edwin) y probar Pulso con el instalador encima de
   una instalación hecha con el zip.
3. `/seguridad` formal (modelo de amenazas y dictamen): ahora hay instalador y desinstalador.
4. Probar a mano en Linux (Codespaces) y en un Mac; un instalador sin comandos también allí
   (.deb/AppImage, .dmg).
5. Publicar en winget (`winget install VillarJA.Pulso`).
6. Notificaciones de Windows que no salen en el equipo de Edwin (¿No molestar?).
7. Muse Code con una cuenta real.
8. CI de macOS: la prueba de actualización falla a veces por el límite de la API de GitHub sin token.
9. Medir el consumo de la franja; menú completo de la bandeja en Avalonia.
10. Android (largo plazo).

## Siguiente paso

Esperar respuesta de Alex con la 0.14.2; que Edwin actualice su Pulso (0.11.1), pruebe el instalador y decida la firma con SignPath.

## Historia corta

- 0.1: widget WPF, Claude por línea de estado, Codex por `app-server`. Error: `instalar.ps1`
  estropeó `settings.json` (PS 5.1) → restaurado, ahora con Node.
- 0.2: núcleo de proveedores, sonda, historial, pruebas, CI. Descubierto: Claude Code de terminal
  estaba con otra cuenta (Max con pago pendiente) → `/login` con el Team.
- 0.3: vistas y medida elegibles, menú oscuro; sonda arreglada (calma que no llegaba).
- 0.4: Ajustes, Historial, personaje por servicio, avisos; estrés de memoria.
- 0.5: Vela, Reloj, Clawd, mascotas de Codex.
- 0.6: proyección, pantalla completa, tamaño, atajo; instrucciones del repo.
- 0.7: auditoría de seguridad, repo público (MIT), Releases, núcleo listo para Linux/macOS.
- 0.8: interfaz en Avalonia (experimental) junto a la WPF; primera comparación de consumo.
