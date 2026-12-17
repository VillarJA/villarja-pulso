# Aviso de actualización

> Pedido por Edwin el 14-dic-2026; decidido «avisa y la instala al aceptar» (0.10.0).

## Qué hace

1. **Una vez al día** (la primera, al minuto de arrancar; nunca más de una en 23 h aunque se
   reinicie) pregunta a `api.github.com` por la última Release de `VillarJA/villarja-pulso`. Sin
   cuenta ni datos del usuario: GitHub ve la IP, la hora y el agente `villarja-pulso`.
2. Si hay una versión **más nueva** (ni borradores ni previas), avisa **una sola vez** por versión
   con una notificación y pone **«Actualizar a la X»** arriba del menú.
3. **Al aceptar** (clic en el aviso o en el menú):
   - descarga el zip y su `.sha256`, **solo** de `github.com/VillarJA/villarja-pulso/releases/download/`,
     siguiendo redirecciones solo a HTTPS de GitHub, con tope de 64 MB;
   - comprueba el **SHA-256** y que `Pulso.exe` traiga **la versión anunciada**;
   - lo descomprime en `%LOCALAPPDATA%\VillarJA\Pulso\actualizacion\<versión>` (carpeta del usuario;
     el zip no puede escribir fuera, *zip slip*);
   - lanza su `scripts\instalar.ps1` con la ruta absoluta de PowerShell y `-SinLineaDeEstado`.
4. El instalador prepara la versión nueva **al lado** (`VillarJA Pulso.nuevo`), cierra Pulso y
   cambia las carpetas; si el cambio falla, **devuelve la anterior y la abre**. La configuración y el
   historial no se tocan.

**Linux y macOS (0.12)**: lo mismo con el paquete de cada sistema (`linux-x64.tar.gz`,
`osx-arm64.tar.gz` u `osx-x64.tar.gz`), descomprimido con `TarFile` (rechaza rutas fuera de la
carpeta). Lanza `/bin/bash instalar.sh` (o `instalar-mac.sh`) con `--sin-linea-de-estado` y, si el
instalador lo entiende, `--pid`, y se cierra solo. El aviso sale con `notify-send` / `osascript`
(sin clic): se actualiza desde el menú. La CI lo prueba de punta a punta en los dos sistemas: una
versión 0.0.1 encuentra la última Release, la instala, la deja abierta y se cierra.

`Pulso.exe --actualizar` hace lo mismo desde una terminal (busca y, si hay versión nueva, instala).
Se apaga en Ajustes → Comodidad → «Buscar actualizaciones».

## Seguridad (revisión de Codex, 14-dic-2026)

Corregido antes de publicar: ruta absoluta de PowerShell; instalación recuperable; la etiqueta de la
Release debe ser `vX.Y.Z` y coincidir con la versión del proyecto (`publicar.yml`), y Pulso
comprueba que el zip trae la versión anunciada (sin esto se podía «actualizar» a una vieja); la
etiqueta pasa al script por variable (inyección).

**Riesgo residual aceptado**: el hash viaja junto al zip, así que comprueba la integridad pero no
la autenticidad: quien controlara la cuenta o las Releases podría sustituir los dos. Mitigación:
cuenta con 2FA, regla en `main`, solo se publica por la CI. Mejora posible sin comprar certificado:
firmar los hashes con una clave propia cuya parte pública vaya dentro de Pulso.

## Comprobado

- Pruebas: versión, JSON de la Release (previas, más viejas, otro origen), hash, redirecciones, zip
  con hash erróneo, sin instalador o con rutas que salen de la carpeta.
- Contra la Release real: una copia marcada 0.8.0 con `--actualizar` encontró la v0.9.0, verificó el
  zip, cerró Pulso, instaló y lo reabrió.
- Fallo forzado (un archivo abierto impide el cambio): quedó la versión anterior y se reabrió.
- Las versiones hasta la 0.9.x no tienen el aviso: quien las tenga actualiza una vez a mano.

## Desde la 0.14: el instalador

Si la Release trae `Pulso-vX.Y.Z-win-x64-setup.exe` (y su `.sha256`), Windows lo prefiere al zip
(`Actualizacion.Interpretar`): lo baja (tope 160 MB), comprueba el SHA-256, comprueba con
`FileVersionInfo` que es la versión anunciada y lo ejecuta con `Actualizacion.ArgumentosSetup`
(`/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP- /CLOSEAPPLICATIONS /TASKS=`). Sin tareas, el
arranque con Windows y la línea de estado se quedan como estaban. Pulso se cierra y el instalador
lo vuelve a abrir al terminar. Las Releases anteriores (sin instalador) siguen con el zip. Diseño:
`docs/diseno/acerca-e-instalador.md`.
