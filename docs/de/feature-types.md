# Funktionstypen

[English](../en/feature-types.md) | [简体中文](../zh-Hans/feature-types.md) | [繁體中文](../zh-Hant/feature-types.md) | [日本語](../ja/feature-types.md) | [한국어](../ko/feature-types.md) | **Deutsch** | [Français](../fr/feature-types.md) | [Español](../es/feature-types.md) | [Português (Brasil)](../pt-BR/feature-types.md) | [Русский](../ru/feature-types.md) | [Italiano](../it/feature-types.md) | [Polski](../pl/feature-types.md) | [Türkçe](../tr/feature-types.md) | [Čeština](../cs/feature-types.md)

Jede öffentliche Funktion in Fiddler Classic CLI wird danach eingeteilt, wie viel ihres Verhaltens direkt aus Fiddler Classic stammt und wie viel aus Host-Code.

## Typen

| Typ | Bedeutung |
| --- | --- |
| `Native` | Ruft Fiddler Classic direkt auf und überlässt Matching, Regeln, Wiederholung, Archivierung oder Proxy-Verhalten Fiddler. |
| `Native adapter` | Kapselt eine Fiddler Classic-Funktion mit stabilen IDs, blockweisem Lesen, Timeouts oder strukturierter Ausgabe, ohne die zugrunde liegende Engine zu ersetzen. |
| `Custom` | Implementiert schreibgeschützte Auswertung oder Exportformatierung auf Basis unveränderter von Fiddler Classic aufgezeichneter Daten. |
| `Hybrid` | Kombiniert einen nativen Fiddler-Hook oder eine Aktion mit Host-seitiger Steuerung, Filterung oder begrenztem Warten. |
| `Host` | Läuft außerhalb von Fiddler Classic (CLI, Daemon, MCP-Server, Installer, Konfiguration oder Prozesssteuerung). |

## Matrix

| Bereich | Typ | Hinweise |
| --- | --- | --- |
| Proxy-Aufzeichnung (`capture start`, `capture stop`) | `Native` | Schaltet die Systemproxy-Einbindung von Fiddler Classic direkt um. |
| SAZ-Archive (`sessions save`, `sessions load`) | `Native` | Nutzt die SAZ-Lese- und Schreibfunktionen von Fiddler Classic. |
| Anfragen wiederholen und senden (`sessions replay`, `request send`) | `Native` | Reiht Anfragen über Fiddler Classic ein; `--wait` ergänzt begrenztes Warten (`Hybrid`). |
| AutoResponder-Regeln und `.farx`-Dateien | `Native adapter` | Delegiert Regelauswertung und `.farx`-I/O an Fiddler Classic und stellt stabile Regel-IDs bereit. |
| Breakpoints (`breakpoints *`) | `Hybrid` | Nutzt Fiddler Classic-Anfrage-/Antwort-Hooks mit begrenzten Haltezeiten, Auslöserfiltern und Fernänderung. |
| Sitzungsliste, Details, Roh-Bodys, WebSockets | `Native adapter` | Erstellt Snapshots des Fiddler-Sitzungszustands mit begrenzten Seiten und blockweisen Rohbyte-Lesevorgängen. |
| Sitzungsüberwachung (`sessions watch`, `wait_for_network_request`) | `Hybrid` | Wartet auf Fiddler-Abschlussereignisse mit Filterabgleich und Timeouts. |
| Zusammenfassung, Vergleich und Exporte (`curl`, `raw-http`, `har`) | `Custom` | Berechnet Aggregate, Unterschiede und Exportdateien aus unveränderten aufgezeichneten Daten. |
| Fiddler-App-Steuerung (`app detect`, `open`, `close`, `restart`) | `Host` | Prüft, startet (`-noattach`) und schließt Fiddler-Prozesse des aktuellen Benutzers regulär. |
| Bridge-Installation, Daemon, MCP stdio/HTTP, Konfiguration, `doctor` | `Host` | Verwaltet lokale Erweiterungsdateien, Daemon-Lebenszyklus, MCP-Transporte, Token, Sprache und Diagnose. |
| Fiddler-Panel (`MCP`, `Named Pipes`, `Einstellungen`) | `Hybrid` | Läuft innerhalb von Fiddler Classic und kommuniziert für Status und Einstellungen mit dem lokalen Daemon. |

## Live-Tests

Das reguläre `dotnet test` läuft, ohne Fiddler Classic zu starten oder zu verändern. Live-Integrationstests mit Fiddler sind über Umgebungsvariablen explizit aktivierbar und stellen den Ausgangszustand danach wieder her:

| Umgebungsvariable | Umfang |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | Schreibgeschützte Prüfungen gegen eine laufende Fiddler Classic-Instanz. |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | Live-Tests für Replay, Send, AutoResponder und Breakpoints. |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | Live-Tests zum Leeren und Entfernen von Sitzungen. |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | Live-Tests zum Umschalten des Systemproxys. |
| `FIDDLER_CLASSIC_PIPE_NAME` | Optionale Überschreibung des Pipe-Namens für isolierte Tests. |

Siehe auch [README](./README.md), [Installation](./installation.md) und [CLI-Referenz](./cli.md).
