# Inventario — Villar JA Pulso

> **Estado:** borrador (13-dic-2026) — herramienta interna; lo llenó el agente con lo que existe.
> Falta que Edwin lo revise.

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
| Dominio, web, redes, correo | no aplica | Herramienta interna, sin publicación |
| Datos | sí | Locales: `%LOCALAPPDATA%\VillarJA\Pulso` (historial 90 días), `%APPDATA%\VillarJA\Pulso` (config) |
| Fiscal, propuesta, contrato | no aplica | Interno |

## Técnica

| Qué | Estado | Dónde |
|---|---|---|
| Repo | sí | `VillarJA/villarja-pulso` (privado) |
| Instalación | sí | `scripts/instalar.ps1`, `scripts/desinstalar.ps1` |
| Pruebas y CI | sí | `tests/Pulso.Pruebas` (42), `.github/workflows/ci.yml` (Linux, solo en PR) |
| Seguridad | parcial | No lee credenciales ni tiene red salvo la sonda (Claude Code), `codex app-server` y la descarga de las hojas de Codex. Sin auditoría formal (`/seguridad`) |

## Lo que falta, en orden

1. Que Edwin revise este inventario.
2. Auditoría de seguridad ligera (`/seguridad`): descarga de hojas de Codex, procesos que lanza.
3. Android (segunda fase): el PC tendría que publicar el dato para un widget del teléfono.
4. Gemini: sin fuente para programas (ver `docs/proveedores.md`).
