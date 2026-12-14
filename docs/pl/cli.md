# Dokumentacja CLI

[English](../en/cli.md) | [简体中文](../zh-Hans/cli.md) | [繁體中文](../zh-Hant/cli.md) | [日本語](../ja/cli.md) | [한국어](../ko/cli.md) | [Deutsch](../de/cli.md) | [Français](../fr/cli.md) | [Español](../es/cli.md) | [Português (Brasil)](../pt-BR/cli.md) | [Русский](../ru/cli.md) | [Italiano](../it/cli.md) | **Polski** | [Türkçe](../tr/cli.md) | [Čeština](../cs/cli.md)

Powrót do [README](./README.md) | [Instalacja](./installation.md) | [Typy funkcji](./feature-types.md)

## Podstawy

Uruchom `fiddler-classic-cli` lub dowolne podpolecenie bez argumentów, aby wyświetlić pomoc. Przekaż `--version`, aby sprawdzić zainstalowaną wersję.

Opcje globalne działają dla każdego polecenia:

- `--json`: zapisuje strukturalny JSON na stdout (błędy pozostają w JSON po angielsku).
- `--locale system|en|zh-Hans|zh-Hant|ja|ko|de|fr|es|pt-BR|ru|it|pl|tr|cs`: nadpisuje język czytelnego wyjścia dla jednego polecenia.

Strumienie wyjścia:

- stdout zawiera wyłącznie zadeklarowane wyjście (tabele, `--json`, surowe bajty z `--output -` lub `mcp stdio`).
- stderr zawiera błędy i diagnostykę.
- Wartości argumentów zaczynające się od `@` pozostają dosłowne (pliki odpowiedzi są wyłączone).
- Polecenia niszczące wymagają potwierdzenia; w skryptach przekaż `--yes` (`-y`).
- Przekierowany stdout oraz `NO_COLOR` renderują zwykłe tabele ASCII; wąskie terminale przełączają się na pionowe rekordy.

## Język

Konfiguruj język wyświetlania (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` lub `cs`) zapisany w polu `Locale` pliku `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` dla CLI oraz panelu Fiddler.

```powershell
# Wyświetl zapisany i aktywny język wyświetlania
fiddler-classic-cli config locale show

# Zapisz język polski jako domyślny
fiddler-classic-cli config locale set pl

# Nadpisz język wyświetlania dla pojedynczego polecenia
fiddler-classic-cli status --locale en
```

## Diagnostyka

Sprawdzaj lokalną konfigurację Fiddler Classic, stan połączenia i stan przechwytywania.

```powershell
# Wykonaj wszystkie lokalne testy środowiska i połączenia
fiddler-classic-cli doctor

# Zapisz raport diagnostyczny zawierający tylko metadane bez ruchu i tokenów
fiddler-classic-cli doctor --output report.json

# Wyświetl bieżący stan przechwytywania, port proxy i liczbę sesji
fiddler-classic-cli status
```

## Aplikacja Fiddler

Zarządzaj procesami Fiddler Classic bieżącego użytkownika bez wymuszonego zabijania i bez automatycznego zamykania natywnych okien dialogowych.

```powershell
# Wyświetl zainstalowane pliki wykonywalne Fiddler Classic i działające procesy
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# Uruchom Fiddler Classic z flagą -noattach
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# Wyślij żądanie normalnego zamknięcia okna działającego procesu Fiddler Classic
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# Zamknij i ponownie uruchom Fiddler Classic z flagą -noattach
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## Przechwytywanie

Przełączaj przechwytywanie systemowego proxy systemu Windows przez Fiddler Classic bez instalowania ani dodawania zaufanych certyfikatów.

```powershell
# Podłącz Fiddler Classic do systemowego proxy systemu Windows
fiddler-classic-cli capture start

# Odłącz Fiddler Classic od systemowego proxy systemu Windows
fiddler-classic-cli capture stop
```

## Sesje

Badaj, obserwuj, powtarzaj, archiwizuj i zarządzaj przechwyconymi sesjami HTTP(S) oraz ramkami WebSocket. Ładunki nigdy nie są dekodowane ani cenzurowane, a ścieżki `.saz` muszą być bezwzględne.

```powershell
# Wyświetl przechwycone sesje lub agreguj liczby, rozmiary i czasy (--summary)
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# Obserwuj nowo ukończone sesje do limitu czasu lub liczby
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# Wyświetl metadane sesji i uporządkowane nagłówki bez odczytywania treści
fiddler-classic-cli sessions show <session-id>

# Zapisz surową treść żądania lub odpowiedzi do pliku albo na stdout (-)
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# Porównaj metadane, nagłówki, czasy i skróty treści dwóch sesji
fiddler-classic-cli sessions diff <left-id> <right-id>

# Wyczyść wszystkie sesje z Fiddler Classic
fiddler-classic-cli sessions clear --yes

# Usuń wskazane identyfikatory sesji z Fiddler Classic
fiddler-classic-cli sessions remove --ids 1 2 --yes

# Zapisz wszystkie lub wybrane sesje do archiwum SAZ
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# Wczytaj sesje z archiwum SAZ do Fiddler Classic
fiddler-classic-cli sessions load <absolute-path.saz>

# Powtórz przechwyconą sesję przez Fiddler Classic
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# Wyświetl przechwycone ramki WebSocket dla sesji tunelu
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# Zapisz surowy ładunek ramki WebSocket do pliku albo na stdout (-)
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

Przykłady:

```powershell
# Znajdź wolne, kończące się błędem odpowiedzi API
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# Sprawdź metadane i nagłówki sesji 42
fiddler-classic-cli sessions show 42

# Zapisz surową treść odpowiedzi sesji 42 na dysk
fiddler-classic-cli sessions body 42 --direction response --output response.json

# Strumieniuj surowe bajty odpowiedzi sesji 42 na stdout
fiddler-classic-cli sessions body 42 --direction response --output -

# Obserwuj 3 kolejne ukończone żądania POST jako JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# Powtórz sesję 42 bez nagłówków warunkowych i poczekaj na zakończenie
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Porównaj oryginalną i powtórzoną sesję
fiddler-classic-cli sessions diff 42 43

# Zapisz wybrane sesje do archiwum SAZ
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# Wyświetl pierwsze 20 ramek WebSocket w sesji 50
fiddler-classic-cli sessions websocket 50 list --limit 20

# Wyeksportuj ładunek ramki 0 z sesji 50
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## Filtry

Opcje filtrowania wspólne dla `sessions list`, `sessions watch` oraz eksportu HAR w `sessions export`:

| Opcja | Znaczenie |
| --- | --- |
| `--min-id`, `--max-id` | Zakres identyfikatorów sesji włącznie (`list` i `export` HAR). |
| `--method` | Dokładna metoda HTTP. |
| `--host` | Fragment nazwy hosta. |
| `--url` | Fragment pełnego adresu URL. |
| `--status` | Dokładny kod stanu HTTP. |
| `--content-type` | Fragment nagłówka `Content-Type` odpowiedzi. |
| `--process` | Fragment nazwy procesu klienta. |
| `--header-name`, `--header-value` | Dokładna nazwa nagłówka / fragment wartości nagłówka (żądania lub odpowiedzi). |
| `--min-duration-ms`, `--max-duration-ms` | Zakres czasu trwania w milisekundach. |
| `--protocol` | Dokładny ciąg protokołu (na przykład `HTTP/1.1`). |
| `--min-body-bytes`, `--max-body-bytes` | Łączny zakres rozmiaru treści żądania i odpowiedzi w bajtach. |
| `--errors-only`, `--successful-only` | Tylko sesje przerwane lub HTTP 400+, albo ich wykluczenie (wzajemnie wykluczające). |
| `--body-contains` | Dokładny podciąg UTF-8 w ograniczonym prefiksie treści. |
| `--body-direction` | Strona przeszukiwania treści: `request` lub `response` (domyślnie `response`). |
| `--body-search-bytes` | Maksymalna liczba bajtów prefiksu przeszukiwanych na sesję (domyślnie 65 536, maks. 1 048 576). |

## Eksporty

Eksportuj przechwycony ruch do `curl`, `raw-http` lub HAR 1.2 bez cenzurowania nagłówków i treści.

```powershell
# Wyeksportuj jedną sesję jako polecenie cURL lub surowe żądanie HTTP
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# Wyeksportuj przefiltrowane sesje jako plik HAR 1.2
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

Przykłady:

```powershell
# Wypisz polecenie cURL dla sesji 42 na stdout
fiddler-classic-cli sessions export 42 --format curl --output -

# Zapisz dokładne przechwycone żądanie sieciowe dla sesji 42
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# Wyeksportuj do 50 pasujących sesji do pliku HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# Wyeksportuj pojedynczą sesję do HAR 1.2 przy użyciu włącznych granic ID
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## Żądania

Wysyłaj żądania `http://` lub `https://` przez Fiddler Classic (`--body` i `--body-file` wzajemnie się wykluczają, maks. 4 MiB).

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

Przykłady:

```powershell
# Wyślij żądanie GET i poczekaj na przechwyconą sesję
fiddler-classic-cli request send https://api.example.test/health --wait

# Wyślij żądanie JSON POST z treścią w wierszu poleceń
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# Prześlij plik binarny metodą PUT
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

Zarządzaj przełącznikami i uporządkowanymi regułami Fiddler Classic AutoResponder (maks. 5000 reguł ocenianych bezpośrednio przez Fiddler).

```powershell
# Wyświetl przełączniki AutoResponder i liczbę reguł
fiddler-classic-cli autoresponder status

# Zaktualizuj globalne przełączniki AutoResponder
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# Wyświetl reguły w kolejności oceny
fiddler-classic-cli autoresponder rules list

# Dopisz regułę dopasowania/akcji
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# Zaktualizuj pola istniejącej reguły
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# Przenieś regułę na indeks liczony od zera
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# Usuń jedną regułę
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# Wyczyść wszystkie reguły AutoResponder
fiddler-classic-cli autoresponder rules clear --yes

# Zapisz wszystkie reguły do pliku FARX
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# Wczytaj lub zastąp reguły z pliku FARX
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

Przykłady:

```powershell
# Dodaj regułę zwracającą lokalny plik z opóźnieniem 150 ms
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Lokalne flagi" --latency-ms 150

# Włącz AutoResponder z przekazywaniem i opóźnieniem reguł
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# Sprawdź aktywne reguły i ich identyfikatory
fiddler-classic-cli autoresponder rules list

# Utwórz kopię zapasową wszystkich reguł AutoResponder w pliku FARX
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## Punkty przerwania

Wstrzymuj, edytuj, wznawiaj lub przerywaj bieżący ruch w Fiddler Classic (domyślnie jednorazowe, domyślny czas wstrzymania 30 s / maks. 300 s, maks. 128 wyzwalaczy i 128 oczekujących wstrzymań).

```powershell
# Wyświetl aktywne wyzwalacze i obecnie wstrzymane sesje
fiddler-classic-cli breakpoints status

# Wyświetl aktywne wyzwalacze punktów przerwania
fiddler-classic-cli breakpoints arms

# Uzbrój punkt przerwania żądania lub odpowiedzi
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# Usuń aktywny wyzwalacz bez wznawiania już wstrzymanych sesji
fiddler-classic-cli breakpoints disarm <arm-id>

# Wyświetl obecnie wstrzymane punkty przerwania
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# Czekaj na nowo wstrzymany punkt przerwania po kursorze sekwencji
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# Wyświetl metadane i nagłówki wstrzymanego punktu przerwania
fiddler-classic-cli breakpoints show <breakpoint-id>

# Zmodyfikuj wstrzymane żądanie lub odpowiedź przed wznowieniem
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# Wznów wstrzymaną sesję
fiddler-classic-cli breakpoints resume <breakpoint-id>

# Przerwij wstrzymaną sesję
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

Przykłady:

```powershell
# Uzbrój jednorazowy punkt przerwania żądania dla wywołań POST
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Czekaj do 30 sekund na wstrzymanie pasującego żądania
fiddler-classic-cli breakpoints wait --timeout 30

# Sprawdź wstrzymane żądanie
fiddler-classic-cli breakpoints show bp-1

# Dodaj nagłówek i usuń If-None-Match
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# Wznów zmodyfikowane żądanie
fiddler-classic-cli breakpoints resume bp-1

# Uzbrój punkt przerwania odpowiedzi dla HTTP 500
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# Poczekaj na wstrzymanie odpowiedzi 500
fiddler-classic-cli breakpoints wait --timeout 30

# Zastąp kod stanu i treść odpowiedzi
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# Wznów zmodyfikowaną odpowiedź
fiddler-classic-cli breakpoints resume bp-2
```

## Demon

Steruj demonem działającym w tle, który przekazuje żądania i hostuje zarządzane HTTP (automatyczne zamykanie domyślnie `never`; `idle` przyjmuje od `1` do `10080` minut).

```powershell
# Uruchom demona w tle, jeśli nie działa
fiddler-classic-cli daemon start

# Wyświetl stan procesu demona, potoku i zasady zamykania
fiddler-classic-cli daemon status

# Zatrzymaj demona w tle oraz jego nasłuch MCP HTTP
fiddler-classic-cli daemon stop

# Skonfiguruj automatyczne zamykanie po bezczynności
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

Uruchamiaj pierwszoplanowe serwery MCP przez stdio lub loopback HTTP (narzędzia treści i WebSocket zwracają maks. 64 KiB na wywołanie).

Pierwszoplanowy serwer stdio:

```powershell
fiddler-classic-cli mcp stdio
```

Pierwszoplanowy serwer loopback HTTP i zarządzanie tokenem:

```powershell
# Uruchom pierwszoplanowy serwer MCP HTTP na loopback
fiddler-classic-cli mcp http [--port 8877]

# Wyświetl domyślny token bearer HTTP
fiddler-classic-cli config token show

# Wygeneruj i zapisz nowy domyślny token bearer HTTP
fiddler-classic-cli config token rotate
```

Grupy narzędzi MCP (łącznie 36 narzędzi):

- Inspekcja: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Akcje: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Punkty przerwania: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

## Zarządzane HTTP

Zarządzaj nasłuchem MCP HTTP należącym do demona, klientami i połączeniami (domyślnie wyłączony i tylko loopback, `--authentication non-loopback`, zawsze odrzuca nagłówki `Origin` przeglądarek).

```powershell
# Wyświetl zapisany i bieżący stan zarządzanego nasłuchu HTTP
fiddler-classic-cli mcp service status

# Skonfiguruj tryb nasłuchu, adresy, port, zasadę startu i uwierzytelnianie
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# Włącz i uruchom zarządzany nasłuch HTTP
fiddler-classic-cli mcp service enable [--yes]

# Wyłącz i zatrzymaj zarządzany nasłuch HTTP
fiddler-classic-cli mcp service disable [--yes]

# Wyświetl autoryzowanych nazwanych klientów bez wyświetlania tokenów
fiddler-classic-cli mcp clients list

# Autoryzuj nazwanego klienta i jednorazowo wyświetl jego token bearer
fiddler-classic-cli mcp clients authorize --name "Local agent"

# Cofnij autoryzację nazwanego klienta i rozłącz jego aktywne połączenia
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# Wyświetl aktywne zarządzane połączenia HTTP
fiddler-classic-cli mcp connections list

# Rozłącz jedno aktywne zarządzane połączenie HTTP
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

Przykład:

```powershell
# Wymagaj tokenów bearer również na loopback i uruchamiaj automatycznie
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# Uruchom zarządzany nasłuch HTTP
fiddler-classic-cli mcp service enable

# Autoryzuj nazwanego klienta dla automatyzacji
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## Przykłady skryptów

Łącz `--json` z potokami PowerShell, aby automatyzować inspekcję sesji i punkty przerwania.

Sprawdź najnowszą sesję zakończoną błędem:

```powershell
# Pobierz najnowszą sesję z błędem jako JSON
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # Wyświetl nagłówki i metadane nieudanej sesji
    fiddler-classic-cli sessions show $id
    # Zapisz surową treść odpowiedzi do analizy
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

Dynamicznie zmień wstrzymane żądanie:

```powershell
# Uzbrój jednorazowy punkt przerwania żądania
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# Poczekaj na kolejne wstrzymane żądanie i odczytaj jego ID punktu przerwania
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # Dodaj nagłówek śledzący do wstrzymanego żądania
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # Wznów zmodyfikowane żądanie
    fiddler-classic-cli breakpoints resume $id
}
```

## Kody wyjścia

Kody wyjścia procesu zwracane przez wszystkie polecenia:

| Kod | Znaczenie |
| --- | --- |
| `0` | Sukces lub wyświetlenie pomocy. |
| `1` | Nieoczekiwany błąd wewnętrzny. |
| `2` | Nieprawidłowe argumenty, nieprawidłowe żądanie lub niezgodność protokołu. |
| `3` | Fiddler Classic nie jest zainstalowany. |
| `4` | Fiddler Classic, most lub demon jest niedostępny. |
| `5` | Operacja odrzucona, nie znaleziono elementu, konflikt lub brak potwierdzenia. |
| `6` | Przekroczono limit czasu operacji. |
