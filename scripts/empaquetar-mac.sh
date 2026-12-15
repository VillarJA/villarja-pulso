#!/usr/bin/env bash
# Empaqueta la interfaz Avalonia para macOS como "Villar JA Pulso.app" (framework-dependent: pide el
# .NET 11 Runtime), un paquete por arquitectura: <salida>/Pulso-<etiqueta>-osx-<arq>.tar.gz con su
# .sha256. Corre en Linux (publicar.yml) o en un Mac (ci.yml). Sin certificado de Apple: si hay
# codesign (en un Mac) se firma ad hoc aqui; si no, la firma ad hoc la pone instalar-mac.sh.
# Uso: scripts/empaquetar-mac.sh vX.Y.Z <salida> [arm64] [x64]
set -euo pipefail
etiqueta="$1"; salida="$2"; shift 2
arqs=("$@"); [ ${#arqs[@]} -eq 0 ] && arqs=(arm64 x64)
version="${etiqueta#v}"
raiz="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
mkdir -p "$salida"
for arq in "${arqs[@]}"; do
  trabajo="$(mktemp -d)"
  app="$trabajo/Pulso/Villar JA Pulso.app"
  mkdir -p "$app/Contents/MacOS" "$app/Contents/Resources/scripts"
  dotnet publish "$raiz/app/Pulso.Avalonia/Pulso.Avalonia.csproj" -c Release -r "osx-$arq" --self-contained false \
    -o "$app/Contents/MacOS" -nologo
  sed "s/VERSION/$version/g" "$raiz/app/Pulso.Avalonia/macos/Info.plist" > "$app/Contents/Info.plist"
  cp "$raiz/app/Pulso.Avalonia/macos/pulso.icns" "$app/Contents/Resources/"
  cp "$raiz"/scripts/statusline.mjs "$raiz"/scripts/poner-statusline.mjs "$app/Contents/Resources/scripts/"
  chmod +x "$app/Contents/MacOS/Pulso.Avalonia"
  if command -v codesign >/dev/null 2>&1; then codesign --force --deep --sign - "$app"; fi
  mkdir -p "$trabajo/Pulso/scripts"
  cp "$raiz"/scripts/instalar-mac.sh "$raiz"/scripts/desinstalar-mac.sh "$trabajo/Pulso/scripts/"
  chmod +x "$trabajo"/Pulso/scripts/*.sh
  cp "$raiz"/README.md "$raiz"/LICENSE "$raiz"/NOTICE.md "$raiz"/SECURITY.md "$trabajo/Pulso/"
  nombre="Pulso-$etiqueta-osx-$arq.tar.gz"
  tar -czf "$salida/$nombre" -C "$trabajo" Pulso
  (cd "$salida" && { command -v sha256sum >/dev/null && sha256sum "$nombre" || shasum -a 256 "$nombre"; } > "$nombre.sha256")
  rm -rf -- "$trabajo"
  echo "$salida/$nombre"
done
