# Oznámení o soukromí

[English](../../PRIVACY.md) | [简体中文](../zh-Hans/PRIVACY.md) | [繁體中文](../zh-Hant/PRIVACY.md) | [日本語](../ja/PRIVACY.md) | [한국어](../ko/PRIVACY.md) | [Deutsch](../de/PRIVACY.md) | [Français](../fr/PRIVACY.md) | [Español](../es/PRIVACY.md) | [Português (Brasil)](../pt-BR/PRIVACY.md) | [Русский](../ru/PRIVACY.md) | [Italiano](../it/PRIVACY.md) | [Polski](../pl/PRIVACY.md) | [Türkçe](../tr/PRIVACY.md) | **Čeština**

## Telemetrie

Fiddler Classic CLI neshromažďuje žádnou telemetrii, analytiku, metriky používání ani hlášení o pádech.

## Místní data

Všechny soubory zapisované aplikací Fiddler Classic CLI zůstávají na vašem počítači v profilu aktuálního uživatele Windows:

| Cesta | Obsah |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | Nastavení MCP HTTP, výchozí přístupový token, otisky SHA-256 tokenů pojmenovaných klientů, zásada vypnutí démona a uložená jazyková předvolba (`Locale`: `system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` nebo `cs`). |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | Cesta a verze nainstalovaného CLI používaná panelem ve Fiddleru. |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | Nainstalovaný soubor `fiddler-classic-cli.exe`. |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | Nasazené knihovny `FiddlerClassicCLI.Bridge.dll` a `FiddlerClassicCLI.Protocol.dll`. |

Exporty (`sessions export`, `sessions body`, `sessions websocket ... get`), archivy (`sessions save`), zálohy pravidel (`autoresponder rules save`) a diagnostické zprávy (`doctor --output`) se zapisují pouze na cesty, které výslovně zadáte.

## Zachycený provoz

Zachycené relace zůstávají ve Fiddler Classic, dokud je neprohlédnete, neexportujete nebo neuložíte.

- Fiddler Classic CLI nikdy necenzuruje ani neupravuje zachycené hlavičky, těla, cookies, tokeny ani rámce WebSocket.
- Démon na pozadí drží v paměti pouze minimální metadata živých připojení a nikdy neukládá na disk zachycené adresy URL, hlavičky, tokeny ani těla.
- Když připojíte klienta MCP (například AI kódovacího agenta), veškerá metadata relací, hlavičky nebo bloky datových částí vrácené nástroji MCP se sdílejí s tímto klientem a s poskytovatelem modelu nebo službou, kterou používá.

## Síťová volání

Fiddler Classic CLI sám o sobě nevysílá žádné síťové požadavky na pozadí. Externí spojení probíhají pouze v těchto případech:

- Spuštění `scripts/install.ps1` stáhne z GitHubu `fiddler-classic-cli.exe` (a při samostatném běhu také lokalizované texty instalátoru). Pokud není předán parametr `-SkipSkills`, spustí také `pnpx`, `pnpm`, `npx` nebo `corepack` pro vyvolání nástroje třetí strany `skills` CLI, který komunikuje s npm a GitHubem a řídí se vlastními zásadami ochrany soukromí.
- Spuštění `request send` nebo `sessions replay` odešle provoz přes Fiddler Classic na vámi zvolené cílové adresy URL.
- Povolení vzdálených vazeb `mcp service` vystaví HTTP posluchač na rozhraních, která nakonfigurujete.
- Samotný Fiddler Classic je samostatný produkt společnosti Progress Telerik s vlastními zásadami ochrany soukromí a kontrolami aktualizací.

## Diagnostika

`doctor --output` zapíše soubor JSON pouze s metadaty, který obsahuje verze, schopnosti, stav posluchače a pevné chybové zprávy. Nezahrnuje zachycený provoz, tokeny, názvy klientů, adresy LAN, místní cesty ani surové texty výjimek. Před veřejným sdílením soubor zkontrolujte.

## Odstranění dat

1. Zastavte démona (`fiddler-classic-cli daemon stop`) a odinstalujte rozšíření (`fiddler-classic-cli bridge uninstall --yes`).
2. Smažte `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` a `%LOCALAPPDATA%\FiddlerClassicCLI`.
3. Smažte veškeré uložené soubory `.saz`, `.farx`, exporty nebo diagnostické zprávy.

## Kontakt

V případě dotazů ohledně soukromí nebo zabezpečení otevřete [GitHub issue](https://github.com/SpecterShell/FiddlerClassicCLI/issues) nebo pro citlivá hlášení použijte [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new).
