# Installation

[English](../en/installation.md) | [简体中文](../zh-Hans/installation.md) | [繁體中文](../zh-Hant/installation.md) | [日本語](../ja/installation.md) | [한국어](../ko/installation.md) | **Deutsch** | [Français](../fr/installation.md) | [Español](../es/installation.md) | [Português (Brasil)](../pt-BR/installation.md) | [Русский](../ru/installation.md) | [Italiano](../it/installation.md) | [Polski](../pl/installation.md) | [Türkçe](../tr/installation.md) | [Čeština](../cs/installation.md)

## Voraussetzungen

- Windows x64
- Fiddler Classic 5.x oder 6.x
- Windows PowerShell 5.1 oder PowerShell 7+ (für das Installationsskript)

## Installation

[install.ps1](../../scripts/install.ps1) herunterladen und ausführen:

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Skript vor der Ausführung prüfen:

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

Das Installationsskript:

1. Lädt `fiddler-classic-cli.exe` aus dem neuesten GitHub-Release herunter und prüft den SHA-256-Hash.
2. Legt die Datei unter `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` ab.
3. Fügt dieses Verzeichnis dem Benutzer-`PATH` hinzu.
4. Kopiert die beiden Fiddler-Erweiterungs-Assemblys (`FiddlerClassicCLI.Bridge.dll` und `FiddlerClassicCLI.Protocol.dll`) nach `%USERPROFILE%\Documents\Fiddler2\Scripts`.
5. Installiert den Agent-Skill `fiddler-classic-cli` über den ersten verfügbaren Runner im `PATH` (`pnpx`, `pnpm`, `npx` oder `corepack`). Ist keiner installiert, wird dieser Schritt mit einem Hinweis übersprungen. In einem interaktiven Terminal läuft die `skills`-CLI interaktiv; bei `-Json` oder umgeleiteter Ein-/Ausgabe werden `--global --yes` übergeben.

Es startet Fiddler Classic nicht automatisch, installiert keine Windows-Dienste und verändert keine Zertifikate.

Starten Sie Fiddler Classic nach der Installation neu. Beim ersten Start fragt Fiddler eventuell nach der Freigabe zweier nicht verifizierter Erweiterungsdateien (`FiddlerClassicCLI.Bridge.dll` und `FiddlerClassicCLI.Protocol.dll`). Bestätigen Sie diese und prüfen Sie die Installation:

```powershell
# Fiddler-Installation, Erweiterungsdateien und Verbindung prüfen
fiddler-classic-cli doctor

# Aktuellen Aufzeichnungsstatus und Sitzungsanzahl anzeigen
fiddler-classic-cli status
```

## Optionen

Übergeben Sie Parameter an `install.ps1`, wenn Sie eine bestimmte Version, ein anderes Verzeichnis oder skriptfähige Ausgabe benötigen:

| Parameter | Standard | Beschreibung |
| --- | --- | --- |
| `-Version` | `latest` | Herunterzuladendes Release-Tag (z. B. `v0.1.0`). |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | Zielverzeichnis der Installation. |
| `-PackagePath` | keiner | Lokale `fiddler-classic-cli.exe`, Publish-Verzeichnis oder Release-ZIP mit benachbarter `SHA256SUMS`. |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | GitHub-Repository im Format `owner/name`. |
| `-NoPathUpdate` | aus | Aktualisierung von Benutzer- und Sitzungs-`PATH` überspringen. |
| `-SkipBridge` | aus | Nur die CLI installieren, ohne die Fiddler-Erweiterung zu kopieren. |
| `-SkipSkills` | aus | Installation des Agent-Skills über `pnpx`, `pnpm`, `npx` oder `corepack` überspringen. |
| `-Json` | aus | Einzelnen JSON-Bericht auf stdout ausgeben. |
| `-Locale` | `system` | Ausgabesprache für den Installationslauf (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`). |

## Überprüfung

Prüfen Sie eine heruntergeladene Programmdatei mit der GitHub CLI gegen GitHub Build-Provenance-Attestierungen:

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

Jedes Release enthält außerdem eine `SHA256SUMS`-Datei für Offline-Prüfsummenkontrollen.

## Offline-Installation

Legen Sie das Release-ZIP und die zugehörige `SHA256SUMS`-Datei im selben Verzeichnis ab und übergeben Sie das ZIP an `-PackagePath`:

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

Sie können `-PackagePath` auch direkt auf eine vertrauenswürdige `fiddler-classic-cli.exe` oder ein lokales Build-Verzeichnis richten.

## Aktualisierung

Führen Sie `install.ps1` erneut aus, um die ausführbare Datei zu ersetzen und die Fiddler-Erweiterung zu aktualisieren. Läuft Fiddler Classic bereits, stoppen Sie den Daemon (`fiddler-classic-cli daemon stop`) und starten Sie Fiddler nach dem Update neu, damit die neuen Erweiterungsdateien geladen werden.

## Deinstallation

1. Hintergrund-Daemon stoppen, falls er läuft:

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. Fiddler-Erweiterung entfernen:

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. Fiddler Classic neu starten, damit die Erweiterung nicht mehr geladen wird.
4. `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` löschen und aus dem Benutzer-`PATH` entfernen.
5. `%LOCALAPPDATA%\FiddlerClassicCLI` löschen, falls auch gespeicherte Konfiguration, Token und Spracheinstellung entfernt werden sollen.

## Fiddler-Panel

Nach dem Laden ergänzt die Erweiterung in Fiddler Classic die Registerkarte `Fiddler Classic CLI` mit folgenden Bereichen:

- `MCP`: Dauerhaften MCP HTTP-Listener konfigurieren und umschalten, autorisierte Clients verwalten und aktive Verbindungen prüfen oder trennen.
- `Named Pipes`: Status der Bridge- und Daemon-Pipes prüfen.
- `Einstellungen`: Sprache umschalten (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), MCP-Start/Authentifizierung und Daemon-Abschaltrichtlinie konfigurieren, installierte Versionen anzeigen und Dokumentation öffnen.

Siehe die [Anleitung zum Fiddler-Panel](gui.md) für Screenshots und detaillierte Beschreibungen der Steuerelemente.

## Build

Das Erstellen aus dem Quellcode erfordert das .NET 10 SDK und eine lokale Fiddler Classic-Installation. Ist Fiddler außerhalb des Standardpfads installiert, übergeben Sie `-p:FiddlerInstallDir="C:\path\to\Fiddler"`.

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Lokale Publish-Ausgabe für den aktuellen Benutzer installieren:

```powershell
./scripts/install-local.ps1
```

Siehe auch [README](./README.md), [CLI-Referenz](./cli.md) und [Funktionstypen](./feature-types.md).
