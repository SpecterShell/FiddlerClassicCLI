# Policy sicurezza

[English](../../SECURITY.md) | [简体中文](../zh-Hans/SECURITY.md) | [繁體中文](../zh-Hant/SECURITY.md) | [日本語](../ja/SECURITY.md) | [한국어](../ko/SECURITY.md) | [Deutsch](../de/SECURITY.md) | [Français](../fr/SECURITY.md) | [Español](../es/SECURITY.md) | [Português (Brasil)](../pt-BR/SECURITY.md) | [Русский](../ru/SECURITY.md) | **Italiano** | [Polski](../pl/SECURITY.md) | [Türkçe](../tr/SECURITY.md) | [Čeština](../cs/SECURITY.md)

## Segnalazioni

Segnala i problemi di sicurezza in privato tramite [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new).

Non aprire issue pubbliche per sospette vulnerabilità e non allegare mai traffico reale catturato, token, cookie o file SAZ/FARX. Includi una riproduzione minima con dati sintetici.

## Ambito

Le correzioni di sicurezza riguardano l'ultima release di Fiddler Classic CLI su Windows x64 con Fiddler Classic 5.x e 6.x.

Fiddler Classic, la sua estensione, la CLI e il daemon in background girano con i privilegi dell'utente Windows corrente. I canali IPC locali, la configurazione salvata e i token memorizzati sono limitati a tale utente, e i token dei client con nome sono archiviati solo come hash SHA-256. Un altro processo eseguito dallo stesso utente Windows può accedere agli stessi file ed endpoint locali; questo progetto non isola malware in esecuzione come lo stesso utente.

## Dati catturati

Le sessioni Fiddler contengono spesso password, cookie, chiavi API e dati personali. Fiddler Classic CLI restituisce header, corpi e frame WebSocket catturati così come sono, senza oscurarli né modificarli.

- Tratta output del terminale, trascrizioni MCP, esportazioni (`curl`, `raw-http`, `har`) e file SAZ/FARX come dati sensibili.
- `sessions list --summary` omette header e corpi, ma include comunque nomi host e conteggi.
- `doctor --output` scrive un report di soli metadati (versioni, funzionalità, stato del listener e messaggi di errore fissi) senza traffico, token, nomi client, IP LAN o percorsi locali. Esaminalo prima di condividerlo.

## MCP HTTP

Esistono due listener HTTP:

- `mcp http` (in primo piano): sempre solo loopback e richiede sempre un token bearer.
- `mcp service` (gestito dal daemon): disabilitato e solo loopback per impostazione predefinita, con `--authentication non-loopback`.

Modalità di autenticazione per `mcp service`:

| Modalità | Comportamento |
| --- | --- |
| `required` | Ogni richiesta deve includere un token bearer valido. |
| `non-loopback` | Predefinita. Salta il controllo del token solo quando entrambi gli IP socket locale e remoto sono loopback. |
| `none` | Salta il controllo del token per tutti i client raggiungibili. Richiede conferma. |

Regole principali:

- Gli header `Host`, `Forwarded` e `X-Forwarded-For` non concedono mai l'esenzione `non-loopback`; le richieste verso un IP LAN richiedono un token anche dalla stessa macchina.
- Con `non-loopback` o `none`, altri account Windows sulla stessa macchina e reverse proxy locali connessi via loopback possono raggiungere il listener con pieno accesso MCP. Usa `required` su macchine condivise o dietro relay locali.
- Le associazioni remote (`all` o indirizzi `selected` non loopback) usano HTTP in chiaro e richiedono conferma esplicita. Chiunque si trovi sul percorso di rete può leggere il traffico e riutilizzare i token bearer.
- Entrambi i listener HTTP rifiutano ogni richiesta con header browser `Origin` (HTTP 403), anche con credenziali valide. Le richieste anonime richiedono inoltre un header `Host` corrispondente all'indirizzo e alla porta del socket ricevente (o `localhost` su loopback) per bloccare il DNS rebinding.
- Ferma `mcp service` prima di modificare modalità di ascolto, porta o autenticazione. La revoca di un token client rifiuta subito le nuove richieste e disconnette le connessioni HTTP gestite attive di quel client.
- I metadati del client (`clientInfo` e capability) non sono attendibili e non concedono mai autorizzazioni.

## Accesso locale

- `capture start` e `capture stop` collegano o scollegano Fiddler Classic solo come proxy di sistema di Windows. Fermare la cattura non blocca i client instradati direttamente alla porta proxy di Fiddler.
- Questo progetto non genera, installa o rende attendibili certificati TLS, né modifica regole di Windows Firewall o rotte di rete. La decrittazione HTTPS si configura esclusivamente in Fiddler Classic.
- `scripts/install.ps1` verifica il digest SHA-256 della risorsa GitHub prima di eseguire `fiddler-classic-cli.exe` (e richiede una voce `SHA256SUMS` corrispondente per le installazioni da ZIP locale). Salvo `-SkipSkills`, richiama il primo runner disponibile tra `pnpx`, `pnpm`, `npx` o `corepack` in `PATH` per installare la skill agente. Esegui solo release e script da fonti attendibili.

## Modifiche traffico

- Le regole di AutoResponder vengono passate direttamente a Fiddler Classic. Le azioni native possono reindirizzare, ritardare, scartare, sintetizzare risposte o leggere file accessibili all'utente Windows corrente. Esamina le regole proposte da un agente prima di abilitarle.
- I breakpoint mettono in pausa e modificano richieste o risposte live prima dell'inoltro. I trigger gestiti sono singoli per impostazione predefinita e rilasciano il traffico in pausa dopo un timeout di attesa limitato; le pause manuali impostate in Fiddler non hanno timeout del bridge.
- Le operazioni distruttive (`app close|restart`, cancellazione sessioni o regole, eliminazione regole, sovrascrittura SAZ/FARX/esportazioni, interruzione breakpoint, revoca token, disconnessione client e abilitazione HTTP remoto o non autenticato) richiedono conferma esplicita (`--yes` nella CLI o il parametro di conferma in MCP).
- `app close` e `app restart` verificano la proprietà del processo per l'utente corrente, richiedono una chiusura normale della finestra e non terminano mai forzatamente Fiddler né chiudono finestre native.
- `daemon stop` e l'arresto automatico per inattività non revocano i token né disabilitano i criteri salvati di avvio HTTP; disabilita il servizio gestito o revoca le credenziali per terminare l'accesso.
