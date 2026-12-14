# Brief — Villar JA Pulso (vistas, proveedores e historial)

> **Estado:** aprobado el 2026-12-13 — Edwin: «Se puede incorporar todas para las vistas, están muy
> buenas y que el usuario elija», y que se pueda elegir cómo se mide (queda o usado).
> Auditoría de variantes (auditor-visual, 13-dic-2026): 1 crítico, 7 altos y 11 medios corregidos en `variantes/generar.mjs`.

## Objetivo y principios

Que Edwin sepa **de un vistazo cuánto le queda de cada servicio, cuándo vuelve y si va demasiado
rápido**, sin abrir nada y sin que el widget gaste.

1. **Una mascota por servicio, siempre.** Responde a la pregunta «¿cómo se vacía si hay dos?»: no
   se reparte 50/50; cada servicio tiene su propia gota y se vacía con **su** ventana de 5 h. La
   semanal se ve aparte (anillo o barra fina), porque es otro límite: la gota muestra «ahora», la
   semana muestra «el fondo». Si cualquiera de las dos llega a 100 %, esa mascota se duerme.
   (La versión actual —una sola mascota que sigue al más apretado— queda solo para la vista
   mínima, donde cabe una.)
2. **Nada se anima en reposo**: respirar = «estás gastando ahora».
3. **Todo muestra lo que QUEDA**: la cifra («queda 58 %»), la barra y el líquido de la Gota bajan
   juntos y nunca se contradicen (hallazgo crítico de la auditoría de variantes: mostrar lo gastado
   junto a una gota que muestra lo que queda confundía). **Rojo solo cuando queda 30 % o menos** y en
   la cuña de la marca; el rojo del líquido de la Gota es su energía (canon aprobado), no un aviso.
4. **N proveedores**: Claude Code y Codex de serie; otros (Gemini u otro) se añaden sin rediseñar.

## Mapa de vistas

| Vista | Para qué tarea | Contenido |
|---|---|---|
| **Completa** | 1, 2, 3 | Una mascota por proveedor activo + % 5 h, cuenta atrás, semana, marca de ritmo |
| **Compacta** | 1 | Mascotas pequeñas con su % debajo; sin textos largos |
| **Mínima (solo muñeco)** | 1 | Una mascota: la del proveedor más apretado, con un punto por proveedor debajo |
| **Bandeja** (minimizado) | 1 | Icono con el % del más apretado; tooltip con todos |
| **Historial** | 4 | Ventana aparte: 24 h y 7 días por proveedor; tabla por día con incidencias (agotado, errores, sondas y su coste) y exportar CSV |
| **Ajustes** | 5 | Proveedores (activar, orden), sonda de Claude, personaje, vista, iniciar con Windows, transparencia |

### Estados (todos con su sitio)

| Estado | Dónde se ve | Cómo |
|---|---|---|
| Primer uso / sin datos de un proveedor | Su columna | Mascota en gris con «Esperando datos» y qué hacer (p. ej. «Usa Claude Code o activa la sonda») |
| Dato viejo (> 10 min) | Su columna | Punto gris y «hace 25 min» |
| Error del proveedor (Codex no responde, `claude` no encontrado) | Su columna + Historial | Icono de aviso y texto corto; detalle en Ajustes |
| Agotado | Su columna | Mascota dormida, «vuelve en 1 h 12 min» |
| Sonda desactivada | Columna de Claude | «Solo se actualiza desde la terminal» |
| Ningún proveedor activo | Vista entera | Mensaje y botón a Ajustes |
| Historial vacío | Historial | «Aún no hay historial: se guarda desde hoy» |

## Flujo completo: «trabajo en la app de Claude y miro cuánto me queda»

1. Edwin escribe en una sesión de la app → Claude Code escribe en `~/.claude/projects/…jsonl`.
2. Pulso ve el cambio (vigía de archivos, sin sondeo) y, si el último dato de Claude tiene más de
   5 min, lanza la **sonda** (1,9 s, `--no-session-persistence`, en una carpeta temporal).
3. La sonda devuelve `rate_limit_event`; Pulso actualiza la gota de Claude, guarda en el
   historial y, como el uso subió, la gota **respira** 2 min.
4. Si la sonda falla (sin red, `claude` no está, sesión caducada): se mantiene el último dato con
   su hora, aparece el aviso en la columna y se reintenta en el siguiente cambio (máx. 1 cada
   5 min). Nunca se encadenan sondas.
5. Si Edwin usa Claude Code en terminal, la línea de estado escribe el dato y la sonda no hace
   falta (el dato más reciente gana).

## Decisiones técnicas

| Decisión | Motivo |
|---|---|
| App local WPF .NET 11, sin servidor, sin base de datos | Una persona, un equipo; nada que sincronizar |
| Histórico en JSONL por mes en `%LOCALAPPDATA%\VillarJA\Pulso\historial` (90 días) | Se lee con cualquier cosa, se exporta a CSV, no necesita base de datos |
| Proveedores como módulos (`IProveedor`) + proveedor **por archivo** (`proveedores\*.json`) | Gemini u otro se enchufa dejando un JSON con el mismo formato, sin recompilar |
| Sonda de Claude **activada de serie**, máx. 1 cada 5 min y solo con actividad | Sin ella el dato de Claude no se mueve al usar la app; coste ~0,004 USD por sonda |
| Núcleo en una biblioteca `net11.0` aparte | Las pruebas corren en Linux en la CI (Windows cuesta ×2) |
| Gemini: **no** se integra todavía | Sin fuente para programas y no está instalado; se documenta cómo enchufarlo por archivo |

## Dirección visual

Panel carbón con la cuña roja de la marca, gotas de vidrio, cifras grandes en Segoe UI Variable,
rojo solo para lo gastado. Ver variantes.

## Línea base (Regla 0)

| # | Punto | Estado |
|---|---|---|
| 1 | Tokens semánticos claro/oscuro | NO APLICA — superficie oscura fija: flota sobre cualquier fondo y la cuña de la marca solo se lee sobre carbón. Los colores salen de los tokens de la marca, en un solo diccionario de recursos |
| 2 | `prefers-color-scheme` | NO APLICA — ídem; no hay modo claro que seguir |
| 3 | Reflow a 320 px | NO APLICA — ventana de tamaño fijo, no web; se respeta el escalado de Windows (100–200 %) |
| 4 | Objetivo táctil ≥ 24 px | HECHO — botones y mascotas ≥ 32 px |
| 5 | Cuatro estados | HECHO — tabla de estados arriba |
| 6 | Foco visible | HECHO — menús y ajustes con foco de WPF visible en carbón |
| 7 | Operable con teclado | HECHO — menú con teclado (Shift+F10 / tecla de menú), Ajustes e Historial con Tab |
| 8 | Contraste | HECHO — tokens del tema oscuro de la marca: `#EDEDED` y `#A8A8A8` sobre `#121212`/`#1C1C1C` (≥ 7:1 y ≥ 6,5:1; sobre la cuña ≥ 4,6:1). Rótulo «PULSO» en `#EDEDED` (el rojo sobre oscuro no llega a 4,5:1). Aviso `#FF8A80`. Mínimo 12 px |
| 9 | Movimiento reducido | HECHO — si Windows tiene desactivadas las animaciones, no respira ni parpadea |
| 10 | Aviso de sesión | NO APLICA — no hay sesión |
| 11 | Confirmar lo irreversible | HECHO — «Borrar historial» pide confirmación |
| 12 | Formatos | HECHO — `es-DO`, hora local; el histórico en UTC |
| 13 | Trazabilidad | NO APLICA — un solo usuario y datos propios; cada punto del historial lleva su hora y su fuente |
| 14 | Exportar a CSV | HECHO — Historial → Exportar CSV |
| — | Campana | NO APLICA como campana: el trabajo automático (sonda, Codex) muestra su error en la columna del proveedor y en Historial |
