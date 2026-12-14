# Zásady zabezpečení

[English](../../SECURITY.md) | [简体中文](../zh-Hans/SECURITY.md) | [繁體中文](../zh-Hant/SECURITY.md) | [日本語](../ja/SECURITY.md) | [한국어](../ko/SECURITY.md) | [Deutsch](../de/SECURITY.md) | [Français](../fr/SECURITY.md) | [Español](../es/SECURITY.md) | [Português (Brasil)](../pt-BR/SECURITY.md) | [Русский](../ru/SECURITY.md) | [Italiano](../it/SECURITY.md) | [Polski](../pl/SECURITY.md) | [Türkçe](../tr/SECURITY.md) | **Čeština**

## Hlášení chyb

Bezpečnostní chyby hlaste soukromě prostřednictvím [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new).

Pro podezření na zranitelnost neotevírejte veřejné issue a nikdy nepřikládejte skutečný zachycený provoz, tokeny, cookies ani soubory SAZ/FARX. Přiložte minimální reprodukci se syntetickými daty.

## Rozsah

Bezpečnostní opravy cílí na nejnovější vydání Fiddler Classic CLI pro Windows x64 s Fiddler Classic 5.x a 6.x.

Fiddler Classic, jeho rozšíření, CLI i démon na pozadí běží s oprávněními aktuálního uživatele Windows. Místní kanály IPC, uložená konfigurace a uložené tokeny jsou omezeny na tohoto uživatele a tokeny pojmenovaných klientů jsou uloženy pouze jako otisky SHA-256. Jiný proces běžící pod stejným uživatelem Windows má přístup ke stejným souborům a místním koncovým bodům; tento projekt neizoluje malware běžící pod stejným uživatelem.

## Zachycená data

Relace Fiddleru často obsahují hesla, cookies, klíče API a osobní údaje. Fiddler Classic CLI vrací zachycené hlavičky, těla a rámce WebSocket tak, jak jsou, bez cenzury nebo úprav.

- S výstupem terminálu, přepisy MCP, exporty (`curl`, `raw-http`, `har`) a soubory SAZ/FARX zacházejte jako s citlivými údaji.
- `sessions list --summary` vynechává hlavičky a těla, ale stále obsahuje názvy hostitelů a počty.
- `doctor --output` zapíše zprávu pouze s metadaty (verze, schopnosti, stav posluchače a pevné chybové zprávy) bez provozu, tokenů, názvů klientů, adres IP v LAN a místních cest. Před sdílením ji zkontrolujte.

## MCP HTTP

Existují dva posluchače HTTP:

- `mcp http` (v popředí): vždy pouze na loopbacku a vždy vyžaduje přístupový token.
- `mcp service` (spravovaný démonem): ve výchozím nastavení zakázaný a pouze na loopbacku s `--authentication non-loopback`.

Režimy ověřování pro `mcp service`:

| Režim | Chování |
| --- | --- |
| `required` | Každý požadavek musí obsahovat platný přístupový token. |
| `non-loopback` | Výchozí. Přeskočí kontrolu tokenu pouze tehdy, když místní i vzdálená IP adresa soketu patří do loopbacku. |
| `none` | Přeskočí kontrolu tokenu pro všechny dostupné klienty. Vyžaduje potvrzení. |

Hlavní pravidla:

- Hlavičky `Host`, `Forwarded` a `X-Forwarded-For` nikdy neposkytují výjimku `non-loopback`; požadavky na adresu IP v LAN vyžadují token i ze stejného počítače.
- V režimech `non-loopback` nebo `none` mohou jiní uživatelé Windows na stejném počítači a místní reverzní proxy připojené přes loopback dosáhnout na posluchač s plným přístupem MCP. Na sdílených počítačích nebo za místními přeposílači používejte `required`.
- Vzdálené vazby (`all` nebo adresy `selected` mimo loopback) používají nešifrovaný HTTP a vyžadují výslovné potvrzení. Kdokoli na síťové trase může číst provoz a znovu použít přístupové tokeny.
- Oba posluchače HTTP odmítnou každý požadavek s prohlížečovou hlavičkou `Origin` (HTTP 403), i s platnými přihlašovacími údaji. Anonymní požadavky navíc vyžadují hlavičku `Host` odpovídající cílové adrese a portu soketu (nebo `localhost` na loopbacku) na ochranu proti DNS rebindingu.
- Před změnou režimu vazby, portu nebo režimu ověřování zastavte `mcp service`. Odvolání tokenu klienta okamžitě odmítne nové požadavky a odpojí aktivní spravovaná připojení HTTP daného klienta.
- Metadata klienta (`clientInfo` a schopnosti) jsou nedůvěryhodná a nikdy neudělují oprávnění.

## Místní přístup

- `capture start` a `capture stop` pouze připojují nebo odpojují Fiddler Classic jako systémovou proxy Windows. Zastavení zachytávání neblokuje klienty směrované přímo na port proxy Fiddleru.
- Tento projekt nikdy negeneruje, neinstaluje ani nedůvěřuje certifikátům TLS a nikdy neupravuje pravidla brány Windows Firewall ani síťové trasy. Dešifrování HTTPS se konfiguruje výhradně ve Fiddler Classic.
- `scripts/install.ps1` před spuštěním `fiddler-classic-cli.exe` ověřuje kontrolní otisk SHA-256 na GitHubu (a pro místní instalace ze ZIP vyžaduje odpovídající položku v `SHA256SUMS`). Pokud není nastaveno `-SkipSkills`, vyvolá první dostupný nástroj `pnpx`, `pnpm`, `npx` nebo `corepack` v `PATH` k instalaci dovednosti agenta. Spouštějte pouze vydání a skripty z důvěryhodných zdrojů.

## Změny provozu

- Pravidla AutoResponder se předávají přímo do Fiddler Classic. Nativní akce mohou přesměrovávat, zpožďovat, zahazovat, syntetizovat odpovědi nebo číst soubory přístupné aktuálnímu uživateli Windows. Před povolením zkontrolujte pravidla navržená agentem.
- Zarážky pozastavují a upravují živé požadavky nebo odpovědi před předáním dál. Spravovaná pravidla jsou ve výchozím nastavení jednorázová a po omezené době podržení provoz uvolní; ruční pozastavení nastavená ve Fiddleru nemají časový limit mostu.
- Destruktivní operace (`app close|restart`, vymazání relací nebo pravidel, mazání pravidel, přepis souborů SAZ/FARX/exportů, přerušení zarážek, odvolání tokenů, odpojení klientů a povolení vzdáleného nebo neověřeného HTTP) vyžadují výslovné potvrzení (`--yes` v CLI nebo parametr potvrzení v MCP).
- `app close` a `app restart` kontrolují vlastnictví procesu aktuálním uživatelem, požádají o řádné zavření okna a nikdy neukončují Fiddler násilně ani nezavírají nativní dialogy.
- `daemon stop` ani vypnutí démona při nečinnosti neodvolávají tokeny ani nezakazují uložené zásady spuštění HTTP; k ukončení přístupu zakažte spravovanou službu nebo odvolejte přihlašovací údaje.
