# Política de seguridad

[English](../../SECURITY.md) | [简体中文](../zh-Hans/SECURITY.md) | [繁體中文](../zh-Hant/SECURITY.md) | [日本語](../ja/SECURITY.md) | [한국어](../ko/SECURITY.md) | [Deutsch](../de/SECURITY.md) | [Français](../fr/SECURITY.md) | **Español** | [Português (Brasil)](../pt-BR/SECURITY.md) | [Русский](../ru/SECURITY.md) | [Italiano](../it/SECURITY.md) | [Polski](../pl/SECURITY.md) | [Türkçe](../tr/SECURITY.md) | [Čeština](../cs/SECURITY.md)

## Notificación

Informe los problemas de seguridad de forma privada mediante [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new).

No abra issues públicos para posibles vulnerabilidades y nunca adjunte tráfico real capturado, tokens, cookies ni archivos SAZ/FARX. Incluya una reproducción mínima usando datos sintéticos.

## Alcance

Las correcciones de seguridad se aplican a la versión más reciente de Fiddler Classic CLI en Windows x64 con Fiddler Classic 5.x y 6.x.

Fiddler Classic, su extensión, la CLI y el daemon en segundo plano se ejecutan con los privilegios del usuario actual de Windows. Los canales IPC locales, la configuración guardada y los tokens almacenados están restringidos a ese usuario, y los tokens de clientes con nombre se guardan solo como hashes SHA-256. Otro proceso que se ejecute con el mismo usuario de Windows puede acceder a los mismos archivos y endpoints locales; este proyecto no aísla malware del mismo usuario.

## Datos capturados

Las sesiones de Fiddler suelen contener contraseñas, cookies, claves de API y datos personales. Fiddler Classic CLI devuelve encabezados, cuerpos y tramas WebSocket capturados tal cual, sin censurarlos ni modificarlos.

- Trate la salida de terminal, transcripciones MCP, exportaciones (`curl`, `raw-http`, `har`) y archivos SAZ/FARX como datos sensibles.
- `sessions list --summary` omite encabezados y cuerpos, pero incluye nombres de host y recuentos.
- `doctor --output` escribe un informe solo de metadatos (versiones, capacidades, estado de escucha y mensajes de error fijos) sin tráfico, tokens, nombres de clientes, IPs LAN ni rutas locales. Revíselo antes de compartirlo.

## MCP HTTP

Existen dos servicios HTTP:

- `mcp http` (primer plano): siempre solo en loopback y siempre requiere token bearer.
- `mcp service` (administrado por el daemon): deshabilitado y solo en loopback por defecto, con `--authentication non-loopback`.

Modos de autenticación para `mcp service`:

| Modo | Comportamiento |
| --- | --- |
| `required` | Cada solicitud debe incluir un token bearer válido. |
| `non-loopback` | Predeterminado. Omite la verificación de token solo cuando las IPs local y remota del socket son loopback. |
| `none` | Omite la verificación de token para todos los clientes alcanzables. Requiere confirmación. |

Reglas clave:

- Los encabezados `Host`, `Forwarded` y `X-Forwarded-For` nunca otorgan la exención `non-loopback`; las solicitudes a una IP LAN requieren token incluso desde la misma máquina.
- Con `non-loopback` o `none`, otras cuentas de Windows en la misma máquina y proxies inversos locales conectados por loopback pueden alcanzar el servicio con acceso MCP completo. Use `required` en equipos compartidos o detrás de retransmisores locales.
- Los enlaces remotos (`all` o direcciones `selected` fuera de loopback) usan HTTP sin cifrar y requieren confirmación explícita. Quien observe la ruta de red puede leer el tráfico y reutilizar tokens bearer.
- Ambos servicios HTTP rechazan toda solicitud con encabezado `Origin` de navegador (HTTP 403), incluso con credenciales válidas. Las solicitudes anónimas también requieren un encabezado `Host` coincidente con la dirección y puerto del socket receptor (o `localhost` en loopback) para bloquear ataques DNS rebinding.
- Detenga `mcp service` antes de cambiar su modo de enlace, puerto o modo de autenticación. Revocar el token de un cliente rechaza nuevas solicitudes de inmediato y desconecta sus conexiones activas de HTTP administrado.
- Los metadatos del cliente (`clientInfo` y capacidades) no son confiables y nunca otorgan autorización.

## Acceso local

- `capture start` y `capture stop` solo conectan o desconectan Fiddler Classic como proxy del sistema de Windows. Detener la captura no bloquea clientes dirigidos directamente al puerto del proxy de Fiddler.
- Este proyecto nunca genera, instala ni confía en certificados TLS, y nunca edita reglas del Firewall de Windows ni rutas de red. El descifrado HTTPS se configura únicamente en Fiddler Classic.
- `scripts/install.ps1` verifica el resumen SHA-256 del recurso de GitHub antes de ejecutar `fiddler-classic-cli.exe` (y exige una entrada coincidente en `SHA256SUMS` para instalaciones locales desde ZIP). Salvo que use `-SkipSkills`, invoca el primer ejecutor disponible entre `pnpx`, `pnpm`, `npx` o `corepack` en `PATH` para instalar la habilidad de agente. Ejecute solo versiones y scripts de fuentes confiables.

## Cambios de tráfico

- Las reglas de AutoResponder se pasan directamente a Fiddler Classic. Las acciones nativas pueden redirigir, retrasar, descartar, sintetizar respuestas o leer archivos accesibles para el usuario actual de Windows. Revise las reglas propuestas por agentes antes de habilitarlas.
- Los puntos de interrupción pausan y editan solicitudes o respuestas en vivo antes de reenviarlas. Las activaciones administradas son de un solo uso por defecto y liberan el tráfico pausado tras un tiempo acotado de retención; las pausas manuales definidas en Fiddler no tienen límite del puente.
- Las operaciones destructivas (`app close|restart`, borrar sesiones o reglas, eliminar reglas, sobrescribir SAZ/FARX/exportaciones, cancelar puntos de interrupción, revocar tokens, desconectar clientes y habilitar HTTP remoto o sin autenticación) requieren confirmación explícita (`--yes` en la CLI o el argumento de confirmación en MCP).
- `app close` y `app restart` verifican la propiedad del proceso del usuario actual, solicitan un cierre normal de ventana y nunca cierran Fiddler a la fuerza ni descartan diálogos nativos.
- `daemon stop` y el apagado por inactividad del daemon no revocan tokens ni deshabilitan políticas de inicio HTTP guardadas; deshabilite el servicio administrado o revoque credenciales para finalizar el acceso.
