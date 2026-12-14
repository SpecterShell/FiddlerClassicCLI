# Panel Fiddler

[English](../en/gui.md) | [简体中文](../zh-Hans/gui.md) | [繁體中文](../zh-Hant/gui.md) | [日本語](../ja/gui.md) | [한국어](../ko/gui.md) | [Deutsch](../de/gui.md) | [Français](../fr/gui.md) | [Español](../es/gui.md) | [Português (Brasil)](../pt-BR/gui.md) | [Русский](../ru/gui.md) | [Italiano](../it/gui.md) | **Polski** | [Türkçe](../tr/gui.md) | [Čeština](../cs/gui.md)

Powrót do [README](./README.md) | [Instalacja](./installation.md) | [Dokumentacja CLI](./cli.md) | [Typy funkcji](./feature-types.md)

Po instalacji rozszerzenie dodaje kartę `Fiddler Classic CLI` wewnątrz Fiddler Classic (dostępną także w `Tools -> Fiddler Classic CLI`). Zarządza trwałym demonem i nasłuchem MCP HTTP poprzez trzy podkarty: `MCP`, `Potoki nazwane` i `Ustawienia`.

## MCP

![Karta MCP w panelu Fiddler Classic CLI](../images/gui-mcp-tab.webp)

Konfiguruj zarządzany nasłuch MCP HTTP, kopiuj adresy URL punktów końcowych oraz zarządzaj klientami i aktywnymi połączeniami:

- **Włącz MCP HTTP**: uruchamia lub zatrzymuje nasłuch MCP HTTP obsługiwany przez demona. Zdalny dostęp, wyłączenie uwierzytelniania oraz rozłączenie aktywnych klientów wymagają potwierdzenia.
- **Nasłuch**: wybiera lokalne adresy, na których nasłuchuje usługa:
  - `loopback`: nasłuchuje wyłącznie na `127.0.0.1` (domyślnie).
  - `wszystkie`: nasłuchuje na loopback oraz wszystkich aktywnych lokalnych interfejsach IPv4.
  - `wybrane`: pozwala zaznaczyć na liście do 16 lokalnych kart IPv4 (zapisane adresy pozostają na liście nawet wtedy, gdy karta jest niedostępna).
- **Port**: port TCP nasłuchu (od `1` do `65535`, domyślnie `8877`).
- **Zastosuj / Odrzuć / Odśwież**: zapisuje niezapisane zmiany nasłuchu (restartując go, jeśli jest włączony), przywraca niezapisane zmiany lub odświeża stan, klientów i połączenia. Niezapisane zmiany trzeba zastosować lub odrzucić przed włączeniem MCP HTTP.
- **Adresy MCP**: wyświetla adres URL loopback do skopiowania oraz, przy nasłuchu poza loopback, adresy URL IPv4 LAN do skopiowania.
- **Autoryzowani klienci**: wyświetla domyślny token CLI oraz nazwanych klientów z czasem utworzenia, czasem ostatniej aktywności i liczbą aktywnych połączeń.
  - `Autoryzuj klienta`: tworzy nazwanego klienta (od `1` do `64` znaków) i pokazuje jego token bearer jeden raz.
  - `Cofnij`: cofa autoryzację wybranego klienta i rozłącza jego aktywne połączenia.
  - `Odnów token CLI`: zastępuje domyślny token bearer CLI i rozłącza korzystających z niego klientów.
- **Aktywne połączenia**: wyświetla otwarte połączenia transportowe HTTP ze zdalnym punktem końcowym, stanem autoryzacji (`autoryzowane`, `anonimowe`, `oczekujące`, `odrzucone` lub `mieszane`), nazwami klientów, znacznikami czasu, liczbą żądań oraz akcją `Rozłącz`.

## Potoki nazwane

![Karta Potoki nazwane w panelu Fiddler Classic CLI](../images/gui-named-pipes-tab.webp)

Diagnostyka tylko do odczytu dla lokalnego IPC:

- **Most**: wyświetla stan nasłuchu mostu (`Nasłuchuje`, `Uruchamianie`, `Ponawia`, `Zatrzymany` lub `Niedostępny`) oraz ścieżkę jego potoku nazwanego do skopiowania.
- **Demon**: wyświetla, czy potok demona CLI odpowiada, ścieżkę jego potoku nazwanego do skopiowania oraz identyfikator procesu demona (`PID`).
- **Protokoły**: wyświetla wersje protokołów potoków nazwanych mostu i demona.
- **Dostęp**: potwierdza, że potoki nazwane są ograniczone wyłącznie do bieżącego użytkownika Windows.
- **Odśwież potoki**: sprawdza stan potoków bez uruchamiania demona i bez zmiany ustawień nasłuchu.

## Ustawienia

![Karta Ustawienia w panelu Fiddler Classic CLI](../images/gui-settings-tab.webp)

Konfiguruj język, domyślne ustawienia uruchamiania i uwierzytelniania MCP oraz cykl życia demona:

- **Język**: wybiera `System` lub jeden z 14 obsługiwanych języków (`English`, `简体中文`, `繁體中文`, `日本語`, `한국어`, `Deutsch`, `Français`, `Español`, `Português (Brasil)`, `Русский`, `Italiano`, `Polski`, `Türkçe`, `Čeština`). `Zastosuj język` zapisuje wartość `Locale` w `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` i natychmiast aktualizuje panel bez zmiany języka interfejsu samego Fiddler Classic.
- **Ustawienia MCP**:
  - `Uruchamianie`: określa, czy MCP HTTP uruchamia się jako `włączone`, `wyłączone` czy przywraca `ostatni stan` przy załadowaniu Fiddler lub starcie demona.
  - `Uwierzytelnianie`: wybiera `Poza loopback` (domyślnie: połączenia loopback do loopback pomijają uwierzytelnianie bearer, a pozostałe wymagają tokena), `Dla wszystkich` (uwierzytelnia także połączenia loopback) lub `Brak` (daje pełny dostęp MCP każdemu osiągalnemu klientowi). Wyłącz MCP HTTP przed zmianą trybu uwierzytelniania.
  - `Zapisz opcje` / `Odrzuć opcje`: zapisuje lub cofa zmiany uruchamiania i uwierzytelniania.
- **Demon**:
  - Wyświetla bieżący stan demona, czas bezczynności i liczbę aktywnych operacji.
  - `Zamykanie`: wybiera `nigdy` (działa aż do ręcznego zatrzymania) lub `bezczynność` (zatrzymuje się po skonfigurowanym okresie bezczynności, gdy nie ma aktywnej pracy CLI ani żądań MCP).
  - `Bezcz. (min)`: limit bezczynności w minutach (od `1` do `10080`, domyślnie `30`) używany z opcją `bezczynność`.
  - `Zapisz zasadę` / `Odrzuć zasadę`: zapisuje lub cofa zmiany zasady zamykania.
  - `Uruchom demona` / `Zatrzymaj demona`: uruchamia lub ponownie łączy z demonem, albo zatrzymuje demona i MCP HTTP po potwierdzeniu, pozostawiając Fiddler otwarty i zapisane ustawienia bez zmian.
- **Wersje**: wyświetla zainstalowane wersje Fiddler Classic, rozszerzenia mostu, protokołów komunikacji, skonfigurowanego hosta CLI i działającego demona.
- **Dokumentacja**: otwiera repozytorium GitHub oraz zlokalizowaną dokumentację dla aktywnego języka panelu.
