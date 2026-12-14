# Inventario — Villar JA Pulso

> **Estado:** borrador (14-dic-2026) — repo público (MIT) desde hoy; lo llenó el agente con lo que
> existe. Falta que Edwin lo revise.

Valores: **sí** (dónde está) · **parcial** (qué falta) · **no** · **no aplica**.

## Negocio

| Qué | Estado | Dónde / notas |
|---|---|---|
| Qué es y para quién, en una frase | sí | Widget de escritorio para que Edwin vea cuánto le queda de Claude Code, Codex y otros servicios |
| Objetivo y fecha | sí | `docs/diseno/descubrimiento.md`; sin fecha: se usa a diario desde el 13-dic-2026 |
| Presupuesto | sí | Cero: todo local. La sonda de Claude cuesta ~0,001–0,004 USD equivalentes por lectura (en el plan) |
| Quién decide | sí | Edwin |
| Competidores | sí | `docs/diseno/investigacion.md` (AI Usage, RateTray, UsageTray, CC Meter, AI Limits…) |

## Marca

| Qué | Estado | Dónde / notas |
|---|---|---|
| Marca | sí | Heredada de Villar JA corporate (`corporate/villarja-marca`) |
| Design system propio | sí | `DESIGN.md` |
| Personajes | sí | `docs/marca/personaje.md` (ficha aprobada; Clawd y Codex, uso interno) |
| Icono | sí | `app/Pulso/Assets/pulso.ico` (Gota) |

## Presencia digital, operación, fiscal, comercial

| Qué | Estado | Notas |
|---|---|---|
| Dominio, web, redes, correo | no aplica | Se distribuye por GitHub (repo público y Releases) |
| Datos | sí | Locales: `%LOCALAPPDATA%\VillarJA\Pulso` (historial 90 días), `%APPDATA%\VillarJA\Pulso` (config) |
| Fiscal, propuesta, contrato | no aplica | Gratuito, licencia MIT (`LICENSE`, `NOTICE.md`) |

## Técnica

| Qué | Estado | Dónde |
|---|---|---|
| Repo | sí | `VillarJA/villarja-pulso` (público, MIT) |
| Instalación | sí | `scripts/instalar.ps1` (desde el código o el zip de Releases), `scripts/desinstalar.ps1` |
| Pruebas y CI | sí | `tests/Pulso.Pruebas` (62), `ci.yml` (Linux en PR; los tres sistemas a mano), `publicar.yml` (Release con etiqueta) |
| Seguridad | sí | Auditoría del 14-dic-2026 (`docs/seguridad/auditoria.md`), `SECURITY.md`, pruebas en `SeguridadPruebas.cs` |
| Linux y macOS | parcial | Núcleo sí; interfaz por hacer (`docs/multiplataforma.md`) |

## Lo que falta, en orden

1. Que Edwin revise este inventario.
2. Linux y macOS: interfaz en Avalonia (`docs/multiplataforma.md`).
3. Android (segunda fase): el PC tendría que publicar el dato para un widget del teléfono.
4. Gemini: sin fuente para programas (ver `docs/proveedores.md`).
