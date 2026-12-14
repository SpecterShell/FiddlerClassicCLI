# Sicherheitsrichtlinie

[English](../../SECURITY.md) | [简体中文](../zh-Hans/SECURITY.md) | [繁體中文](../zh-Hant/SECURITY.md) | [日本語](../ja/SECURITY.md) | [한국어](../ko/SECURITY.md) | **Deutsch** | [Français](../fr/SECURITY.md) | [Español](../es/SECURITY.md) | [Português (Brasil)](../pt-BR/SECURITY.md) | [Русский](../ru/SECURITY.md) | [Italiano](../it/SECURITY.md) | [Polski](../pl/SECURITY.md) | [Türkçe](../tr/SECURITY.md) | [Čeština](../cs/SECURITY.md)

## Meldung

Melden Sie Sicherheitsprobleme vertraulich über [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new).

Öffnen Sie keine öffentlichen Issues für vermutete Schwachstellen und hängen Sie niemals echte aufgezeichnete Daten, Token, Cookies oder SAZ-/FARX-Dateien an. Fügen Sie eine minimale Reproduktion mit synthetischen Daten bei.

## Geltungsbereich

Sicherheitskorrekturen richten sich an das neueste Release von Fiddler Classic CLI unter Windows x64 mit Fiddler Classic 5.x und 6.x.

Fiddler Classic, seine Erweiterung, die CLI und der Hintergrund-Daemon laufen mit den Rechten des aktuellen Windows-Benutzers. Lokale IPC-Kanäle, gespeicherte Konfigurationen und abgelegte Token sind auf diesen Benutzer beschränkt, und benannte Client-Token werden ausschließlich als SHA-256-Hashes gespeichert. Andere Prozesse desselben Windows-Benutzers können auf dieselben Dateien und lokalen Endpunkte zugreifen; dieses Projekt isoliert keine Schadsoftware desselben Benutzers.

## Aufgezeichnete Daten

Fiddler-Sitzungen enthalten häufig Passwörter, Cookies, API-Schlüssel und personenbezogene Daten. Fiddler Classic CLI gibt aufgezeichnete Header, Bodys und WebSocket-Frames unverändert zurück, ohne sie zu schwärzen oder zu modifizieren.

- Behandeln Sie Terminalausgaben, MCP-Protokolle, Exporte (`curl`, `raw-http`, `har`) und SAZ-/FARX-Dateien als sensible Daten.
- `sessions list --summary` lässt Header und Bodys aus, enthält jedoch weiterhin Hostnamen und Zählwerte.
- `doctor --output` schreibt einen reinen Metadatenbericht (Versionen, Fähigkeiten, Listener-Status und feste Fehlermeldungen) ohne Datenverkehr, Token, Client-Namen, LAN-IPs oder lokale Pfade. Prüfen Sie ihn vor der Weitergabe.

## MCP HTTP

Es gibt zwei HTTP-Listener:

- `mcp http` (Vordergrund): immer nur auf Loopback und erfordert immer ein Bearer-Token.
- `mcp service` (vom Daemon verwaltet): standardmäßig deaktiviert und nur auf Loopback, mit `--authentication non-loopback`.

Authentifizierungsmodi für `mcp service`:

| Modus | Verhalten |
| --- | --- |
| `required` | Jede Anfrage erfordert ein gültiges Bearer-Token. |
| `non-loopback` | Standard. Überspringt die Token-Prüfung nur, wenn lokale und entfernte Socket-IP beide Loopback sind. |
| `none` | Überspringt die Token-Prüfung für alle erreichbaren Clients. Erfordert Bestätigung. |

Wichtige Regeln:

- `Host`-, `Forwarded`- und `X-Forwarded-For`-Header gewähren niemals die `non-loopback`-Ausnahme; Anfragen an eine LAN-IP erfordern selbst vom selben Rechner ein Token.
- Unter `non-loopback` oder `none` können andere Windows-Konten auf demselben Rechner und lokale Reverse-Proxys über Loopback vollen MCP-Zugriff erhalten. Verwenden Sie `required` auf gemeinsam genutzten Rechnern oder hinter lokalen Relays.
- Remote-Bindungen (`all` oder nicht-Loopback-`selected`-Adressen) nutzen unverschlüsseltes HTTP und erfordern eine ausdrückliche Bestätigung. Jeder auf dem Netzwerkpfad kann Datenverkehr mitlesen und Bearer-Token wiederverwenden.
- Beide HTTP-Listener lehnen jede Anfrage mit einem Browser-`Origin`-Header ab (HTTP 403), selbst bei gültigen Anmeldedaten. Anonyme Anfragen erfordern zudem einen `Host`-Header, der zur empfangenden Socket-Adresse und zum Port (oder `localhost` auf Loopback) passt, um DNS-Rebinding zu verhindern.
- Stoppen Sie `mcp service`, bevor Sie Bindungsmodus, Port oder Authentifizierungsmodus ändern. Das Widerrufen eines Client-Tokens lehnt neue Anfragen sofort ab und trennt aktive verwaltete HTTP-Verbindungen dieses Clients.
- Client-Metadaten (`clientInfo` und Fähigkeiten) sind nicht vertrauenswürdig und gewähren niemals Berechtigungen.

## Lokaler Zugriff

- `capture start` und `capture stop` binden Fiddler Classic nur als Windows-Systemproxy ein oder trennen es davon. Das Beenden der Aufzeichnung blockiert keine Clients, die direkt an den Fiddler-Proxy-Port senden.
- Dieses Projekt erzeugt, installiert oder vertraut niemals TLS-Zertifikaten und ändert weder Windows-Firewall-Regeln noch Netzwerkrouten. HTTPS-Entschlüsselung wird ausschließlich in Fiddler Classic konfiguriert.
- `scripts/install.ps1` prüft den GitHub-SHA-256-Asset-Digest vor dem Ausführen von `fiddler-classic-cli.exe` (und verlangt einen passenden `SHA256SUMS`-Eintrag bei lokalen ZIP-Installationen). Ohne `-SkipSkills` ruft es das erste verfügbare `pnpx`, `pnpm`, `npx` oder `corepack` im `PATH` auf, um den Agent-Skill zu installieren. Führen Sie nur Releases und Skripte aus vertrauenswürdigen Quellen aus.

## Änderungen am Datenverkehr

- AutoResponder-Regeln werden direkt an Fiddler Classic weitergereicht. Native Aktionen können umleiten, verzögern, verwerfen, Antworten erzeugen oder für den aktuellen Windows-Benutzer lesbare Dateien lesen. Prüfen Sie von Agenten vorgeschlagene Regeln vor der Aktivierung.
- Breakpoints pausieren und bearbeiten laufende Anfragen oder Antworten vor der Weiterleitung. Verwaltete Auslöser sind standardmäßig einmalig und geben pausierten Verkehr nach einem begrenzten Halte-Timeout frei; manuelle Pausen in Fiddler haben kein Bridge-Timeout.
- Destruktive Operationen (`app close|restart`, Leeren von Sitzungen oder Regeln, Entfernen von Regeln, Überschreiben von SAZ/FARX/Exporten, Abbrechen von Breakpoints, Widerrufen von Token, Trennen von Clients sowie Aktivieren von Remote- oder unauthentifiziertem HTTP) erfordern eine ausdrückliche Bestätigung (`--yes` in der CLI oder das Bestätigungsargument in MCP).
- `app close` und `app restart` prüfen die Prozesseigentümerschaft des aktuellen Benutzers, fordern ein reguläres Schließen des Fensters an und beenden Fiddler niemals gewaltsam oder schließen native Dialoge.
- `daemon stop` und automatisches Leerlauf-Beenden widerrufen weder Token noch deaktivieren sie gespeicherte HTTP-Startrichtlinien; deaktivieren Sie den verwalteten Dienst oder widerrufen Sie Anmeldedaten, um den Zugriff zu beenden.
