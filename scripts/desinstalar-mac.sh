#!/usr/bin/env bash
# Desinstala Villar JA Pulso en macOS: cierra el widget, borra la app y el arranque al iniciar
# sesion, y la linea de estado de Claude Code (solo si es la de Pulso). El historial y la
# configuracion se quedan, salvo con --borrar-datos.
# Uso: ./scripts/desinstalar-mac.sh [--borrar-datos]
set -euo pipefail

destino="${PULSO_DESTINO:-$HOME/Applications/Villar JA Pulso.app}"
agente="$HOME/Library/LaunchAgents/com.villarja.pulso.plist"
borrar_datos=0
for a in "$@"; do
  case "$a" in
    --borrar-datos) borrar_datos=1 ;;
    *) echo "Opcion desconocida: $a" >&2; exit 2 ;;
  esac
done

# Solo el Pulso instalado aqui, por la ruta exacta de su ejecutable (nunca por texto en la linea de ordenes).
exe="$destino/Contents/MacOS/Pulso.Avalonia"
for p in $(pgrep -x Pulso.Avalonia 2>/dev/null || true); do
  r="$(if [ -r "/proc/$p/exe" ]; then readlink "/proc/$p/exe"; else ps -o comm= -p "$p" 2>/dev/null; fi)"
  [ "$r" = "$exe" ] && kill "$p" 2>/dev/null || true
done
sleep 1
if [ -f "$agente" ]; then
  launchctl bootout "gui/$(id -u)" "$agente" 2>/dev/null || true
  rm -f -- "$agente"
fi
poner="$destino/Contents/Resources/scripts/poner-statusline.mjs"
if command -v node >/dev/null 2>&1 && [ -f "$poner" ]; then
  echo "Linea de estado: $(node "$poner" --quitar)"
fi
if [ -d "$destino" ]; then rm -rf -- "$destino"; echo "Borrada $destino"; fi

if [ "$borrar_datos" = 1 ]; then
  # Donde .NET pone los datos y la configuracion en macOS (segun la version, una u otra).
  for d in "$HOME/Library/Application Support/VillarJA/Pulso" "$HOME/.config/VillarJA/Pulso" "$HOME/.local/share/VillarJA/Pulso"; do
    if [ -d "$d" ]; then rm -rf -- "$d"; echo "Borrada $d"; fi
  done
else
  echo "Historial y configuracion conservados (usa --borrar-datos para quitarlos)."
fi
