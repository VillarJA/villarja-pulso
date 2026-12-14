# Ficha de personaje — Villar JA Pulso

> **Estado:** aprobado el 2026-12-13 — Edwin: «Vamos con la B pero para el repo poner las 3 y que
> el usuario elija cuál quiere y se pueda cambiar».

Personajes del widget. Heredan la marca corporativa de Villar JA (no tienen marca propia).
Direcciones y razonamiento: `docs/diseno/personaje/direcciones.md`.

## Canon

| Personaje | Papel | Canon (imágenes) | Receta |
|---|---|---|---|
| **Gota** | De serie | `app/Pulso/Assets/personajes/gota/nivel-100.png` (llena) y `nivel-000.png` (vacía) | `arte/blender/sprites.py` |
| Pulso | Alternativo | `app/Pulso/Assets/personajes/pulso/fresco.png` | ídem |
| Bit | Alternativo | `app/Pulso/Assets/personajes/bit/fresco.png` | ídem |

## Rasgos fijos

- **Gota:** gota de vidrio carbón (`#1F1F21` al 38 % de opacidad, capa de barniz), punta cónica,
  base carbón `#1A1A1A`. Dentro, energía roja `#C41230` con brillo `#D8203C`; **el nivel del
  líquido es lo que queda** (11 niveles, de 10 en 10). Dos ojos blancos `#FFF8F2` con halo, que
  flotan delante del líquido.
- **Pulso:** cuerpo de arcilla blanco roto, visera carbón brillante, núcleo y antena roja.
- **Bit:** cubo carbón con biseles, pantalla-cara negra, diagonal roja de la marca a 45° en el
  costado, LED de antena.
- Luz: clave cálida arriba a la izquierda, relleno frío, **contraluz roja de marca** detrás.
- Los ojos los dibuja el widget (no van en la imagen): parpadeo y gestos sin fotogramas.

## Expresiones (todas)

| Ánimo | Uso del servicio | Ojos | Cuerpo |
|---|---|---|---|
| Fresco | < 40 % | Cápsulas altas | Erguido (Gota: llena) |
| Concentrado | 40–70 % | Entrecerrados 62 % | Erguido |
| Cansado | 70–90 % | 42 %, caídos 7° hacia fuera | Algo encorvado |
| Agotado | 90–100 % | 26 %, caídos 14° | Encorvado |
| Dormido | 100 % (espera el reinicio) | Línea cerrada | Hundido, «z» que sube |

## Tamaños y usos

- Mínimo legible: 72 px de lado (ojos ≥ 6 px de alto). Por debajo no se usa el personaje: la vista
  compacta de B pone el nombre y la barra, y la bandeja usa el icono con la cifra.
- No recolorear el líquido ni los ojos por servicio: cada servicio se distingue por su etiqueta y
  su posición, no por otro color (la paleta es la de la marca).
- No poner texto dentro del personaje.
