# Firmar el zip de Windows

> Investigado el 15-dic-2026 (paso 9 del plan). Sin decidir: es Edwin quien elige.

Hoy el zip no va firmado: SmartScreen avisa «editor desconocido» la primera vez que alguien lo
descarga. Firmar no quita el aviso de un día para otro: desde 2024 ni siquiera un certificado EV
se salta SmartScreen; la reputación se gana con descargas de una misma identidad firmante
([Microsoft, opciones de firma](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/code-signing-options)).

## Opciones

| Opción | Coste | A nombre de | Encaja con Pulso |
|---|---|---|---|
| **SignPath Foundation** ([signpath.org](https://signpath.org/), [condiciones](https://signpath.org/terms)) | **Gratis** para código abierto | «SignPath Foundation» (no Villar JA) | Probable, con trabajo: ver abajo |
| Certum Open Source Code Signing ([tienda](https://shop.certum.eu/open-source-code-signing.html)) | €25 (código, con tarjeta y lector propios) · €49 (en la nube, SimplySign) · €69 (juego con tarjeta y lector), al año | La persona, con «Open Source Developer» delante | Sí, pero a nombre de Edwin y firmar en la CI con SimplySign es incómodo |
| Azure Artifact Signing (antes Trusted Signing) | US$9,99/mes (básico) | La persona u organización verificada | **No**: individuos solo en EE. UU. y Canadá; organizaciones en una lista de países donde no está República Dominicana ([resumen de precios y requisitos](https://licenseseat.com/azure-trusted-signing)) |
| Microsoft Store (MSIX) | La tienda vuelve a firmar el paquete | Microsoft | Otro canal de distribución (MSIX), otro proyecto |
| Certificado OV o EV clásico | ~US$300–900/año | Villar JA | Caro para una app gratuita |

## SignPath Foundation, qué pide

De sus [condiciones](https://signpath.org/terms) (resumen):

- Licencia OSI sin doble licencia comercial (**MIT: sí**) y sin componentes cerrados.
- Proyecto mantenido y ya publicado; funciones descritas en la página de descarga (**sí**: README).
- Solo binarios compilados por una CI desde el repo (**sí**: `publicar.yml`).
- Aprobación manual de cada firma; MFA para todo el equipo en SignPath y en GitHub.
- Una página «Code signing policy» en la portada y la descarga con la atribución («Free code
  signing provided by SignPath.io, certificate by SignPath Foundation»), los roles del equipo y una
  política de privacidad.
- Transferencias de datos declaradas y que se puedan apagar (**sí**: la búsqueda de versiones en
  GitHub, apagable en Ajustes; hay que ponerlo en la política de privacidad).
- SignPath puede rechazarlo si el proyecto no tiene reputación comprobable (Pulso es nuevo).
- Dudas a resolver con ellos: los personajes de marcas ajenas (Clawd se dibuja en código; las
  mascotas de Codex se descargan, no van en el zip) — `NOTICE.md` ya los deja fuera de la licencia.

Proyectos que ya lo usan: Stellarium, LiteDB, Flameshot ([lista de ejemplos](https://www.ossperks.com/programs/signpath)).

## Recomendación

1. **SignPath Foundation** (gratis): preparar el repo (página de política de firma y de
   privacidad, roles, el paso de firma en `publicar.yml` con aprobación manual) y que Edwin envíe la
   solicitud en [signpath.org/apply](https://signpath.org/apply). El editor que verá la gente será
   «SignPath Foundation».
2. Si la rechazan: **Certum Open Source** (€25–69 al año), a nombre de Edwin.
3. macOS sigue con firma ad hoc (`instalar-mac.sh`): SignPath no firma para Apple.
