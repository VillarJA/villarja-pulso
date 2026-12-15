#!/usr/bin/env bash
# Desinstala Villar JA Pulso en Linux: cierra el widget, borra la app, el comando, el lanzador y el
# arranque al iniciar sesion, y la linea de estado de Claude Code (solo si es la de Pulso). El
# historial y la configuracion se quedan, salvo con --borrar-datos.
# Uso: ~/.local/opt/villarja-pulso/scripts/desinstalar.sh [--borrar-datos]
set -euo pipefail

destino="${PULSO_DESTINO:-$HOME/.local/opt/villarja-pulso}"
datos_apps="${XDG_DATA_HOME:-$HOME/.local/share}"
case "$datos_apps" in /*) ;; *) datos_apps="$HOME/.local/share" ;; esac
config_apps="${XDG_CONFIG_HOME:-$HOME/.config}"
case "$config_apps" in /*) ;; *) config_apps="$HOME/.config" ;; esac
borrar_datos=0
for a in "$@"; do
  case "$a" in
    --borrar-datos) borrar_datos=1 ;;
    *) echo "Opcion desconocida: $a" >&2; exit 2 ;;
  esac
done

# Solo el Pulso instalado aqui, por la ruta exacta de su ejecutable (nunca por texto en la linea de ordenes).
exe="$destino/Pulso.Avalonia"
for p in $(pgrep -x Pulso.Avalonia 2>/dev/null || true); do
  r="$(if [ -r "/proc/$p/exe" ]; then readlink "/proc/$p/exe"; else ps -o comm= -p "$p" 2>/dev/null; fi)"
  [ "$r" = "$exe" ] && kill "$p" 2>/dev/null || true
done
sleep 1
if command -v node >/dev/null 2>&1 && [ -f "$destino/scripts/poner-statusline.mjs" ]; then
  echo "Linea de estado: $(node "$destino/scripts/poner-statusline.mjs" --quitar)"
fi
rm -f -- "$datos_apps/applications/villarja-pulso.desktop" "$config_apps/autostart/villarja-pulso.desktop"
[ -L "$HOME/.local/bin/pulso" ] && rm -f -- "$HOME/.local/bin/pulso"
if [ -d "$destino" ]; then rm -rf -- "$destino"; echo "Borrada $destino"; fi

if [ "$borrar_datos" = 1 ]; then
  for d in "$datos_apps/VillarJA/Pulso" "$config_apps/VillarJA/Pulso"; do
    if [ -d "$d" ]; then rm -rf -- "$d"; echo "Borrada $d"; fi
  done
else
  echo "Historial y configuracion conservados (usa --borrar-datos para quitarlos)."
fi
