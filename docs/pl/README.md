# Fiddler Classic CLI

[English](../../README.md) | [简体中文](../zh-Hans/README.md) | [繁體中文](../zh-Hant/README.md) | [日本語](../ja/README.md) | [한국어](../ko/README.md) | [Deutsch](../de/README.md) | [Français](../fr/README.md) | [Español](../es/README.md) | [Português (Brasil)](../pt-BR/README.md) | [Русский](../ru/README.md) | [Italiano](../it/README.md) | **Polski** | [Türkçe](../tr/README.md) | [Čeština](../cs/README.md)

Interfejs wiersza poleceń i serwer MCP dla Fiddler Classic 5.x i 6.x w systemie Windows. Badaj przechwycony ruch, powtarzaj żądania, edytuj reguły AutoResponder i steruj punktami przerwania ze skryptów lub przez agentów AI.

Projekt nie jest powiązany z Progress Telerik. Fiddler Classic pozostaje silnikiem przechwytywania.

![Fiddler Classic z Fiddler Classic CLI wyświetlającym i badającym przechwyconą sesję](../images/cli-sessions-preview.webp)

## Wymagania

- Windows x64
- Fiddler Classic 5.x lub 6.x

## Instalacja

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Pobiera `fiddler-classic-cli.exe` z najnowszego wydania GitHub, weryfikuje skrót SHA-256, instaluje plik w `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`, aktualizuje zmienną `PATH` użytkownika, instaluje rozszerzenie Fiddler oraz instaluje agent skill, gdy dostępne jest `pnpx`, `pnpm`, `npx` lub `corepack` (użyj `-SkipSkills`, aby pominąć). Przejrzyj [install.ps1](../../scripts/install.ps1) przed uruchomieniem.

Uruchom ponownie Fiddler Classic po instalacji. Przy pierwszym uruchomieniu Fiddler może poprosić o zatwierdzenie dwóch niezweryfikowanych plików rozszerzenia (`FiddlerClassicCLI.Bridge.dll` oraz `FiddlerClassicCLI.Protocol.dll`). Zatwierdź je, a następnie sprawdź połączenie:

```powershell
# Sprawdź instalację Fiddler, pliki rozszerzenia i lokalne połączenie
fiddler-classic-cli doctor

# Wyświetl stan przechwytywania Fiddler i bieżącą liczbę sesji
fiddler-classic-cli status
```

Zobacz [instalację](./installation.md), aby poznać instalację offline, własne ścieżki i weryfikację za pomocą `gh attestation verify`.

## Szybki start

Przechwytuj i badaj ruch:

```powershell
# Uruchom Fiddler Classic bez podłączania systemowego proxy
fiddler-classic-cli app open

# Podłącz Fiddler Classic jako systemowe proxy systemu Windows
fiddler-classic-cli capture start

# Wyświetl przechwycone sesje dla wybranego hosta
fiddler-classic-cli sessions list --host example.test

# Wyświetl metadane i uporządkowane nagłówki sesji 1
fiddler-classic-cli sessions show 1

# Zapisz surową treść odpowiedzi sesji 1 na dysk
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# Odłącz Fiddler Classic od systemowego proxy systemu Windows
fiddler-classic-cli capture stop
```

Filtruj nieudane wywołania i obserwuj nowy ruch:

```powershell
# Wyświetl do 20 przerwanych sesji lub sesji HTTP 400+ dla hosta
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# Podsumuj liczbę sesji, rozmiary i czasy bez odczytywania treści
fiddler-classic-cli sessions list --host api.example.test --summary

# Strumieniuj 5 kolejnych ukończonych sesji POST jako JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

Powtarzaj, porównuj i eksportuj sesje:

```powershell
# Powtórz sesję 42 bez nagłówków warunkowych i poczekaj na zakończenie
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Porównaj metadane, nagłówki, czasy i skróty treści dwóch sesji
fiddler-classic-cli sessions diff 41 42

# Wyeksportuj sesję 42 jako polecenie cURL
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# Wyeksportuj pasujące sesje jako archiwum HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

Zastąp odpowiedź endpointu przez AutoResponder:

```powershell
# Dodaj regułę zwracającą HTTP 200 dla dokładnego adresu URL
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Lokalna zaślepka"

# Włącz AutoResponder z przekazywaniem niedopasowanych żądań do sieci
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

Wstrzymaj i zmodyfikuj bieżące żądanie za pomocą punktu przerwania:

```powershell
# Uzbrój jednorazowy punkt przerwania żądania z wstrzymaniem do 60 sekund
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Czekaj do 30 sekund na wstrzymanie pasującego żądania
fiddler-classic-cli breakpoints wait --timeout 30

# Dodaj nagłówek i podmień treść wstrzymanego punktu przerwania bp-1
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# Wznów wstrzymany punkt przerwania bp-1
fiddler-classic-cli breakpoints resume bp-1
```

Więcej przykładów znajdziesz w [dokumentacji CLI](./cli.md).

## Polecenia

Uruchom `fiddler-classic-cli` lub dowolne podpolecenie bez argumentów, aby wyświetlić pomoc. Dodaj `--json` dla wyjścia maszynowego lub `--locale system|en|zh-Hans|zh-Hant|ja|ko|de|fr|es|pt-BR|ru|it|pl|tr|cs`, aby zmienić język dla jednego wywołania.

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

Najważniejsze zasady:

- `sessions list` zwraca domyślnie 100 sesji (maks. 1000), a `--summary` agreguje liczby, rozmiary i czasy bez odczytu nagłówków i treści.
- `sessions show` wyświetla metadane i nagłówki w oryginalnej kolejności bez odczytu treści.
- `sessions body` oraz `sessions websocket ... get` przesyłają surowe bajty; `--output -` zapisuje na stdout wyłącznie bajty ładunku.
- `sessions export` zapisuje w formacie `curl`, `raw-http` lub `har`.
- `app open` uruchamia Fiddler z `-noattach`; `app close` i `app restart` proszą o normalne zamknięcie okna po potwierdzeniu.
- Polecenia niszczące wymagają potwierdzenia (`--yes` w trybie nieinteraktywnym).

Zobacz [dokumentację CLI](./cli.md), aby poznać flagi, filtry i kody wyjścia.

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

Uruchom pierwszoplanowy serwer loopback (zawsze wymaga tokena bearer z `config token show`):

```powershell
fiddler-classic-cli mcp http
```

Lub użyj trwałego nasłuchu demona (domyślnie wyłączony i tylko loopback):

```powershell
# Skonfiguruj zarządzany nasłuch MCP HTTP na porcie loopback 8877
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# Uruchom zarządzany nasłuch MCP HTTP
fiddler-classic-cli mcp service enable

# Utwórz nazwane poświadczenie klienta i wyświetl jego token bearer raz
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### Narzędzia

- Inspekcja: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Akcje: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Punkty przerwania: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

Narzędzia zwracające ładunki przesyłają porcje po 64 KiB osobno od metadanych.

## Panel Fiddler

Rozszerzenie dodaje kartę `Fiddler Classic CLI` wewnątrz Fiddler Classic (`Tools -> Fiddler Classic CLI`) do zarządzania trwałym nasłuchem MCP HTTP, autoryzowanymi klientami, aktywnymi połączeniami, potokami nazwanymi, językiem i zasadą zamykania demona.

![Karta MCP w panelu Fiddler Classic CLI](../images/gui-mcp-tab.webp)

![Karta Ustawienia w panelu Fiddler Classic CLI](../images/gui-settings-tab.webp)

Zobacz [przewodnik po panelu Fiddler](./gui.md), aby poznać wszystkie opcje w kartach `MCP`, `Potoki nazwane` i `Ustawienia`.

## Umiejętności

Agent Skill znajduje się w [skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md). Skrypt `install.ps1` instaluje go automatycznie, gdy w `PATH` znajduje się `pnpx`, `pnpm`, `npx` lub `corepack` (pomiń przez `-SkipSkills`), albo możesz zainstalować go ręcznie:

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## Bezpieczeństwo

Przechwycony ruch nigdy nie jest cenzurowany ani modyfikowany, więc dane wyjściowe mogą zawierać hasła, pliki cookie i tokeny. Traktuj stdout, eksporty i pliki SAZ jako dane wrażliwe.

- Lokalne IPC i zapisane tokeny są ograniczone do bieżącego użytkownika systemu Windows.
- Zdalne nasłuchy MCP HTTP i tryb anonimowy `none` wymagają wyraźnego potwierdzenia.
- `capture start|stop` przełącza wyłącznie systemowe proxy systemu Windows i nigdy nie instaluje ani nie dodaje zaufanych certyfikatów.

Zobacz [SECURITY.md](./SECURITY.md) (polityka bezpieczeństwa), [PRIVACY.md](./PRIVACY.md) (prywatność) oraz [CONTRIBUTING.md](./CONTRIBUTING.md) (współtworzenie).

## Dokumentacja

- [Instalacja](./installation.md)
- [Panel Fiddler](./gui.md)
- [Dokumentacja CLI](./cli.md)
- [Typy funkcji](./feature-types.md)

## Kompilacja

Wymaga .NET 10 SDK oraz lokalnej instalacji Fiddler Classic (przekaż `-p:FiddlerInstallDir="C:\path\to\Fiddler"`, jeśli zainstalowano poza domyślną ścieżką):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Zainstaluj lokalną kompilację za pomocą `./scripts/install-local.ps1`.

## Licencja

Copyright 2026 SpecterShell. [Apache License 2.0](../../LICENSE).
