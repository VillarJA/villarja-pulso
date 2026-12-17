# «Acerca de» e instalador de Windows

> Pedido de Edwin (17-dic-2026): saber en qué versión está Pulso y poder instalarlo sin comandos.
> Modo *evolucionar*: sigue `DESIGN.md` (ventanas oscuras, segmentos, botón oscuro, mínimo 12 px).
> **Estado:** decisiones técnicas tomadas con Edwin el 17-dic-2026 («¿qué recomiendas?»; sin
> administrador). Las pantallas se revisan con capturas antes de publicar.

## Decisiones técnicas

| Decisión | Por qué |
|---|---|
| **Inno Setup 7** (gratis), `Setup.exe` por usuario, **sin administrador** | Pulso solo lee la carpeta del usuario; se instala en `%LOCALAPPDATA%\Programs\VillarJA Pulso`, la misma de `instalar.ps1`, así que instalar encima de una instalación hecha con el zip la actualiza |
| **.NET dentro** (self-contained) | Era el único requisito que obligaba a instalar algo, y el instalador de .NET de Microsoft pide administrador. ~50 MB de descarga; la memoria en uso no cambia (es el mismo runtime) |
| **El aviso de actualización usa el `Setup.exe`** cuando la Release lo trae (`/VERYSILENT`, sin tocar tareas ni la línea de estado); si no, el zip como hasta ahora | Un solo camino de instalación; las versiones 0.10–0.13 siguen actualizando con el zip |
| Inno Setup se baja en la CI de su Release oficial con **SHA-256 fijado** | No depende de lo que traiga la máquina de GitHub (6.7.1 vieja o ninguna) y no ejecuta nada sin comprobar |
| Velopack descartado por ahora | Sustituiría el actualizador recién probado en los tres sistemas |
| Sin firma de código todavía | Windows SmartScreen avisará «Editor desconocido» → *Más información → Ejecutar de todas formas*. Firma gratuita: SignPath (`docs/firma.md`), pendiente de decidir |

## Instalador (secuencia)

1. **Bienvenida**: «Villar JA Pulso 0.14.0 — cuánto te queda de Claude Code, Codex y otros». Sin
   carpeta que elegir (siempre la del usuario).
2. **Lo que encontré en este equipo** (página propia, solo lectura):
   - Claude Code (terminal o app de escritorio) — encontrado / no encontrado.
   - Codex (terminal o app) — encontrado / no encontrado.
   - Node — necesario solo para la línea de estado de Claude Code en terminal.
   - Si falta algo, qué pasa: «Pulso lo leerá en cuanto lo instales; no hace falta reinstalar».
     **No instala nada de esto por su cuenta.**
3. **Opciones** (tareas): *Conectar con la línea de estado de Claude Code* (marcada si hay Node;
   si ya hay otra línea de estado, no se toca), *Iniciar con Windows* (marcada), *Icono en el
   escritorio* (sin marcar).
4. **Instalar**: si Pulso está abierto, se cierra solo (Restart Manager).
5. **Fin**: *Abrir Pulso* marcado.

**Si algo falla a mitad**: Inno deshace los archivos copiados; la configuración e historial
(`%LOCALAPPDATA%\VillarJA\Pulso`, `%APPDATA%\VillarJA\Pulso`) no se tocan nunca.
**Desinstalar** (Configuración → Aplicaciones): cierra Pulso, quita el arranque con Windows y la
línea de estado (solo si es la de Pulso); conserva historial y configuración.

## «Acerca de Pulso» (menú y bandeja → «Acerca de Pulso…»)

Ventana de 420 px, como Ajustes:

- Personaje de serie (64 px) + «PULSO» (Jura) + «de Villar JA».
- **Versión 0.14.0** (20 px semibold) y debajo la compilación (`+abc1234`, 12 px, `#A8A8A8`).
- **Estado de actualización** (una línea + una acción), al abrir comprueba en GitHub:

| Estado | Texto | Acción |
|---|---|---|
| Comprobando | «Comprobando si hay una versión nueva…» | — |
| Al día | «Estás al día · comprobado a las 10:42» | Buscar de nuevo |
| Hay nueva | «Hay una versión nueva: 0.15.0» | **Actualizar ahora** · Novedades |
| Instalando | «Descargando la 0.15.0…» | (desactivado) |
| Sin conexión | «No se pudo comprobar (sin conexión con GitHub)» en `#FF8A80` | Reintentar |

- Enlaces: Novedades · Código y ayuda (GitHub) · Licencia (MIT; personajes de terceros fuera) ·
  Abrir la carpeta de datos.
- Pie: «© 2026 Villar JA · Licencia MIT».

## Línea base

| # | Punto | Estado |
|---|---|---|
| 1–2 | Tokens y modo del sistema | NO APLICA: Pulso es siempre oscuro (DESIGN.md, flota sobre cualquier escritorio); el instalador usa el estilo oscuro de Inno para ir a juego |
| 3 | Reflow a 320 px | NO APLICA: ventana de escritorio de ancho fijo (420 px) |
| 4 | Objetivo ≥ 24 px | HECHO: botones de 30 px (DESIGN.md) |
| 5 | Estados | HECHO: la tabla de arriba (comprobando, al día, nueva, instalando, sin conexión) |
| 6–7 | Foco visible, teclado | HECHO: botones y enlaces con los estilos de Estilos.xaml; Esc cierra |
| 8 | Contraste | HECHO: `#EDEDED` y `#A8A8A8` sobre `#1C1C1C`; error en `#FF8A80` |
| 9 | Movimiento reducido | NO APLICA: nada se anima |
| 10, 13, 14 | Sesión, trazabilidad, CSV | NO APLICA: sin sesión ni datos tabulares |
| 11 | Confirmar lo irreversible | HECHO: desinstalar lo confirma Windows; actualizar pide el clic |
| 12 | Formatos | HECHO: hora local `HH:mm` |
