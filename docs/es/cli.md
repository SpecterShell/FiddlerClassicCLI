# Referencia de la CLI

[English](../en/cli.md) | [简体中文](../zh-Hans/cli.md) | [繁體中文](../zh-Hant/cli.md) | [日本語](../ja/cli.md) | [한국어](../ko/cli.md) | [Deutsch](../de/cli.md) | [Français](../fr/cli.md) | **Español** | [Português (Brasil)](../pt-BR/cli.md) | [Русский](../ru/cli.md) | [Italiano](../it/cli.md) | [Polski](../pl/cli.md) | [Türkçe](../tr/cli.md) | [Čeština](../cs/cli.md)

## Fundamentos

Ejecute `fiddler-classic-cli` o cualquier subcomando sin argumentos para mostrar la ayuda. Pase `--version` para ver la versión instalada.

Las opciones globales funcionan en cualquier comando:

- `--json`: escribe JSON estructurado en stdout (los errores permanecen en JSON en inglés).
- `--locale <locale>`: cambia el idioma de salida humana para un comando (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`).

Flujos de salida:

- stdout lleva solo la salida declarada (tablas legibles, `--json`, bytes sin procesar con `--output -` o `mcp stdio`).
- stderr lleva errores y diagnósticos.
- Los valores de argumentos con prefijo `@` se mantienen literales (los archivos de respuesta están deshabilitados).
- Los comandos destructivos requieren confirmación; pase `--yes` (`-y`) en scripts.
- stdout redirigido y `NO_COLOR` muestran tablas ASCII simples; las terminales estrechas cambian a registros verticales apilados.

## Idioma

Configure el idioma de visualización (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` o `cs`) guardado en el campo `Locale` de `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` tanto para la CLI como para el panel de Fiddler.

```powershell
# Mostrar el idioma guardado y el activo
fiddler-classic-cli config locale show

# Guardar español como idioma predeterminado
fiddler-classic-cli config locale set es

# Cambiar el idioma de visualización para un solo comando
fiddler-classic-cli status --locale en
```

## Diagnóstico

Inspeccione la configuración local de Fiddler Classic, el estado de la conexión y la captura.

```powershell
# Ejecutar todas las comprobaciones locales del entorno y la conexión
fiddler-classic-cli doctor

# Escribir un informe de diagnóstico solo de metadatos sin tráfico ni tokens
fiddler-classic-cli doctor --output report.json

# Mostrar estado de captura en vivo, puerto proxy y recuento de sesiones
fiddler-classic-cli status
```

## Aplicación Fiddler

Administre procesos de Fiddler Classic del usuario actual sin forzar el cierre ni descartar diálogos nativos.

```powershell
# Listar ejecutables de Fiddler Classic instalados y procesos en ejecución
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# Iniciar Fiddler Classic con -noattach
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# Solicitar un cierre normal de ventana para un proceso de Fiddler Classic en ejecución
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# Cerrar y volver a iniciar Fiddler Classic con -noattach
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## Captura

Active o desactive la captura del proxy del sistema de Windows a través de Fiddler Classic sin instalar ni confiar en certificados.

```powershell
# Conectar Fiddler Classic al proxy del sistema de Windows
fiddler-classic-cli capture start

# Desconectar Fiddler Classic del proxy del sistema de Windows
fiddler-classic-cli capture stop
```

## Sesiones

Inspeccione, observe, repita, archive y administre sesiones HTTP(S) y tramas WebSocket capturadas. Las cargas útiles nunca se decodifican ni censuran, y las rutas `.saz` deben ser absolutas.

```powershell
# Listar sesiones capturadas o agregar recuentos, tamaños y tiempos (--summary)
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# Observar sesiones recién completadas hasta el tiempo límite o cantidad
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# Mostrar metadatos de la sesión y encabezados ordenados sin leer cuerpos
fiddler-classic-cli sessions show <session-id>

# Escribir un cuerpo sin procesar de solicitud o respuesta en un archivo o stdout (-)
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# Comparar metadatos, encabezados, tiempos y hashes de cuerpo de dos sesiones
fiddler-classic-cli sessions diff <left-id> <right-id>

# Borrar todas las sesiones de Fiddler Classic
fiddler-classic-cli sessions clear --yes

# Eliminar IDs de sesión específicos de Fiddler Classic
fiddler-classic-cli sessions remove --ids 1 2 --yes

# Guardar todas las sesiones o las seleccionadas en un archivo SAZ
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# Cargar sesiones desde un archivo SAZ en Fiddler Classic
fiddler-classic-cli sessions load <absolute-path.saz>

# Repetir una sesión capturada a través de Fiddler Classic
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# Listar tramas WebSocket capturadas en una sesión de túnel
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# Escribir la carga útil sin procesar de una trama WebSocket en un archivo o stdout (-)
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

Ejemplos:

```powershell
# Buscar respuestas lentas de API con error
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# Inspeccionar metadatos y encabezados de la sesión 42
fiddler-classic-cli sessions show 42

# Guardar el cuerpo de respuesta sin procesar de la sesión 42 en disco
fiddler-classic-cli sessions body 42 --direction response --output response.json

# Transmitir los bytes de respuesta sin procesar de la sesión 42 a stdout
fiddler-classic-cli sessions body 42 --direction response --output -

# Observar las próximas 3 solicitudes POST completadas como JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# Repetir la sesión 42 sin encabezados condicionales y esperar su finalización
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Comparar la sesión original con la repetida
fiddler-classic-cli sessions diff 42 43

# Guardar sesiones seleccionadas en un archivo SAZ
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# Listar las primeras 20 tramas WebSocket de la sesión 50
fiddler-classic-cli sessions websocket 50 list --limit 20

# Exportar la carga útil de la trama 0 de la sesión 50
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## Filtros

Opciones de filtrado compartidas por `sessions list`, `sessions watch` y `sessions export` en formato HAR:

| Opción | Significado |
| --- | --- |
| `--min-id`, `--max-id` | Límites inclusivos de ID de sesión (`list` y `export` HAR). |
| `--method` | Método HTTP exacto. |
| `--host` | Subcadena del host. |
| `--url` | Subcadena de la URL completa. |
| `--status` | Código de estado HTTP exacto. |
| `--content-type` | Subcadena de `Content-Type` de la respuesta. |
| `--process` | Subcadena del proceso cliente. |
| `--header-name`, `--header-value` | Nombre exacto de encabezado / subcadena de valor de encabezado (solicitud o respuesta). |
| `--min-duration-ms`, `--max-duration-ms` | Rango de duración en milisegundos. |
| `--protocol` | Cadena exacta de protocolo (por ejemplo `HTTP/1.1`). |
| `--min-body-bytes`, `--max-body-bytes` | Rango combinado de bytes de cuerpo de solicitud y respuesta. |
| `--errors-only`, `--successful-only` | Solo sesiones canceladas o HTTP 400+, o excluirlas (mutuamente excluyentes). |
| `--body-contains` | Subcadena UTF-8 exacta dentro de un prefijo acotado del cuerpo. |
| `--body-direction` | Lado de búsqueda del cuerpo: `request` o `response` (predeterminado `response`). |
| `--body-search-bytes` | Máximo de bytes de prefijo buscados por sesión (predeterminado 65.536, máximo 1.048.576). |

## Exportaciones

Exporte tráfico capturado a `curl`, `raw-http` o HAR 1.2 sin censurar encabezados ni cuerpos.

```powershell
# Exportar una sesión como comando cURL o solicitud HTTP sin procesar
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# Exportar sesiones filtradas como archivo HAR 1.2
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

Ejemplos:

```powershell
# Imprimir un comando cURL para la sesión 42 en stdout
fiddler-classic-cli sessions export 42 --format curl --output -

# Guardar la solicitud exacta capturada en red para la sesión 42
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# Exportar hasta 50 sesiones coincidentes a un archivo HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# Exportar una sola sesión a HAR 1.2 usando límites inclusivos de ID
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## Solicitudes

Envíe solicitudes `http://` o `https://` a través de Fiddler Classic (`--body` y `--body-file` son mutuamente excluyentes, máximo 4 MiB).

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

Ejemplos:

```powershell
# Enviar una solicitud GET y esperar la sesión capturada
fiddler-classic-cli request send https://api.example.test/health --wait

# Enviar una solicitud POST JSON con cuerpo en línea
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# Subir un archivo binario con PUT
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

Administre los interruptores y reglas ordenadas de AutoResponder en Fiddler Classic (máximo 5.000 reglas, evaluadas directamente por Fiddler).

```powershell
# Mostrar interruptores y recuento de reglas de AutoResponder
fiddler-classic-cli autoresponder status

# Actualizar interruptores globales de AutoResponder
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# Listar reglas en orden de evaluación
fiddler-classic-cli autoresponder rules list

# Agregar al final una regla coincidencia/acción
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# Actualizar campos de una regla existente
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# Mover una regla a un índice basado en cero
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# Quitar una sola regla
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# Borrar todas las reglas de AutoResponder
fiddler-classic-cli autoresponder rules clear --yes

# Guardar todas las reglas en un archivo FARX
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# Cargar o reemplazar reglas desde un archivo FARX
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

Ejemplos:

```powershell
# Agregar una regla de respuesta con archivo local y 150 ms de latencia
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Local flags" --latency-ms 150

# Habilitar AutoResponder con paso directo y latencia por regla
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# Inspeccionar las reglas activas y sus IDs
fiddler-classic-cli autoresponder rules list

# Respaldar todas las reglas de AutoResponder en un archivo FARX
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## Puntos de interrupción

Pause, edite, reanude o cancele tráfico en vivo en Fiddler Classic (un solo uso por defecto, retención predeterminada de 30s / máxima de 300s, máximo 128 activaciones y 128 pausas pendientes).

```powershell
# Mostrar activaciones vigentes y sesiones pausadas actualmente
fiddler-classic-cli breakpoints status

# Listar activaciones de puntos de interrupción vigentes
fiddler-classic-cli breakpoints arms

# Activar un punto de interrupción de solicitud o respuesta
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# Quitar una activación vigente sin reanudar sesiones ya pausadas
fiddler-classic-cli breakpoints disarm <arm-id>

# Listar puntos de interrupción pausados actualmente
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# Esperar un punto de interrupción recién pausado tras un cursor de secuencia
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# Mostrar metadatos y encabezados de un punto de interrupción pausado
fiddler-classic-cli breakpoints show <breakpoint-id>

# Modificar una solicitud o respuesta pausada antes de reanudar
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# Reanudar una sesión pausada
fiddler-classic-cli breakpoints resume <breakpoint-id>

# Cancelar una sesión pausada
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

Ejemplos:

```powershell
# Activar un punto de interrupción de solicitud de un solo uso para llamadas POST
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Esperar hasta 30 segundos a que se pause una solicitud coincidente
fiddler-classic-cli breakpoints wait --timeout 30

# Inspeccionar la solicitud pausada
fiddler-classic-cli breakpoints show bp-1

# Inyectar un encabezado y quitar If-None-Match
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# Reanudar la solicitud modificada
fiddler-classic-cli breakpoints resume bp-1

# Activar un punto de interrupción de respuesta para HTTP 500
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# Esperar a que se pause la respuesta 500
fiddler-classic-cli breakpoints wait --timeout 30

# Reemplazar el estado y el cuerpo de la respuesta
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# Reanudar la respuesta modificada
fiddler-classic-cli breakpoints resume bp-2
```

## Daemon

Controle el daemon en segundo plano que retransmite solicitudes y aloja MCP HTTP administrado (el apagado automático usa `never` por defecto; `idle` acepta de `1` a `10080` minutos).

```powershell
# Iniciar el daemon en segundo plano si no está en ejecución
fiddler-classic-cli daemon start

# Mostrar estado del proceso, pipe y política de apagado del daemon
fiddler-classic-cli daemon status

# Detener el daemon en segundo plano y su servicio MCP HTTP
fiddler-classic-cli daemon stop

# Configurar la política de apagado automático por inactividad
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

Ejecute servidores MCP en primer plano sobre stdio o HTTP en loopback (las herramientas de cuerpo y WebSocket devuelven como máximo 64 KiB por llamada).

Servidor stdio en primer plano:

```powershell
fiddler-classic-cli mcp stdio
```

Servidor HTTP en loopback en primer plano y gestión de tokens:

```powershell
# Iniciar el servidor MCP HTTP en loopback en primer plano
fiddler-classic-cli mcp http [--port 8877]

# Imprimir el token bearer HTTP predeterminado
fiddler-classic-cli config token show

# Generar y guardar un nuevo token bearer HTTP predeterminado
fiddler-classic-cli config token rotate
```

Grupos de herramientas MCP (36 herramientas en total):

- Inspección: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Acciones: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Puntos de interrupción: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

## HTTP administrado

Administre el servicio MCP HTTP del daemon, sus clientes y sus conexiones (deshabilitado y solo en loopback por defecto, `--authentication non-loopback`, siempre rechaza encabezados `Origin` de navegadores).

```powershell
# Mostrar estado guardado y activo del servicio HTTP administrado
fiddler-classic-cli mcp service status

# Configurar modo de enlace, direcciones, puerto, política de inicio y autenticación
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# Habilitar e iniciar el servicio HTTP administrado
fiddler-classic-cli mcp service enable [--yes]

# Deshabilitar y detener el servicio HTTP administrado
fiddler-classic-cli mcp service disable [--yes]

# Listar clientes con nombre autorizados sin imprimir tokens
fiddler-classic-cli mcp clients list

# Autorizar un cliente con nombre e imprimir su token bearer una sola vez
fiddler-classic-cli mcp clients authorize --name "Local agent"

# Revocar un cliente con nombre y desconectar sus conexiones activas
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# Listar conexiones activas de HTTP administrado
fiddler-classic-cli mcp connections list

# Desconectar una conexión activa de HTTP administrado
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

Ejemplo:

```powershell
# Requerir tokens bearer incluso en loopback e iniciar automáticamente
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# Iniciar el servicio HTTP administrado
fiddler-classic-cli mcp service enable

# Autorizar un cliente con nombre para automatización
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## Ejemplos con scripts

Combine `--json` con canalizaciones de PowerShell para automatizar la inspección de sesiones y puntos de interrupción.

Inspeccionar la última sesión con error:

```powershell
# Obtener la sesión con error más reciente como JSON
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # Imprimir encabezados y metadatos de la sesión fallida
    fiddler-classic-cli sessions show $id
    # Guardar su cuerpo de respuesta sin procesar para análisis
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

Reescribir una solicitud pausada de forma dinámica:

```powershell
# Activar un punto de interrupción de solicitud de un solo uso
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# Esperar la próxima solicitud pausada y obtener su ID de punto de interrupción
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # Agregar un encabezado de rastreo a la solicitud pausada
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # Reanudar la solicitud modificada
    fiddler-classic-cli breakpoints resume $id
}
```

## Códigos de salida

Códigos de salida de proceso devueltos por todos los comandos:

| Código | Significado |
| --- | --- |
| `0` | Éxito o salida de ayuda. |
| `1` | Error interno inesperado. |
| `2` | Argumentos no válidos, solicitud no válida o incompatibilidad de protocolo. |
| `3` | Fiddler Classic no está instalado. |
| `4` | Fiddler Classic, el puente o el daemon no está disponible. |
| `5` | Operación rechazada, elemento no encontrado, conflicto o falta de confirmación. |
| `6` | Se agotó el tiempo de espera de la operación. |
