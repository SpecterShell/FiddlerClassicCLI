# Installazione

[English](../en/installation.md) | [简体中文](../zh-Hans/installation.md) | [繁體中文](../zh-Hant/installation.md) | [日本語](../ja/installation.md) | [한국어](../ko/installation.md) | [Deutsch](../de/installation.md) | [Français](../fr/installation.md) | [Español](../es/installation.md) | [Português (Brasil)](../pt-BR/installation.md) | [Русский](../ru/installation.md) | **Italiano** | [Polski](../pl/installation.md) | [Türkçe](../tr/installation.md) | [Čeština](../cs/installation.md)

Torna a [README](./README.md) | [Pannello Fiddler](./gui.md) | [Riferimento CLI](./cli.md) | [Tipi di funzionalità](./feature-types.md)

## Requisiti

- Windows x64
- Fiddler Classic 5.x o 6.x
- Windows PowerShell 5.1 o PowerShell 7+ (per lo script di installazione)

## Installazione

Scarica ed esegui [install.ps1](../../scripts/install.ps1):

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Per esaminare lo script prima di eseguirlo:

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

L'installer:

1. Scarica `fiddler-classic-cli.exe` dall'ultima release GitHub e verifica il digest SHA-256.
2. Lo salva in `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`.
3. Aggiunge la directory al `PATH` utente.
4. Copia i due assembly dell'estensione Fiddler (`FiddlerClassicCLI.Bridge.dll` e `FiddlerClassicCLI.Protocol.dll`) in `%USERPROFILE%\Documents\Fiddler2\Scripts`.
5. Installa la skill agente `fiddler-classic-cli` tramite il primo runner disponibile in `PATH` (`pnpx`, `pnpm`, `npx` o `corepack`). Se nessuno è installato, salta questo passaggio con una nota. In un terminale interattivo esegue la CLI `skills` in modo interattivo; con `-Json` o I/O reindirizzato passa `--global --yes`.

Non avvia Fiddler Classic, non installa servizi Windows e non modifica certificati.

Riavvia Fiddler Classic dopo l'installazione. Al primo avvio, Fiddler potrebbe chiedere di consentire due file di estensione non verificati (`FiddlerClassicCLI.Bridge.dll` e `FiddlerClassicCLI.Protocol.dll`). Confermali, poi verifica l'installazione:

```powershell
# Verifica installazione, estensione e connessione locale
fiddler-classic-cli doctor

# Mostra lo stato del proxy e delle sessioni
fiddler-classic-cli status
```

## Opzioni

Passa parametri a `install.ps1` per specificare una versione, una directory o un output per script:

| Parametro | Predefinito | Descrizione |
| --- | --- | --- |
| `-Version` | `latest` | Tag di release da scaricare (ad esempio `v0.1.0`). |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | Directory di installazione di destinazione. |
| `-PackagePath` | nessuno | File locale `fiddler-classic-cli.exe`, directory di pubblicazione o ZIP di release con `SHA256SUMS` adiacente. |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | Repository GitHub `owner/name` da cui scaricare. |
| `-NoPathUpdate` | disattivo | Salta l'aggiornamento del `PATH` utente e di sessione. |
| `-SkipBridge` | disattivo | Installa solo la CLI senza distribuire l'estensione Fiddler. |
| `-SkipSkills` | disattivo | Salta l'installazione della skill agente tramite `pnpx`, `pnpm`, `npx` o `corepack`. |
| `-Json` | disattivo | Scrive una singola ricevuta JSON su stdout. |
| `-Locale` | `system` | Lingua di output dell'installazione (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` o `cs`). |

## Verifica

Verifica un eseguibile scaricato rispetto alle attestazioni di provenienza della build GitHub con GitHub CLI:

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

Ogni release include anche un file `SHA256SUMS` per il controllo offline dei checksum.

## Installazione offline

Metti lo ZIP della release e il relativo file `SHA256SUMS` nella stessa directory, poi passa lo ZIP a `-PackagePath`:

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

Puoi anche puntare `-PackagePath` direttamente a un `fiddler-classic-cli.exe` attendibile o a una directory di build locale.

## Aggiornamento

Esegui di nuovo `install.ps1` per sostituire l'eseguibile e aggiornare l'estensione Fiddler. Se Fiddler Classic è in esecuzione, ferma il daemon (`fiddler-classic-cli daemon stop`) e riavvia Fiddler dopo l'aggiornamento per caricare i nuovi file dell'estensione.

## Disinstallazione

1. Ferma il daemon in background se è in esecuzione:

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. Rimuovi l'estensione Fiddler:

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. Riavvia Fiddler Classic affinché l'estensione non sia più caricata.
4. Elimina `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` e rimuovilo dal `PATH` utente.
5. Elimina `%LOCALAPPDATA%\FiddlerClassicCLI` se vuoi rimuovere anche configurazione, token e preferenza di lingua salvati.

## Pannello Fiddler

Una volta caricata, l'estensione aggiunge una scheda `Fiddler Classic CLI` dentro Fiddler Classic con tre sotto-schede:

- `MCP`: configura e attiva il listener MCP HTTP persistente, gestisce i client autorizzati e ispeziona o disconnette le connessioni attive.
- `Named pipe`: controlla lo stato delle pipe del bridge e del daemon.
- `Impostazioni`: cambia lingua (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), configura avvio e autenticazione MCP e il criterio di arresto del daemon, visualizza le versioni installate e apre la documentazione.

Consulta la [guida al pannello Fiddler](gui.md) per schermate e descrizioni dettagliate dei controlli.

## Compilazione

Compilare dai sorgenti richiede .NET 10 SDK e un'installazione locale di Fiddler Classic. Se Fiddler è installato fuori dal percorso predefinito, passa `-p:FiddlerInstallDir="C:\path\to\Fiddler"`.

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Installa l'output di pubblicazione locale per l'utente corrente:

```powershell
./scripts/install-local.ps1
```
