# Cambios — Villar JA Pulso

Versión en `app/Pulso/Pulso.csproj`. Fechas de 2026.

## 0.6.0 — 13-dic

- **Proyección de agotamiento**: «a este ritmo, sin margen a las HH:mm» con el ritmo de la última
  hora, si se agotaría antes de renovarse; una notificación por ventana.
- **Ocultar en pantalla completa** (vídeo, juego, presentación); vuelve solo.
- **Tamaño** del widget: 80, 100, 125 o 150 %.
- **Atajo global Ctrl+Alt+P** para mostrar u ocultar.
- Instrucciones completas: `README.md`, `AGENTS.md`, `DESIGN.md`, `docs/inventario.md`.

## 0.5.0 — 13-dic

- Personajes **Vela** y **Reloj de arena** (Blender, vivos).
- **Clawd** (Claude Code) en píxeles dibujado en código; **8 mascotas oficiales de Codex** leídas de
  su hoja de sprites (descarga al elegirlas). Uso interno.
- Gestos: «trabajando» mientras gasta, reposo, salto al volver.

## 0.4.0 — 13-dic

- Ventanas de **Ajustes** e **Historial** (gráfica 24 h / 7 días, tabla por día, CSV).
- **Personaje por servicio**, avisos de Windows con umbral, transparencia, incidencias en el historial.
- Estrés de memoria: sin fugas en la interfaz.

## 0.3.0 — 13-dic

- Vistas **Dúo, Lista, Tira, Compacta y Solo el muñeco**; una gota por servicio.
- **Cómo medir**: lo que queda, lo usado o como cada servicio.
- Menú oscuro propio. La sonda ya salta mientras se trabaja (límite de frecuencia en vez de calma).

## 0.2.0 — 13-dic

- Núcleo con proveedores enchufables: Claude (línea de estado + **sonda** para la app de escritorio),
  Codex (`codex app-server`) y proveedores por archivo.
- Historial de consumo (JSONL, 90 días); todo muestra lo que queda; pruebas y CI.

## 0.1.0 — 13-dic

- Primer widget WPF con la Gota, Pulso y Bit; Claude por la línea de estado, Codex por su servidor.
