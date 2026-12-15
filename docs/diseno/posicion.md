# Posición del widget respecto a las demás ventanas

> Decidido con Edwin el 14-dic-2026 (0.9). Rol: `arquitecto-diseno`, modo evolucionar.

## Problema

Hasta 0.8 había dos estados: **siempre visible** (de serie), que tapaba lo que hubiera debajo
mientras se trabajaba, y apagado, que dejaba el widget enterrado tras cualquier ventana. Volverlo
transparente al pasar el ratón no resuelve el problema de fondo: sigue estando encima (Edwin lo
descartó como solución principal).

## Qué dicen las buenas prácticas

- **«Encima de todo» es la excepción, no la regla.** Una ventana topmost tapa a todas las demás
  aunque no esté activa ([z-order, Microsoft](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features#z-order));
  y si dos programas lo hacen, compiten ([Raymond Chen, «What if two programs did this?»](https://devblogs.microsoft.com/oldnewthing/20050607-00/?p=35413),
  [y su seguimiento](https://devblogs.microsoft.com/oldnewthing/20110310-00/?p=11253)).
- **Los widgets maduros viven en el escritorio, no encima.** macOS Sonoma pone los widgets en el
  escritorio, detrás de las ventanas, y los atenúa mientras se trabaja
  ([MacStories](https://www.macstories.net/stories/macos-sonoma-the-macstories-review/2/),
  [MacRumors](https://www.macrumors.com/guide/how-widgets-work-macos-sonoma/)). Rainmeter, la
  referencia de widgets en Windows, tiene de serie «Normal» y ofrece «On desktop» (detrás de las
  ventanas, no sube al hacer clic); «Stay topmost» avisa de que pelea con otras ventanas
  ([Rainmeter](https://docs.rainmeter.net/manual/settings/skin-sections/)).
- **Para estar siempre a la vista sin tapar**: reservar una franja del borde como la barra de
  tareas ([appbars, Microsoft](https://learn.microsoft.com/en-us/windows/win32/shell/application-desktop-toolbars)),
  o guardarse en una pestaña del borde como el vídeo flotante de Android
  ([Android, picture-in-picture](https://developer.android.com/design/ui/mobile/guides/home-screen/picture-in-picture)).

## Decisión

| Modo | Qué hace | Estado |
|---|---|---|
| **Detrás de las ventanas** (de serie) | Al fondo: nunca tapa una ventana; se ve en el escritorio y en los huecos. **Se asoma** delante con Ctrl+Alt+P, el icono de la bandeja o un aviso (umbral, agotado, volvió, proyección). Vuelve atrás al usar otra ventana, o a los 10 s si nadie lo usa. Un aviso lo asoma sin robar el foco | Hecho (WPF y Avalonia en Windows) |
| **Encima de todo** | Como hasta 0.8 | Hecho |
| **Apartarse al pasar el ratón** (opcional, apagado) | Cuando está delante y el ratón pasa por encima: ~15 % visible y los clics atraviesan a la ventana de abajo; con Ctrl se usa. Solo mira el ratón mientras está apartado | Hecho en la WPF y en Avalonia (Windows, 0.9.1); en Linux y macOS no aparece |
| **Acoplado a un borde** (appbar; decidido con Edwin el 15-dic: abajo de serie, con personaje) | Franja de 44 px (escala con «Tamaño») de lado a lado del monitor, abajo sobre la barra de tareas o arriba; Windows la reserva (`SHAppBarMessage`): las ventanas maximizadas se paran antes y nada la tapa. Por servicio: personaje a 28 px, nombre, cifra y barra con marca de ritmo; al final, el aviso de proyección. No se arrastra; con una app a pantalla completa se aparta; se suelta al salir o cerrar | Hecho en la WPF (0.11.0). En Avalonia, no (se comporta como «Encima») |

La configuración anterior (`SiempreVisible`) no se migra: todos pasan a «Detrás», que es lo que
se decidió como mejor por defecto.

## Comprobado (14-dic-2026, instancia aislada en el escritorio real)

- Detrás: al arrancar queda al fondo (por debajo de las ventanas abiertas) y no roba el foco.
- Ctrl+Alt+P lo pone delante; sin usarlo, a los 10 s vuelve atrás.
- Encima: arriba de todas las ventanas normales.
- Apartarse: con el ratón encima los clics atraviesan; al salir, vuelve a recibirlos.
- Acoplado abajo (15-dic): en un monitor de 1366×768 con la barra de tareas de 48 px, la franja
  quedó en 0,676 1366×44 y el área de trabajo pasó de 720 a 676 px; al cerrar con Alt+F4 volvió a
  720. Matando el proceso, Windows también devuelve el espacio.
