# Polityka prywatności

[English](../../PRIVACY.md) | [简体中文](../zh-Hans/PRIVACY.md) | [繁體中文](../zh-Hant/PRIVACY.md) | [日本語](../ja/PRIVACY.md) | [한국어](../ko/PRIVACY.md) | [Deutsch](../de/PRIVACY.md) | [Français](../fr/PRIVACY.md) | [Español](../es/PRIVACY.md) | [Português (Brasil)](../pt-BR/PRIVACY.md) | [Русский](../ru/PRIVACY.md) | [Italiano](../it/PRIVACY.md) | **Polski** | [Türkçe](../tr/PRIVACY.md) | [Čeština](../cs/PRIVACY.md)

## Telemetria

Fiddler Classic CLI nie zbiera telemetrii, statystyk, metryk użycia ani raportów awarii.

## Dane lokalne

Wszystkie pliki zapisywane przez Fiddler Classic CLI pozostają na Twoim komputerze w profilu bieżącego użytkownika systemu Windows:

| Ścieżka | Zawartość |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | Ustawienia MCP HTTP, domyślny token bearer, skróty SHA-256 tokenów nazwanych klientów, zasada zamykania demona oraz zapisana preferencja języka w polu `Locale` (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` lub `cs`). |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | Ścieżka i wersja zainstalowanego CLI używane przez panel Fiddler. |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | Zainstalowany plik `fiddler-classic-cli.exe`. |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | Wdrożone pliki `FiddlerClassicCLI.Bridge.dll` oraz `FiddlerClassicCLI.Protocol.dll`. |

Eksporty (`sessions export`, `sessions body`, `sessions websocket ... get`), archiwa (`sessions save`), kopie zapasowe reguł (`autoresponder rules save`) i raporty diagnostyczne (`doctor --output`) są zapisywane wyłącznie w jawnie wskazanych ścieżkach.

## Przechwycony ruch

Przechwycone sesje pozostają w Fiddler Classic do czasu ich odczytu, eksportu lub zapisania.

- Fiddler Classic CLI nigdy nie cenzuruje ani nie zmienia przechwyconych nagłówków, treści, plików cookie, tokenów ani ramek WebSocket.
- Demon działający w tle przechowuje w pamięci tylko minimalne metadane aktywnych połączeń i nigdy nie zapisuje przechwyconych adresów URL, nagłówków, tokenów ani treści.
- Gdy łączysz klienta MCP (np. agenta AI do kodowania), wszelkie metadane sesji, nagłówki i porcje ładunków zwracane przez narzędzia MCP są przekazywane temu klientowi oraz dostawcy modelu lub usłudze, z której korzysta.

## Połączenia sieciowe

Fiddler Classic CLI nie wykonuje własnych żądań sieciowych w tle. Połączenia zewnętrzne występują wyłącznie w następujących sytuacjach:

- Uruchomienie `scripts/install.ps1` pobiera `fiddler-classic-cli.exe` (oraz zlokalizowane komunikaty instalatora przy uruchomieniu samodzielnym) z serwisu GitHub. Jeśli nie podano `-SkipSkills`, wywołuje również `pnpx`, `pnpm`, `npx` lub `corepack`, aby uruchomić zewnętrzne CLI `skills`, które łączy się z npm i GitHub zgodnie z własną polityką prywatności.
- Uruchomienie `request send` lub `sessions replay` wysyła ruch przez Fiddler Classic na wybrane docelowe adresy URL.
- Włączenie zdalnych adresów nasłuchu `mcp service` udostępnia nasłuch HTTP na skonfigurowanych interfejsach.
- Sam Fiddler Classic jest odrębnym produktem Progress Telerik z własną polityką prywatności i mechanizmem sprawdzania aktualizacji.

## Diagnostyka

`doctor --output` zapisuje plik JSON zawierający wyłącznie metadane: wersje, możliwości, stan nasłuchu i stałe komunikaty błędów. Wyklucza przechwycony ruch, tokeny, nazwy klientów, adresy LAN, ścieżki lokalne i surowe treści wyjątków. Przejrzyj plik przed jego publicznym udostępnieniem.

## Usuwanie danych

1. Zatrzymaj demona (`fiddler-classic-cli daemon stop`) i odinstaluj rozszerzenie (`fiddler-classic-cli bridge uninstall --yes`).
2. Usuń `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` oraz `%LOCALAPPDATA%\FiddlerClassicCLI`.
3. Usuń wszelkie zapisane pliki `.saz`, `.farx`, eksporty i pliki diagnostyczne.

## Kontakt

W sprawach prywatności lub bezpieczeństwa otwórz [zgłoszenie GitHub](https://github.com/SpecterShell/FiddlerClassicCLI/issues) lub skorzystaj z [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new) dla zgłoszeń wrażliwych.
