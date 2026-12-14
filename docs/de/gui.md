# Fiddler-Panel

[English](../en/gui.md) | [简体中文](../zh-Hans/gui.md) | [繁體中文](../zh-Hant/gui.md) | [日本語](../ja/gui.md) | [한국어](../ko/gui.md) | **Deutsch** | [Français](../fr/gui.md) | [Español](../es/gui.md) | [Português (Brasil)](../pt-BR/gui.md) | [Русский](../ru/gui.md) | [Italiano](../it/gui.md) | [Polski](../pl/gui.md) | [Türkçe](../tr/gui.md) | [Čeština](../cs/gui.md)

Nach der Installation ergänzt die Erweiterung in Fiddler Classic die Registerkarte `Fiddler Classic CLI` (auch erreichbar über `Tools -> Fiddler Classic CLI`). Sie verwaltet den dauerhaften Daemon und den MCP HTTP-Listener über drei Unterregisterkarten: `MCP`, `Named Pipes` und `Einstellungen`.

## MCP

![Registerkarte MCP im Fiddler Classic CLI-Panel](../images/gui-mcp-tab.webp)

Verwalten Sie den MCP HTTP-Listener, kopieren Sie Endpunkt-URLs und steuern Sie autorisierte Clients sowie aktive Verbindungen:

- **MCP HTTP aktivieren**: startet oder stoppt den vom Daemon gehosteten MCP HTTP-Listener. Fernzugriff, das Deaktivieren der Authentifizierung und das Trennen aktiver Clients erfordern eine Bestätigung.
- **Bindung**: wählt aus, an welche lokalen Adressen der Listener bindet:
  - `Loopback`: bindet nur an `127.0.0.1` (Standard).
  - `Alle`: bindet an Loopback und alle aktiven lokalen IPv4-Schnittstellen.
  - `Auswahl`: erlaubt die Auswahl von bis zu 16 lokalen IPv4-Adaptern aus der Liste (gespeicherte Adressen bleiben gelistet, auch wenn ein Adapter nicht verfügbar ist).
- **Port**: TCP-Port für den Listener (`1` bis `65535`, Standard `8877`).
- **Anwenden / Verwerfen / Neu laden**: speichert ausstehende Listener-Änderungen (startet den Listener bei Aktivierung neu), verwirft ungespeicherte Änderungen oder aktualisiert Status, Clients und Verbindungen. Ausstehende Änderungen müssen vor dem Aktivieren von MCP HTTP angewendet oder verworfen werden.
- **MCP-Adressen**: zeigt die kopierbare Loopback-URL und, bei Bindung über Loopback hinaus, kopierbare LAN-IPv4-URLs.
- **Autorisierte Clients**: listet das Standard-CLI-Token und benannte Clients mit Erstellungszeit, letztem Zugriff und Anzahl aktiver Verbindungen auf.
  - `Client autorisieren`: legt einen benannten Client (`1` bis `64` Zeichen) an und zeigt sein Bearer-Token einmalig an.
  - `Widerrufen`: widerruft den ausgewählten Client und trennt seine aktiven Verbindungen.
  - `Standard-Token neu`: ersetzt das Standard-CLI-Bearer-Token und trennt Clients, die es verwenden.
- **Aktive Verbindungen**: listet offene HTTP-Transportverbindungen mit Gegenstelle, Autorisierungsstatus (`autorisiert`, `anonym`, `ausstehend`, `abgelehnt` oder `gemischt`), Client-Namen, Zeitstempeln, Anfrageanzahl und der Aktion `Trennen` auf.

## Named Pipes

![Registerkarte Named Pipes im Fiddler Classic CLI-Panel](../images/gui-named-pipes-tab.webp)

Schreibgeschützte Diagnose für lokale IPC:

- **Bridge**: zeigt den Status des Bridge-Listeners (`Lauscht`, `Startet`, `Wiederholt`, `Gestoppt` oder `Nicht verfügbar`) sowie den kopierbaren Named-Pipe-Pfad.
- **Daemon**: zeigt an, ob die CLI-Daemon-Pipe antwortet, den kopierbaren Named-Pipe-Pfad und die Daemon-Prozess-ID (`PID`).
- **Protokolle**: zeigt die Named-Pipe-Protokollversionen von Bridge und Daemon.
- **Zugriff**: bestätigt, dass die Named Pipes auf den aktuellen Windows-Benutzer beschränkt sind.
- **Pipes neu laden**: prüft den Pipe-Status, ohne den Daemon zu starten oder Listener-Einstellungen zu ändern.

## Einstellungen

![Registerkarte Einstellungen im Fiddler Classic CLI-Panel](../images/gui-settings-tab.webp)

Konfigurieren Sie Sprache, Standardwerte für MCP-Start und Authentifizierung sowie den Daemon-Lebenszyklus:

- **Sprache**: wählt `System` oder eine der 14 unterstützten Sprachen (`English`, `简体中文`, `繁體中文`, `日本語`, `한국어`, `Deutsch`, `Français`, `Español`, `Português (Brasil)`, `Русский`, `Italiano`, `Polski`, `Türkçe`, `Čeština`). `Sprache anwenden` speichert `Locale` in `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` und aktualisiert das Panel sofort, ohne die eigene UI-Sprache von Fiddler Classic zu ändern.
- **MCP-Einstellungen**:
  - `Start`: legt fest, ob MCP HTTP beim Laden von Fiddler oder beim Start des Daemons als `Aktiviert`, `Deaktiviert` oder als `Letzter Zustand` startet.
  - `Authentifizierung`: wählt `Nur Nicht-Loopback` (Standard: Verbindungen mit Loopback-Adressen an beiden Enden überspringen die Bearer-Authentifizierung, andere Verbindungen erfordern ein Token), `Immer erforderlich` (authentifiziert auch Loopback-Verbindungen) oder `Keine Authentifizierung` (gibt jedem erreichbaren Client vollen MCP-Zugriff). Deaktivieren Sie MCP HTTP vor dem Ändern des Authentifizierungsmodus.
  - `MCP speichern` / `MCP verwerfen`: speichert oder verwirft Änderungen an Start und Authentifizierung.
- **Daemon**:
  - Zeigt Live-Status des Daemons, Leerlaufzeit und Anzahl aktiver Operationen.
  - `Beenden`: wählt `Nie` (bleibt aktiv, bis Sie manuell stoppen) oder `Bei Leerlauf` (stoppt nach der konfigurierten Inaktivitätszeit, wenn keine CLI-Arbeit und keine MCP-Anfragen aktiv sind).
  - `Leerlauf (Min)`: Inaktivitäts-Timeout in Minuten (`1` bis `10080`, Standard `30`) für `Bei Leerlauf`.
  - `Regel sichern` / `Regel verwerfen`: speichert oder verwirft Änderungen an der Abschaltrichtlinie.
  - `Daemon starten` / `Daemon stoppen`: startet oder verbindet den Daemon erneut, oder stoppt Daemon und MCP HTTP nach Bestätigung, während Fiddler geöffnet und gespeicherte Einstellungen erhalten bleiben.
- **Versionen**: zeigt die installierten Versionen von Fiddler Classic, der Bridge-Erweiterung, der Protokolle, des konfigurierten CLI-Hosts und des laufenden Daemons an.
- **Dokumentation**: öffnet das GitHub-Repository und die lokalisierte Dokumentation für die aktive Panel-Sprache.
