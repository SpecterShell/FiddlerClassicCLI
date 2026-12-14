# Typy funkcí

[English](../en/feature-types.md) | [简体中文](../zh-Hans/feature-types.md) | [繁體中文](../zh-Hant/feature-types.md) | [日本語](../ja/feature-types.md) | [한국어](../ko/feature-types.md) | [Deutsch](../de/feature-types.md) | [Français](../fr/feature-types.md) | [Español](../es/feature-types.md) | [Português (Brasil)](../pt-BR/feature-types.md) | [Русский](../ru/feature-types.md) | [Italiano](../it/feature-types.md) | [Polski](../pl/feature-types.md) | [Türkçe](../tr/feature-types.md) | **Čeština**

[Přehled](./README.md) | [Instalace](./installation.md) | [Přehled CLI](./cli.md)

Každá veřejná funkce ve Fiddler Classic CLI je klasifikována podle toho, jaká část jejího chování pochází přímo z Fiddler Classic oproti kódu na straně hostitele.

## Typy

| Typ | Význam |
| --- | --- |
| `Native` | Volá přímo Fiddler Classic a ponechává vyhodnocování shody, pravidel, opakování, archivace nebo proxy na Fiddleru. |
| `Native adapter` | Obaluje funkci Fiddler Classic stabilními ID, čtením po blocích, časovými limity nebo strukturovaným výstupem bez nahrazování základního jádra. |
| `Custom` | Provádí analýzu jen pro čtení nebo formátování exportu nad surovými daty zachycenými Fiddler Classic. |
| `Hybrid` | Kombinuje nativní zachycení nebo akci Fiddleru s orchestrací, filtrováním nebo omezeným čekáním na straně hostitele. |
| `Host` | Běží mimo Fiddler Classic (CLI, démon, MCP servery, instalátor, konfigurace nebo správa procesů). |

## Matice

| Oblast | Typ | Poznámky |
| --- | --- | --- |
| Zachytávání proxy (`capture start`, `capture stop`) | `Native` | Přímo přepíná připojení Fiddler Classic k systémové proxy. |
| Archivy SAZ (`sessions save`, `sessions load`) | `Native` | Používá nativní podporu čtení a zápisu SAZ ve Fiddler Classic. |
| Opakování a odesílání požadavků (`sessions replay`, `request send`) | `Native` | Řadí požadavky přes Fiddler Classic; `--wait` přidává omezené čekání (`Hybrid`). |
| Pravidla AutoResponder a soubory `.farx` | `Native adapter` | Deleguje vyhodnocování pravidel a operace `.farx` na Fiddler Classic a poskytuje stabilní ID pravidel. |
| Zarážky (`breakpoints *`) | `Hybrid` | Používá háky požadavků a odpovědí Fiddler Classic s omezeným podržením, filtry pravidel a vzdálenou úpravou. |
| Výpis relací, detaily, surová těla, WebSocket | `Native adapter` | Pořizuje snímky stavu relací Fiddleru s omezenými stránkami a blokovým čtením surových bajtů. |
| Sledování relací (`sessions watch`, `wait_for_network_request`) | `Hybrid` | Čeká na události dokončení relací Fiddleru s filtrováním a časovými limity. |
| Souhrn relací, porovnání a exporty (`curl`, `raw-http`, `har`) | `Custom` | Počítá souhrny, rozdíly a exportní soubory z neupravených zachycených záznamů. |
| Ovládání aplikace Fiddler (`app detect`, `open`, `close`, `restart`) | `Host` | Zjišťuje, spouští (`-noattach`) a řádně zavírá procesy Fiddleru aktuálního uživatele. |
| Instalace mostu, démon, MCP stdio/HTTP, konfigurace, `doctor` | `Host` | Spravuje místní soubory rozšíření, životní cyklus démona, přenosy MCP, tokeny, jazyk a diagnostiku. |
| Panel ve Fiddleru (`MCP`, `Pojmenované roury`, `Nastavení`) | `Hybrid` | Hostován uvnitř Fiddler Classic a komunikuje s místním démonem pro stav a nastavení. |

## Živé testy

Výchozí `dotnet test` běží bez spouštění nebo úpravy Fiddler Classic. Živé integrační testy Fiddleru se zapínají volitelně pomocí proměnných prostředí a po dokončení obnovují původní stav:

| Proměnná prostředí | Rozsah |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | Kontroly jen pro čtení vůči běžící instanci Fiddler Classic. |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | Živé testy opakování, odesílání, AutoResponder a zarážek. |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | Živé testy vymazání a odebrání relací. |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | Živé testy přepínání systémové proxy. |
| `FIDDLER_CLASSIC_PIPE_NAME` | Volitelné přepsání názvu roury pro izolované testování. |
