#!/usr/bin/env bash
# Instala (o actualiza) Villar JA Pulso en Linux para el usuario actual, sin sudo.
#   1. Comprueba lo que hace falta: .NET 11 Runtime, Node, Claude Code y Codex (avisa; no instala nada).
#   2. Pone la app en ~/.local/opt/villarja-pulso (cierra la que este abierta). Recuperable: la
#      version nueva se prepara al lado y solo al final reemplaza a la instalada.
#   3. Un lanzador en el menu de aplicaciones y el comando ~/.local/bin/pulso.
#   4. La linea de estado de Claude Code (con copia de ~/.claude/settings.json); si ya hay otra, no
#      la toca salvo con --reemplazar-linea-de-estado.
#   5. Arranca el widget (salvo con --sin-abrir).
# Uso: ./scripts/instalar.sh [--reemplazar-linea-de-estado] [--sin-linea-de-estado] [--sin-abrir]
# Solo desde el paquete de una Release (Pulso-vX.Y.Z-linux-x64.tar.gz). Interfaz experimental (Avalonia).
set -euo pipefail

origen="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
destino="${PULSO_DESTINO:-$HOME/.local/opt/villarja-pulso}"
datos_apps="${XDG_DATA_HOME:-$HOME/.local/share}"
case "$datos_apps" in /*) ;; *) datos_apps="$HOME/.local/share" ;; esac
reemplazar=0; sin_linea=0; sin_abrir=0
for a in "$@"; do
  case "$a" in
    --reemplazar-linea-de-estado) reemplazar=1 ;;
    --sin-linea-de-estado) sin_linea=1 ;;
    --sin-abrir) sin_abrir=1 ;;
    *) echo "Opcion desconocida: $a" >&2; exit 2 ;;
  esac
done

if [ ! -x "$origen/Pulso.Avalonia" ] && [ ! -f "$origen/Pulso.Avalonia" ]; then
  echo "No encuentro Pulso.Avalonia junto a scripts/: usa el paquete de una Release." >&2
  exit 1
fi

echo "Requisitos:"
ok() { echo "  [ok] $1"; }
falta() { echo "  [falta] $1"; }
if command -v dotnet >/dev/null 2>&1 && dotnet --list-runtimes 2>/dev/null | grep -q '^Microsoft\.NETCore\.App 11\.'; then
  ok ".NET 11 Runtime"
else
  falta ".NET 11 Runtime: sin el, Pulso no arranca (https://dotnet.microsoft.com/download)"
  exit 1
fi
if command -v node >/dev/null 2>&1; then ok "Node - linea de estado de Claude Code"; tiene_node=1
else falta "Node: sin el no hay linea de estado (la sonda sigue funcionando)"; tiene_node=0; fi
if command -v claude >/dev/null 2>&1; then ok "Claude Code"; else falta "Claude Code no esta en el PATH: Claude se quedara sin datos"; fi
if command -v codex >/dev/null 2>&1; then ok "Codex"; else falta "Codex no esta en el PATH: Codex se quedara sin datos"; fi

# Preparar la version nueva al lado; la instalada sigue intacta si algo falla aqui.
nuevo="$destino.nuevo"; anterior="$destino.anterior"
rm -rf -- "$nuevo" "$anterior"
mkdir -p "$nuevo/scripts"
for f in "$origen"/*; do
  [ "$(basename "$f")" = "scripts" ] && continue
  cp -R -- "$f" "$nuevo/"
done
cp -- "$origen"/scripts/*.mjs "$origen"/scripts/*.sh "$nuevo/scripts/"
chmod +x "$nuevo/Pulso.Avalonia" "$nuevo"/scripts/*.sh

# Cerrar la abierta y cambiar las carpetas; si el cambio falla, vuelve la anterior.
pkill -f -- "$destino/Pulso.Avalonia" 2>/dev/null || true
sleep 1
if [ -d "$destino" ]; then mv -- "$destino" "$anterior"; fi
if ! mv -- "$nuevo" "$destino"; then
  [ -d "$anterior" ] && mv -- "$anterior" "$destino"
  rm -rf -- "$nuevo"
  echo "No se pudo reemplazar la version instalada (se dejo la anterior)." >&2
  exit 1
fi
rm -rf -- "$anterior"
echo "App en $destino"

# Comando y lanzador del menu (Exec entre comillas: la ruta puede tener espacios).
mkdir -p "$HOME/.local/bin" "$datos_apps/applications"
ln -sfn -- "$destino/Pulso.Avalonia" "$HOME/.local/bin/pulso"
exe_desktop="$(printf '%s' "$destino/Pulso.Avalonia" | sed -e 's/\\/\\\\\\\\/g' -e 's/"/\\\\"/g' -e 's/`/\\\\`/g' -e 's/\$/\\\\$/g' -e 's/%/%%/g')"
cat > "$datos_apps/applications/villarja-pulso.desktop" <<DESKTOP
[Desktop Entry]
Type=Application
Name=Villar JA Pulso
Comment=Cuanto queda de los limites de Claude Code y Codex
Exec="$exe_desktop"
Terminal=false
Categories=Utility;
DESKTOP

if [ "$sin_linea" = 0 ] && [ "$tiene_node" = 1 ]; then
  # En Node, como en Windows: reescribe settings.json sin estropear los caracteres.
  if [ "$reemplazar" = 1 ]; then r="$(node "$destino/scripts/poner-statusline.mjs" --reemplazar)"
  else r="$(node "$destino/scripts/poner-statusline.mjs")"; fi
  case "$r" in
    ya) echo "La linea de estado ya apunta a Pulso." ;;
    otra:*) echo "Ya hay otra linea de estado (${r#otra:}). No se toca; usa --reemplazar-linea-de-estado." ;;
    *) echo "Linea de estado puesta (copia en ~/.claude/settings.json.antes-de-pulso)." ;;
  esac
fi

if [ "$sin_abrir" = 0 ]; then
  # Separado de esta terminal: sigue vivo al cerrarla.
  setsid "$destino/Pulso.Avalonia" >/dev/null 2>&1 < /dev/null &
  echo "Pulso en marcha. Clic derecho en el muneco para los ajustes (ahi, "Abrir al iniciar sesion")."
fi
