# CLI-Referenz

[English](../en/cli.md) | [简体中文](../zh-Hans/cli.md) | [繁體中文](../zh-Hant/cli.md) | [日本語](../ja/cli.md) | [한국어](../ko/cli.md) | **Deutsch** | [Français](../fr/cli.md) | [Español](../es/cli.md) | [Português (Brasil)](../pt-BR/cli.md) | [Русский](../ru/cli.md) | [Italiano](../it/cli.md) | [Polski](../pl/cli.md) | [Türkçe](../tr/cli.md) | [Čeština](../cs/cli.md)

## Grundlagen

Rufen Sie `fiddler-classic-cli` oder einen Unterbefehl ohne Argumente auf, um die Hilfe anzuzeigen. Mit `--version` wird die installierte Version ausgegeben.

Globale Optionen gelten für jeden Befehl:

- `--json`: strukturiertes JSON auf stdout ausgeben (Fehlermeldungen im JSON bleiben Englisch).
- `--locale system|en|zh-Hans|zh-Hant|ja|ko|de|fr|es|pt-BR|ru|it|pl|tr|cs`: Anzeigesprache für einen Aufruf überschreiben.

Ausgabeströme:

- stdout liefert nur die vereinbarte Ausgabe (Tabellen, `--json`, Rohbytes bei `--output -` oder `mcp stdio`).
- stderr liefert Fehler und Diagnosemeldungen.
- Argumentwerte mit führendem `@` bleiben wörtlich erhalten (Response-Dateien sind deaktiviert).
- Destruktive Befehle erfordern eine Bestätigung; verwenden Sie `--yes` (`-y`) in Skripten.
- Umgeleitetes stdout und `NO_COLOR` rendern einfache ASCII-Tabellen; schmale Terminals wechseln zu gestapelten Datensätzen.

## Sprache

Legen Sie die Anzeigesprache (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) im Feld `Locale` von `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` für CLI und Fiddler-Panel fest.

```powershell
# Gespeicherte und aktive Anzeigesprache anzeigen
fiddler-classic-cli config locale show

# Deutsch als Standardsprache speichern
fiddler-classic-cli config locale set de

# Anzeigesprache für einen einzelnen Befehl überschreiben
fiddler-classic-cli status --locale en
```

## Diagnose

Prüfen Sie lokale Fiddler Classic-Installation, Verbindungszustand und Aufzeichnungsstatus.

```powershell
# Alle lokalen Umgebungs- und Verbindungsprüfungen ausführen
fiddler-classic-cli doctor

# Diagnosebericht nur mit Metadaten ohne Traffic oder Token schreiben
fiddler-classic-cli doctor --output report.json

# Aktuellen Aufzeichnungsstatus, Proxy-Port und Sitzungsanzahl anzeigen
fiddler-classic-cli status
```

## Fiddler-App

Verwalten Sie Fiddler Classic-Prozesse des aktuellen Benutzers, ohne Prozesse gewaltsam zu beenden oder native Dialoge zu schließen.

```powershell
# Installierte Fiddler Classic-Dateien und laufende Prozesse auflisten
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# Fiddler Classic mit -noattach starten
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# Reguläres Schließen eines laufenden Fiddler Classic-Prozesses anfordern
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# Fiddler Classic schließen und mit -noattach neu starten
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## Aufzeichnung

Schalten Sie die Windows-Systemproxy-Aufzeichnung über Fiddler Classic um, ohne Zertifikate zu installieren oder als vertrauenswürdig einzustufen.

```powershell
# Fiddler Classic als Windows-Systemproxy einbinden
fiddler-classic-cli capture start

# Fiddler Classic vom Windows-Systemproxy trennen
fiddler-classic-cli capture stop
```

## Sitzungen

Prüfen, verfolgen, wiederholen, archivieren und verwalten Sie aufgezeichnete HTTP(S)-Sitzungen und WebSocket-Frames. Nutzdaten werden niemals dekodiert oder geschwärzt, und `.saz`-Pfade müssen absolut sein.

```powershell
# Aufgezeichnete Sitzungen auflisten oder Anzahl, Größen und Laufzeiten aggregieren (--summary)
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# Neu abgeschlossene Sitzungen bis zu Timeout oder Anzahl verfolgen
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# Sitzungs-Metadaten und geordnete Header ohne Lesen der Bodys anzeigen
fiddler-classic-cli sessions show <session-id>

# Unveränderten Anfrage- oder Antwort-Body in eine Datei oder nach stdout (-) schreiben
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# Metadaten, Header, Laufzeiten und Body-Hashes zweier Sitzungen vergleichen
fiddler-classic-cli sessions diff <left-id> <right-id>

# Alle Sitzungen aus Fiddler Classic löschen
fiddler-classic-cli sessions clear --yes

# Bestimmte Sitzungs-IDs aus Fiddler Classic entfernen
fiddler-classic-cli sessions remove --ids 1 2 --yes

# Alle oder ausgewählte Sitzungen in einem SAZ-Archiv speichern
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# Sitzungen aus einem SAZ-Archiv in Fiddler Classic laden
fiddler-classic-cli sessions load <absolute-path.saz>

# Aufgezeichnete Sitzung über Fiddler Classic wiederholen
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# Aufgezeichnete WebSocket-Frames einer Tunnel-Sitzung auflisten
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# Unveränderte Nutzdaten eines WebSocket-Frames in eine Datei oder nach stdout (-) schreiben
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

Beispiele:

```powershell
# Langsame fehlerhafte API-Antworten finden
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# Metadaten und Header von Sitzung 42 prüfen
fiddler-classic-cli sessions show 42

# Unveränderten Antwort-Body von Sitzung 42 speichern
fiddler-classic-cli sessions body 42 --direction response --output response.json

# Unveränderte Antwort-Bytes von Sitzung 42 auf stdout ausgeben
fiddler-classic-cli sessions body 42 --direction response --output -

# Die nächsten 3 abgeschlossenen POST-Anfragen als JSON Lines verfolgen
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# Sitzung 42 ohne bedingte Header wiederholen und auf Abschluss warten
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Original- und wiederholte Sitzung vergleichen
fiddler-classic-cli sessions diff 42 43

# Ausgewählte Sitzungen in einem SAZ-Archiv speichern
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# Die ersten 20 WebSocket-Frames von Sitzung 50 auflisten
fiddler-classic-cli sessions websocket 50 list --limit 20

# Nutzdaten von Frame 0 aus Sitzung 50 exportieren
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## Filter

Gemeinsame Filteroptionen für `sessions list`, `sessions watch` und HAR-`sessions export`:

| Option | Bedeutung |
| --- | --- |
| `--min-id`, `--max-id` | Inklusive Grenzen der Sitzungs-ID (`list` und HAR-`export`). |
| `--method` | Exakte HTTP-Methode. |
| `--host` | Teilzeichenkette des Hosts. |
| `--url` | Teilzeichenkette der vollständigen URL. |
| `--status` | Exakter HTTP-Statuscode. |
| `--content-type` | Teilzeichenkette des Antwort-`Content-Type`. |
| `--process` | Teilzeichenkette des Client-Prozesses. |
| `--header-name`, `--header-value` | Exakter Header-Name / Teilzeichenkette des Header-Werts (Anfrage oder Antwort). |
| `--min-duration-ms`, `--max-duration-ms` | Dauerbereich in Millisekunden. |
| `--protocol` | Exakte Protokollzeichenkette (z. B. `HTTP/1.1`). |
| `--min-body-bytes`, `--max-body-bytes` | Bereich der kombinierten Anfrage- und Antwort-Body-Bytes. |
| `--errors-only`, `--successful-only` | Nur abgebrochene Sitzungen oder HTTP 400+, bzw. diese ausschließen (gegenseitig ausschließend). |
| `--body-contains` | Exakte UTF-8-Teilzeichenkette in einem begrenzten Body-Präfix. |
| `--body-direction` | Suchseite im Body: `request` oder `response` (Standard `response`). |
| `--body-search-bytes` | Maximale durchsuchte Präfix-Bytes pro Sitzung (Standard 65.536, max. 1.048.576). |

## Exporte

Exportieren Sie aufgezeichneten Datenverkehr als `curl`, `raw-http` oder HAR 1.2 ohne Schwärzung von Headern oder Bodys.

```powershell
# Einzelne Sitzung als cURL-Befehl oder rohe HTTP-Anfrage exportieren
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# Gefilterte Sitzungen als HAR-1.2-Datei exportieren
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

Beispiele:

```powershell
# cURL-Befehl für Sitzung 42 auf stdout ausgeben
fiddler-classic-cli sessions export 42 --format curl --output -

# Exakte aufgezeichnete Wire-Anfrage von Sitzung 42 speichern
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# Bis zu 50 passende Sitzungen als HAR-1.2-Datei exportieren
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# Einzelne Sitzung über inklusive ID-Grenzen als HAR 1.2 exportieren
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## Anfragen

Senden Sie `http://`- oder `https://`-Anfragen über Fiddler Classic (`--body` und `--body-file` schließen einander aus, max. 4 MiB).

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

Beispiele:

```powershell
# GET-Anfrage senden und auf die aufgezeichnete Sitzung warten
fiddler-classic-cli request send https://api.example.test/health --wait

# JSON-POST-Anfrage mit Inline-Body senden
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# Binärdatei per PUT hochladen
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

Verwalten Sie Fiddler Classic AutoResponder-Schalter und geordnete Regeln (max. 5.000 Regeln, direkt durch Fiddler ausgewertet).

```powershell
# AutoResponder-Schalter und Regelanzahl anzeigen
fiddler-classic-cli autoresponder status

# Globale AutoResponder-Schalter aktualisieren
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# Regeln in Auswertungsreihenfolge auflisten
fiddler-classic-cli autoresponder rules list

# Muster/Aktions-Regel anhängen
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# Felder einer vorhandenen Regel aktualisieren
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# Regel an einen nullbasierten Index verschieben
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# Einzelne Regel entfernen
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# Alle AutoResponder-Regeln leeren
fiddler-classic-cli autoresponder rules clear --yes

# Alle Regeln in einer FARX-Datei speichern
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# Regeln aus einer FARX-Datei laden oder ersetzen
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

Beispiele:

```powershell
# Lokale Datei-Antwortregel mit 150 ms Latenz hinzufügen
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Local flags" --latency-ms 150

# AutoResponder mit Fallthrough und Regellatenz aktivieren
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# Aktive Regeln und ihre IDs prüfen
fiddler-classic-cli autoresponder rules list

# Alle AutoResponder-Regeln in einer FARX-Datei sichern
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## Breakpoints

Pausieren, bearbeiten, fortsetzen oder brechen Sie laufenden Datenverkehr in Fiddler Classic ab (standardmäßig einmalig, 30 s Standard- / 300 s Maximal-Haltezeit, max. 128 Auslöser und 128 ausstehende Pausen).

```powershell
# Aktive Auslöser und aktuell pausierte Sitzungen anzeigen
fiddler-classic-cli breakpoints status

# Aktive Breakpoint-Auslöser auflisten
fiddler-classic-cli breakpoints arms

# Anfrage- oder Antwort-Breakpoint aktivieren
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# Aktiven Auslöser entfernen, ohne bereits pausierte Sitzungen fortzusetzen
fiddler-classic-cli breakpoints disarm <arm-id>

# Aktuell pausierte Breakpoints auflisten
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# Auf einen neu pausierten Breakpoint nach einem Sequenzcursor warten
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# Metadaten und Header eines pausierten Breakpoints anzeigen
fiddler-classic-cli breakpoints show <breakpoint-id>

# Pausierte Anfrage oder Antwort vor dem Fortsetzen ändern
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# Pausierte Sitzung fortsetzen
fiddler-classic-cli breakpoints resume <breakpoint-id>

# Pausierte Sitzung abbrechen
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

Beispiele:

```powershell
# Einmaligen Anfrage-Breakpoint für POST-Aufrufe aktivieren
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Bis zu 30 Sekunden auf eine passende pausierte Anfrage warten
fiddler-classic-cli breakpoints wait --timeout 30

# Pausierte Anfrage prüfen
fiddler-classic-cli breakpoints show bp-1

# Header einfügen und If-None-Match entfernen
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# Geänderte Anfrage fortsetzen
fiddler-classic-cli breakpoints resume bp-1

# Antwort-Breakpoint für HTTP 500 aktivieren
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# Auf pausierte 500-Antwort warten
fiddler-classic-cli breakpoints wait --timeout 30

# Status und Antwort-Body ersetzen
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# Geänderte Antwort fortsetzen
fiddler-classic-cli breakpoints resume bp-2
```

## Daemon

Steuern Sie den Hintergrund-Daemon, der Anfragen weiterleitet und verwaltetes HTTP betreibt (automatisches Beenden standardmäßig `never`; `idle` akzeptiert `1` bis `10080` Minuten).

```powershell
# Hintergrund-Daemon starten, falls er nicht läuft
fiddler-classic-cli daemon start

# Prozess-, Pipe- und Abschaltrichtlinien-Status des Daemons anzeigen
fiddler-classic-cli daemon status

# Hintergrund-Daemon und seinen MCP HTTP-Listener stoppen
fiddler-classic-cli daemon stop

# Automatische Leerlauf-Abschaltrichtlinie konfigurieren
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

Starten Sie Vordergrund-MCP-Server über stdio oder Loopback-HTTP (Body- und WebSocket-Werkzeuge liefern maximal 64 KiB pro Aufruf).

Vordergrund-Stdio-Server:

```powershell
fiddler-classic-cli mcp stdio
```

Vordergrund-Loopback-HTTP-Server und Token-Verwaltung:

```powershell
# Vordergrund-Loopback-HTTP-MCP-Server starten
fiddler-classic-cli mcp http [--port 8877]

# Standard-HTTP-Bearer-Token ausgeben
fiddler-classic-cli config token show

# Neues Standard-HTTP-Bearer-Token erzeugen und speichern
fiddler-classic-cli config token rotate
```

MCP-Werkzeuggruppen (36 Werkzeuge insgesamt):

- Inspektion: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Aktionen: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Breakpoints: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

## Verwaltetes HTTP

Steuern Sie den vom Daemon betriebenen MCP HTTP-Listener, Clients und Verbindungen (standardmäßig deaktiviert und nur auf Loopback, `--authentication non-loopback`, lehnt Browser-`Origin`-Header stets ab).

```powershell
# Gespeicherten und aktuellen Status des verwalteten HTTP-Listeners anzeigen
fiddler-classic-cli mcp service status

# Bindungsmodus, Adressen, Port, Startrichtlinie und Authentifizierung konfigurieren
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# Verwalteten HTTP-Listener aktivieren und starten
fiddler-classic-cli mcp service enable [--yes]

# Verwalteten HTTP-Listener deaktivieren und stoppen
fiddler-classic-cli mcp service disable [--yes]

# Autorisierte benannte Clients ohne Ausgabe von Token auflisten
fiddler-classic-cli mcp clients list

# Benannten Client autorisieren und Bearer-Token einmalig ausgeben
fiddler-classic-cli mcp clients authorize --name "Local agent"

# Benannten Client widerrufen und aktive Verbindungen trennen
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# Aktive verwaltete HTTP-Verbindungen auflisten
fiddler-classic-cli mcp connections list

# Eine aktive verwaltete HTTP-Verbindung trennen
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

Beispiel:

```powershell
# Bearer-Token auch auf Loopback verlangen und automatisch starten
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# Verwalteten HTTP-Listener starten
fiddler-classic-cli mcp service enable

# Benannten Client für Automatisierung autorisieren
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## Skriptbeispiele

Kombinieren Sie `--json` mit PowerShell-Pipelines, um Sitzungsinspektion und Breakpoints zu automatisieren.

Neueste fehlgeschlagene Sitzung prüfen:

```powershell
# Neueste Fehlersitzung als JSON abrufen
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # Header und Metadaten der fehlgeschlagenen Sitzung ausgeben
    fiddler-classic-cli sessions show $id
    # Unveränderten Antwort-Body zur Analyse speichern
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

Pausierte Anfrage dynamisch umschreiben:

```powershell
# Einmaligen Anfrage-Breakpoint aktivieren
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# Auf nächste pausierte Anfrage warten und Breakpoint-ID auslesen
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # Trace-Header zur pausierten Anfrage hinzufügen
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # Geänderte Anfrage fortsetzen
    fiddler-classic-cli breakpoints resume $id
}
```

## Exit-Codes

Prozess-Exit-Codes aller Befehle:

| Code | Bedeutung |
| --- | --- |
| `0` | Erfolg oder Hilfeausgabe. |
| `1` | Unerwarteter interner Fehler. |
| `2` | Ungültige Argumente, ungültige Anfrage oder Protokollkonflikt. |
| `3` | Fiddler Classic ist nicht installiert. |
| `4` | Fiddler Classic, Bridge oder Daemon ist nicht verfügbar. |
| `5` | Operation abgelehnt, Element nicht gefunden, Konflikt oder fehlende Bestätigung. |
| `6` | Zeitüberschreitung der Operation. |

Siehe auch [README](./README.md), [Installation](./installation.md) und [Funktionstypen](./feature-types.md).
