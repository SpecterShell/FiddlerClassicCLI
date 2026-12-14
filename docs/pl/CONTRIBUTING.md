# Współtworzenie Fiddler Classic CLI

[English](../../CONTRIBUTING.md) | [简体中文](../zh-Hans/CONTRIBUTING.md) | [繁體中文](../zh-Hant/CONTRIBUTING.md) | [日本語](../ja/CONTRIBUTING.md) | [한국어](../ko/CONTRIBUTING.md) | [Deutsch](../de/CONTRIBUTING.md) | [Français](../fr/CONTRIBUTING.md) | [Español](../es/CONTRIBUTING.md) | [Português (Brasil)](../pt-BR/CONTRIBUTING.md) | [Русский](../ru/CONTRIBUTING.md) | [Italiano](../it/CONTRIBUTING.md) | **Polski** | [Türkçe](../tr/CONTRIBUTING.md) | [Čeština](../cs/CONTRIBUTING.md)

Dziękujemy za zainteresowanie współtworzeniem projektu. Przed otwarciem pull requesta zapoznaj się z zasadami inżynierskimi w [AGENTS.md](../../AGENTS.md) oraz spisem dokumentacji w [docs/README.md](../README.md).

## Zakres projektu

- Obsługuje wyłącznie **Windows x64** oraz **Fiddler Classic 5.x / 6.x**.
- Zachowuje Fiddler Classic jako silnik przechwytywania bez automatycznego uruchamiania Fiddler (poza jawnymi poleceniami `app open` / `app restart` z `-noattach`), bez instalowania usług/MSI oraz bez generowania i dodawania zaufanych certyfikatów.
- Nigdy nie redystrybuuje `Fiddler.exe` ani innych plików binarnych Telerik.

## Kompilacja i testy

Użyj zestawu .NET SDK wskazanego w `global.json` oraz lokalnej referencji kompilacji Fiddler Classic (domyślnie `%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe` lub przekaż `-p:FiddlerInstallDir="C:\path\to\Fiddler"`):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

Testy integracyjne na żywo z Fiddler są opcjonalne i zachowują lub przywracają stan Fiddler; zobacz [AGENTS.md](../../AGENTS.md#build-verification-and-hygiene), aby poznać zmienne środowiskowe `FIDDLER_CLASSIC_*_INTEGRATION`.

## Dokumentacja i bezpieczeństwo

- Utrzymuj zgodność dokumentacji (angielskie pliki w katalogu głównym oraz `docs/<locale>/`) i katalogów lokalizacji (`locales/<locale>/`) we wszystkich 14 obsługiwanych językach (`en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), gdy zmienia się zachowanie publiczne lub komunikaty dla użytkownika.
- Nigdy nie commituj sekretów, lokalnych tokenów, przechwyconego ruchu, eksportów `.saz`/`.farx`/`.har` ani plików z `artifacts/`.
- Zgłaszaj problemy bezpieczeństwa prywatnie zgodnie z opisem w [SECURITY.md](./SECURITY.md).
