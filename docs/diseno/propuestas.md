# Propuestas: personajes nuevos y ajustes

> **Estado:** decidido el 13-dic-2026 — Edwin pidió incluir los personajes de las marcas, la Vela y el
> Reloj (ver `docs/marca/personaje.md`, «Personajes añadidos»). Ajustes: al día el 15-dic-2026 (0.11).
> El 15-dic Edwin eligió hacer el horario sin avisos, anclar a una esquina y la Luciérnaga.

## Personajes de las marcas (Clawd de Claude Code, la mascota de Codex/OpenAI)

**Recomendación inicial: no integrarlos** (Edwin decidió incluirlos como uso interno; ver la ficha). Clawd (el muñequito naranja de píxeles del arranque de Claude Code) es de
Anthropic, y las mascotas de Codex/OpenAI son de OpenAI. Redibujarlos sería copiar personajes
ajenos con marca registrada, aunque sea para uso interno, y la propia regla del estudio lo prohíbe
(`video-studio/references/animacion-2d.md`: «Clawd nunca sale en un entregable»). Codex tiene una
carpeta `~/.codex/pets` (vacía en este equipo): si algún día OpenAI o Anthropic publican sus
mascotas con una licencia que permita usarlas, se puede leer de ahí; hoy no.

Lo que sí se puede: **personajes propios que evoquen la idea de cada servicio** sin copiar nada,
con la marca de Villar JA y la misma técnica (Blender en local, ojos en vector, sin coste).

## Personajes propios recomendados

Todos cuentan «lo que queda» con su forma, como la Gota, que es lo que hace que se lean sin números.

| Personaje | Cómo muestra lo que queda | Por qué | Recomendación |
|---|---|---|---|
| **Vela** | La cera baja y la llama se achica; agotada, humo; al renovarse, vela nueva | La metáfora más clara de «se consume con el uso» | **Sí** (p. ej. para Claude) |
| **Reloj de arena** | La arena de arriba es lo que queda; al renovarse se da la vuelta | Las ventanas son de tiempo (5 h, semana): encaja con el dato | **Sí** (p. ej. para Codex) |
| Luciérnaga | La luz se apaga poco a poco | Muy expresiva y pequeña | Hecho (0.11): luz cálida, elegida por Edwin; ficha en `docs/marca/personaje.md` |
| Brote | Hojas que se marchitan y reviven | Amable, pero se lee peor a 72 px | No por ahora |
| Pila con cara | La carga baja | Demasiado vista | No |

Ruta del estudio para cada uno: ficha en `/marca` (`docs/marca/personaje.md`, sección nueva) →
Blender con `arte/blender/sprites.py` (11 niveles como la Gota) → se elige en Ajustes, por servicio.

## Ajustes que se pueden añadir

Hechos en la 0.4: vista, cómo medir, personaje de serie y por servicio, proveedores (encender,
apagar, orden, por archivo), avisos y umbral, sonda y su frecuencia, transparencia, siempre visible,
iniciar con Windows, borrar historial.

| Ajuste | Para qué | Coste | Recomendación |
|---|---|---|---|
| **Proyección de agotamiento** | «A este ritmo te quedas sin margen a las 15:40» (con el ritmo que ya se calcula) | Ninguno | Hecho (0.6) |
| **Ocultar en pantalla completa** | Que no tape juegos, vídeos ni presentaciones | Ninguno | Hecho (0.6) |
| **Tamaño** (80–150 %) | Pantallas grandes o pequeñas | Ninguno | Hecho (0.6) |
| Atajo de teclado global | Mostrar u ocultar (p. ej. Ctrl+Alt+P) | Ninguno | Hecho (0.6) |
| Posición: detrás de las ventanas / encima / acoplado a un borde | Que no tape el trabajo (`posicion.md`) | Ninguno | Hecho (0.9 y 0.11) |
| Aviso de actualización | Instalar versiones nuevas al aceptar (`actualizar.md`) | Ninguno | Hecho (0.10) |
| Clic a través | Hecho en 0.9 como «Apartarse al pasar el ratón» (Ctrl para usarlo); ver `posicion.md` | Ninguno | Hecho |
| Anclar a una esquina | Que vuelva a su esquina al cambiar de monitor, de resolución o de vista; al arrastrarlo se ancla a la más cercana (Ajustes → Panel → Lugar) | Ninguno | Hecho (0.11, Edwin lo pidió el 15-dic) |
| Horario sin avisos | Silenciar notificaciones de noche. **Opcional, apagado de serie: avisa siempre** (decisión de Edwin, 15-dic) | Ninguno | Hecho (0.11) |
| Sonido al agotarse | Aviso audible | Ninguno | No (molesta) |
