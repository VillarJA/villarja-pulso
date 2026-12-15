#!/usr/bin/env bash
# Instala (o actualiza) Villar JA Pulso en macOS para el usuario actual, sin sudo.
#   1. Comprueba lo que hace falta: .NET 11 Runtime, Node, Claude Code y Codex (avisa; no instala nada).
#   2. Pone la app en ~/Applications/Villar JA Pulso.app (cierra la que este abierta). Recuperable:
#      la version nueva se prepara al lado y solo al final reemplaza a la instalada.
#   3. Sin certificado de Apple: le quita la marca de "descargado de internet" y la firma ad hoc en
#      este Mac, para que Gatekeeper la deje abrir.
#   4. La linea de estado de Claude Code (con copia de ~/.claude/settings.json); si ya hay otra, no
#      la toca salvo con --reemplazar-linea-de-estado.
#   5. Abre el widget (salvo con --sin-abrir). Abrir al iniciar sesion: en sus Ajustes.
# Uso: ./scripts/instalar-mac.sh [--reemplazar-linea-de-estado] [--sin-linea-de-estado] [--sin-abrir]
# Solo desde el paquete de una Release (Pulso-vX.Y.Z-osx-<arq>.tar.gz). Interfaz experimental (Avalonia).
set -euo pipefail

origen="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
paquete="$origen/Villar JA Pulso.app"
destino="${PULSO_DESTINO:-$HOME/Applications/Villar JA Pulso.app}"
reemplazar=0; sin_linea=0; sin_abrir=0; pid_pedido=""
for a in "$@"; do
  if [ "$pid_pedido" = "-" ]; then pid_pedido="$a"; continue; fi
  case "$a" in
    --pid) pid_pedido="-" ;;
    --reemplazar-linea-de-estado) reemplazar=1 ;;
    --sin-linea-de-estado) sin_linea=1 ;;
    --sin-abrir) sin_abrir=1 ;;
    *) echo "Opcion desconocida: $a" >&2; exit 2 ;;
  esac
done
case "$pid_pedido" in ""|*[!0-9]*) pid_pedido="" ;; esac
exe="$destino/Contents/MacOS/Pulso.Avalonia"

# Ruta del ejecutable de un proceso (Linux: /proc; macOS: ps da la ruta completa).
ruta_de() { if [ -r "/proc/$1/exe" ]; then readlink "/proc/$1/exe"; else ps -o comm= -p "$1" 2>/dev/null; fi; }
# Los Pulso que hay que cerrar: el instalado aqui (por su ruta exacta, nunca por texto en la linea de
# ordenes) y el que pidio la actualizacion (--pid), si de verdad es Pulso.Avalonia.
pulsos() {
  for p in $(pgrep -x Pulso.Avalonia 2>/dev/null || true); do
    [ "$(ruta_de "$p")" = "$exe" ] && echo "$p"
  done
  if [ -n "$pid_pedido" ] && [ "$(basename "$(ruta_de "$pid_pedido")" 2>/dev/null)" = "Pulso.Avalonia" ]; then echo "$pid_pedido"; fi
}
cerrar_pulso() {
  local ps; ps="$(pulsos | sort -u)"
  [ -z "$ps" ] && return 0
  kill $ps 2>/dev/null || true
  for i in $(seq 1 20); do
    local vivos=""; for p in $ps; do kill -0 "$p" 2>/dev/null && vivos="$vivos $p"; done
    [ -z "$vivos" ] && return 0
    sleep 0.5
  done
  kill -9 $ps 2>/dev/null || true
}
# La version recien instalada esta abierta (unos segundos despues de lanzarla).
arranco() {
  for i in $(seq 1 16); do
    for p in $(pgrep -x Pulso.Avalonia 2>/dev/null || true); do [ "$(ruta_de "$p")" = "$exe" ] && return 0; done
    sleep 0.5
  done
  return 1
}
if [ ! -d "$paquete" ]; then
  echo "No encuentro 'Villar JA Pulso.app' junto a scripts/: usa el paquete de una Release." >&2
  exit 1
fi

echo "Requisitos:"
ok() { echo "  [ok] $1"; }
falta() { echo "  [falta] $1"; }
dotnet_exe="$(command -v dotnet || true)"
[ -z "$dotnet_exe" ] && [ -x /usr/local/share/dotnet/dotnet ] && dotnet_exe=/usr/local/share/dotnet/dotnet
if [ -n "$dotnet_exe" ] && "$dotnet_exe" --list-runtimes 2>/dev/null | grep -q '^Microsoft\.NETCore\.App 11\.'; then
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
mkdir -p "$(dirname "$destino")"
cp -R -- "$paquete" "$nuevo"
xattr -dr com.apple.quarantine "$nuevo" 2>/dev/null || true
codesign --force --deep --sign - "$nuevo"

# Cerrar la abierta y cambiar las carpetas; si el cambio falla, vuelve la anterior.
cerrar_pulso
if [ -d "$destino" ]; then mv -- "$destino" "$anterior"; fi
if ! mv -- "$nuevo" "$destino"; then
  [ -d "$anterior" ] && mv -- "$anterior" "$destino"
  rm -rf -- "$nuevo"
  echo "No se pudo reemplazar la version instalada (se dejo la anterior)." >&2
  exit 1
fi
# La anterior se queda hasta comprobar que la nueva arranca (abajo).
echo "App en $destino"

if [ "$sin_linea" = 0 ] && [ "$tiene_node" = 1 ]; then
  poner="$destino/Contents/Resources/scripts/poner-statusline.mjs"
  if [ "$reemplazar" = 1 ]; then r="$(node "$poner" --reemplazar)"; else r="$(node "$poner")"; fi
  case "$r" in
    ya) echo "La linea de estado ya apunta a Pulso." ;;
    otra:*) echo "Ya hay otra linea de estado (${r#otra:}). No se toca; usa --reemplazar-linea-de-estado." ;;
    *) echo "Linea de estado puesta (copia en ~/.claude/settings.json.antes-de-pulso)." ;;
  esac
fi

if [ "$sin_abrir" = 0 ]; then
  open "$destino"
  if ! arranco && [ -d "$anterior" ]; then
    # La nueva no abre: vuelve la anterior, abierta.
    echo "La version nueva no arranco: se deja la anterior." >&2
    cerrar_pulso; rm -rf -- "$destino"; mv -- "$anterior" "$destino"
    open "$destino"
    exit 1
  fi
  echo "Pulso en marcha: su icono esta en la barra de menus. Clic derecho en el muneco para los ajustes."
fi
rm -rf -- "$anterior"
