# Panel ve Fiddleru

[English](../en/gui.md) | [简体中文](../zh-Hans/gui.md) | [繁體中文](../zh-Hant/gui.md) | [日本語](../ja/gui.md) | [한국어](../ko/gui.md) | [Deutsch](../de/gui.md) | [Français](../fr/gui.md) | [Español](../es/gui.md) | [Português (Brasil)](../pt-BR/gui.md) | [Русский](../ru/gui.md) | [Italiano](../it/gui.md) | [Polski](../pl/gui.md) | [Türkçe](../tr/gui.md) | **Čeština**

[Přehled](./README.md) | [Instalace](./installation.md) | [Přehled CLI](./cli.md) | [Typy funkcí](./feature-types.md)

Po instalaci přidá rozšíření do Fiddler Classic kartu `Fiddler Classic CLI` (dostupnou také v nabídce `Tools -> Fiddler Classic CLI`). Spravuje trvalého démona a posluchač MCP HTTP prostřednictvím tří podkaret: `MCP`, `Pojmenované roury` a `Nastavení`.

## MCP

![Karta MCP v panelu Fiddler Classic CLI](../images/gui-mcp-tab.webp)

Nastavte spravovaný posluchač MCP HTTP, zkopírujte adresy URL koncových bodů a spravujte klienty a aktivní připojení:

- **Povolit MCP HTTP**: spustí nebo zastaví posluchač MCP HTTP hostovaný démonem. Vzdálený přístup, vypnutí ověřování a odpojení aktivních klientů vyžadují potvrzení.
- **Vazba**: určuje, na které místní adresy se posluchač naváže:
  - `loopback`: naváže se pouze na `127.0.0.1` (výchozí).
  - `vše`: naváže se na loopback a všechna aktivní místní rozhraní IPv4.
  - `vybrané`: umožní vybrat ze seznamu až 16 místních adaptérů IPv4 (uložené adresy zůstávají v seznamu, i když adaptér není dostupný).
- **Port**: port TCP pro posluchač (`1` až `65535`, výchozí `8877`).
- **Použít / Zahodit / Obnovit**: uloží čekající změny posluchače (pokud je posluchač povolen, restartuje jej), vrátí neuložené úpravy nebo obnoví stav, klienty a připojení. Neuložené úpravy musíte před povolením MCP HTTP použít nebo zahodit.
- **Adresy MCP**: zobrazí kopírovatelnou adresu URL pro loopback a při vazbě mimo loopback také kopírovatelné adresy URL IPv4 v síti LAN.
- **Autorizovaní klienti**: vypisuje výchozí token CLI a pojmenované klienty včetně času vytvoření, poslední aktivity a počtu aktivních připojení.
  - `Autorizovat klienta`: vytvoří pojmenovaného klienta (`1` až `64` znaků) a jednou zobrazí jeho přístupový token.
  - `Odvolat`: odvolá vybraného klienta a odpojí jeho aktivní připojení.
  - `Obnovit výchozí token`: nahradí výchozí přístupový token CLI a odpojí klienty, kteří jej používají.
- **Aktivní připojení**: vypisuje otevřená přenosová připojení HTTP se vzdáleným koncovým bodem, stavem autorizace (`autorizováno`, `anonymní`, `čeká`, `odmítnuto` nebo `smíšené`), názvy klientů, časovými razítky, počty požadavků a akcí `Odpojit`.

## Pojmenované roury

![Karta Pojmenované roury v panelu Fiddler Classic CLI](../images/gui-named-pipes-tab.webp)

Diagnostika místního IPC pouze pro čtení:

- **Most**: zobrazuje stav posluchače mostu (`Naslouchá`, `Spouští se`, `Opakuje pokus`, `Zastaveno` nebo `Nedostupné`) a jeho kopírovatelnou cestu pojmenované roury.
- **Démon**: zobrazuje, zda roura démona CLI odpovídá, její kopírovatelnou cestu pojmenované roury a ID procesu démona (`PID`).
- **Protokoly**: zobrazuje verze protokolů pojmenovaných rour mostu a démona.
- **Přístup**: potvrzuje, že pojmenované roury jsou omezeny pouze na aktuálního uživatele Windows.
- **Obnovit roury**: zkontroluje stav rour bez spuštění démona nebo změny nastavení posluchače.

## Nastavení

![Karta Nastavení v panelu Fiddler Classic CLI](../images/gui-settings-tab.webp)

Nastavte jazyk, výchozí chování spuštění a ověřování MCP a životní cyklus démona:

- **Jazyk**: zvolí `Systém` nebo kterýkoli ze 14 podporovaných jazyků (`English`, `简体中文`, `繁體中文`, `日本語`, `한국어`, `Deutsch`, `Français`, `Español`, `Português (Brasil)`, `Русский`, `Italiano`, `Polski`, `Türkçe`, `Čeština`). `Použít jazyk` uloží `Locale` do `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` a okamžitě aktualizuje panel bez změny vlastního jazyka rozhraní Fiddler Classic.
- **Nastavení MCP**:
  - `Spuštění`: zvolí, zda se MCP HTTP při načtení Fiddleru nebo startu démona spustí ve stavu `povoleno`, `zakázáno` nebo `poslední stav`.
  - `Ověřování`: vybere `Mimo loopback` (výchozí: připojení používající adresy loopback na obou koncích nevyžadují přístupový token, ostatní připojení jej vyžadují), `Vyžadovat vždy` (ověřuje také připojení loopback) nebo `Bez ověřování` (dává plný přístup MCP každému dostupnému klientovi). Před změnou režimu ověřování zakažte MCP HTTP.
  - `Uložit nastavení` / `Zahodit nastavení`: uloží nebo vrátí úpravy spuštění a ověřování.
- **Démon**:
  - Zobrazuje aktuální stav démona, dobu nečinnosti a počet aktivních operací.
  - `Vypnutí`: zvolí `nikdy` (zůstává spuštěný až do ručního zastavení) nebo `při nečinnosti` (zastaví se po nastavené době bez aktivní práce CLI nebo požadavků MCP).
  - `Nečinnost (min)`: časový limit nečinnosti v minutách (`1` až `10080`, výchozí `30`) používaný v režimu `při nečinnosti`.
  - `Uložit zásadu` / `Zahodit zásadu`: uloží nebo vrátí úpravy zásady vypnutí.
  - `Spustit démona` / `Zastavit démona`: spustí démona nebo se k němu znovu připojí, případně po potvrzení zastaví démona a MCP HTTP při zachování otevřeného Fiddleru a uložených nastavení.
- **Verze**: zobrazuje nainstalované verze Fiddler Classic, rozšíření mostu, komunikačních protokolů, nakonfigurovaného hostitele CLI a běžícího démona.
- **Dokumentace**: otevře repozitář na GitHubu a lokalizovanou dokumentaci pro aktivní jazyk panelu.
