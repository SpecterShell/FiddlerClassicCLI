# Contributing to Fiddler Classic CLI

**English** | [简体中文](docs/zh-Hans/CONTRIBUTING.md) | [繁體中文](docs/zh-Hant/CONTRIBUTING.md) | [日本語](docs/ja/CONTRIBUTING.md) | [한국어](docs/ko/CONTRIBUTING.md) | [Deutsch](docs/de/CONTRIBUTING.md) | [Français](docs/fr/CONTRIBUTING.md) | [Español](docs/es/CONTRIBUTING.md) | [Português (Brasil)](docs/pt-BR/CONTRIBUTING.md) | [Русский](docs/ru/CONTRIBUTING.md) | [Italiano](docs/it/CONTRIBUTING.md) | [Polski](docs/pl/CONTRIBUTING.md) | [Türkçe](docs/tr/CONTRIBUTING.md) | [Čeština](docs/cs/CONTRIBUTING.md)

Thank you for your interest in contributing. Before opening a pull request, please review the repository engineering rules in [AGENTS.md](AGENTS.md) and the documentation index in [docs/README.md](docs/README.md).

## Project scope

- Targets **Windows x64** and **Fiddler Classic 5.x / 6.x** only.
- Keeps Fiddler Classic as the capture engine without auto-launching Fiddler (outside explicit `app open` / `app restart` with `-noattach`), installing services/MSIs, or generating/trusting certificates.
- Never redistributes `Fiddler.exe` or other Telerik binaries.

## Building and testing

Use the .NET SDK pinned in `global.json` and a local Fiddler Classic compile reference (`%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe` by default, or pass `-p:FiddlerInstallDir="C:\path\to\Fiddler"`):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

Live Fiddler integration tests are opt-in and preserve/restore Fiddler state; see [AGENTS.md](AGENTS.md#build-verification-and-hygiene) for the `FIDDLER_CLASSIC_*_INTEGRATION` environment variables.

## Documentation, localization, and security

- Keep English root docs (`README.md`, `CONTRIBUTING.md`, `PRIVACY.md`, `SECURITY.md`), localized docs (`docs/<locale>/`), and localization catalogs (`locales/<locale>/`) aligned across all 14 supported locales (`en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) when public behavior or user-facing strings change.
- Never commit secrets, local tokens, captured traffic, `.saz`/`.farx`/`.har` exports, or `artifacts/` outputs.
- Report security issues privately as described in [SECURITY.md](SECURITY.md).
