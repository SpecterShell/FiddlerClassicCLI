# Fiddler Classic CLI

[English](../../README.md) | [简体中文](../zh-Hans/README.md) | [繁體中文](../zh-Hant/README.md) | [日本語](../ja/README.md) | [한국어](../ko/README.md) | [Deutsch](../de/README.md) | [Français](../fr/README.md) | [Español](../es/README.md) | [Português (Brasil)](../pt-BR/README.md) | [Русский](../ru/README.md) | [Italiano](../it/README.md) | [Polski](../pl/README.md) | [Türkçe](../tr/README.md) | **Čeština**

Rozhraní příkazového řádku a MCP server pro Fiddler Classic 5.x a 6.x ve Windows. Prohlížejte zachycený provoz, opakujte požadavky, upravujte pravidla AutoResponder a ovládejte zarážky ze skriptů nebo AI agentů.

Bez vazby na společnost Progress Telerik. Zachytávacím jádrem zůstává Fiddler Classic.

![Fiddler Classic s Fiddler Classic CLI vypisující a prohlížející zachycenou relaci](../images/cli-sessions-preview.webp)

## Požadavky

- Windows x64
- Fiddler Classic 5.x nebo 6.x

## Instalace

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Skript stáhne `fiddler-classic-cli.exe` z nejnovějšího vydání na GitHubu, ověří kontrolní součet SHA-256, nainstaluje jej do `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`, aktualizuje uživatelskou proměnnou `PATH`, nainstaluje rozšíření Fiddleru a při dostupnosti `pnpx`, `pnpm`, `npx` nebo `corepack` nainstaluje dovednost agenta (přeskočte parametrem `-SkipSkills`). Před spuštěním si prohlédněte [install.ps1](../../scripts/install.ps1).

Po instalaci restartujte Fiddler Classic. Při prvním spuštění může Fiddler požádat o potvrzení dvou neověřených souborů rozšíření (`FiddlerClassicCLI.Bridge.dll` a `FiddlerClassicCLI.Protocol.dll`). Povolte je a poté zkontrolujte připojení:

```powershell
# Zkontrolovat instalaci Fiddleru, soubory rozšíření a místní připojení
fiddler-classic-cli doctor

# Zobrazit stav zachytávání Fiddleru a aktuální počty relací
fiddler-classic-cli status
```

Offline instalace, vlastní cesty a ověření pomocí `gh attestation verify` najdete v [průvodci instalací](./installation.md).

## Rychlý start

Zachytávání a prohlížení provozu:

```powershell
# Spustit Fiddler Classic bez připojení k systémové proxy
fiddler-classic-cli app open

# Připojit Fiddler Classic k systémové proxy Windows
fiddler-classic-cli capture start

# Vypsat zachycené relace odpovídající hostiteli
fiddler-classic-cli sessions list --host example.test

# Zobrazit metadata a uspořádané hlavičky relace 1
fiddler-classic-cli sessions show 1

# Uložit surové tělo odpovědi relace 1 na disk
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# Odpojit Fiddler Classic od systémové proxy Windows
fiddler-classic-cli capture stop
```

Filtrování selhaných volání a sledování nového provozu:

```powershell
# Vypsat až 20 přerušených relací nebo relací HTTP 400+ pro hostitele
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# Shrnout počty relací, velikosti a časy bez čtení těl
fiddler-classic-cli sessions list --host api.example.test --summary

# Sledovat dalších 5 dokončených relací POST jako JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

Opakování, porovnání a export relací:

```powershell
# Opakovat relaci 42 bez podmíněných hlaviček a počkat na dokončení
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Porovnat metadata, hlavičky, časování a otisky těl dvou relací
fiddler-classic-cli sessions diff 41 42

# Exportovat relaci 42 jako příkaz cURL
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# Exportovat odpovídající relace jako archiv HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

Nahrazení koncového bodu pomocí AutoResponder:

```powershell
# Přidat pravidlo vracející HTTP 200 pro přesnou adresu URL
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Local stub"

# Povolit AutoResponder a propouštět neshodující se požadavky do sítě
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

Pozastavení a úprava živého požadavku pomocí zarážky:

```powershell
# Aktivovat jednorázovou zarážku požadavku s podržením až 60 sekund
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Čekat až 30 sekund na pozastavení odpovídajícího požadavku
fiddler-classic-cli breakpoints wait --timeout 30

# Přidat hlavičku a nahradit tělo pozastavené zarážky bp-1
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# Obnovit pozastavenou zarážku bp-1
fiddler-classic-cli breakpoints resume bp-1
```

Další příklady najdete v [přehledu CLI](./cli.md).

## Příkazy

Spusťte `fiddler-classic-cli` nebo jakýkoli podpříkaz bez parametrů pro vypsání nápovědy. Přidejte `--json` pro strojový výstup nebo `--locale system|en|zh-Hans|zh-Hant|ja|ko|de|fr|es|pt-BR|ru|it|pl|tr|cs` pro změnu jazyka jednoho volání.

```text
doctor | status
app detect|open|close|restart
capture start|stop
sessions list|watch|show|body|clear|remove|save|load|replay|export|diff|websocket
request send
autoresponder status|configure|rules
breakpoints status|arms|arm|disarm|list|wait|show|update|resume|abort
bridge install|uninstall
daemon start|status|stop|configure
mcp stdio|http|service|clients|connections
config token|locale
```

Klíčové vlastnosti:

- `sessions list` vrací ve výchozím nastavení 100 relací (max. 1 000) a `--summary` agreguje počty, velikosti a časy bez čtení hlaviček nebo těl.
- `sessions show` vypisuje metadata a hlavičky v původním pořadí bez čtení těl.
- `sessions body` a `sessions websocket ... get` proudově zapisují surové bajty; `--output -` zapisuje na stdout pouze bajty datové části.
- `sessions export` vytváří výstup ve formátech `curl`, `raw-http` nebo `har`.
- `app open` spouští Fiddler s `-noattach`; `app close` a `app restart` po potvrzení požádají o řádné zavření okna.
- Destruktivní příkazy vyžadují potvrzení (`--yes` v neinteraktivním režimu).

Přepínače, filtry a návratové kódy jsou v [přehledu CLI](./cli.md).

## MCP

### Stdio

```json
{
  "mcpServers": {
    "fiddler-classic-cli": {
      "command": "C:\\path\\to\\fiddler-classic-cli.exe",
      "args": ["mcp", "stdio"]
    }
  }
}
```

### HTTP

Spusťte server na loopbacku v popředí (vždy vyžaduje přístupový token z `config token show`):

```powershell
fiddler-classic-cli mcp http
```

Nebo použijte trvalý posluchač v démonu (ve výchozím nastavení zakázaný a pouze na loopbacku):

```powershell
# Nakonfigurovat spravovaný posluchač MCP HTTP na portu 8877 na loopbacku
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# Spustit spravovaný posluchač MCP HTTP
fiddler-classic-cli mcp service enable

# Vytvořit pojmenovaného klienta a jednou vypsat jeho přístupový token
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### Nástroje

- Inspekce: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Akce: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Zarážky: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

Nástroje pro datové části vracejí bloky po 64 KiB odděleně od metadat.

## Panel ve Fiddleru

Rozšíření přidá do Fiddler Classic kartu `Fiddler Classic CLI` (`Tools -> Fiddler Classic CLI`) pro správu trvalého posluchače MCP HTTP, autorizovaných klientů, aktivních připojení, pojmenovaných rour, jazyka a zásady vypnutí démona.

![Karta MCP v panelu Fiddler Classic CLI](../images/gui-mcp-tab.webp)

![Karta Nastavení v panelu Fiddler Classic CLI](../images/gui-settings-tab.webp)

Přehled všech ovládacích prvků na kartách `MCP`, `Pojmenované roury` a `Nastavení` najdete v [průvodci panelem ve Fiddleru](./gui.md).

## Dovednosti

Dovednost pro agenty je uložena v [skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md). Skript `install.ps1` ji nainstaluje automaticky, pokud je v `PATH` dostupné `pnpx`, `pnpm`, `npx` nebo `corepack` (přeskočte pomocí `-SkipSkills`), případně ji můžete nainstalovat přímo:

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## Zabezpečení

Zachycený provoz není nikdy cenzurován ani upravován, takže výstup může obsahovat hesla, cookies a tokeny. Se stdout, exporty a soubory SAZ zacházejte jako s citlivými údaji.

- Místní IPC a uložené tokeny jsou omezeny na aktuálního uživatele Windows.
- Vzdálené vazby MCP HTTP a anonymní ověřování `none` vyžadují výslovné potvrzení.
- `capture start|stop` pouze přepíná systémovou proxy Windows a nikdy neinstaluje ani nedůvěřuje certifikátům.

Zásady zabezpečení najdete v [SECURITY.md](./SECURITY.md), informace o soukromí v [PRIVACY.md](./PRIVACY.md) a pokyny pro přispívání v [CONTRIBUTING.md](./CONTRIBUTING.md).

## Dokumentace

- [Instalace](./installation.md)
- [Panel ve Fiddleru](./gui.md)
- [Přehled CLI](./cli.md)
- [Typy funkcí](./feature-types.md)

## Sestavení

Vyžaduje .NET 10 SDK a místní instalaci Fiddler Classic (pokud je mimo výchozí cestu, použijte `-p:FiddlerInstallDir="C:\path\to\Fiddler"`):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Místní sestavení nainstalujte pomocí `./scripts/install-local.ps1`.

## Licence

Copyright 2026 SpecterShell. [Apache License 2.0](../../LICENSE).
