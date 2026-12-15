---
name: Villar JA Pulso
description: Widget de escritorio de Edwin para ver de un vistazo cuánto queda de Claude Code, Codex y otros servicios; sobrio, oscuro, con un personaje vivo.
extiende: corporate/villarja-marca/design-system (tema oscuro)
colors:
  surface: "#1C1C1C"        # panel y ventanas (95 % / 85 % / 72 % de opacidad en el panel)
  surface-deep: "#121212"   # fondo del degradado del panel
  surface-2: "#262626"      # controles apagados
  resalte: "#2E2E2E"        # opción del menú bajo el ratón o con foco
  border: "#3A3A3A"         # pistas de barra, bordes de menú y ventanas
  border-strong: "#6F6F6F"  # bordes de control (≥ 3:1)
  text: "#EDEDED"
  text-muted: "#A8A8A8"
  primary: "#C41230"        # rojo Villar: interruptor encendido, cuña de la marca, barra en aviso
  primary-bright: "#D8203C" # final del degradado rojo de la barra
  danger-text: "#FF8A80"    # avisos de error y de proyección (texto sobre oscuro)
  bar-full: "#F5F5F5"       # barra de lo que queda (degradado desde #CFCFCF)
typography:
  display: { family: "Jura, Segoe UI Variable Display", weight: 600 }      # solo el rótulo PULSO
  body: { family: "Segoe UI Variable Text, Segoe UI", weight: 400, size: "12–13px" }
  cifra: { family: "Segoe UI Variable Text", weight: 600, size: "20px (fila) / 26px (Dúo) / 18px (Tira) / 15px (Compacta)" }
radius: { control: "7–8px", menu-item: "5px", panel: "22px", tira: "14px" }
spacing: { base: "4px" }
motion:
  parpadeo: "170ms cada 4–9 s, FillBehavior.Stop, 30 fps"
  respirar: "1,5–3,6 s ida y vuelta, 15 fps, solo mientras el servicio gasta"
  gesto: "Clawd 3 fps, Codex 8 fps, solo mientras gasta"
---

# Villar JA Pulso

> Fuente de verdad del diseño del widget. Leer antes de tocar cualquier cosa visual.
> Origen: `docs/diseno/brief.md` (aprobado el 13-dic-2026: «que el usuario elija» las tres
> variantes), variantes en `docs/diseno/variantes/`, ficha de personajes en `docs/marca/personaje.md`.

## Principios

1. **De un vistazo**: cuánto queda, cuándo vuelve y si voy demasiado rápido, sin leer párrafos.
2. **Lo que queda manda** (o lo usado, si el usuario lo elige): la cifra lleva siempre su etiqueta
   («queda» / «usado») y la cifra, la barra y el personaje dicen lo mismo.
3. **Una gota por servicio**: cada servicio con su personaje y su ventana; nunca se reparte.
4. **Nada se anima en reposo**: el movimiento significa «está gastando».
5. **Rojo = aviso** (queda ≤ umbral, error, proyección) y la cuña de la marca. Nada más.
6. **No tapa el trabajo**: de serie vive detrás de las ventanas y se asoma cuando se le llama (atajo,
   bandeja) o cuando hay un aviso; vuelve atrás solo. «Encima de todo» es una opción, no la regla.
   Para tenerlo siempre a la vista sin tapar: **acoplado**, una franja que Windows reserva como la
   barra de tareas (`docs/diseno/posicion.md`).

## Vistas

| Vista | Composición | Ancho |
|---|---|---|
| **Dúo** | Cabecera; una columna por servicio: personaje 96 px, nombre, cifra 26 px, barras, texto centrado | 156 px por servicio |
| **Lista** | Cabecera; una fila por servicio: personaje 72 px + medidor | 360 px |
| **Tira** | «PULSO» vertical; por servicio: personaje 72 px + medidor de 200 px; minigráfica de 24 h | horizontal, 14 px de radio |
| **Compacta** | Una línea por servicio: nombre, cifra 15 px, barra; sin personaje | 250 px |
| **Solo el muñeco** | Un personaje de 104 px por servicio, con su punto de estado debajo (gris sin datos, rojo bajo el umbral) | 112 px por servicio, sin panel |

Doble clic alterna con «Solo el muñeco». Tamaño global: 80, 100, 125 o 150 %.

## Color

- Superficie siempre oscura (flota sobre cualquier escritorio; la cuña de la marca solo se lee
  sobre carbón). Panel: degradado `#1C1C1C → #121212` con la cuña `#3A1119 → #C41230` abajo a la
  derecha al 50 %.
- Barra de lo que queda en claro; pasa a rojo cuando queda ≤ umbral (30 % de serie). Pista
  `#3A3A3A`. Semana: barra fina gris, roja bajo el umbral.
- Marca de ritmo: rectángulo `#121212` con borde `#EDEDED` (visible sobre la barra clara y la pista).
- Punto de estado: `#EDEDED` dato fresco, `#6F6F6F` viejo o sin datos, `#FF8A80` error.
- Gráficas: series en `#EDEDED` continua, `#A8A8A8` discontinua, `#8C8C8C` punteada. Nunca colores
  de estado como series.

## Tipografía

Segoe UI Variable (texto) y Jura solo para «PULSO». Mínimo 12 px. Cifras en semibold. Las cuentas
atrás con espacio entre número y unidad («2 h 04 min»).

## Componentes

- **Medidor** (`Medidor.xaml`): disposiciones Fila, Columna, Chip y Compacta. Cifra con etiqueta,
  barra de 5 px con marca de ritmo, barra semanal de 2 px, detalle («renueva en… · sem. …») y una
  línea de aviso (error, dato viejo en gris, proyección).
- **Muñeco** (`Muneco.xaml`): sprite + ojos en vector (o ojos propios en Clawd y Codex); caché de
  textura a la escala de pantalla; un reloj de parpadeo compartido.
- **Menú contextual**: plantillas propias (`App.xaml`), sin columna de iconos; marca blanca a la
  izquierda, flecha de submenú, resalte `#2E2E2E`, separadores `#3A3A3A`.
- **Ventanas** (Ajustes, Historial): barra de título oscura, `#1C1C1C`, controles de `Estilos.xaml`:
  **segmentos** (opción elegida en `#EDEDED` con texto `#121212`) e **interruptores** (44×24, rojo
  encendido). Todo se aplica al momento; acciones destructivas con confirmación en el mismo botón.

## Estados

Sin datos (personaje gris + qué hacer), dato viejo (> 10 min, gris), error (aviso `#FF8A80`),
agotado (personaje dormido + «vuelve en»), sonda apagada, ningún proveedor (mensaje + botón),
historial vacío. Notificaciones de Windows solo en los cruces (umbral, agotado, volvió, proyección).

## Motion

Ver frontmatter. Si Windows tiene las animaciones desactivadas (`ClientAreaAnimation`), nada se
mueve. Coste medido: reposo ≤ 1 % de un núcleo; respirando ~3 % (la gota solo se redibuja cada medio
píxel de pantalla, 0.8.2).

## Accesibilidad

Contraste en tema oscuro: `#EDEDED` ≥ 15:1 y `#A8A8A8` ≥ 6,5:1 sobre `#1C1C1C`. Foco visible en
menú (resalte), segmentos (borde rojo) e interruptores (borde claro). Menú operable con teclado.
Controles ≥ 30 px de alto.

## No hacer

- Animaciones continuas en reposo.
- Rojo para algo que no sea aviso o marca; colores nuevos fuera de este archivo.
- Texto rojo de la marca sobre oscuro (no llega a 4,5:1): usar `#FF8A80`.
- Personajes de Anthropic u OpenAI en nada publicado.
- Controles de Windows sin plantilla (desplegables, menús blancos).
