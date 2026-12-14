# Polityka bezpieczeństwa

[English](../../SECURITY.md) | [简体中文](../zh-Hans/SECURITY.md) | [繁體中文](../zh-Hant/SECURITY.md) | [日本語](../ja/SECURITY.md) | [한국어](../ko/SECURITY.md) | [Deutsch](../de/SECURITY.md) | [Français](../fr/SECURITY.md) | [Español](../es/SECURITY.md) | [Português (Brasil)](../pt-BR/SECURITY.md) | [Русский](../ru/SECURITY.md) | [Italiano](../it/SECURITY.md) | **Polski** | [Türkçe](../tr/SECURITY.md) | [Čeština](../cs/SECURITY.md)

## Zgłaszanie

Zgłaszaj podatności bezpieczeństwa prywatnie przez [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new).

Nie otwieraj publicznych zgłoszeń dla podejrzewanych podatności i nigdy nie dołączaj prawdziwego przechwyconego ruchu, tokenów, plików cookie ani plików SAZ/FARX. Dołącz minimalny przykład reprodukcji oparty na danych syntetycznych.

## Zakres

Poprawki bezpieczeństwa dotyczą najnowszego wydania Fiddler Classic CLI w systemie Windows x64 z Fiddler Classic 5.x i 6.x.

Fiddler Classic, jego rozszerzenie, CLI oraz demon działający w tle działają z uprawnieniami bieżącego użytkownika systemu Windows. Lokalne kanały IPC, zapisana konfiguracja i przechowywane tokeny są ograniczone do tego użytkownika, a tokeny nazwanych klientów są zapisywane wyłącznie jako skróty SHA-256. Inny proces uruchomiony na tym samym koncie użytkownika Windows może uzyskać dostęp do tych samych plików i lokalnych punktów końcowych; projekt nie izoluje złośliwego oprogramowania działającego w kontekście tego samego użytkownika.

## Przechwycone dane

Sesje Fiddler często zawierają hasła, pliki cookie, klucze API i dane osobowe. Fiddler Classic CLI zwraca przechwycone nagłówki, treści i ramki WebSocket bez zmian, bez cenzurowania i modyfikacji.

- Traktuj wyjście terminala, zapisy MCP, eksporty (`curl`, `raw-http`, `har`) oraz pliki SAZ/FARX jako dane wrażliwe.
- `sessions list --summary` pomija nagłówki i treści, ale nadal zawiera nazwy hostów i liczniki.
- `doctor --output` zapisuje raport zawierający wyłącznie metadane (wersje, możliwości, stan nasłuchu i stałe komunikaty błędów) bez ruchu, tokenów, nazw klientów, adresów IP LAN i ścieżek lokalnych. Przejrzyj go przed udostępnieniem.

## MCP HTTP

Istnieją dwa nasłuchy HTTP:

- `mcp http` (pierwszoplanowy): zawsze tylko loopback i zawsze wymaga tokena bearer.
- `mcp service` (zarządzany przez demona): domyślnie wyłączony i tylko loopback, z opcją `--authentication non-loopback`.

Tryby uwierzytelniania dla `mcp service`:

| Tryb | Zachowanie |
| --- | --- |
| `required` | Każde żądanie musi zawierać prawidłowy token bearer. |
| `non-loopback` | Domyślny. Pomija weryfikację tokena tylko wtedy, gdy zarówno lokalny, jak i zdalny adres IP gniazda to loopback. |
| `none` | Pomija weryfikację tokena dla wszystkich osiągalnych klientów. Wymaga potwierdzenia. |

Kluczowe zasady:

- Nagłówki `Host`, `Forwarded` i `X-Forwarded-For` nigdy nie nadają zwolnienia `non-loopback`; żądania kierowane na adres IP LAN wymagają tokena nawet z tego samego komputera.
- W trybie `non-loopback` lub `none` inne konta systemu Windows na tym samym komputerze oraz lokalne serwery reverse proxy łączące się przez loopback mogą uzyskać pełny dostęp MCP. Na współdzielonych komputerach lub za lokalnymi przekaźnikami użyj `required`.
- Zdalne nasłuchy (`all` lub wybrane adresy `selected` spoza loopback) używają nieszyfrowanego HTTP i wymagają wyraźnego potwierdzenia. Każdy na ścieżce sieciowej może odczytać ruch i ponownie użyć tokenów bearer.
- Oba nasłuchy HTTP odrzucają każde żądanie zawierające nagłówek przeglądarki `Origin` (HTTP 403), nawet przy prawidłowych poświadczeniach. Żądania anonimowe wymagają dodatkowo nagłówka `Host` zgodnego z adresem i portem gniazda odbiorczego (lub `localhost` na loopback), co blokuje ataki DNS rebinding.
- Zatrzymaj `mcp service` przed zmianą trybu nasłuchu, portu lub trybu uwierzytelniania. Cofnięcie tokena klienta natychmiast odrzuca nowe żądania i rozłącza aktywne zarządzane połączenia HTTP tego klienta.
- Metadane klienta (`clientInfo` i możliwości) nie są zaufane i nigdy nie przyznają uprawnień.

## Dostęp lokalny

- `capture start` i `capture stop` jedynie podłączają lub odłączają Fiddler Classic jako systemowe proxy systemu Windows. Zatrzymanie przechwytywania nie blokuje klientów kierowanych bezpośrednio na port proxy Fiddler.
- Projekt nigdy nie generuje, nie instaluje ani nie dodaje zaufanych certyfikatów TLS, ani nie modyfikuje reguł Zapory systemu Windows czy tras sieciowych. Odszyfrowywanie HTTPS konfiguruje się wyłącznie w Fiddler Classic.
- `scripts/install.ps1` weryfikuje skrót SHA-256 zasobu GitHub przed uruchomieniem `fiddler-classic-cli.exe` (oraz wymaga zgodnego wpisu w `SHA256SUMS` dla lokalnych instalacji z ZIP). O ile nie ustawiono `-SkipSkills`, uruchamia pierwsze dostępne narzędzie `pnpx`, `pnpm`, `npx` lub `corepack` w `PATH`, aby zainstalować agent skill. Uruchamiaj wyłącznie wydania i skrypty z zaufanych źródeł.

## Zmiany ruchu

- Reguły AutoResponder są przekazywane bezpośrednio do Fiddler Classic. Natywne akcje mogą przekierowywać, opóźniać, odrzucać, generować odpowiedzi lub odczytywać pliki dostępne dla bieżącego użytkownika systemu Windows. Przejrzyj reguły proponowane przez agenta przed ich włączeniem.
- Punkty przerwania wstrzymują i edytują bieżące żądania lub odpowiedzi przed przekazaniem dalej. Zarządzane wyzwalacze są domyślnie jednorazowe i zwalniają wstrzymany ruch po ograniczonym czasie wstrzymania; ręczne wstrzymania ustawione w Fiddler nie mają limitu czasu po stronie mostu.
- Operacje niszczące (`app close|restart`, czyszczenie sesji lub reguł, usuwanie reguł, nadpisywanie SAZ/FARX/eksportów, przerywanie punktów przerwania, cofanie tokenów, rozłączanie klientów oraz włączanie zdalnego lub nieuwierzytelnionego HTTP) wymagają wyraźnego potwierdzenia (`--yes` w CLI lub argumentu potwierdzenia w MCP).
- `app close` i `app restart` weryfikują własność procesu przez bieżącego użytkownika, żądają normalnego zamknięcia okna i nigdy nie wymuszają zabicia Fiddler ani nie zamykają natywnych okien dialogowych.
- `daemon stop` i automatyczne zamykanie po bezczynności nie cofają tokenów ani nie wyłączają zapisanych zasad startu HTTP; wyłącz zarządzaną usługę lub cofnij poświadczenia, aby zakończyć dostęp.
