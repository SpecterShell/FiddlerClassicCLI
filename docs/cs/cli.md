# Přehled CLI

[English](../en/cli.md) | [简体中文](../zh-Hans/cli.md) | [繁體中文](../zh-Hant/cli.md) | [日本語](../ja/cli.md) | [한국어](../ko/cli.md) | [Deutsch](../de/cli.md) | [Français](../fr/cli.md) | [Español](../es/cli.md) | [Português (Brasil)](../pt-BR/cli.md) | [Русский](../ru/cli.md) | [Italiano](../it/cli.md) | [Polski](../pl/cli.md) | [Türkçe](../tr/cli.md) | **Čeština**

[Přehled](./README.md) | [Instalace](./installation.md) | [Typy funkcí](./feature-types.md)

## Základy

Spusťte `fiddler-classic-cli` nebo jakýkoli podpříkaz bez parametrů pro zobrazení nápovědy. Pro zjištění nainstalované verze předejte `--version`.

Globální přepínače fungují u každého příkazu:

- `--json`: zapíše strukturovaný JSON na stdout (chyby zůstávají v anglickém JSON).
- `--locale system|en|zh-Hans|zh-Hant|ja|ko|de|fr|es|pt-BR|ru|it|pl|tr|cs`: přepíše jazyk čitelného výstupu pro jeden příkaz.

Výstupní proudy:

- stdout nese pouze deklarovaný výstup (čitelné tabulky, `--json`, surové bajty s `--output -` nebo `mcp stdio`).
- stderr nese chyby a diagnostiku.
- Hodnoty parametrů začínající znakem `@` zůstávají doslovné (soubory odpovědí jsou zakázány).
- Destruktivní příkazy vyžadují potvrzení; ve skriptech použijte `--yes` (`-y`).
- Přesměrovaný stdout a `NO_COLOR` vykreslují prosté ASCII tabulky; úzké terminály přepínají na svislé bloky záznamů.

## Jazyk

Nakonfigurujte jazyk zobrazení (`system` nebo jeden ze 14 podporovaných jazyků: `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) uložený v poli `Locale` souboru `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` pro CLI i panel ve Fiddleru.

```powershell
# Zobrazit uložený a aktivní jazyk zobrazení
fiddler-classic-cli config locale show

# Uložit češtinu jako výchozí jazyk
fiddler-classic-cli config locale set cs

# Přepsat jazyk zobrazení pro jeden příkaz
fiddler-classic-cli status --locale en
```

## Diagnostika

Zkontrolujte místní instalaci Fiddler Classic, stav připojení a stav zachytávání.

```powershell
# Spustit všechny místní kontroly prostředí a připojení
fiddler-classic-cli doctor

# Zapsat diagnostickou zprávu pouze s metadaty bez provozu a tokenů
fiddler-classic-cli doctor --output report.json

# Zobrazit aktuální stav zachytávání, port proxy a počty relací
fiddler-classic-cli status
```

## Aplikace Fiddler

Spravujte procesy Fiddler Classic aktuálního uživatele bez násilného ukončování nebo zavírání nativních dialogů.

```powershell
# Vypsat nainstalované soubory Fiddler Classic a běžící procesy
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# Spustit Fiddler Classic s parametrem -noattach
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# Požádat běžící proces Fiddler Classic o řádné zavření okna
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# Zavřít a znovu spustit Fiddler Classic s parametrem -noattach
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## Zachytávání

Přepínejte zachytávání přes systémovou proxy Windows ve Fiddler Classic bez instalace nebo důvěry certifikátům.

```powershell
# Připojit Fiddler Classic k systémové proxy Windows
fiddler-classic-cli capture start

# Odpojit Fiddler Classic od systémové proxy Windows
fiddler-classic-cli capture stop
```

## Relace

Prohlížejte, sledujte, opakujte, archivujte a spravujte zachycené relace HTTP(S) a rámce WebSocket. Datové části se nikdy nedekódují ani necenzurují a cesty `.saz` musí být absolutní.

```powershell
# Vypsat zachycené relace nebo agregovat počty, velikosti a časy (--summary)
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# Sledovat nově dokončené relace do časového limitu nebo počtu
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# Zobrazit metadata relace a uspořádané hlavičky bez čtení těl
fiddler-classic-cli sessions show <session-id>

# Zapsat surové tělo požadavku nebo odpovědi do souboru nebo na stdout (-)
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# Porovnat metadata, hlavičky, časování a otisky těl dvou relací
fiddler-classic-cli sessions diff <left-id> <right-id>

# Vymazat všechny relace z Fiddler Classic
fiddler-classic-cli sessions clear --yes

# Odebrat konkrétní ID relací z Fiddler Classic
fiddler-classic-cli sessions remove --ids 1 2 --yes

# Uložit všechny nebo vybrané relace do archivu SAZ
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# Načíst relace z archivu SAZ do Fiddler Classic
fiddler-classic-cli sessions load <absolute-path.saz>

# Opakovat zachycenou relaci přes Fiddler Classic
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# Vypsat zachycené rámce WebSocket pro tunelovou relaci
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# Zapsat surovou datovou část rámce WebSocket do souboru nebo na stdout (-)
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

Příklady:

```powershell
# Najít pomalé selhané odpovědi API
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# Prohlédnout metadata a hlavičky relace 42
fiddler-classic-cli sessions show 42

# Uložit surové tělo odpovědi relace 42 na disk
fiddler-classic-cli sessions body 42 --direction response --output response.json

# Poslat surové bajty odpovědi relace 42 na stdout
fiddler-classic-cli sessions body 42 --direction response --output -

# Sledovat další 3 dokončené požadavky POST jako JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# Opakovat relaci 42 bez podmíněných hlaviček a počkat na dokončení
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Porovnat původní a opakovanou relaci
fiddler-classic-cli sessions diff 42 43

# Uložit vybrané relace do archivu SAZ
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# Vypsat prvních 20 rámců WebSocket v relaci 50
fiddler-classic-cli sessions websocket 50 list --limit 20

# Exportovat datovou část rámce 0 z relace 50
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## Filtry

Přepínače filtrů sdílené příkazy `sessions list`, `sessions watch` a exportem HAR v `sessions export`:

| Přepínač | Význam |
| --- | --- |
| `--min-id`, `--max-id` | Rozsah ID relací včetně (`list` a HAR `export`). |
| `--method` | Přesná metoda HTTP. |
| `--host` | Podřetězec hostitele. |
| `--url` | Podřetězec celé adresy URL. |
| `--status` | Přesný stavový kód HTTP. |
| `--content-type` | Podřetězec hlavičky `Content-Type` odpovědi. |
| `--process` | Podřetězec klientského procesu. |
| `--header-name`, `--header-value` | Přesný název hlavičky / podřetězec hodnoty hlavičky (požadavek nebo odpověď). |
| `--min-duration-ms`, `--max-duration-ms` | Rozsah trvání v milisekundách. |
| `--protocol` | Přesný řetězec protokolu (například `HTTP/1.1`). |
| `--min-body-bytes`, `--max-body-bytes` | Rozsah kombinované velikosti těla požadavku a odpovědi v bajtech. |
| `--errors-only`, `--successful-only` | Pouze přerušené relace a relace HTTP 400+, nebo jejich vyloučení (vzájemně se vylučují). |
| `--body-contains` | Přesný podřetězec UTF-8 v omezené předponě těla. |
| `--body-direction` | Strana prohledávání těla: `request` nebo `response` (výchozí `response`). |
| `--body-search-bytes` | Max. bajtů předpony prohledaných na relaci (výchozí 65 536, max. 1 048 576). |

## Exporty

Exportujte zachycený provoz do `curl`, `raw-http` nebo HAR 1.2 bez cenzury hlaviček nebo těl.

```powershell
# Exportovat jednu relaci jako příkaz cURL nebo surový požadavek HTTP
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# Exportovat filtrované relace do souboru HAR 1.2
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

Příklady:

```powershell
# Vypsat příkaz cURL pro relaci 42 na stdout
fiddler-classic-cli sessions export 42 --format curl --output -

# Uložit přesný zachycený síťový požadavek relace 42
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# Exportovat až 50 odpovídajících relací do souboru HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# Exportovat jednu relaci do HAR 1.2 pomocí rozsahu ID
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## Požadavky

Odesílejte požadavky `http://` nebo `https://` přes Fiddler Classic (`--body` a `--body-file` se vzájemně vylučují, max. 4 MiB).

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

Příklady:

```powershell
# Odeslat požadavek GET a počkat na zachycenou relaci
fiddler-classic-cli request send https://api.example.test/health --wait

# Odeslat požadavek JSON POST s vloženým tělem
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# Nahrát binární soubor metodou PUT
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

Spravujte přepínače a uspořádaná pravidla Fiddler Classic AutoResponder (max. 5 000 pravidel, vyhodnocuje přímo Fiddler).

```powershell
# Zobrazit přepínače AutoResponder a počet pravidel
fiddler-classic-cli autoresponder status

# Aktualizovat globální přepínače AutoResponder
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# Vypsat pravidla v pořadí vyhodnocování
fiddler-classic-cli autoresponder rules list

# Přidat pravidlo shody a akce
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# Aktualizovat pole u existujícího pravidla
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# Přesunout pravidlo na index číslovaný od nuly
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# Odebrat jedno pravidlo
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# Vymazat všechna pravidla AutoResponder
fiddler-classic-cli autoresponder rules clear --yes

# Uložit všechna pravidla do souboru FARX
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# Načíst nebo nahradit pravidla ze souboru FARX
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

Příklady:

```powershell
# Přidat pravidlo vracející místní soubor se zpožděním 150 ms
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Local flags" --latency-ms 150

# Povolit AutoResponder s propouštěním a zpožděním podle pravidel
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# Zkontrolovat aktivní pravidla a jejich ID
fiddler-classic-cli autoresponder rules list

# Zálohovat všechna pravidla AutoResponder do souboru FARX
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## Zarážky

Pozastavujte, upravujte, obnovujte nebo přerušujte živý provoz ve Fiddler Classic (výchozí jednorázové, výchozí podržení 30 s / max. 300 s, max. 128 pravidel a 128 čekajících pozastavení).

```powershell
# Zobrazit aktivní pravidla a aktuálně pozastavené relace
fiddler-classic-cli breakpoints status

# Vypsat aktivní pravidla zarážek
fiddler-classic-cli breakpoints arms

# Aktivovat zarážku požadavku nebo odpovědi
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# Odebrat aktivní pravidlo bez obnovení již pozastavených relací
fiddler-classic-cli breakpoints disarm <arm-id>

# Vypsat aktuálně pozastavené zarážky
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# Počkat na nově pozastavenou zarážku po pořadovém kurzoru
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# Zobrazit metadata a hlavičky pozastavené zarážky
fiddler-classic-cli breakpoints show <breakpoint-id>

# Upravit pozastavený požadavek nebo odpověď před obnovením
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# Obnovit pozastavenou relaci
fiddler-classic-cli breakpoints resume <breakpoint-id>

# Přerušit pozastavenou relaci
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

Příklady:

```powershell
# Aktivovat jednorázovou zarážku požadavku pro volání POST
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Čekat až 30 sekund na pozastavení odpovídajícího požadavku
fiddler-classic-cli breakpoints wait --timeout 30

# Prohlédnout pozastavený požadavek
fiddler-classic-cli breakpoints show bp-1

# Vložit hlavičku a odebrat If-None-Match
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# Obnovit upravený požadavek
fiddler-classic-cli breakpoints resume bp-1

# Aktivovat zarážku odpovědi při HTTP 500
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# Počkat na pozastavení odpovědi 500
fiddler-classic-cli breakpoints wait --timeout 30

# Nahradit stav a tělo odpovědi
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# Obnovit upravenou odpověď
fiddler-classic-cli breakpoints resume bp-2
```

## Démon

Ovládejte démona na pozadí, který předává požadavky a provozuje spravovaný HTTP posluchač (automatické vypnutí je ve výchozím nastavení `never`; `idle` přijímá `1` až `10080` minut).

```powershell
# Spustit démona na pozadí, pokud neběží
fiddler-classic-cli daemon start

# Zobrazit stav procesu démona, roury a zásady vypnutí
fiddler-classic-cli daemon status

# Zastavit démona na pozadí a jeho posluchač MCP HTTP
fiddler-classic-cli daemon stop

# Nastavit zásadu automatického vypnutí při nečinnosti
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

Spouštějte MCP servery v popředí přes stdio nebo loopback HTTP (nástroje pro těla a WebSocket vracejí nejvýše 64 KiB na volání).

Stdio server v popředí:

```powershell
fiddler-classic-cli mcp stdio
```

Loopback HTTP server v popředí a správa tokenů:

```powershell
# Spustit loopback HTTP MCP server v popředí
fiddler-classic-cli mcp http [--port 8877]

# Vypsat výchozí přístupový token HTTP
fiddler-classic-cli config token show

# Vygenerovat a uložit nový výchozí přístupový token HTTP
fiddler-classic-cli config token rotate
```

Skupiny nástrojů MCP (celkem 36 nástrojů):

- Inspekce: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Akce: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Zarážky: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

## Spravované HTTP

Spravujte posluchač MCP HTTP vlastněný démonem, klienty a připojení (ve výchozím nastavení zakázaný a pouze na loopbacku, `--authentication non-loopback`, vždy odmítá prohlížečové hlavičky `Origin`).

```powershell
# Zobrazit uložený a aktuální stav spravovaného posluchače HTTP
fiddler-classic-cli mcp service status

# Nakonfigurovat režim vazby, adresy, port, zásadu spuštění a ověřování
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# Povolit a spustit spravovaný posluchač HTTP
fiddler-classic-cli mcp service enable [--yes]

# Zakázat a zastavit spravovaný posluchač HTTP
fiddler-classic-cli mcp service disable [--yes]

# Vypsat autorizované pojmenované klienty bez výpisu tokenů
fiddler-classic-cli mcp clients list

# Autorizovat pojmenovaného klienta a jednou vypsat jeho přístupový token
fiddler-classic-cli mcp clients authorize --name "Local agent"

# Odvolat pojmenovaného klienta a odpojit jeho aktivní připojení
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# Vypsat aktivní spravovaná připojení HTTP
fiddler-classic-cli mcp connections list

# Odpojit jedno aktivní spravované připojení HTTP
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

Příklad:

```powershell
# Vyžadovat přístupové tokeny i na loopbacku a spouštět automaticky
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# Spustit spravovaný posluchač HTTP
fiddler-classic-cli mcp service enable

# Autorizovat pojmenovaného klienta pro automatizaci
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## Příklady skriptů

Kombinujte `--json` s rourami PowerShellu pro automatizaci kontroly relací a zarážek.

Kontrola poslední chybové relace:

```powershell
# Načíst nejnovější chybovou relaci jako JSON
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # Vypsat hlavičky a metadata selhané relace
    fiddler-classic-cli sessions show $id
    # Uložit surové tělo odpovědi pro analýzu
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

Dynamická úprava pozastaveného požadavku:

```powershell
# Aktivovat jednorázovou zarážku požadavku
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# Počkat na další pozastavený požadavek a načíst ID zarážky
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # Přidat sledovací hlavičku do pozastaveného požadavku
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # Obnovit upravený požadavek
    fiddler-classic-cli breakpoints resume $id
}
```

## Návratové kódy

Návratové kódy procesu vracené všemi příkazy:

| Kód | Význam |
| --- | --- |
| `0` | Úspěch nebo výpis nápovědy. |
| `1` | Neočekávaná vnitřní chyba. |
| `2` | Neplatné parametry, neplatný požadavek nebo neshoda protokolu. |
| `3` | Fiddler Classic není nainstalován. |
| `4` | Fiddler Classic, most nebo démon není dostupný. |
| `5` | Operace odmítnuta, položka nenalezena, konflikt nebo chybějící potvrzení. |
| `6` | Operace vypršela. |
