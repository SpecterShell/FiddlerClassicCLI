# Contribuer à Fiddler Classic CLI

[English](../../CONTRIBUTING.md) | [简体中文](../zh-Hans/CONTRIBUTING.md) | [繁體中文](../zh-Hant/CONTRIBUTING.md) | [日本語](../ja/CONTRIBUTING.md) | [한국어](../ko/CONTRIBUTING.md) | [Deutsch](../de/CONTRIBUTING.md) | **Français** | [Español](../es/CONTRIBUTING.md) | [Português (Brasil)](../pt-BR/CONTRIBUTING.md) | [Русский](../ru/CONTRIBUTING.md) | [Italiano](../it/CONTRIBUTING.md) | [Polski](../pl/CONTRIBUTING.md) | [Türkçe](../tr/CONTRIBUTING.md) | [Čeština](../cs/CONTRIBUTING.md)

Merci de votre intérêt pour contribuer. Avant d'ouvrir une pull request, consultez les règles d'ingénierie du dépôt dans [AGENTS.md](../../AGENTS.md) et l'index de la documentation dans [docs/README.md](../README.md).

## Périmètre du projet

- Cible uniquement **Windows x64** et **Fiddler Classic 5.x / 6.x**.
- Conserve Fiddler Classic comme moteur de capture sans lancer Fiddler automatiquement (hors `app open` / `app restart` explicites avec `-noattach`), sans installer de services ou MSI, et sans générer ni approuver de certificats.
- Ne redistribue jamais `Fiddler.exe` ni d'autres binaires Telerik.

## Compilation et tests

Utilisez le SDK .NET fixé dans `global.json` et une référence locale de compilation Fiddler Classic (`%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe` par défaut, ou passez `-p:FiddlerInstallDir="C:\path\to\Fiddler"`) :

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

Les tests d'intégration en direct avec Fiddler sont facultatifs et préservent ou restaurent l'état de Fiddler ; consultez [AGENTS.md](../../AGENTS.md#build-verification-and-hygiene) pour les variables d'environnement `FIDDLER_CLASSIC_*_INTEGRATION`.

## Documentation, localisation et sécurité

- Gardez la documentation (`README.md`, `CONTRIBUTING.md`, `PRIVACY.md`, `SECURITY.md`, `docs/<locale>/`) et les catalogues de localisation (`locales/<locale>/`) alignés sur les 14 langues prises en charge (`en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) lors de tout changement de comportement public ou de texte affiché.
- Ne commitez jamais de secrets, jetons locaux, trafic capturé, exports `.saz`/`.farx`/`.har` ou sorties `artifacts/`.
- Signalez les problèmes de sécurité en privé selon la procédure décrite dans [SECURITY.md](./SECURITY.md).
