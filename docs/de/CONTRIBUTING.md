# Mitwirken an Fiddler Classic CLI

[English](../../CONTRIBUTING.md) | [简体中文](../zh-Hans/CONTRIBUTING.md) | [繁體中文](../zh-Hant/CONTRIBUTING.md) | [日本語](../ja/CONTRIBUTING.md) | [한국어](../ko/CONTRIBUTING.md) | **Deutsch** | [Français](../fr/CONTRIBUTING.md) | [Español](../es/CONTRIBUTING.md) | [Português (Brasil)](../pt-BR/CONTRIBUTING.md) | [Русский](../ru/CONTRIBUTING.md) | [Italiano](../it/CONTRIBUTING.md) | [Polski](../pl/CONTRIBUTING.md) | [Türkçe](../tr/CONTRIBUTING.md) | [Čeština](../cs/CONTRIBUTING.md)

Vielen Dank für Ihr Interesse an Beiträgen. Lesen Sie vor dem Öffnen eines Pull Requests die Entwicklungsregeln in [AGENTS.md](../../AGENTS.md) und die Dokumentationsübersicht in [docs/README.md](../README.md).

## Projektumfang

- Unterstützt ausschließlich **Windows x64** und **Fiddler Classic 5.x / 6.x**.
- Belässt Fiddler Classic als Capture-Engine, ohne Fiddler automatisch zu starten (außer über explizites `app open` / `app restart` mit `-noattach`), Dienste oder MSIs zu installieren oder Zertifikate zu erzeugen bzw. als vertrauenswürdig einzustufen.
- Verteilt niemals `Fiddler.exe` oder andere Telerik-Binärdateien weiter.

## Build und Tests

Verwenden Sie das in `global.json` festgelegte .NET SDK sowie eine lokale Fiddler Classic-Referenz (`%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe` standardmäßig, oder über `-p:FiddlerInstallDir="C:\path\to\Fiddler"`):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

Live-Integrationstests mit Fiddler sind optional und stellen den Ausgangszustand wieder her; siehe [AGENTS.md](../../AGENTS.md#build-verification-and-hygiene) für die `FIDDLER_CLASSIC_*_INTEGRATION`-Umgebungsvariablen.

## Dokumentation, Lokalisierung und Sicherheit

- Halten Sie die Dokumentation (`README.md`, `CONTRIBUTING.md`, `PRIVACY.md`, `SECURITY.md`, `docs/<locale>/`) und Lokalisierungskataloge (`locales/<locale>/`) über alle 14 unterstützten Sprachen (`en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) synchron, sobald sich öffentliches Verhalten oder sichtbare Texte ändern.
- Committen Sie niemals Geheimnisse, lokale Token, aufgezeichneten Datenverkehr, `.saz`/`.farx`/`.har`-Exporte oder `artifacts/`-Ausgaben.
- Melden Sie Sicherheitsprobleme vertraulich wie in [SECURITY.md](./SECURITY.md) beschrieben.
