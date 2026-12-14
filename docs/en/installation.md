# Installation

**English** | [简体中文](../zh-Hans/installation.md) | [繁體中文](../zh-Hant/installation.md) | [日本語](../ja/installation.md) | [한국어](../ko/installation.md) | [Deutsch](../de/installation.md) | [Français](../fr/installation.md) | [Español](../es/installation.md) | [Português (Brasil)](../pt-BR/installation.md) | [Русский](../ru/installation.md) | [Italiano](../it/installation.md) | [Polski](../pl/installation.md) | [Türkçe](../tr/installation.md) | [Čeština](../cs/installation.md)

## Requirements

- Windows x64
- Fiddler Classic 5.x or 6.x
- Windows PowerShell 5.1 or PowerShell 7+ (for the install script)

## Install

Download and run [install.ps1](../../scripts/install.ps1):

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

To inspect the script before running it:

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

The installer:

1. Downloads `fiddler-classic-cli.exe` from the latest GitHub release and checks its SHA-256 digest.
2. Places it in `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`.
3. Adds that directory to your user `PATH`.
4. Copies the two Fiddler extension assemblies (`FiddlerClassicCLI.Bridge.dll` and `FiddlerClassicCLI.Protocol.dll`) into `%USERPROFILE%\Documents\Fiddler2\Scripts`.
5. Installs the `fiddler-classic-cli` agent skill using the first available runner on `PATH` (`pnpx`, `pnpm`, `npx`, or `corepack`). If none is installed, it skips this step with a note. In an interactive terminal it runs the `skills` CLI interactively; with `-Json` or redirected I/O it passes `--global --yes`.

It does not launch Fiddler Classic, install Windows services, or touch certificates.

Restart Fiddler Classic after installing. On first launch, Fiddler may prompt to allow two unverified extension files (`FiddlerClassicCLI.Bridge.dll` and `FiddlerClassicCLI.Protocol.dll`). Confirm them, then check the install:

```powershell
fiddler-classic-cli doctor
fiddler-classic-cli status
```

## Options

Pass parameters to `install.ps1` when you need a specific version, directory, or scriptable output:

| Parameter | Default | Description |
| --- | --- | --- |
| `-Version` | `latest` | Release tag to download (for example `v0.1.0`). |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | Target install directory. |
| `-PackagePath` | none | Local `fiddler-classic-cli.exe`, publish directory, or release ZIP with adjacent `SHA256SUMS`. |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | GitHub `owner/name` to download from. |
| `-NoPathUpdate` | off | Skip updating user and session `PATH`. |
| `-SkipBridge` | off | Install only the CLI without deploying the Fiddler extension. |
| `-SkipSkills` | off | Skip installing the agent skill with `pnpx`, `pnpm`, `npx`, or `corepack`. |
| `-Json` | off | Write a single JSON receipt to stdout. |
| `-Locale` | `system` | Output language for the install run (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, or `cs`). |

## Verify

Verify a downloaded executable against GitHub build provenance attestations with the GitHub CLI:

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

Each release also includes a `SHA256SUMS` file for offline checksum checks.

## Offline install

Place the release ZIP and its matching `SHA256SUMS` file in the same directory, then pass the ZIP to `-PackagePath`:

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

You can also point `-PackagePath` at a trusted `fiddler-classic-cli.exe` or local build directory directly.

## Update

Run `install.ps1` again to replace the executable and refresh the Fiddler extension. If Fiddler Classic is running, stop the daemon (`fiddler-classic-cli daemon stop`) and restart Fiddler after updating so it loads the new extension files.

## Uninstall

1. Stop the background daemon if it is running:

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. Remove the Fiddler extension:

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. Restart Fiddler Classic so the extension is no longer loaded.
4. Delete `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` and remove it from your user `PATH`.
5. Delete `%LOCALAPPDATA%\FiddlerClassicCLI` if you also want to remove saved configuration, tokens, and language preference.

## Fiddler panel

Once loaded, the extension adds a `Fiddler Classic CLI` tab inside Fiddler Classic with three subtabs:

- `MCP`: configure and toggle the persistent MCP HTTP listener, manage authorized clients, and inspect or disconnect active connections.
- `Named pipes`: inspect the bridge and daemon pipe status.
- `Settings`: switch language (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), configure MCP startup/authentication and daemon shutdown policy, view installed versions, and open documentation.

See the [Fiddler panel guide](gui.md) for screenshots and detailed control descriptions.

## Build

Building from source requires the .NET 10 SDK and a local Fiddler Classic install. If Fiddler is installed outside the default path, pass `-p:FiddlerInstallDir="C:\path\to\Fiddler"`.

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Install the local publish output for the current user:

```powershell
./scripts/install-local.ps1
```
