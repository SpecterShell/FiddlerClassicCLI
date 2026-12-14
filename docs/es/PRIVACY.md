# Aviso de privacidad

[English](../../PRIVACY.md) | [简体中文](../zh-Hans/PRIVACY.md) | [繁體中文](../zh-Hant/PRIVACY.md) | [日本語](../ja/PRIVACY.md) | [한국어](../ko/PRIVACY.md) | [Deutsch](../de/PRIVACY.md) | [Français](../fr/PRIVACY.md) | **Español** | [Português (Brasil)](../pt-BR/PRIVACY.md) | [Русский](../ru/PRIVACY.md) | [Italiano](../it/PRIVACY.md) | [Polski](../pl/PRIVACY.md) | [Türkçe](../tr/PRIVACY.md) | [Čeština](../cs/PRIVACY.md)

## Telemetría

Fiddler Classic CLI no recopila telemetría, análisis, métricas de uso ni informes de fallos.

## Datos locales

Todos los archivos escritos por Fiddler Classic CLI permanecen en su equipo dentro del perfil del usuario actual de Windows:

| Ruta | Contenido |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | Ajustes de MCP HTTP, preferencia de idioma (`Locale`: `system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` o `cs`), token bearer predeterminado, hashes SHA-256 de tokens de clientes con nombre y política de apagado del daemon. |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | Ruta y versión de la CLI instalada usadas por el panel de Fiddler. |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | Ejecutable instalado `fiddler-classic-cli.exe`. |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | Ensamblados desplegados `FiddlerClassicCLI.Bridge.dll` y `FiddlerClassicCLI.Protocol.dll`. |

Las exportaciones (`sessions export`, `sessions body`, `sessions websocket ... get`), archivos (`sessions save`), copias de seguridad de reglas (`autoresponder rules save`) e informes de diagnóstico (`doctor --output`) se escriben solo en las rutas que usted indique explícitamente.

## Tráfico capturado

Las sesiones capturadas permanecen dentro de Fiddler Classic hasta que usted las inspecciona, exporta o guarda.

- Fiddler Classic CLI nunca censura ni altera encabezados, cuerpos, cookies, tokens ni tramas WebSocket capturados.
- El daemon en segundo plano solo mantiene en memoria metadatos mínimos de conexiones activas y nunca guarda en disco URLs, encabezados, tokens ni cuerpos capturados.
- Cuando conecta un cliente MCP (como un agente de programación con IA), cualquier metadato de sesión, encabezado o bloque de carga útil devuelto por las herramientas MCP se comparte con ese cliente y con el proveedor de modelos o servicio que utilice.

## Llamadas de red

Fiddler Classic CLI no realiza solicitudes de red en segundo plano por su cuenta. Las conexiones externas solo ocurren en estos casos:

- Ejecutar `scripts/install.ps1` descarga `fiddler-classic-cli.exe` (y el texto localizado del instalador cuando se ejecuta de forma independiente) desde GitHub. Salvo que pase `-SkipSkills`, también ejecuta `pnpx`, `pnpm`, `npx` o `corepack` para invocar la CLI de terceros `skills`, que se conecta a npm y GitHub y sigue su propia política de privacidad.
- Ejecutar `request send` o `sessions replay` envía tráfico a través de Fiddler Classic a las URLs de destino que usted elija.
- Habilitar enlaces remotos de `mcp service` expone un servicio HTTP en las interfaces que usted configure.
- Fiddler Classic es un producto independiente de Progress Telerik con su propia política de privacidad y comprobaciones de actualización.

## Diagnóstico

`doctor --output` escribe un archivo JSON solo de metadatos con versiones, capacidades, estado de escucha y mensajes de error fijos. Excluye tráfico capturado, tokens, nombres de clientes, direcciones LAN, rutas locales y texto sin procesar de excepciones. Revise el archivo antes de compartirlo públicamente.

## Eliminación de datos

1. Detenga el daemon (`fiddler-classic-cli daemon stop`) y desinstale la extensión (`fiddler-classic-cli bridge uninstall --yes`).
2. Elimine `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` y `%LOCALAPPDATA%\FiddlerClassicCLI`.
3. Elimine cualquier archivo `.saz`, `.farx`, de exportación o de diagnóstico que haya guardado.

## Contacto

Para preguntas de privacidad o seguridad, abra un [issue en GitHub](https://github.com/SpecterShell/FiddlerClassicCLI/issues) o use [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new) para informes sensibles.
