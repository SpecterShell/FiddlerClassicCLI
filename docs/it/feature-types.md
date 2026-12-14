# Tipi di funzionalità

[English](../en/feature-types.md) | [简体中文](../zh-Hans/feature-types.md) | [繁體中文](../zh-Hant/feature-types.md) | [日本語](../ja/feature-types.md) | [한국어](../ko/feature-types.md) | [Deutsch](../de/feature-types.md) | [Français](../fr/feature-types.md) | [Español](../es/feature-types.md) | [Português (Brasil)](../pt-BR/feature-types.md) | [Русский](../ru/feature-types.md) | **Italiano** | [Polski](../pl/feature-types.md) | [Türkçe](../tr/feature-types.md) | [Čeština](../cs/feature-types.md)

Torna a [README](./README.md) | [Installazione](./installation.md) | [Riferimento CLI](./cli.md)

Ogni funzionalità pubblica in Fiddler Classic CLI è classificata in base a quanta parte del suo comportamento dipende da Fiddler Classic rispetto al codice lato host.

## Tipi

| Tipo | Significato |
| --- | --- |
| `Native` | Chiama Fiddler Classic direttamente e lascia a Fiddler corrispondenze, regole, riesecuzione, archiviazione o comportamento proxy. |
| `Native adapter` | Avvolge una funzionalità di Fiddler Classic con ID stabili, letture a blocchi, timeout o output strutturato senza sostituire il motore sottostante. |
| `Custom` | Implementa analisi in sola lettura o formattazione di esportazione sui dati grezzi catturati da Fiddler Classic. |
| `Hybrid` | Combina un hook o un'azione nativa di Fiddler con orchestrazione lato host, filtri o attese limitate. |
| `Host` | Viene eseguito fuori da Fiddler Classic (CLI, daemon, server MCP, installer, configurazione o controllo processi). |

## Matrice

| Area | Tipo | Note |
| --- | --- | --- |
| Cattura proxy (`capture start`, `capture stop`) | `Native` | Attiva o disattiva direttamente il collegamento di Fiddler Classic al proxy di sistema. |
| Archivi SAZ (`sessions save`, `sessions load`) | `Native` | Usa il supporto nativo di lettura/scrittura SAZ di Fiddler Classic. |
| Riesecuzione e invio richieste (`sessions replay`, `request send`) | `Native` | Accoda richieste tramite Fiddler Classic; `--wait` aggiunge attesa limitata (`Hybrid`). |
| Regole AutoResponder e file `.farx` | `Native adapter` | Delega valutazione delle regole e I/O `.farx` a Fiddler Classic esponendo ID regola stabili. |
| Breakpoint (`breakpoints *`) | `Hybrid` | Usa gli hook richiesta/risposta di Fiddler Classic con timeout di attesa limitati, filtri e modifiche remote. |
| Elenco sessioni, dettagli, corpi grezzi, WebSocket | `Native adapter` | Crea snapshot dello stato delle sessioni Fiddler con pagine limitate e letture a blocchi di byte grezzi. |
| Osservazione sessioni (`sessions watch`, `wait_for_network_request`) | `Hybrid` | Attende gli eventi di completamento delle sessioni Fiddler con filtri e timeout. |
| Riepilogo, diff ed esportazioni (`curl`, `raw-http`, `har`) | `Custom` | Calcola aggregati, diff e file di esportazione da dati catturati non modificati. |
| Controllo app Fiddler (`app detect`, `open`, `close`, `restart`) | `Host` | Ispeziona, avvia (`-noattach`) e chiude normalmente i processi Fiddler dell'utente corrente. |
| Installazione bridge, daemon, MCP stdio/HTTP, config, `doctor` | `Host` | Gestisce file locali dell'estensione, ciclo di vita del daemon, trasporti MCP, token, lingua e diagnostica. |
| Pannello Fiddler (`MCP`, `Named pipe`, `Impostazioni`) | `Hybrid` | Ospitato dentro Fiddler Classic, comunica con il daemon locale per stato e impostazioni. |

## Test live

Il comando predefinito `dotnet test` gira senza avviare né modificare Fiddler Classic. I test di integrazione live con Fiddler sono opzionali tramite variabili d'ambiente e ripristinano lo stato originale al termine:

| Variabile d'ambiente | Ambito |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | Controlli in sola lettura su un'istanza di Fiddler Classic in esecuzione. |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | Test live di riesecuzione, invio, AutoResponder e breakpoint. |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | Test live di cancellazione e rimozione sessioni. |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | Test live di attivazione/disattivazione del proxy di sistema. |
| `FIDDLER_CLASSIC_PIPE_NAME` | Nome pipe opzionale per test isolati. |
