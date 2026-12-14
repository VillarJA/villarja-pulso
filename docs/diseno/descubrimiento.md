# Descubrimiento — Villar JA Pulso

> **Estado:** borrador (13-dic-2026)

## Negocio y usuario

- **Quién lo usa:** Edwin (dueño de Villar JA), en su portátil Windows 11, todo el día. Trabaja con
  Claude Code (sobre todo en la pestaña Code de la app de escritorio de Claude) y con Codex, en
  paralelo y en varios proyectos a la vez (`proyectos.json`: 18).
- **Qué dinero está en juego:** los planes de suscripción (Claude Team, ChatGPT Plus para Codex).
  Quedarse sin límite a media tarea para el trabajo de clientes; no ver el consumo hace que se
  gaste el semanal en dos días.
- **Hoy:** mira `/usage` o la tarjeta de uso de la app cuando ya va mal. No hay histórico.

## Tareas críticas

1. **De un vistazo, cuánto me queda** de cada servicio antes de lanzar algo largo.
2. **Cuándo vuelve** si está agotado (para decidir: espero o paso al otro).
3. **Si voy demasiado rápido**: ritmo de gasto respecto a la ventana (5 h y semana).
4. **Repasar el consumo** de la semana (qué día, qué servicio).
5. **Configurarlo una vez y olvidarse**: personaje, vista, qué servicios, que arranque solo.

## Restricciones

- **Consumo mínimo**: es una utilidad que vive siempre abierta (medido: reposo 1,9 % de un núcleo).
- **Sin credenciales**: no lee tokens; usa lo que Claude Code y Codex ya exponen.
- **Sin servidor**: todo local; el histórico no sale del equipo.
- La app de escritorio de Claude **no ejecuta la línea de estado** ni los hooks reciben límites
  (comprobado el 13-dic-2026): para leer Claude cuando se usa desde la app hace falta una **sonda**
  (llamada mínima a Claude Code, ~0,004 USD equivalentes con caché).
