# Riferimento CLI

[English](../en/cli.md) | [简体中文](../zh-Hans/cli.md) | [繁體中文](../zh-Hant/cli.md) | [日本語](../ja/cli.md) | [한국어](../ko/cli.md) | [Deutsch](../de/cli.md) | [Français](../fr/cli.md) | [Español](../es/cli.md) | [Português (Brasil)](../pt-BR/cli.md) | [Русский](../ru/cli.md) | **Italiano** | [Polski](../pl/cli.md) | [Türkçe](../tr/cli.md) | [Čeština](../cs/cli.md)

Torna a [README](./README.md) | [Installazione](./installation.md) | [Tipi di funzionalità](./feature-types.md)

## Nozioni base

Esegui `fiddler-classic-cli` o qualsiasi sottocomando senza argomenti per mostrare la guida. Passa `--version` per la versione installata.

Le opzioni globali funzionano con qualsiasi comando:

- `--json`: scrive JSON strutturato su stdout (gli errori restano in JSON inglese).
- `--locale system|en|zh-Hans|zh-Hant|ja|ko|de|fr|es|pt-BR|ru|it|pl|tr|cs`: sovrascrive la lingua dell'output testuale per un comando.

Flussi di output:

- stdout trasporta solo l'output dichiarato (tabelle leggibili, `--json`, byte grezzi con `--output -` o `mcp stdio`).
- stderr trasporta errori e diagnostica.
- I valori degli argomenti con prefisso `@` restano letterali (i response file sono disabilitati).
- I comandi distruttivi richiedono conferma; passa `--yes` (`-y`) negli script.
- stdout reindirizzato e `NO_COLOR` usano tabelle ASCII semplici; i terminali stretti passano a record verticali impilati.

## Lingua

Configura la lingua di visualizzazione (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` o `cs`) salvata nel campo `Locale` di `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` sia per la CLI che per il pannello Fiddler.

```powershell
# Mostra la lingua di visualizzazione salvata e quella attiva
fiddler-classic-cli config locale show

# Salva l'italiano come lingua predefinita
fiddler-classic-cli config locale set it

# Sovrascrive la lingua di visualizzazione per un singolo comando
fiddler-classic-cli status --locale en
```

## Diagnostica

Ispeziona la configurazione locale di Fiddler Classic, lo stato della connessione e lo stato di cattura.

```powershell
# Esegue tutti i controlli locali su ambiente e connessione
fiddler-classic-cli doctor

# Scrive un report diagnostico di soli metadati senza traffico né token
fiddler-classic-cli doctor --output report.json

# Mostra lo stato di cattura live, la porta proxy e il conteggio delle sessioni
fiddler-classic-cli status
```

## App Fiddler

Gestisce i processi di Fiddler Classic dell'utente corrente senza terminazioni forzate né chiusura automatica di finestre native.

```powershell
# Elenca gli eseguibili Fiddler Classic installati e i processi attivi
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# Avvia Fiddler Classic con -noattach
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# Richiede una chiusura normale della finestra di un processo Fiddler Classic attivo
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# Chiude e riavvia Fiddler Classic con -noattach
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## Cattura

Attiva o disattiva la cattura del proxy di sistema di Windows tramite Fiddler Classic senza installare né rendere attendibili certificati.

```powershell
# Collega Fiddler Classic al proxy di sistema di Windows
fiddler-classic-cli capture start

# Scollega Fiddler Classic dal proxy di sistema di Windows
fiddler-classic-cli capture stop
```

## Sessioni

Ispeziona, osserva, riesegue, archivia e gestisce sessioni HTTP(S) catturate e frame WebSocket. I payload non vengono mai decodificati né oscurati e i percorsi `.saz` devono essere assoluti.

```powershell
# Elenca le sessioni catturate o aggrega conteggi, dimensioni e tempi (--summary)
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# Osserva le nuove sessioni completate fino a timeout o conteggio
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# Mostra metadati della sessione ed header ordinati senza leggere i corpi
fiddler-classic-cli sessions show <session-id>

# Scrive il corpo grezzo di una richiesta o risposta su file o stdout (-)
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# Confronta metadati, header, tempi e hash dei corpi di due sessioni
fiddler-classic-cli sessions diff <left-id> <right-id>

# Cancella tutte le sessioni da Fiddler Classic
fiddler-classic-cli sessions clear --yes

# Rimuove specifici ID sessione da Fiddler Classic
fiddler-classic-cli sessions remove --ids 1 2 --yes

# Salva tutte o alcune sessioni in un archivio SAZ
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# Carica sessioni da un archivio SAZ in Fiddler Classic
fiddler-classic-cli sessions load <absolute-path.saz>

# Riesegue una sessione catturata tramite Fiddler Classic
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# Elenca i frame WebSocket catturati per una sessione tunnel
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# Scrive il payload grezzo di un frame WebSocket su file o stdout (-)
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

Esempi:

```powershell
# Trova risposte API lente e in errore
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# Ispeziona metadati ed header della sessione 42
fiddler-classic-cli sessions show 42

# Salva su disco il corpo grezzo della risposta della sessione 42
fiddler-classic-cli sessions body 42 --direction response --output response.json

# Trasmette su stdout i byte grezzi della risposta della sessione 42
fiddler-classic-cli sessions body 42 --direction response --output -

# Osserva le prossime 3 richieste POST completate in JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# Riesegue la sessione 42 senza header condizionali e attende il completamento
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Confronta la sessione originale con quella rieseguita
fiddler-classic-cli sessions diff 42 43

# Salva le sessioni selezionate in un archivio SAZ
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# Elenca i primi 20 frame WebSocket della sessione 50
fiddler-classic-cli sessions websocket 50 list --limit 20

# Esporta il payload del frame 0 dalla sessione 50
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## Filtri

Opzioni di filtro condivise da `sessions list`, `sessions watch` e `sessions export` in formato HAR:

| Opzione | Significato |
| --- | --- |
| `--min-id`, `--max-id` | Limiti inclusivi dell'ID sessione (`list` ed `export` HAR). |
| `--method` | Metodo HTTP esatto. |
| `--host` | Sottostringa dell'host. |
| `--url` | Sottostringa dell'URL completo. |
| `--status` | Codice di stato HTTP esatto. |
| `--content-type` | Sottostringa di `Content-Type` della risposta. |
| `--process` | Sottostringa del processo client. |
| `--header-name`, `--header-value` | Nome esatto dell'header / sottostringa del valore (richiesta o risposta). |
| `--min-duration-ms`, `--max-duration-ms` | Intervallo di durata in millisecondi. |
| `--protocol` | Stringa esatta del protocollo (ad esempio `HTTP/1.1`). |
| `--min-body-bytes`, `--max-body-bytes` | Intervallo combinato in byte dei corpi di richiesta e risposta. |
| `--errors-only`, `--successful-only` | Solo sessioni interrotte o HTTP 400+, oppure esclusione (mutuamente esclusivi). |
| `--body-contains` | Sottostringa UTF-8 esatta in un prefisso limitato del corpo. |
| `--body-direction` | Lato di ricerca del corpo: `request` o `response` (predefinito `response`). |
| `--body-search-bytes` | Numero massimo di byte del prefisso cercati per sessione (predefinito 65.536, max 1.048.576). |

## Esportazioni

Esporta il traffico catturato in `curl`, `raw-http` o HAR 1.2 senza oscurare header o corpi.

```powershell
# Esporta una sessione come comando cURL o richiesta HTTP grezza
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# Esporta le sessioni filtrate come file HAR 1.2
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

Esempi:

```powershell
# Stampa su stdout un comando cURL per la sessione 42
fiddler-classic-cli sessions export 42 --format curl --output -

# Salva la richiesta wire esatta catturata per la sessione 42
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# Esporta fino a 50 sessioni corrispondenti in un file HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# Esporta una singola sessione in HAR 1.2 usando limiti ID inclusivi
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## Richieste

Invia richieste `http://` o `https://` tramite Fiddler Classic (`--body` e `--body-file` sono mutuamente esclusivi, max 4 MiB).

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

Esempi:

```powershell
# Invia una richiesta GET e attende la sessione catturata
fiddler-classic-cli request send https://api.example.test/health --wait

# Invia una richiesta POST JSON con corpo inline
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# Carica un file binario con PUT
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

Gestisce gli interruttori e le regole ordinate di AutoResponder di Fiddler Classic (max 5.000 regole, valutate direttamente da Fiddler).

```powershell
# Mostra gli interruttori di AutoResponder e il conteggio delle regole
fiddler-classic-cli autoresponder status

# Aggiorna gli interruttori globali di AutoResponder
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# Elenca le regole in ordine di valutazione
fiddler-classic-cli autoresponder rules list

# Aggiunge in coda una regola match/action
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# Aggiorna i campi di una regola esistente
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# Sposta una regola a un indice in base zero
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# Rimuove una singola regola
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# Cancella tutte le regole di AutoResponder
fiddler-classic-cli autoresponder rules clear --yes

# Salva tutte le regole in un file FARX
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# Carica o sostituisce le regole da un file FARX
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

Esempi:

```powershell
# Aggiunge una regola di risposta da file locale con 150 ms di latenza
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Flag locali" --latency-ms 150

# Abilita AutoResponder con fallthrough e latenza per regola
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# Ispeziona le regole attive e i relativi ID
fiddler-classic-cli autoresponder rules list

# Salva tutte le regole di AutoResponder in un file FARX di backup
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## Breakpoint

Mette in pausa, modifica, riprende o interrompe il traffico live in Fiddler Classic (singolo per impostazione predefinita, attesa 30s predefinita / 300s max, max 128 trigger e 128 pause in sospeso).

```powershell
# Mostra i trigger attivi e le sessioni attualmente in pausa
fiddler-classic-cli breakpoints status

# Elenca i trigger di breakpoint attivi
fiddler-classic-cli breakpoints arms

# Attiva un breakpoint di richiesta o risposta
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# Rimuove un trigger attivo senza riprendere le sessioni già in pausa
fiddler-classic-cli breakpoints disarm <arm-id>

# Elenca i breakpoint attualmente in pausa
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# Attende un nuovo breakpoint in pausa dopo un cursore di sequenza
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# Mostra metadati ed header di un breakpoint in pausa
fiddler-classic-cli breakpoints show <breakpoint-id>

# Modifica una richiesta o risposta in pausa prima di riprendere
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# Riprende una sessione in pausa
fiddler-classic-cli breakpoints resume <breakpoint-id>

# Interrompe una sessione in pausa
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

Esempi:

```powershell
# Attiva un breakpoint di richiesta singolo per chiamate POST
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Attende fino a 30 secondi una richiesta corrispondente in pausa
fiddler-classic-cli breakpoints wait --timeout 30

# Ispeziona la richiesta in pausa
fiddler-classic-cli breakpoints show bp-1

# Inserisce un header e rimuove If-None-Match
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# Riprende la richiesta modificata
fiddler-classic-cli breakpoints resume bp-1

# Attiva un breakpoint di risposta su HTTP 500
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# Attende la risposta 500 in pausa
fiddler-classic-cli breakpoints wait --timeout 30

# Sostituisce codice di stato e corpo della risposta
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# Riprende la risposta modificata
fiddler-classic-cli breakpoints resume bp-2
```

## Daemon

Controlla il daemon in background che inoltra le richieste e ospita il servizio HTTP gestito (arresto automatico predefinito `never`; `idle` accetta da `1` a `10080` minuti).

```powershell
# Avvia il daemon in background se non è in esecuzione
fiddler-classic-cli daemon start

# Mostra stato del processo, della pipe e del criterio di arresto del daemon
fiddler-classic-cli daemon status

# Ferma il daemon in background e il suo listener MCP HTTP
fiddler-classic-cli daemon stop

# Configura il criterio di arresto automatico per inattività
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

Avvia server MCP in primo piano su stdio o HTTP loopback (gli strumenti per corpi e WebSocket restituiscono al massimo 64 KiB per chiamata).

Server stdio in primo piano:

```powershell
fiddler-classic-cli mcp stdio
```

Server HTTP loopback in primo piano e gestione del token:

```powershell
# Avvia il server MCP HTTP loopback in primo piano
fiddler-classic-cli mcp http [--port 8877]

# Stampa il token bearer HTTP predefinito
fiddler-classic-cli config token show

# Genera e salva un nuovo token bearer HTTP predefinito
fiddler-classic-cli config token rotate
```

Gruppi di strumenti MCP (36 strumenti in totale):

- Ispezione: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Azioni: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Breakpoint: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

## HTTP gestito

Gestisce il listener MCP HTTP controllato dal daemon, i client e le connessioni (disabilitato e solo loopback per impostazione predefinita, `--authentication non-loopback`, rifiuta sempre gli header `Origin` dei browser).

```powershell
# Mostra lo stato salvato e attivo del listener HTTP gestito
fiddler-classic-cli mcp service status

# Configura modalità di ascolto, indirizzi, porta, avvio e autenticazione
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# Abilita e avvia il listener HTTP gestito
fiddler-classic-cli mcp service enable [--yes]

# Disabilita e ferma il listener HTTP gestito
fiddler-classic-cli mcp service disable [--yes]

# Elenca i client con nome autorizzati senza stampare i token
fiddler-classic-cli mcp clients list

# Autorizza un client con nome e stampa il suo token bearer una sola volta
fiddler-classic-cli mcp clients authorize --name "Local agent"

# Revoca un client con nome e disconnette le sue connessioni attive
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# Elenca le connessioni HTTP gestite attive
fiddler-classic-cli mcp connections list

# Disconnette una connessione HTTP gestita attiva
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

Esempio:

```powershell
# Richiede token bearer anche su loopback e avvia automaticamente
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# Avvia il listener HTTP gestito
fiddler-classic-cli mcp service enable

# Autorizza un client con nome per l'automazione
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## Esempi script

Combina `--json` con le pipeline di PowerShell per automatizzare ispezione delle sessioni e breakpoint.

Ispeziona l'ultima sessione in errore:

```powershell
# Recupera la sessione in errore più recente come JSON
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # Stampa header e metadati della sessione fallita
    fiddler-classic-cli sessions show $id
    # Salva il corpo grezzo della risposta per l'analisi
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

Riscrive dinamicamente una richiesta in pausa:

```powershell
# Attiva un breakpoint di richiesta singolo
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# Attende la prossima richiesta in pausa e legge il suo ID breakpoint
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # Aggiunge un header di tracciamento alla richiesta in pausa
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # Riprende la richiesta modificata
    fiddler-classic-cli breakpoints resume $id
}
```

## Codici di uscita

Codici di uscita del processo restituiti da tutti i comandi:

| Codice | Significato |
| --- | --- |
| `0` | Operazione riuscita o output della guida. |
| `1` | Errore interno imprevisto. |
| `2` | Argomenti non validi, richiesta non valida o versione del protocollo incompatibile. |
| `3` | Fiddler Classic non è installato. |
| `4` | Fiddler Classic, bridge o daemon non disponibile. |
| `5` | Operazione rifiutata, elemento non trovato, conflitto o conferma mancante. |
| `6` | Operazione scaduta per timeout. |
