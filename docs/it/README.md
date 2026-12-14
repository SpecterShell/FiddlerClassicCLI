# Fiddler Classic CLI

[English](../../README.md) | [简体中文](../zh-Hans/README.md) | [繁體中文](../zh-Hant/README.md) | [日本語](../ja/README.md) | [한국어](../ko/README.md) | [Deutsch](../de/README.md) | [Français](../fr/README.md) | [Español](../es/README.md) | [Português (Brasil)](../pt-BR/README.md) | [Русский](../ru/README.md) | **Italiano** | [Polski](../pl/README.md) | [Türkçe](../tr/README.md) | [Čeština](../cs/README.md)

Interfaccia a riga di comando e server MCP per Fiddler Classic 5.x e 6.x su Windows. Ispeziona il traffico catturato, riesegui richieste, modifica regole di AutoResponder e controlla i breakpoint da script o agenti AI.

Non affiliato a Progress Telerik. Fiddler Classic resta il motore di cattura.

![Fiddler Classic con Fiddler Classic CLI che elenca e ispeziona una sessione catturata](../images/cli-sessions-preview.webp)

## Requisiti

- Windows x64
- Fiddler Classic 5.x o 6.x

## Installazione

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Scarica `fiddler-classic-cli.exe` dall'ultima release GitHub, verifica il digest SHA-256, lo installa in `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`, aggiorna il `PATH` utente, installa l'estensione Fiddler e installa la skill agente quando `pnpx`, `pnpm`, `npx` o `corepack` è disponibile (usa `-SkipSkills` per saltarla). Esamina [install.ps1](../../scripts/install.ps1) prima di eseguirlo.

Riavvia Fiddler Classic dopo l'installazione. Al primo avvio, Fiddler potrebbe chiederti di confermare due file di estensione non verificati (`FiddlerClassicCLI.Bridge.dll` e `FiddlerClassicCLI.Protocol.dll`). Consentili, poi verifica la connessione:

```powershell
# Controlla installazione Fiddler, file dell'estensione e connessione locale
fiddler-classic-cli doctor

# Mostra lo stato di cattura di Fiddler e il conteggio delle sessioni
fiddler-classic-cli status
```

Consulta [installazione](./installation.md) per installazioni offline, percorsi personalizzati e verifica con `gh attestation verify`.

## Avvio rapido

Cattura e ispeziona il traffico:

```powershell
# Avvia Fiddler Classic senza collegare il proxy di sistema
fiddler-classic-cli app open

# Collega Fiddler Classic al proxy di sistema di Windows
fiddler-classic-cli capture start

# Elenca le sessioni catturate per un host
fiddler-classic-cli sessions list --host example.test

# Mostra metadati ed header ordinati della sessione 1
fiddler-classic-cli sessions show 1

# Salva su disco il corpo grezzo della risposta della sessione 1
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# Scollega Fiddler Classic dal proxy di sistema di Windows
fiddler-classic-cli capture stop
```

Filtra le chiamate fallite e osserva il nuovo traffico:

```powershell
# Elenca fino a 20 sessioni interrotte o HTTP 400+ per un host
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# Riepiloga conteggi, dimensioni e tempi delle sessioni senza leggere i corpi
fiddler-classic-cli sessions list --host api.example.test --summary

# Mostra in streaming le prossime 5 sessioni POST completate in JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

Riesegui, confronta ed esporta sessioni:

```powershell
# Riesegui la sessione 42 senza header condizionali e attendi il completamento
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Confronta metadati, header, tempi e hash dei corpi di due sessioni
fiddler-classic-cli sessions diff 41 42

# Esporta la sessione 42 come comando cURL
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# Esporta le sessioni corrispondenti come archivio HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

Simula un endpoint con AutoResponder:

```powershell
# Aggiunge una regola che restituisce HTTP 200 per un URL esatto
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Stub locale"

# Abilita AutoResponder lasciando passare le richieste senza corrispondenza
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

Metti in pausa e modifica una richiesta live con un breakpoint:

```powershell
# Attiva un breakpoint di richiesta singolo con attesa fino a 60 secondi
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Attende fino a 30 secondi una richiesta corrispondente in pausa
fiddler-classic-cli breakpoints wait --timeout 30

# Aggiunge un header e sostituisce il corpo del breakpoint in pausa bp-1
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# Riprende il breakpoint in pausa bp-1
fiddler-classic-cli breakpoints resume bp-1
```

Altri esempi sono nel [riferimento CLI](./cli.md).

## Comandi

Esegui `fiddler-classic-cli` o qualsiasi sottocomando senza argomenti per stampare la guida. Aggiungi `--json` per output macchina, oppure `--locale system|en|zh-Hans|zh-Hant|ja|ko|de|fr|es|pt-BR|ru|it|pl|tr|cs` per cambiare lingua per una singola chiamata.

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

Comportamenti principali:

- `sessions list` restituisce 100 sessioni per impostazione predefinita (max 1.000) e `--summary` aggrega conteggi, dimensioni e tempi senza leggere header o corpi.
- `sessions show` stampa metadati ed header nell'ordine originale senza leggere i corpi.
- `sessions body` e `sessions websocket ... get` trasmettono byte grezzi; `--output -` scrive solo i byte del payload su stdout.
- `sessions export` esporta in `curl`, `raw-http` o `har`.
- `app open` avvia Fiddler con `-noattach`; `app close` e `app restart` richiedono una chiusura normale della finestra dopo conferma.
- I comandi distruttivi richiedono conferma (`--yes` in modalità non interattiva).

Consulta il [riferimento CLI](./cli.md) per flag, filtri e codici di uscita.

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

Avvia un server loopback in primo piano (richiede sempre un token bearer da `config token show`):

```powershell
fiddler-classic-cli mcp http
```

Oppure usa il listener persistente gestito dal daemon (disabilitato e solo loopback per impostazione predefinita):

```powershell
# Configura il listener MCP HTTP gestito sulla porta loopback 8877
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# Avvia il listener MCP HTTP gestito
fiddler-classic-cli mcp service enable

# Crea una credenziale client con nome e stampa il token bearer una sola volta
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### Strumenti

- Ispezione: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Azioni: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Breakpoint: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

Gli strumenti per i payload restituiscono blocchi da 64 KiB separatamente dai metadati.

## Pannello Fiddler

L'estensione aggiunge una scheda `Fiddler Classic CLI` dentro Fiddler Classic (`Tools -> Fiddler Classic CLI`) per gestire il listener MCP HTTP persistente, i client autorizzati, le connessioni attive, le named pipe, la lingua e il criterio di arresto del daemon.

![Scheda MCP nel pannello Fiddler Classic CLI](../images/gui-mcp-tab.webp)

![Scheda Impostazioni nel pannello Fiddler Classic CLI](../images/gui-settings-tab.webp)

Consulta la [guida al pannello Fiddler](./gui.md) per tutti i controlli delle schede `MCP`, `Named pipe` e `Impostazioni`.

## Skill

Una Agent Skill è disponibile in [skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md). `install.ps1` la installa automaticamente se `pnpx`, `pnpm`, `npx` o `corepack` è in `PATH` (saltala con `-SkipSkills`), oppure puoi installarla direttamente:

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## Sicurezza

Il traffico catturato non viene mai oscurato né modificato, quindi l'output può contenere password, cookie e token. Tratta stdout, esportazioni e file SAZ come dati sensibili.

- IPC locale e token salvati sono limitati all'utente Windows corrente.
- Le associazioni MCP HTTP remote e l'autenticazione anonima `none` richiedono conferma esplicita.
- `capture start|stop` attiva o disattiva solo il proxy di sistema di Windows e non installa né rende attendibili certificati.

Consulta [SECURITY.md](./SECURITY.md) per la policy di sicurezza, [PRIVACY.md](./PRIVACY.md) per i dettagli sulla privacy e [CONTRIBUTING.md](./CONTRIBUTING.md) per contribuire.

## Documentazione

- [Installazione](./installation.md)
- [Pannello Fiddler](./gui.md)
- [Riferimento CLI](./cli.md)
- [Tipi di funzionalità](./feature-types.md)

## Compilazione

Richiede .NET 10 SDK e un'installazione locale di Fiddler Classic (usa `-p:FiddlerInstallDir="C:\path\to\Fiddler"` se installato fuori dal percorso predefinito):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Installa la build locale con `./scripts/install-local.ps1`.

## Licenza

Copyright 2026 SpecterShell. [Apache License 2.0](../../LICENSE).
