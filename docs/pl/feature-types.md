# Typy funkcji

[English](../en/feature-types.md) | [简体中文](../zh-Hans/feature-types.md) | [繁體中文](../zh-Hant/feature-types.md) | [日本語](../ja/feature-types.md) | [한국어](../ko/feature-types.md) | [Deutsch](../de/feature-types.md) | [Français](../fr/feature-types.md) | [Español](../es/feature-types.md) | [Português (Brasil)](../pt-BR/feature-types.md) | [Русский](../ru/feature-types.md) | [Italiano](../it/feature-types.md) | **Polski** | [Türkçe](../tr/feature-types.md) | [Čeština](../cs/feature-types.md)

Powrót do [README](./README.md) | [Instalacja](./installation.md) | [Dokumentacja CLI](./cli.md)

Każda publiczna funkcja Fiddler Classic CLI jest klasyfikowana według tego, jaka część jej działania pochodzi z samego Fiddler Classic, a jaka z kodu po stronie hosta.

## Typy

| Typ | Znaczenie |
| --- | --- |
| `Native` | Wywołuje Fiddler Classic bezpośrednio i pozostawia dopasowanie, reguły, powtarzanie, archiwizację lub proxy programowi Fiddler. |
| `Native adapter` | Opakowuje funkcję Fiddler Classic stabilnymi identyfikatorami, odczytem porcjowanym, limitami czasu lub ustrukturyzowanym wyjściem bez zastępowania silnika. |
| `Custom` | Realizuje analizę tylko do odczytu lub formatowanie eksportu na surowych danych przechwyconych przez Fiddler Classic. |
| `Hybrid` | Łączy natywny punkt zaczepienia lub akcję Fiddler z orkiestracją po stronie hosta, filtrowaniem lub ograniczonym oczekiwaniem. |
| `Host` | Działa poza Fiddler Classic (CLI, demon, serwery MCP, instalator, konfiguracja lub sterowanie procesami). |

## Macierz

| Obszar | Typ | Uwagi |
| --- | --- | --- |
| Przechwytywanie proxy (`capture start`, `capture stop`) | `Native` | Bezpośrednio przełącza podłączenie Fiddler Classic do systemowego proxy. |
| Archiwa SAZ (`sessions save`, `sessions load`) | `Native` | Korzysta z natywnej obsługi odczytu i zapisu SAZ w Fiddler Classic. |
| Powtarzanie i wysyłanie żądań (`sessions replay`, `request send`) | `Native` | Kolejkuje żądania przez Fiddler Classic; `--wait` dodaje ograniczone oczekiwanie (`Hybrid`). |
| Reguły AutoResponder i pliki `.farx` | `Native adapter` | Deleguje ocenę reguł oraz operacje `.farx` do Fiddler Classic, udostępniając stabilne ID reguł. |
| Punkty przerwania (`breakpoints *`) | `Hybrid` | Korzysta z haków żądań i odpowiedzi Fiddler Classic z ograniczonymi limitami wstrzymania, filtrami i zdalną modyfikacją. |
| Lista sesji, szczegóły, surowe treści, WebSocket | `Native adapter` | Tworzy migawki stanu sesji Fiddler z ograniczonymi stronami i porcjowanym odczytem surowych bajtów. |
| Obserwowanie sesji (`sessions watch`, `wait_for_network_request`) | `Hybrid` | Oczekuje na zdarzenia zakończenia sesji Fiddler z filtrowaniem i limitami czasu. |
| Podsumowanie, diff i eksporty (`curl`, `raw-http`, `har`) | `Custom` | Oblicza agregaty, różnice i pliki eksportu z niemodyfikowanych przechwyconych danych. |
| Sterowanie aplikacją Fiddler (`app detect`, `open`, `close`, `restart`) | `Host` | Bada, uruchamia (`-noattach`) i normalnie zamyka procesy Fiddler bieżącego użytkownika. |
| Instalacja mostu, demon, MCP stdio/HTTP, konfiguracja, `doctor` | `Host` | Zarządza lokalnymi plikami rozszerzenia, cyklem życia demona, transportami MCP, tokenami, językiem i diagnostyką. |
| Panel Fiddler (`MCP`, `Potoki nazwane`, `Ustawienia`) | `Hybrid` | Osadzony w Fiddler Classic; komunikuje się z lokalnym demonem w sprawie stanu i ustawień. |

## Testy na żywo

Domyślne `dotnet test` działa bez uruchamiania i modyfikowania Fiddler Classic. Testy integracyjne na żywo z Fiddler są włączane jawnie przez zmienne środowiskowe i przywracają stan początkowy po zakończeniu:

| Zmienna środowiskowa | Zakres |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | Sprawdzenia tylko do odczytu wobec uruchomionej instancji Fiddler Classic. |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | Testy na żywo powtarzania, wysyłania, AutoResponder i punktów przerwania. |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | Testy na żywo czyszczenia i usuwania sesji. |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | Testy na żywo przełączania systemowego proxy. |
| `FIDDLER_CLASSIC_PIPE_NAME` | Opcjonalna nazwa potoku do izolowanych testów. |
