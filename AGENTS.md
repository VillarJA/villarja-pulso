# Reglas de Villar JA Pulso

Widget de escritorio para Windows que muestra cuánto queda de los límites de Claude Code, Codex y
otros servicios, con un personaje. De Villar JA, **público con licencia MIT** desde el 14-dic-2026
(lo que se suba lo ve cualquiera). Léase con `README.md` (uso),
`DESIGN.md` (diseño) y `docs/relevo.md` (estado y siguiente paso).

## Antes de tocar nada

- Estado y siguiente paso: `docs/relevo.md`. Lo que tiene y no tiene el proyecto: `docs/inventario.md`.
- Marca de Villar JA (`corporate/villarja-marca`): se hereda y se adapta a la función, no al gusto.
  El sistema propio del widget está en `DESIGN.md`.
- Secretos: no hay. Pulso **no lee credenciales** (ni `~/.claude/.credentials.json` ni `~/.codex/auth.json`).
  No añadir nada que las lea.

## Estructura

| Carpeta | Qué | Reglas |
|---|---|---|
| `nucleo/Pulso.Nucleo` | Proveedores, análisis, historial, configuración (`net11.0`, sin WPF) | Toda la lógica que se pueda probar va aquí, con su prueba |
| `app/Pulso` | Widget WPF (`net11.0-windows`): ventana, `Muneco`, `Medidor`, personajes, Ajustes, Historial | Sin lógica de negocio; colores y estilos de `App.xaml`/`Estilos.xaml` |
| `app/Pulso.Avalonia` | La interfaz en Avalonia (`net11.0`, experimental, fase 1 de `docs/multiplataforma.md`); lo propio de cada sistema en `Sistema.cs` | Mismo aspecto que la WPF (compararlo con `--captura`); nada que solo compile en Windows |
| `tests/Pulso.Pruebas` | xUnit v3 sobre el núcleo | Se corre en Linux en la CI |
| `tests/Pulso.Interfaz.Pruebas` | La interfaz Avalonia sin pantalla (Avalonia.Headless + Skia), con capturas | En la CI de los tres sistemas; `PULSO_CAPTURAS` dice dónde guardar |
| `arte/blender` | `sprites.py`: personajes de Blender (Gota, Vela, Reloj, Pulso, Bit) | Render local, sin coste |
| `instalador` | `pulso.iss` (Inno Setup 7: Setup.exe por usuario, con .NET dentro), `compilar.ps1` y `probar.ps1` | Inno se baja con SHA-256 fijado; las imágenes del asistente salen de la Gota |
| `scripts` | Instalar, desinstalar, línea de estado, diagnóstico, consumo, estrés | Los `.ps1`, **solo ASCII** (PowerShell 5.1 estropea los acentos) |
| `docs` | Diseño, proveedores, ficha del personaje, propuestas, relevo | |
| `arte/salida` | Capturas y renders intermedios | Ignorada por git |

## Comandos

```powershell
dotnet build app/Pulso/Pulso.csproj -c Release           # compilar
dotnet build app/Pulso.Avalonia/Pulso.Avalonia.csproj -c Release   # interfaz Avalonia
dotnet test --project tests/Pulso.Pruebas                # pruebas (180)
dotnet test --project tests/Pulso.Interfaz.Pruebas       # interfaz Avalonia sin pantalla (16)
& scripts\instalar.ps1                                   # publicar en %LOCALAPPDATA%\Programs y arrancar
& scripts\estado.ps1                                     # diagnóstico
& scripts\consumo.ps1                                    # consumo del widget e historial
& scripts\medir-todo.ps1                                 # CPU y memoria por modo (en la terminal real)
& scripts\estres-memoria.ps1                             # fugas de la interfaz
& scripts\medir-comparar.ps1                             # WPF contra Avalonia, mismas condiciones
Pulso.exe --captura x.png [--vista …] [--personaje …] [--medida …] [--tamano …] [--uso n] [--menu] [--ventana ajustes|historial]
```

- **Ver el diseño con `--captura`**, no capturando el escritorio. No arranca proveedores ni guarda la
  configuración; usa datos de ejemplo.
- **Medir en la terminal real** (`run_in_terminal` o la del usuario). En el sandbox de Claude, WPF no
  tiene GPU y las cifras salen infladas. Mirar antes la carga del equipo: con la CPU al 100 % por
  otras apps, las mediciones no valen.
- Instancia aislada para pruebas: `PULSO_DATOS` y `PULSO_CONFIG` (no choca con la instalada).

## Reglas que salen de errores ya cometidos

- **Nada se anima en reposo.** Una animación continua en WPF cuesta 8–12 % de un núcleo. El muñeco
  solo respira o hace su gesto mientras su servicio gasta (`Activo`), a 15 fps o menos; los relojes
  de animación con `FillBehavior.Stop`. **Lo que se mueve poco, por pasos**: la ventana es
  transparente y cada dibujo la compone entera, así que la respiración solo cambia la posición cuando
  avanza medio píxel de pantalla (~2 dibujos/s): 3,1 % en vez de 8,6 % (WPF), 4,5 % en vez de 16,2 %
  (Avalonia). Una animación del compositor de Avalonia fue peor (26 %: dibuja a la frecuencia de la
  pantalla). Medir el consumo tras cualquier cambio visual (meta: reposo
  ≤ 1 % de un núcleo).
- **Disparadores por actividad: límite de frecuencia, no «esperar calma».** Mientras se trabaja los
  registros se escriben sin parar y la calma no llega nunca (la sonda no saltaba).
- **La sonda de Claude cuesta dinero** (~0,001–0,004 USD equivalentes). Como mucho una cada N min y
  solo con actividad; `--no-session-persistence` (no se dispara a sí misma) y `--setting-sources
  project` en una carpeta vacía (no ejecuta los hooks del usuario). No probarla en bucle.
- **Todo muestra lo que queda** (o lo usado si el usuario lo elige), con la etiqueta al lado. La cifra,
  la barra y el personaje nunca se contradicen.
- **`settings.json` de Claude Code se edita con `scripts/poner-statusline.mjs`** (Node), nunca con
  PowerShell 5.1: lo leyó como ANSI y estropeó los «—» de `autoMode`.
- **El widget se arranca por `explorer.exe`**: con `Start-Process` moría al cerrar la terminal.
- **Personajes de marcas ajenas (Clawd, las mascotas de Codex)**: el repo es público desde el
  14-dic-2026 y Edwin decidió mantenerlos. No están cubiertos por la licencia MIT (ver `NOTICE.md`),
  nunca van en promoción ni en la marca de Villar JA, y no son el personaje de serie. Las hojas de
  Codex no se versionan: se descargan del sitio de Codex al elegirlas. Clawd se dibuja en código
  (`PersonajeClawd.cs`), no se copia como imagen. Si Anthropic u OpenAI lo piden, se quitan.
- **Repo público**: nada de rutas, cuentas ni datos personales en código o documentos nuevos; los
  procesos que se lanzan corren en `Rutas.Sonda`/`Rutas.CodexTrabajo` (privadas), nunca en la
  carpeta temporal compartida; todo valor de la configuración que llegue a una línea de comandos se
  valida (`Config.ModeloValido`). Auditoría: `docs/seguridad/auditoria.md`.
- **Contraste**: textos con los tokens del tema oscuro (`#EDEDED`, `#A8A8A8`), mínimo 12 px; el rojo
  de la marca no va en texto sobre oscuro (no llega a 4,5:1).

## Al terminar una tarea

1. `dotnet test --project tests/Pulso.Pruebas` en verde y, si se tocó la interfaz, capturas con
   `--captura` revisadas.
2. Si cambió algo visual o de proveedores: medir el consumo (`scripts\medir-todo.ps1`).
3. Subir la versión en `app/Pulso/Pulso.csproj` y anotar en `CHANGELOG.md`.
4. Actualizar `docs/relevo.md`, commit y push. Nada queda solo en local.
5. Para publicar una versión: etiqueta `vX.Y.Z` en `main` **igual a la `<Version>` de
   `app/Pulso/Pulso.csproj`** (si no, `publicar.yml` se niega; el aviso de actualización se fía de
   ella) y push de la etiqueta (`publicar.yml`
   compila y crea la Release con el zip).
