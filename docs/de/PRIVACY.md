# Datenschutzhinweis

[English](../../PRIVACY.md) | [简体中文](../zh-Hans/PRIVACY.md) | [繁體中文](../zh-Hant/PRIVACY.md) | [日本語](../ja/PRIVACY.md) | [한국어](../ko/PRIVACY.md) | **Deutsch** | [Français](../fr/PRIVACY.md) | [Español](../es/PRIVACY.md) | [Português (Brasil)](../pt-BR/PRIVACY.md) | [Русский](../ru/PRIVACY.md) | [Italiano](../it/PRIVACY.md) | [Polski](../pl/PRIVACY.md) | [Türkçe](../tr/PRIVACY.md) | [Čeština](../cs/PRIVACY.md)

## Telemetrie

Fiddler Classic CLI erfasst keine Telemetrie, Analysen, Nutzungsmetriken oder Absturzberichte.

## Lokale Daten

Alle von Fiddler Classic CLI geschriebenen Dateien verbleiben lokal im Profil des aktuellen Windows-Benutzers:

| Pfad | Inhalt |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | MCP HTTP-Einstellungen, Standard-Bearer-Token, SHA-256-Hashes benannter Client-Token, Daemon-Abschaltrichtlinie und gespeicherte Spracheinstellung (`Locale`: `system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` oder `cs`). |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | Pfad und Version der installierten CLI für das Fiddler-Panel. |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | Installierte `fiddler-classic-cli.exe`. |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | Bereitgestellte `FiddlerClassicCLI.Bridge.dll` und `FiddlerClassicCLI.Protocol.dll`. |

Exporte (`sessions export`, `sessions body`, `sessions websocket ... get`), Archive (`sessions save`), Regelsicherungen (`autoresponder rules save`) und Diagnoseberichte (`doctor --output`) werden ausschließlich an explizit angegebene Pfade geschrieben.

## Aufgezeichneter Datenverkehr

Aufgezeichnete Sitzungen bleiben in Fiddler Classic, bis Sie sie prüfen, exportieren oder speichern.

- Fiddler Classic CLI schwärzt oder verändert niemals aufgezeichnete Header, Bodys, Cookies, Token oder WebSocket-Frames.
- Der Hintergrund-Daemon hält nur minimale Live-Verbindungsmetadaten im Arbeitsspeicher und speichert niemals aufgezeichnete URLs, Header, Token oder Bodys dauerhaft.
- Wenn Sie einen MCP-Client (z. B. einen KI-Programmieragenten) verbinden, werden alle von MCP-Werkzeugen zurückgegebenen Sitzungsmetadaten, Header oder Nutzdatenblöcke mit diesem Client und dem von ihm genutzten Modellanbieter oder Dienst geteilt.

## Netzwerkverbindungen

Fiddler Classic CLI sendet von sich aus keine Hintergrund-Netzwerkanfragen. Externe Verbindungen entstehen nur in folgenden Fällen:

- `scripts/install.ps1` lädt `fiddler-classic-cli.exe` (und bei eigenständiger Ausführung lokalisierte Installer-Texte) von GitHub herunter. Ohne `-SkipSkills` ruft es außerdem `pnpx`, `pnpm`, `npx` oder `corepack` auf, um die Drittanbieter-`skills`-CLI auszuführen, die npm und GitHub kontaktiert und ihrer eigenen Datenschutzerklärung unterliegt.
- `request send` oder `sessions replay` senden Datenverkehr über Fiddler Classic an die von Ihnen gewählten Ziel-URLs.
- Das Aktivieren von Remote-`mcp service`-Bindungen öffnet einen HTTP-Listener auf den von Ihnen konfigurierten Schnittstellen.
- Fiddler Classic selbst ist ein eigenständiges Produkt von Progress Telerik mit eigener Datenschutzerklärung und eigenen Update-Prüfungen.

## Diagnose

`doctor --output` schreibt eine reine Metadaten-JSON-Datei mit Versionen, Fähigkeiten, Listener-Status und festen Fehlermeldungen. Sie schließt aufgezeichneten Datenverkehr, Token, Client-Namen, LAN-Adressen, lokale Pfade und rohe Ausnahmetexte aus. Prüfen Sie die Datei vor einer öffentlichen Weitergabe.

## Datenlöschung

1. Daemon stoppen (`fiddler-classic-cli daemon stop`) und Erweiterung deinstallieren (`fiddler-classic-cli bridge uninstall --yes`).
2. `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` und `%LOCALAPPDATA%\FiddlerClassicCLI` löschen.
3. Alle selbst gespeicherten `.saz`-, `.farx`-, Export- oder Diagnosedateien löschen.

## Kontakt

Bei Fragen zu Datenschutz oder Sicherheit öffnen Sie ein [GitHub-Issue](https://github.com/SpecterShell/FiddlerClassicCLI/issues) oder nutzen Sie [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new) für vertrauliche Meldungen.
