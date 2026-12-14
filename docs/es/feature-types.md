# Tipos de funciones

[English](../en/feature-types.md) | [简体中文](../zh-Hans/feature-types.md) | [繁體中文](../zh-Hant/feature-types.md) | [日本語](../ja/feature-types.md) | [한국어](../ko/feature-types.md) | [Deutsch](../de/feature-types.md) | [Français](../fr/feature-types.md) | **Español** | [Português (Brasil)](../pt-BR/feature-types.md) | [Русский](../ru/feature-types.md) | [Italiano](../it/feature-types.md) | [Polski](../pl/feature-types.md) | [Türkçe](../tr/feature-types.md) | [Čeština](../cs/feature-types.md)

Cada capacidad pública de Fiddler Classic CLI se clasifica según cuánto de su comportamiento proviene del propio Fiddler Classic frente al código del host.

## Tipos

| Tipo | Significado |
| --- | --- |
| `Native` | Llama directamente a Fiddler Classic y delega coincidencias, reglas, repetición, archivado o comportamiento del proxy en Fiddler. |
| `Native adapter` | Envuelve una función de Fiddler Classic con IDs estables, lecturas por bloques, tiempos límite o salida estructurada sin reemplazar el motor subyacente. |
| `Custom` | Implementa análisis de solo lectura o formato de exportación sobre los datos sin procesar capturados por Fiddler Classic. |
| `Hybrid` | Combina un gancho o acción nativa de Fiddler con orquestación, filtrado o espera acotada en el host. |
| `Host` | Se ejecuta fuera de Fiddler Classic (CLI, daemon, servidores MCP, instalador, configuración o control de procesos). |

## Matriz

| Área | Tipo | Notas |
| --- | --- | --- |
| Captura por proxy (`capture start`, `capture stop`) | `Native` | Cambia directamente la conexión del proxy del sistema de Fiddler Classic. |
| Archivos SAZ (`sessions save`, `sessions load`) | `Native` | Usa el soporte nativo de lectura/escritura SAZ de Fiddler Classic. |
| Repetición y envío (`sessions replay`, `request send`) | `Native` | Encola solicitudes a través de Fiddler Classic; `--wait` agrega espera acotada (`Hybrid`). |
| Reglas de AutoResponder y archivos `.farx` | `Native adapter` | Delega la evaluación de reglas y la E/S de `.farx` a Fiddler Classic exponiendo IDs estables de reglas. |
| Puntos de interrupción (`breakpoints *`) | `Hybrid` | Usa ganchos de solicitud/respuesta de Fiddler Classic con retención acotada, filtros y modificación remota. |
| Listado, detalles, cuerpos sin procesar, WebSockets | `Native adapter` | Toma instantáneas del estado de sesiones de Fiddler con páginas acotadas y lecturas por bloques de bytes sin procesar. |
| Observación de sesiones (`sessions watch`, `wait_for_network_request`) | `Hybrid` | Espera eventos de finalización de sesiones de Fiddler con filtrado y tiempos límite. |
| Resumen, comparación y exportaciones (`curl`, `raw-http`, `har`) | `Custom` | Calcula agregados, diferencias y archivos de exportación a partir de evidencia capturada sin modificar. |
| Control de la app Fiddler (`app detect`, `open`, `close`, `restart`) | `Host` | Inspecciona, inicia (`-noattach`) y cierra de forma ordenada procesos de Fiddler del usuario actual. |
| Instalación del puente, daemon, MCP stdio/HTTP, configuración, `doctor` | `Host` | Administra archivos locales de extensión, ciclo de vida del daemon, transportes MCP, tokens, idioma y diagnósticos. |
| Panel de Fiddler (`MCP`, `Pipes con nombre`, `Ajustes`) | `Hybrid` | Alojado dentro de Fiddler Classic; se comunica con el daemon local para estado y ajustes. |

## Pruebas en vivo

`dotnet test` por defecto se ejecuta sin iniciar ni modificar Fiddler Classic. Las pruebas de integración en vivo con Fiddler son opcionales mediante variables de entorno y restauran el estado original al terminar:

| Variable de entorno | Alcance |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | Comprobaciones de solo lectura contra una instancia activa de Fiddler Classic. |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | Pruebas en vivo de repetición, envío, AutoResponder y puntos de interrupción. |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | Pruebas en vivo de borrado y eliminación de sesiones. |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | Pruebas en vivo de activación del proxy del sistema. |
| `FIDDLER_CLASSIC_PIPE_NAME` | Nombre de pipe opcional para pruebas aisladas. |
