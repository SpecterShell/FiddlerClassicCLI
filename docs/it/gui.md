# Pannello Fiddler

[English](../en/gui.md) | [简体中文](../zh-Hans/gui.md) | [繁體中文](../zh-Hant/gui.md) | [日本語](../ja/gui.md) | [한국어](../ko/gui.md) | [Deutsch](../de/gui.md) | [Français](../fr/gui.md) | [Español](../es/gui.md) | [Português (Brasil)](../pt-BR/gui.md) | [Русский](../ru/gui.md) | **Italiano** | [Polski](../pl/gui.md) | [Türkçe](../tr/gui.md) | [Čeština](../cs/gui.md)

Torna a [README](./README.md) | [Installazione](./installation.md) | [Riferimento CLI](./cli.md) | [Tipi di funzionalità](./feature-types.md)

Dopo l'installazione, l'estensione aggiunge una scheda `Fiddler Classic CLI` dentro Fiddler Classic (disponibile anche in `Tools -> Fiddler Classic CLI`). Gestisce il daemon persistente e il listener MCP HTTP tramite tre sotto-schede: `MCP`, `Named pipe` e `Impostazioni`.

## MCP

![Scheda MCP nel pannello Fiddler Classic CLI](../images/gui-mcp-tab.webp)

Configura il listener MCP HTTP gestito, copia gli URL degli endpoint e gestisci client e connessioni attive:

- **Abilita MCP HTTP**: avvia o ferma il listener MCP HTTP ospitato dal daemon. L'accesso remoto, la disabilitazione dell'autenticazione e la disconnessione dei client attivi richiedono conferma.
- **Ascolto**: seleziona gli indirizzi locali su cui il listener resta in ascolto:
  - `loopback`: ascolta solo su `127.0.0.1` (predefinito).
  - `tutti`: ascolta su loopback e su tutte le interfacce IPv4 locali attive.
  - `selezionati`: consente di scegliere fino a 16 schede IPv4 locali dall'elenco (gli indirizzi salvati restano in elenco anche quando una scheda non è disponibile).
- **Porta**: porta TCP del listener (da `1` a `65535`, predefinita `8877`).
- **Applica / Annulla / Aggiorna**: salva le modifiche in sospeso del listener (riavviandolo se abilitato), ripristina le modifiche non salvate o aggiorna stato, client e connessioni. Le modifiche in sospeso vanno applicate o annullate prima di abilitare MCP HTTP.
- **Indirizzi MCP**: mostra l'URL loopback copiabile e, se in ascolto oltre loopback, gli URL IPv4 LAN copiabili.
- **Client autorizzati**: elenca il token CLI predefinito e i client con nome con data di creazione, ultimo accesso e conteggio delle connessioni attive.
  - `Autorizza client`: crea un client con nome (da `1` a `64` caratteri) e mostra il relativo token bearer una sola volta.
  - `Revoca`: revoca il client selezionato e disconnette le sue connessioni attive.
  - `Ruota token CLI`: sostituisce il token bearer CLI predefinito e disconnette i client che lo usano.
- **Connessioni attive**: elenca le connessioni di trasporto HTTP aperte con endpoint remoto, stato di autorizzazione (`autorizzato`, `anonimo`, `in attesa`, `rifiutato` o `misto`), nomi dei client, timestamp, conteggio richieste e azione `Disconnetti`.

## Named pipe

![Scheda Named pipe nel pannello Fiddler Classic CLI](../images/gui-named-pipes-tab.webp)

Diagnostica di sola lettura per IPC locale:

- **Bridge**: mostra lo stato del listener bridge (`In ascolto`, `Avvio`, `Nuovo tentativo`, `Fermo` o `Non disponibile`) e il percorso copiabile della sua named pipe.
- **Daemon**: mostra se la pipe del daemon CLI risponde, il percorso copiabile della sua named pipe e l'ID di processo del daemon (`PID`).
- **Protocolli**: mostra le versioni del protocollo named pipe di bridge e daemon.
- **Accesso**: conferma che le named pipe sono limitate al solo utente Windows corrente.
- **Aggiorna pipe**: verifica lo stato delle pipe senza avviare il daemon né modificare le impostazioni dei listener.

## Impostazioni

![Scheda Impostazioni nel pannello Fiddler Classic CLI](../images/gui-settings-tab.webp)

Configura lingua, opzioni predefinite di avvio e autenticazione MCP e ciclo di vita del daemon:

- **Lingua**: seleziona `Sistema` o una delle 14 lingue supportate (`English`, `简体中文`, `繁體中文`, `日本語`, `한국어`, `Deutsch`, `Français`, `Español`, `Português (Brasil)`, `Русский`, `Italiano`, `Polski`, `Türkçe`, `Čeština`). `Applica lingua` salva `Locale` in `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` e aggiorna subito il pannello senza modificare la lingua dell'interfaccia di Fiddler Classic.
- **Impostazioni MCP**:
  - `Avvio`: sceglie se MCP HTTP si avvia come `abilitato`, `disabilitato` o nell'`ultimo stato` al caricamento di Fiddler o all'avvio del daemon.
  - `Autenticazione`: seleziona `Solo non-loopback` (predefinito: le connessioni loopback-a-loopback saltano l'autenticazione bearer mentre le altre connessioni richiedono un token), `Per tutti` (autentica anche le connessioni loopback) o `Nessuna` (concede pieno accesso MCP a ogni client raggiungibile). Disabilita MCP HTTP prima di cambiare modalità di autenticazione.
  - `Salva opzioni` / `Annulla opzioni`: salva o ripristina le modifiche ad avvio e autenticazione.
- **Daemon**:
  - Mostra lo stato live del daemon, la durata di inattività e il conteggio delle operazioni attive.
  - `Arresto`: sceglie `mai` (resta in esecuzione finché non viene fermato manualmente) o `inattività` (si ferma dopo il periodo di inattività configurato quando non ci sono attività CLI o richieste MCP attive).
  - `Inatt. (min)`: timeout di inattività in minuti (da `1` a `10080`, predefinito `30`) usato con `inattività`.
  - `Salva criterio` / `Scarta criterio`: salva o ripristina le modifiche al criterio di arresto.
  - `Avvia daemon` / `Ferma daemon`: avvia o riconnette il daemon, oppure ferma il daemon e MCP HTTP dopo conferma lasciando Fiddler aperto e le impostazioni salvate invariate.
- **Versioni**: mostra le versioni installate di Fiddler Classic, dell'estensione bridge, dei protocolli di comunicazione, dell'host CLI configurato e del daemon in esecuzione.
- **Documentazione**: apre il repository GitHub e la documentazione localizzata per la lingua attiva nel pannello.
