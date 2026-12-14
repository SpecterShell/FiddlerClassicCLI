# Fiddler Classic CLI

[English](../../README.md) | [简体中文](../zh-Hans/README.md) | [繁體中文](../zh-Hant/README.md) | [日本語](../ja/README.md) | [한국어](../ko/README.md) | [Deutsch](../de/README.md) | [Français](../fr/README.md) | **Español** | [Português (Brasil)](../pt-BR/README.md) | [Русский](../ru/README.md) | [Italiano](../it/README.md) | [Polski](../pl/README.md) | [Türkçe](../tr/README.md) | [Čeština](../cs/README.md)

Interfaz de línea de comandos y servidor MCP para Fiddler Classic 5.x y 6.x en Windows. Inspeccione tráfico capturado, repita solicitudes, edite reglas de AutoResponder y controle puntos de interrupción desde scripts o agentes de IA.

Sin afiliación con Progress Telerik. Fiddler Classic sigue siendo el motor de captura.

![Fiddler Classic con Fiddler Classic CLI listando e inspeccionando una sesión capturada](../images/cli-sessions-preview.webp)

## Requisitos

- Windows x64
- Fiddler Classic 5.x o 6.x

## Instalación

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Esto descarga `fiddler-classic-cli.exe` desde la última versión de GitHub, verifica su resumen SHA-256, lo instala en `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`, actualiza su `PATH` de usuario, instala la extensión de Fiddler e instala la habilidad de agente cuando `pnpx`, `pnpm`, `npx` o `corepack` está disponible (pase `-SkipSkills` para omitirla). Revise [install.ps1](../../scripts/install.ps1) antes de ejecutarlo.

Reinicie Fiddler Classic después de instalar. En el primer inicio, Fiddler puede pedir confirmación para dos archivos de extensión sin verificar (`FiddlerClassicCLI.Bridge.dll` y `FiddlerClassicCLI.Protocol.dll`). Permítalos y compruebe la conexión:

```powershell
# Comprobar instalación de Fiddler, archivos de extensión y conexión local
fiddler-classic-cli doctor

# Mostrar estado de captura de Fiddler y recuento de sesiones actuales
fiddler-classic-cli status
```

Consulte la [guía de instalación](./installation.md) para instalaciones sin conexión, rutas personalizadas y verificación con `gh attestation verify`.

## Inicio rápido

Capturar e inspeccionar tráfico:

```powershell
# Iniciar Fiddler Classic sin conectarlo al proxy del sistema
fiddler-classic-cli app open

# Conectar Fiddler Classic al proxy del sistema de Windows
fiddler-classic-cli capture start

# Listar sesiones capturadas que coincidan con un host
fiddler-classic-cli sessions list --host example.test

# Mostrar metadatos y encabezados ordenados de la sesión 1
fiddler-classic-cli sessions show 1

# Guardar el cuerpo sin procesar de la respuesta de la sesión 1 en disco
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# Desconectar Fiddler Classic del proxy del sistema de Windows
fiddler-classic-cli capture stop
```

Filtrar llamadas con error y observar tráfico nuevo:

```powershell
# Listar hasta 20 sesiones canceladas o HTTP 400+ de un host
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# Resumir recuentos, tamaños y tiempos de sesiones sin leer cuerpos
fiddler-classic-cli sessions list --host api.example.test --summary

# Emitir las próximas 5 sesiones POST completadas como JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

Repetir, comparar y exportar sesiones:

```powershell
# Repetir la sesión 42 sin encabezados condicionales y esperar su finalización
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Comparar metadatos, encabezados, tiempos y hashes de cuerpo de dos sesiones
fiddler-classic-cli sessions diff 41 42

# Exportar la sesión 42 como un comando cURL
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# Exportar sesiones coincidentes como archivo HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

Simular un endpoint con AutoResponder:

```powershell
# Agregar una regla que devuelva HTTP 200 para una URL exacta
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Local stub"

# Habilitar AutoResponder permitiendo que las solicitudes sin coincidencia lleguen a la red
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

Pausar y modificar una solicitud en vivo con un punto de interrupción:

```powershell
# Activar un punto de interrupción de solicitud de un solo uso con retención de hasta 60 segundos
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Esperar hasta 30 segundos a que se pause una solicitud coincidente
fiddler-classic-cli breakpoints wait --timeout 30

# Agregar un encabezado y reemplazar el cuerpo del punto de interrupción pausado bp-1
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# Reanudar el punto de interrupción pausado bp-1
fiddler-classic-cli breakpoints resume bp-1
```

Hay más ejemplos en la [referencia de la CLI](./cli.md).

## Comandos

Ejecute `fiddler-classic-cli` o cualquier subcomando sin argumentos para ver la ayuda. Agregue `--json` para salida estructurada, o `--locale <locale>` (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) para cambiar el idioma en una sola ejecución.

```text
doctor | status
app detect|open|close|restart
capture start|stop
sessions list|watch|show|body|clear|remove|save|load|replay|export|diff|websocket
request send
autoresponder status|configure|rules
breakpoints status|arms|arm|disarm|list|wait|show|update|resume|abort
bridge install|uninstall
daemon start|status|stop|configure
mcp stdio|http|service|clients|connections
config token|locale
```

Comportamiento clave:

- `sessions list` devuelve 100 sesiones por defecto (máximo 1.000), y `--summary` agrega recuentos, tamaños y tiempos sin leer encabezados ni cuerpos.
- `sessions show` imprime metadatos y encabezados en orden original sin leer cuerpos.
- `sessions body` y `sessions websocket ... get` transmiten bytes sin procesar; `--output -` escribe solo los bytes de carga útil en stdout.
- `sessions export` genera `curl`, `raw-http` o `har`.
- `app open` inicia Fiddler con `-noattach`; `app close` y `app restart` solicitan un cierre normal de ventana tras confirmación.
- Los comandos destructivos requieren confirmación (`--yes` en modo no interactivo).

Consulte la [referencia de la CLI](./cli.md) para ver indicadores, filtros y códigos de salida.

## MCP

### Stdio

```json
{
  "mcpServers": {
    "fiddler-classic-cli": {
      "command": "C:\\path\\to\\fiddler-classic-cli.exe",
      "args": ["mcp", "stdio"]
    }
  }
}
```

### HTTP

Ejecute un servidor loopback en primer plano (siempre requiere un token bearer de `config token show`):

```powershell
fiddler-classic-cli mcp http
```

O use el servicio persistente del daemon (deshabilitado y solo en loopback por defecto):

```powershell
# Configurar el servicio administrado MCP HTTP en el puerto 8877 de loopback
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# Iniciar el servicio administrado MCP HTTP
fiddler-classic-cli mcp service enable

# Crear una credencial de cliente con nombre e imprimir su token bearer una sola vez
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### Herramientas

- Inspección: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Acciones: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Puntos de interrupción: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

Las herramientas de carga útil devuelven bloques de 64 KiB por separado de los metadatos.

## Panel de Fiddler

La extensión agrega una pestaña `Fiddler Classic CLI` dentro de Fiddler Classic (`Tools -> Fiddler Classic CLI`) para administrar el servicio persistente MCP HTTP, clientes autorizados, conexiones activas, pipes con nombre, el idioma y la política de apagado del daemon.

![Pestaña MCP en el panel de Fiddler Classic CLI](../images/gui-mcp-tab.webp)

![Pestaña Ajustes en el panel de Fiddler Classic CLI](../images/gui-settings-tab.webp)

Consulte la [guía del panel de Fiddler](./gui.md) para ver todos los controles de las pestañas `MCP`, `Pipes con nombre` y `Ajustes`.

## Habilidades

Hay una habilidad de agente disponible en [skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md). `install.ps1` la instala automáticamente cuando `pnpx`, `pnpm`, `npx` o `corepack` está en `PATH` (omítala con `-SkipSkills`), o puede instalarla directamente:

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## Seguridad

El tráfico capturado nunca se censura ni modifica, por lo que la salida puede contener contraseñas, cookies y tokens. Trate stdout, las exportaciones y los archivos SAZ como datos sensibles.

- La IPC local y los tokens guardados se restringen al usuario actual de Windows.
- Los enlaces remotos de MCP HTTP y la autenticación anónima `none` requieren confirmación explícita.
- `capture start|stop` solo cambia el proxy del sistema de Windows y nunca instala ni confía en certificados.

Consulte [SECURITY.md](./SECURITY.md) para la política de seguridad y [PRIVACY.md](./PRIVACY.md) para detalles de privacidad.

## Documentación

- [Instalación](./installation.md)
- [Panel de Fiddler](./gui.md)
- [Referencia de la CLI](./cli.md)
- [Tipos de funciones](./feature-types.md)
- [Guía de contribución](./CONTRIBUTING.md)

## Compilación

Requiere el SDK de .NET 10 y una instalación local de Fiddler Classic (`-p:FiddlerInstallDir="C:\path\to\Fiddler"` si está instalado fuera de la ruta predeterminada):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Instale la compilación local con `./scripts/install-local.ps1`.

## Licencia

Copyright 2026 SpecterShell. [Apache License 2.0](../../LICENSE).
