#!/usr/bin/env bash
# Empaqueta la interfaz Avalonia para Linux x64 (framework-dependent: pide el .NET 11 Runtime) en
# <salida>/Pulso-<etiqueta>-linux-x64.tar.gz con su .sha256. Lo usan publicar.yml y ci.yml.
# Uso: scripts/empaquetar-linux.sh vX.Y.Z <salida>
set -euo pipefail
etiqueta="$1"; salida="$2"
raiz="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
trabajo="$(mktemp -d)"
trap 'rm -rf -- "$trabajo"' EXIT
dotnet publish "$raiz/app/Pulso.Avalonia/Pulso.Avalonia.csproj" -c Release -r linux-x64 --self-contained false \
  -o "$trabajo/Pulso" -nologo
mkdir -p "$trabajo/Pulso/scripts" "$salida"
cp "$raiz"/scripts/statusline.mjs "$raiz"/scripts/poner-statusline.mjs "$raiz"/scripts/instalar.sh "$raiz"/scripts/desinstalar.sh "$trabajo/Pulso/scripts/"
cp "$raiz"/README.md "$raiz"/LICENSE "$raiz"/NOTICE.md "$raiz"/SECURITY.md "$trabajo/Pulso/"
chmod +x "$trabajo/Pulso/Pulso.Avalonia" "$trabajo"/Pulso/scripts/*.sh
nombre="Pulso-$etiqueta-linux-x64.tar.gz"
tar -czf "$salida/$nombre" -C "$trabajo" Pulso
(cd "$salida" && sha256sum "$nombre" > "$nombre.sha256")
echo "$salida/$nombre"
