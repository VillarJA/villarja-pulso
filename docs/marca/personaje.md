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

## Personajes añadidos (13-dic-2026)

Edwin: «Igual incluye los personajes de las marcas» y «Y sí a la vela y al reloj, estos personajes
están vivos».

| Personaje | Grupo | Cómo muestra lo que queda | De dónde sale |
|---|---|---|---|
| **Vela** | Villar JA | La cera baja y la llama se achica; a 0, apagada | Blender (`sprites.py`, `vela`), 11 niveles, ojos en vector |
| **Reloj de arena** | Villar JA | La arena roja de arriba es lo que queda; abajo, lo usado | Blender (`sprites.py`, `reloj`), 11 niveles, ojos en el marco |
| **Clawd** | Claude (Anthropic) | El cuerpo se vacía de arriba abajo; ojos según el ánimo; se agacha al cansarse; brazos arriba mientras gasta | Dibujado en píxeles en código (`PersonajeClawd.cs`) con la forma y los colores del dibujo de Clawd que trae Claude Code (`#D77757`, ojos `#141414`) |
| **Codex, Dewey, Fireball, Rocky, Seedy, Stacky, BSOD, Null Signal** | Codex (OpenAI) | Pose por ánimo (reposo, revisando, esperando, fallo); «trabajando» mientras gasta; salto al volver | Las hojas oficiales de Codex (`persistent.oaistatic.com/codex/pets/v1`), descargadas la primera vez que se eligen a `%LOCALAPPDATA%\VillarJA\Pulso\mascotas` |

### Luciérnaga (15-dic-2026)

Edwin la eligió entre las propuestas y, de dos direcciones (luz roja de la marca o cálida), eligió
**la cálida**.

| Personaje | Grupo | Cómo muestra lo que queda | De dónde sale |
|---|---|---|---|
| **Luciérnaga** | Villar JA | El farol de vidrio del abdomen se llena de luz ámbar y brilla más con lo que queda; a 0, apagado | Blender (`sprites.py`, `luciernaga`), 11 niveles, ojos en vector sobre la cabeza |

Rasgos: cabeza y anillos carbón `#1A1A1A` con barniz, farol de vidrio como la Gota, luz ámbar
(base `(1, 0.24, 0)` lineal, emisión moderada para que AgX no la lave a crema), alas de vidrio,
**antenas con la punta roja de la marca** (el rojo de Villar JA queda en el personaje aunque la luz
sea cálida). `blender -b -P arte/blender/sprites.py -- <salida> 384 luciernaga ojos` saca la hoja
con ojos de muestra para revisarla.

### Regla de uso de Clawd y de las mascotas de Codex

Son personajes de **Anthropic** y de **OpenAI**. El 14-dic-2026 el repo pasó a público y Edwin
decidió mantenerlos como opción elegible (no de serie):

- **No están cubiertos por la licencia MIT** del proyecto (`NOTICE.md`): son marcas de sus dueños;
  Pulso no está afiliado ni respaldado por ellos.
- **Nunca** en promoción ni material de Villar JA: capturas para redes, web, clientes o el kit de
  marca usan Gota, Vela, Reloj, Pulso y Bit.
- Las imágenes de Codex **no se guardan en el repo**: se descargan del mismo sitio que Codex.
- Clawd no se copia como imagen: se dibuja en código.
- Si Anthropic u OpenAI piden retirarlos, se quitan en la versión siguiente.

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
