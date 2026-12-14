# Contribuire a Fiddler Classic CLI

[English](../../CONTRIBUTING.md) | [简体中文](../zh-Hans/CONTRIBUTING.md) | [繁體中文](../zh-Hant/CONTRIBUTING.md) | [日本語](../ja/CONTRIBUTING.md) | [한국어](../ko/CONTRIBUTING.md) | [Deutsch](../de/CONTRIBUTING.md) | [Français](../fr/CONTRIBUTING.md) | [Español](../es/CONTRIBUTING.md) | [Português (Brasil)](../pt-BR/CONTRIBUTING.md) | [Русский](../ru/CONTRIBUTING.md) | **Italiano** | [Polski](../pl/CONTRIBUTING.md) | [Türkçe](../tr/CONTRIBUTING.md) | [Čeština](../cs/CONTRIBUTING.md)

Grazie per il tuo interesse a contribuire. Prima di aprire una pull request, consulta le regole di ingegneria del repository in [AGENTS.md](../../AGENTS.md) e l'indice della documentazione in [docs/README.md](../README.md).

## Ambito

- Supporta solo **Windows x64** e **Fiddler Classic 5.x / 6.x**.
- Mantiene Fiddler Classic come motore di cattura senza avviare Fiddler automaticamente (salvo `app open` / `app restart` espliciti con `-noattach`), senza installare servizi/MSI e senza generare o rendere attendibili certificati.
- Non ridistribuisce mai `Fiddler.exe` né altri binari Telerik.

## Compilazione e test

Usa .NET SDK fissato in `global.json` e un riferimento locale di compilazione di Fiddler Classic (`%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe` per impostazione predefinita, oppure passa `-p:FiddlerInstallDir="C:\path\to\Fiddler"`):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

I test di integrazione live con Fiddler sono opzionali e preservano o ripristinano lo stato di Fiddler; consulta [AGENTS.md](../../AGENTS.md#build-verification-and-hygiene) per le variabili d'ambiente `FIDDLER_CLASSIC_*_INTEGRATION`.

## Documentazione e sicurezza

- Mantieni allineati la documentazione (file inglesi nella root e `docs/<locale>/`) e i cataloghi di localizzazione (`locales/<locale>/`) in tutte le 14 lingue supportate (`en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) quando cambiano il comportamento pubblico o le stringhe rivolte all'utente.
- Non eseguire mai commit di segreti, token locali, traffico catturato, esportazioni `.saz`/`.farx`/`.har` o output di `artifacts/`.
- Segnala i problemi di sicurezza privatamente come descritto in [SECURITY.md](./SECURITY.md).
