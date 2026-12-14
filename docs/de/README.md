# Fiddler Classic CLI

[English](../../README.md) | [简体中文](../zh-Hans/README.md) | [繁體中文](../zh-Hant/README.md) | [日本語](../ja/README.md) | [한국어](../ko/README.md) | **Deutsch** | [Français](../fr/README.md) | [Español](../es/README.md) | [Português (Brasil)](../pt-BR/README.md) | [Русский](../ru/README.md) | [Italiano](../it/README.md) | [Polski](../pl/README.md) | [Türkçe](../tr/README.md) | [Čeština](../cs/README.md)

Kommandozeile und MCP-Server für Fiddler Classic 5.x und 6.x unter Windows. Aufgezeichneten Datenverkehr prüfen, Anfragen wiederholen, AutoResponder-Regeln bearbeiten und Breakpoints per Skript oder KI-Agent steuern.

Nicht mit Progress Telerik verbunden. Fiddler Classic bleibt die Capture-Engine.

![Fiddler Classic mit Fiddler Classic CLI beim Auflisten und Prüfen einer aufgezeichneten Sitzung](../images/cli-sessions-preview.webp)

## Voraussetzungen

- Windows x64
- Fiddler Classic 5.x oder 6.x

## Installation

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Das Skript lädt `fiddler-classic-cli.exe` aus dem neuesten GitHub-Release, prüft die SHA-256-Prüfsumme, installiert die Datei unter `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`, aktualisiert den Benutzer-`PATH`, installiert die Fiddler-Erweiterung und richtet den Agent-Skill ein, sofern `pnpx`, `pnpm`, `npx` oder `corepack` verfügbar ist (mit `-SkipSkills` überspringen). Prüfen Sie [install.ps1](../../scripts/install.ps1) vor der Ausführung.

Starten Sie Fiddler Classic nach der Installation neu. Beim ersten Start fragt Fiddler eventuell nach der Freigabe zweier nicht verifizierter Erweiterungsdateien (`FiddlerClassicCLI.Bridge.dll` und `FiddlerClassicCLI.Protocol.dll`). Erlauben Sie diese und prüfen Sie anschließend die Verbindung:

```powershell
# Fiddler-Installation, Erweiterungsdateien und lokale Verbindung prüfen
fiddler-classic-cli doctor

# Fiddler-Aufzeichnungsstatus und aktuelle Sitzungsanzahl anzeigen
fiddler-classic-cli status
```

Siehe [Installation](./installation.md) für Offline-Installation, benutzerdefinierte Pfade und Prüfung mit `gh attestation verify`.

## Schnellstart

Datenverkehr aufzeichnen und prüfen:

```powershell
# Fiddler Classic starten, ohne den Systemproxy einzubinden
fiddler-classic-cli app open

# Fiddler Classic als Windows-Systemproxy einbinden
fiddler-classic-cli capture start

# Aufgezeichnete Sitzungen für einen Host auflisten
fiddler-classic-cli sessions list --host example.test

# Metadaten und geordnete Header von Sitzung 1 anzeigen
fiddler-classic-cli sessions show 1

# Unveränderten Antwort-Body von Sitzung 1 speichern
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# Fiddler Classic vom Windows-Systemproxy trennen
fiddler-classic-cli capture stop
```

Fehlerhafte Aufrufe filtern und neuen Datenverkehr verfolgen:

```powershell
# Bis zu 20 abgebrochene oder HTTP-400+-Sitzungen eines Hosts auflisten
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# Sitzungsanzahl, Größen und Laufzeiten ohne Lesen der Bodys zusammenfassen
fiddler-classic-cli sessions list --host api.example.test --summary

# Die nächsten 5 abgeschlossenen POST-Sitzungen als JSON Lines streamen
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

Sitzungen wiederholen, vergleichen und exportieren:

```powershell
# Sitzung 42 ohne bedingte Header wiederholen und auf Abschluss warten
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Metadaten, Header, Laufzeiten und Body-Hashes zweier Sitzungen vergleichen
fiddler-classic-cli sessions diff 41 42

# Sitzung 42 als cURL-Befehl exportieren
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# Passende Sitzungen als HAR-1.2-Archiv exportieren
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

Endpunkt mit AutoResponder simulieren:

```powershell
# Regel hinzufügen, die HTTP 200 für eine exakte URL zurückgibt
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Local stub"

# AutoResponder aktivieren und unpassende Anfragen weiterleiten
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

Laufende Anfrage mit einem Breakpoint anhalten und ändern:

```powershell
# Einmaligen Anfrage-Breakpoint mit bis zu 60 Sekunden Haltezeit aktivieren
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Bis zu 30 Sekunden auf eine passende pausierte Anfrage warten
fiddler-classic-cli breakpoints wait --timeout 30

# Header hinzufügen und Body von Breakpoint bp-1 ersetzen
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# Pausierten Breakpoint bp-1 fortsetzen
fiddler-classic-cli breakpoints resume bp-1
```

Weitere Beispiele finden Sie in der [CLI-Referenz](./cli.md).

## Befehle

Rufen Sie `fiddler-classic-cli` oder einen Unterbefehl ohne Argumente auf, um die Hilfe anzuzeigen. Nutzen Sie `--json` für maschinenlesbare Ausgabe oder `--locale <code|system>` (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), um die Sprache für einen Aufruf zu überschreiben.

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

Wichtige Eigenschaften:

- `sessions list` liefert standardmäßig 100 Sitzungen (max. 1.000); `--summary` aggregiert Anzahl, Größen und Laufzeiten ohne Lesen von Headern oder Bodys.
- `sessions show` gibt Metadaten und Header in Originalreihenfolge aus, ohne Bodys zu lesen.
- `sessions body` und `sessions websocket ... get` streamen unveränderte Bytes; `--output -` schreibt ausschließlich Nutzdaten auf stdout.
- `sessions export` schreibt `curl`, `raw-http` oder `har`.
- `app open` startet Fiddler mit `-noattach`; `app close` und `app restart` fordern nach Bestätigung ein reguläres Schließen des Fensters an.
- Destruktive Befehle erfordern eine Bestätigung (`--yes` im nicht-interaktiven Betrieb).

Siehe [CLI-Referenz](./cli.md) für Optionen, Filter und Exit-Codes.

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

Loopback-Server im Vordergrund starten (erfordert immer das Bearer-Token aus `config token show`):

```powershell
fiddler-classic-cli mcp http
```

Oder den dauerhaften Daemon-Listener nutzen (standardmäßig deaktiviert und nur auf Loopback):

```powershell
# Verwalteten MCP HTTP-Listener auf Loopback-Port 8877 konfigurieren
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# Verwalteten MCP HTTP-Listener starten
fiddler-classic-cli mcp service enable

# Benannten Client autorisieren und Bearer-Token einmalig ausgeben
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### Werkzeuge

- Inspektion: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Aktionen: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Breakpoints: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

Nutzdaten-Werkzeuge liefern 64-KiB-Blöcke getrennt von Metadaten.

## Fiddler-Panel

Die Erweiterung ergänzt in Fiddler Classic die Registerkarte `Fiddler Classic CLI` (`Tools -> Fiddler Classic CLI`) zur Verwaltung des dauerhaften MCP HTTP-Listeners, autorisierter Clients, aktiver Verbindungen, Named Pipes, der Sprache und der Daemon-Abschaltrichtlinie.

![Registerkarte MCP im Fiddler Classic CLI-Panel](../images/gui-mcp-tab.webp)

![Registerkarte Einstellungen im Fiddler Classic CLI-Panel](../images/gui-settings-tab.webp)

Siehe die [Anleitung zum Fiddler-Panel](./gui.md) für alle Steuerelemente auf den Registerkarten `MCP`, `Named Pipes` und `Einstellungen`.

## Skills

Ein Agent-Skill liegt unter [skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md). `install.ps1` installiert ihn automatisch, wenn `pnpx`, `pnpm`, `npx` oder `corepack` im `PATH` liegt (mit `-SkipSkills` überspringen), oder Sie installieren ihn direkt:

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## Sicherheit

Aufgezeichneter Datenverkehr wird niemals geschwärzt oder verändert, sodass Ausgaben Passwörter, Cookies und Token enthalten können. Behandeln Sie stdout, Exporte und SAZ-Dateien als sensible Daten.

- Lokale IPC und gespeicherte Token sind auf den aktuellen Windows-Benutzer beschränkt.
- Remote-MCP HTTP-Bindungen und anonyme `none`-Authentifizierung erfordern eine ausdrückliche Bestätigung.
- `capture start|stop` schaltet nur den Windows-Systemproxy um und installiert oder vertraut niemals Zertifikaten.

Siehe [SECURITY.md](./SECURITY.md) für die Sicherheitsrichtlinie, [PRIVACY.md](./PRIVACY.md) für Datenschutzhinweise und [CONTRIBUTING.md](./CONTRIBUTING.md) für Beiträge.

## Dokumentation

- [Installation](./installation.md)
- [Fiddler-Panel](./gui.md)
- [CLI-Referenz](./cli.md)
- [Funktionstypen](./feature-types.md)

## Build

Erfordert das .NET 10 SDK und eine lokale Fiddler Classic-Installation (`-p:FiddlerInstallDir="C:\path\to\Fiddler"`, falls außerhalb des Standardpfads installiert):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Lokalen Build mit `./scripts/install-local.ps1` installieren.

## Lizenz

Copyright 2026 SpecterShell. [Apache License 2.0](../../LICENSE).
