# Přispívání do Fiddler Classic CLI

[English](../../CONTRIBUTING.md) | [简体中文](../zh-Hans/CONTRIBUTING.md) | [繁體中文](../zh-Hant/CONTRIBUTING.md) | [日本語](../ja/CONTRIBUTING.md) | [한국어](../ko/CONTRIBUTING.md) | [Deutsch](../de/CONTRIBUTING.md) | [Français](../fr/CONTRIBUTING.md) | [Español](../es/CONTRIBUTING.md) | [Português (Brasil)](../pt-BR/CONTRIBUTING.md) | [Русский](../ru/CONTRIBUTING.md) | [Italiano](../it/CONTRIBUTING.md) | [Polski](../pl/CONTRIBUTING.md) | [Türkçe](../tr/CONTRIBUTING.md) | **Čeština**

Děkujeme za váš zájem přispět. Před otevřením pull requestu si prosím přečtěte inženýrská pravidla repozitáře v [AGENTS.md](../../AGENTS.md) a přehled dokumentace v [docs/README.md](../README.md).

## Rozsah projektu

- Cílí výhradně na **Windows x64** a **Fiddler Classic 5.x / 6.x**.
- Ponechává Fiddler Classic jako zachytávací jádro bez automatického spouštění Fiddleru (mimo výslovné příkazy `app open` / `app restart` s `-noattach`), instalace služeb nebo MSI či generování a důvěřování certifikátům.
- Nikdy nedistribuuje `Fiddler.exe` ani jiné binární soubory společnosti Telerik.

## Sestavení a testování

Použijte .NET SDK určené v `global.json` a místní referenci Fiddler Classic pro překlad (ve výchozím nastavení `%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe`, nebo předejte `-p:FiddlerInstallDir="C:\path\to\Fiddler"`):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

Živé integrační testy Fiddleru jsou volitelné a zachovávají a obnovují stav Fiddleru; proměnné prostředí `FIDDLER_CLASSIC_*_INTEGRATION` najdete v [AGENTS.md](../../AGENTS.md#build-verification-and-hygiene).

## Dokumentace, lokalizace a zabezpečení

- Při změně veřejného chování nebo textů pro uživatele udržujte dokumentaci (anglické soubory v kořeni a `docs/<locale>/`) a lokalizační katalogy (`locales/<locale>/`) sladěné napříč všemi 14 podporovanými jazyky (`en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`).
- Nikdy necommitujte tajné údaje, místní tokeny, zachycený provoz, exporty `.saz`/`.farx`/`.har` ani výstupy v `artifacts/`.
- Bezpečnostní chyby hlaste soukromě podle pokynů v [SECURITY.md](./SECURITY.md).
