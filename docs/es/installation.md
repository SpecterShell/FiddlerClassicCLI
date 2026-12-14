# Instalación

[English](../en/installation.md) | [简体中文](../zh-Hans/installation.md) | [繁體中文](../zh-Hant/installation.md) | [日本語](../ja/installation.md) | [한국어](../ko/installation.md) | [Deutsch](../de/installation.md) | [Français](../fr/installation.md) | **Español** | [Português (Brasil)](../pt-BR/installation.md) | [Русский](../ru/installation.md) | [Italiano](../it/installation.md) | [Polski](../pl/installation.md) | [Türkçe](../tr/installation.md) | [Čeština](../cs/installation.md)

## Requisitos

- Windows x64
- Fiddler Classic 5.x o 6.x
- Windows PowerShell 5.1 o PowerShell 7+ (para el script de instalación)

## Instalar

Descargue y ejecute [install.ps1](../../scripts/install.ps1):

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Para revisar el script antes de ejecutarlo:

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

El instalador realiza lo siguiente:

1. Descarga `fiddler-classic-cli.exe` de la última versión de GitHub y verifica su resumen SHA-256.
2. Lo coloca en `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`.
3. Agrega ese directorio a su `PATH` de usuario.
4. Copia los dos ensamblados de la extensión de Fiddler (`FiddlerClassicCLI.Bridge.dll` y `FiddlerClassicCLI.Protocol.dll`) en `%USERPROFILE%\Documents\Fiddler2\Scripts`.
5. Instala la habilidad de agente `fiddler-classic-cli` usando el primer ejecutor disponible en `PATH` (`pnpx`, `pnpm`, `npx` o `corepack`). Si no hay ninguno instalado, omite este paso con una nota. En una terminal interactiva ejecuta la CLI `skills` de forma interactiva; con `-Json` o E/S redirigida pasa `--global --yes`.

No inicia Fiddler Classic, no instala servicios de Windows ni modifica certificados.

Reinicie Fiddler Classic después de instalar. En el primer inicio, Fiddler puede pedirle permiso para dos archivos de extensión sin verificar (`FiddlerClassicCLI.Bridge.dll` y `FiddlerClassicCLI.Protocol.dll`). Confírmelos y luego verifique la instalación:

```powershell
fiddler-classic-cli doctor
fiddler-classic-cli status
```

## Opciones

Pase parámetros a `install.ps1` cuando necesite una versión específica, un directorio distinto o salida para scripts:

| Parámetro | Predeterminado | Descripción |
| --- | --- | --- |
| `-Version` | `latest` | Etiqueta de versión a descargar (por ejemplo `v0.1.0`). |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | Directorio de destino de la instalación. |
| `-PackagePath` | ninguno | Archivo local `fiddler-classic-cli.exe`, directorio de publicación o ZIP de versión con `SHA256SUMS` junto a él. |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | Repositorio de GitHub `owner/name` del que descargar. |
| `-NoPathUpdate` | desactivado | Omitir la actualización del `PATH` del usuario y de la sesión. |
| `-SkipBridge` | desactivado | Instalar solo la CLI sin desplegar la extensión de Fiddler. |
| `-SkipSkills` | desactivado | Omitir la instalación de la habilidad de agente con `pnpx`, `pnpm`, `npx` o `corepack`. |
| `-Json` | desactivado | Escribir un único recibo JSON en stdout. |
| `-Locale` | `system` | Idioma de salida para la instalación (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` o `cs`). |

## Verificar

Verifique un ejecutable descargado frente a las atestaciones de procedencia de compilación de GitHub con GitHub CLI:

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

Cada versión incluye además un archivo `SHA256SUMS` para comprobaciones sin conexión.

## Instalación sin conexión

Coloque el ZIP de la versión y su archivo `SHA256SUMS` correspondiente en el mismo directorio y pase el ZIP a `-PackagePath`:

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

También puede apuntar `-PackagePath` directamente a un `fiddler-classic-cli.exe` de confianza o a un directorio de compilación local.

## Actualizar

Ejecute `install.ps1` de nuevo para reemplazar el ejecutable y actualizar la extensión de Fiddler. Si Fiddler Classic está en ejecución, detenga el daemon (`fiddler-classic-cli daemon stop`) y reinicie Fiddler tras actualizar para que cargue los nuevos archivos de la extensión.

## Desinstalar

1. Detenga el daemon en segundo plano si está en ejecución:

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. Quite la extensión de Fiddler:

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. Reinicie Fiddler Classic para que la extensión deje de cargarse.
4. Elimine `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` y quítelo de su `PATH` de usuario.
5. Elimine `%LOCALAPPDATA%\FiddlerClassicCLI` si también desea borrar la configuración guardada, los tokens y la preferencia de idioma.

## Panel de Fiddler

Una vez cargada, la extensión agrega una pestaña `Fiddler Classic CLI` dentro de Fiddler Classic con tres subpestañas:

- `MCP`: configurar y activar o desactivar el servicio persistente MCP HTTP, administrar clientes autorizados e inspeccionar o desconectar conexiones activas.
- `Pipes con nombre`: inspeccionar el estado de los pipes del puente y del daemon.
- `Ajustes`: cambiar el idioma (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), configurar el inicio y la autenticación de MCP y la política de apagado del daemon, ver las versiones instaladas y abrir la documentación.

Consulte la [guía del panel de Fiddler](gui.md) para ver capturas de pantalla y descripciones detalladas de los controles.

## Compilar

Compilar desde el código fuente requiere el SDK de .NET 10 y una instalación local de Fiddler Classic. Si Fiddler está instalado fuera de la ruta predeterminada, pase `-p:FiddlerInstallDir="C:\path\to\Fiddler"`.

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Instale la compilación publicada local para el usuario actual:

```powershell
./scripts/install-local.ps1
```
