# Inventario — Villar JA Pulso

> **Estado:** borrador (puesto al día el 15-dic-2026, versión 0.11.0 en el repo) — lo llenó el
> agente con lo que existe. Falta que Edwin lo revise.

Valores: **sí** (dónde está) · **parcial** (qué falta) · **no** · **no aplica**.

## Negocio

| Qué | Estado | Dónde / notas |
|---|---|---|
| Qué es y para quién, en una frase | sí | Widget de escritorio para ver cuánto queda de los límites de Claude Code, Codex y otros servicios; primero para Edwin, público desde el 14-dic-2026 para quien lo quiera usar |
| Objetivo y fecha | sí | `docs/diseno/descubrimiento.md`; sin fecha: se usa a diario desde el 13-dic-2026 |
| Presupuesto | sí | Cero: todo local. La sonda de Claude cuesta ~0,001–0,004 USD equivalentes por lectura (en el plan) |
| Quién decide | sí | Edwin |
| Competidores | sí | `docs/diseno/investigacion.md` (AI Usage, RateTray, UsageTray, CC Meter, AI Limits…) |

## Marca

| Qué | Estado | Dónde / notas |
|---|---|---|
| Marca | sí | Heredada de Villar JA corporate (`corporate/villarja-marca`) |
| Design system propio | sí | `DESIGN.md` |
| Personajes | sí | `docs/marca/personaje.md` (ficha aprobada). Clawd y los de Codex: de Anthropic y OpenAI, fuera de la licencia (`NOTICE.md`) |
| Icono | sí | `app/Pulso/Assets/pulso.ico` (Gota); `app/Pulso.Avalonia/macos/pulso.icns` para macOS |

## Presencia digital, operación, fiscal, comercial

| Qué | Estado | Notas |
|---|---|---|
| Dominio, web, redes, correo | no aplica | Se distribuye por GitHub (repo público y Releases) |
| Datos | sí | Locales: `%LOCALAPPDATA%\VillarJA\Pulso` (historial 90 días), `%APPDATA%\VillarJA\Pulso` (config); en Linux y macOS, las carpetas equivalentes. Red: solo GitHub (actualizaciones, una vez al día) y el sitio de Codex (sus mascotas) |
| Fiscal, propuesta, contrato | no aplica | Gratuito, licencia MIT (`LICENSE`, `NOTICE.md`) |

## Técnica

| Qué | Estado | Dónde |
|---|---|---|
| Repo | sí | `VillarJA/villarja-pulso` (público, MIT) |
| Instalación | sí | Windows: `scripts/instalar.ps1` (código o zip), recuperable; se actualiza sola desde la 0.10 (`docs/diseno/actualizar.md`). Linux: `instalar.sh`; macOS: `instalar-mac.sh` (experimentales) |
| Pruebas y CI | sí | `tests/Pulso.Pruebas` (124), `tests/Pulso.Interfaz.Pruebas` (14, sin pantalla); `ci.yml` (Linux en PR; los tres a mano, con instalar y abrir la app de verdad en Linux y macOS); `publicar.yml` (Release con etiqueta = versión) |
| Seguridad | sí | `docs/seguridad/auditoria.md`: auditoría del 14-dic y dos revisiones de Codex (interfaz Avalonia y actualización automática), todo corregido salvo riesgos aceptados por escrito; `SECURITY.md` |
| Linux y macOS | parcial | Interfaz Avalonia con paquetes e instaladores (0.11, sin publicar); probada en la CI, falta probarla a mano en un escritorio Linux y en un Mac (`docs/multiplataforma.md`) |

## Lo que falta, en orden

1. Que Edwin revise este inventario.
2. Publicar la v0.11.0 (Linux, macOS y la franja acoplada) e instalarla en el equipo de Edwin.
3. Probar a mano en un escritorio Linux (Codespaces) y que alguien con Mac pruebe la `.app`.
4. Aviso de actualización en Avalonia (Linux y macOS hoy se actualizan a mano).
5. Firma del zip de Windows (paso 9; es una compra: decide Edwin).
6. Android (segunda fase): el PC tendría que publicar el dato para un widget del teléfono.
7. Gemini: sin fuente para programas (ver `docs/proveedores.md`).
