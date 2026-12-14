# Informativa privacy

[English](../../PRIVACY.md) | [简体中文](../zh-Hans/PRIVACY.md) | [繁體中文](../zh-Hant/PRIVACY.md) | [日本語](../ja/PRIVACY.md) | [한국어](../ko/PRIVACY.md) | [Deutsch](../de/PRIVACY.md) | [Français](../fr/PRIVACY.md) | [Español](../es/PRIVACY.md) | [Português (Brasil)](../pt-BR/PRIVACY.md) | [Русский](../ru/PRIVACY.md) | **Italiano** | [Polski](../pl/PRIVACY.md) | [Türkçe](../tr/PRIVACY.md) | [Čeština](../cs/PRIVACY.md)

## Telemetria

Fiddler Classic CLI non raccoglie telemetria, statistiche, metriche di utilizzo o segnalazioni di arresto anomalo.

## Dati locali

Tutti i file scritti da Fiddler Classic CLI rimangono sul tuo computer sotto il profilo utente Windows corrente:

| Percorso | Contenuto |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | Impostazioni MCP HTTP, token bearer predefinito, hash SHA-256 dei token dei client con nome, criterio di arresto del daemon e preferenza di lingua salvata nel campo `Locale` (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` o `cs`). |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | Percorso e versione della CLI installata usati dal pannello Fiddler. |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | File `fiddler-classic-cli.exe` installato. |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | File `FiddlerClassicCLI.Bridge.dll` e `FiddlerClassicCLI.Protocol.dll` distribuiti. |

Esportazioni (`sessions export`, `sessions body`, `sessions websocket ... get`), archivi (`sessions save`), backup delle regole (`autoresponder rules save`) e report diagnostici (`doctor --output`) vengono scritti solo nei percorsi indicati esplicitamente.

## Traffico catturato

Le sessioni catturate restano in Fiddler Classic finché non le ispezioni, esporti o salvi.

- Fiddler Classic CLI non oscura né altera mai header, corpi, cookie, token o frame WebSocket catturati.
- Il daemon in background mantiene in memoria solo metadati minimi delle connessioni attive e non salva mai su disco URL, header, token o corpi catturati.
- Quando colleghi un client MCP (come un agente di programmazione AI), eventuali metadati di sessione, header o blocchi di payload restituiti dagli strumenti MCP vengono condivisi con quel client e con il fornitore o servizio del modello usato.

## Chiamate di rete

Fiddler Classic CLI non effettua richieste di rete in background di propria iniziativa. Le connessioni esterne avvengono solo nei seguenti casi:

- L'esecuzione di `scripts/install.ps1` scarica `fiddler-classic-cli.exe` (e i testi localizzati dell'installer quando eseguito autonomamente) da GitHub. A meno che non sia passato `-SkipSkills`, esegue anche `pnpx`, `pnpm`, `npx` o `corepack` per richiamare la CLI di terze parti `skills`, che contatta npm e GitHub secondo la propria informativa privacy.
- L'esecuzione di `request send` o `sessions replay` invia traffico tramite Fiddler Classic agli URL di destinazione scelti.
- L'abilitazione di associazioni remote per `mcp service` espone un listener HTTP sulle interfacce configurate.
- Fiddler Classic è un prodotto separato di Progress Telerik con la propria informativa privacy e i propri controlli degli aggiornamenti.

## Diagnostica

`doctor --output` scrive un file JSON di soli metadati contenente versioni, funzionalità, stato del listener e messaggi di errore fissi. Esclude traffico catturato, token, nomi client, indirizzi LAN, percorsi locali e testo grezzo delle eccezioni. Verifica il file prima di condividerlo pubblicamente.

## Rimozione dati

1. Ferma il daemon (`fiddler-classic-cli daemon stop`) e disinstalla l'estensione (`fiddler-classic-cli bridge uninstall --yes`).
2. Elimina `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` e `%LOCALAPPDATA%\FiddlerClassicCLI`.
3. Elimina eventuali file `.saz`, `.farx`, di esportazione o diagnostici che hai salvato.

## Contatti

Per domande su privacy o sicurezza, apri una [GitHub issue](https://github.com/SpecterShell/FiddlerClassicCLI/issues) oppure usa [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new) per segnalazioni riservate.
