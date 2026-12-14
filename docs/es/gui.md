# Panel de Fiddler

[English](../en/gui.md) | [简体中文](../zh-Hans/gui.md) | [繁體中文](../zh-Hant/gui.md) | [日本語](../ja/gui.md) | [한국어](../ko/gui.md) | [Deutsch](../de/gui.md) | [Français](../fr/gui.md) | **Español** | [Português (Brasil)](../pt-BR/gui.md) | [Русский](../ru/gui.md) | [Italiano](../it/gui.md) | [Polski](../pl/gui.md) | [Türkçe](../tr/gui.md) | [Čeština](../cs/gui.md)

Tras la instalación, la extensión agrega una pestaña `Fiddler Classic CLI` dentro de Fiddler Classic (también disponible en `Tools -> Fiddler Classic CLI`). Administra el daemon persistente y el servicio MCP HTTP mediante tres subpestañas: `MCP`, `Pipes con nombre` y `Ajustes`.

## MCP

![Pestaña MCP en el panel de Fiddler Classic CLI](../images/gui-mcp-tab.webp)

Configure el servicio administrado MCP HTTP, copie las URL de los endpoints y administre clientes y conexiones activas:

- **Habilitar MCP HTTP**: inicia o detiene el servicio MCP HTTP alojado en el daemon. El acceso remoto, deshabilitar la autenticación y desconectar clientes activos solicitan confirmación.
- **Enlace**: elige a qué direcciones locales se enlaza el servicio:
  - `loopback`: se enlaza solo a `127.0.0.1` (predeterminado).
  - `todas`: se enlaza a loopback y a todas las interfaces IPv4 locales activas.
  - `seleccionadas`: permite elegir hasta 16 adaptadores IPv4 locales de la lista (las direcciones guardadas permanecen listadas aunque un adaptador no esté disponible).
- **Puerto**: puerto TCP del servicio (`1` a `65535`, predeterminado `8877`).
- **Aplicar / Descartar / Actualizar**: guarda los cambios pendientes del servicio (reiniciándolo si está habilitado), revierte las ediciones sin guardar o actualiza el estado, los clientes y las conexiones. Los cambios pendientes deben aplicarse o descartarse antes de habilitar MCP HTTP.
- **Direcciones MCP**: muestra la URL loopback copiable y, cuando se enlaza más allá de loopback, las URL IPv4 de LAN copiables.
- **Clientes autorizados**: lista el token CLI predeterminado y los clientes con nombre con fecha de creación, última vez visto y recuento de conexiones activas.
  - `Autorizar cliente`: crea un cliente con nombre (`1` a `64` caracteres) y muestra su token bearer una sola vez.
  - `Revocar`: revoca el cliente seleccionado y desconecta sus conexiones activas.
  - `Rotar token CLI`: reemplaza el token bearer CLI predeterminado y desconecta los clientes que lo usan.
- **Conexiones activas**: lista las conexiones abiertas de transporte HTTP con extremo remoto, estado de autorización (`autorizado`, `anónimo`, `pendiente`, `rechazado` o `mixto`), nombres de cliente, marcas de tiempo, recuento de solicitudes y la acción `Desconectar`.

## Pipes con nombre

![Pestaña Pipes con nombre en el panel de Fiddler Classic CLI](../images/gui-named-pipes-tab.webp)

Diagnósticos de solo lectura para la IPC local:

- **Puente**: muestra el estado de escucha del puente (`Escuchando`, `Iniciando`, `Reintentando`, `Detenido` o `No disponible`) y la ruta copiable de su pipe con nombre.
- **Daemon**: muestra si el pipe del daemon de la CLI responde, la ruta copiable de su pipe con nombre y el ID de proceso del daemon (`PID`).
- **Protocolos**: muestra las versiones de protocolo de los pipes con nombre del puente y del daemon.
- **Acceso**: confirma que los pipes con nombre están restringidos solo al usuario actual de Windows.
- **Actualizar pipes**: comprueba el estado de los pipes sin iniciar el daemon ni cambiar la configuración de escucha.

## Ajustes

![Pestaña Ajustes en el panel de Fiddler Classic CLI](../images/gui-settings-tab.webp)

Configure el idioma, los valores predeterminados de inicio y autenticación de MCP y el ciclo de vida del daemon:

- **Idioma**: selecciona `Sistema` o cualquiera de los 14 idiomas compatibles (`English`, `简体中文`, `繁體中文`, `日本語`, `한국어`, `Deutsch`, `Français`, `Español`, `Português (Brasil)`, `Русский`, `Italiano`, `Polski`, `Türkçe`, `Čeština`). `Aplicar idioma` guarda `Locale` en `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` y actualiza el panel de inmediato sin cambiar el idioma de la interfaz de Fiddler Classic.
- **Ajustes de MCP**:
  - `Inicio`: elige si MCP HTTP inicia como `habilitado`, `deshabilitado` o en su `último estado` al cargar Fiddler o iniciar el daemon.
  - `Autenticación`: selecciona `Solo no loopback` (predeterminado: las conexiones con loopback en ambos extremos omiten el token bearer mientras las demás requieren un token), `Todos los clientes` (también autentica conexiones loopback) o `Sin autenticación` (otorga acceso MCP completo a todo cliente que alcance el servicio). Deshabilite MCP HTTP antes de cambiar el modo de autenticación.
  - `Guardar ajustes` / `Descartar ajustes`: guarda o revierte las ediciones de inicio y autenticación.
- **Daemon**:
  - Muestra el estado actual del daemon, el tiempo de inactividad y el recuento de operaciones activas.
  - `Apagado`: elige `nunca` (sigue ejecutándose hasta que lo detenga manualmente) o `inactivo` (se detiene tras el periodo de inactividad configurado cuando no hay trabajo de CLI ni solicitudes MCP activas).
  - `Inactivo (min)`: tiempo límite de inactividad en minutos (`1` a `10080`, predeterminado `30`) usado con `inactivo`.
  - `Guardar política` / `Descartar política`: guarda o revierte las ediciones de la política de apagado.
  - `Iniciar daemon` / `Detener daemon`: inicia o reconecta al daemon, o detiene el daemon y MCP HTTP tras confirmación manteniendo Fiddler abierto y los ajustes guardados intactos.
- **Versiones**: muestra las versiones instaladas de Fiddler Classic, la extensión del puente, los protocolos de comunicación, el host CLI configurado y el daemon en ejecución.
- **Documentación**: abre el repositorio de GitHub y la documentación localizada para el idioma activo del panel.
