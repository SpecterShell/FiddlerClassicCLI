# Instalacja

[English](../en/installation.md) | [简体中文](../zh-Hans/installation.md) | [繁體中文](../zh-Hant/installation.md) | [日本語](../ja/installation.md) | [한국어](../ko/installation.md) | [Deutsch](../de/installation.md) | [Français](../fr/installation.md) | [Español](../es/installation.md) | [Português (Brasil)](../pt-BR/installation.md) | [Русский](../ru/installation.md) | [Italiano](../it/installation.md) | **Polski** | [Türkçe](../tr/installation.md) | [Čeština](../cs/installation.md)

Powrót do [README](./README.md) | [Panel Fiddler](./gui.md) | [Dokumentacja CLI](./cli.md) | [Typy funkcji](./feature-types.md)

## Wymagania

- Windows x64
- Fiddler Classic 5.x lub 6.x
- Windows PowerShell 5.1 lub PowerShell 7+ (dla skryptu instalacyjnego)

## Instalacja

Pobierz i uruchom [install.ps1](../../scripts/install.ps1):

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Aby sprawdzić skrypt przed uruchomieniem:

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

Instalator:

1. Pobiera `fiddler-classic-cli.exe` z najnowszego wydania GitHub i sprawdza skrót SHA-256.
2. Umieszcza go w `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`.
3. Dodaje ten katalog do zmiennej `PATH` użytkownika.
4. Kopiuje dwa zestawy rozszerzenia Fiddler (`FiddlerClassicCLI.Bridge.dll` i `FiddlerClassicCLI.Protocol.dll`) do `%USERPROFILE%\Documents\Fiddler2\Scripts`.
5. Instaluje agent skill `fiddler-classic-cli` przy użyciu pierwszego dostępnego narzędzia w `PATH` (`pnpx`, `pnpm`, `npx` lub `corepack`). Jeśli żadnego nie ma, pomija ten krok z komunikatem. W interaktywnym terminalu uruchamia CLI `skills` interaktywnie; z `-Json` lub przekierowanym I/O przekazuje `--global --yes`.

Nie uruchamia Fiddler Classic, nie instaluje usług systemu Windows i nie modyfikuje certyfikatów.

Uruchom ponownie Fiddler Classic po instalacji. Przy pierwszym starcie Fiddler może poprosić o zezwolenie na dwa niezweryfikowane pliki rozszerzenia (`FiddlerClassicCLI.Bridge.dll` i `FiddlerClassicCLI.Protocol.dll`). Zatwierdź je, a następnie sprawdź instalację:

```powershell
# Sprawdź instalację, rozszerzenie i lokalne połączenie
fiddler-classic-cli doctor

# Wyświetl stan proxy i sesji
fiddler-classic-cli status
```

## Opcje

Przekaż parametry do `install.ps1`, gdy potrzebujesz konkretnej wersji, katalogu lub wyjścia dla skryptów:

| Parametr | Domyślnie | Opis |
| --- | --- | --- |
| `-Version` | `latest` | Tag wydania do pobrania (na przykład `v0.1.0`). |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | Docelowy katalog instalacyjny. |
| `-PackagePath` | brak | Lokalny plik `fiddler-classic-cli.exe`, katalog publikacji lub archiwum ZIP wydania z plikiem `SHA256SUMS` obok. |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | Repozytorium GitHub `owner/name` do pobrania. |
| `-NoPathUpdate` | wyłączone | Pomija aktualizację zmiennej `PATH` użytkownika i sesji. |
| `-SkipBridge` | wyłączone | Instaluje tylko CLI bez wdrażania rozszerzenia Fiddler. |
| `-SkipSkills` | wyłączone | Pomija instalację agent skill przez `pnpx`, `pnpm`, `npx` lub `corepack`. |
| `-Json` | wyłączone | Zapisuje pojedyncze potwierdzenie JSON na stdout. |
| `-Locale` | `system` | Język komunikatów instalacji (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` lub `cs`). |

## Weryfikacja

Zweryfikuj pobrany plik wykonywalny względem poświadczeń pochodzenia kompilacji GitHub za pomocą GitHub CLI:

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

Każde wydanie zawiera także plik `SHA256SUMS` do sprawdzania sum kontrolnych offline.

## Instalacja offline

Umieść archiwum ZIP wydania i pasujący plik `SHA256SUMS` w tym samym katalogu, a następnie przekaż ZIP do `-PackagePath`:

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

Możesz także wskazać w `-PackagePath` bezpośrednio zaufany plik `fiddler-classic-cli.exe` lub lokalny katalog kompilacji.

## Aktualizacja

Uruchom `install.ps1` ponownie, aby zastąpić plik wykonywalny i odświeżyć rozszerzenie Fiddler. Jeśli Fiddler Classic działa, zatrzymaj demona (`fiddler-classic-cli daemon stop`) i uruchom ponownie Fiddler po aktualizacji, aby załadować nowe pliki rozszerzenia.

## Odinstalowanie

1. Zatrzymaj działającego w tle demona:

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. Usuń rozszerzenie Fiddler:

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. Uruchom ponownie Fiddler Classic, aby rozszerzenie nie było już ładowane.
4. Usuń `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` oraz wpis z `PATH` użytkownika.
5. Usuń `%LOCALAPPDATA%\FiddlerClassicCLI`, jeśli chcesz usunąć także zapisaną konfigurację, tokeny i preferencję języka.

## Panel Fiddler

Po załadowaniu rozszerzenie dodaje kartę `Fiddler Classic CLI` w Fiddler Classic z trzema podkartami:

- `MCP`: konfiguracja i przełączanie trwałego nasłuchu MCP HTTP, zarządzanie autoryzowanymi klientami oraz przeglądanie i rozłączanie aktywnych połączeń.
- `Potoki nazwane`: podgląd stanu potoków mostu i demona.
- `Ustawienia`: zmiana języka (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), konfiguracja uruchamiania i uwierzytelniania MCP oraz zasady zamykania demona, podgląd wersji i otwieranie dokumentacji.

Zobacz [przewodnik po panelu Fiddler](gui.md), aby zobaczyć zrzuty ekranu i szczegółowe opisy kontrolek.

## Kompilacja

Kompilacja ze źródeł wymaga .NET 10 SDK i lokalnej instalacji Fiddler Classic. Jeśli Fiddler jest zainstalowany poza domyślną ścieżką, przekaż `-p:FiddlerInstallDir="C:\path\to\Fiddler"`.

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Zainstaluj lokalne pliki publikacji dla bieżącego użytkownika:

```powershell
./scripts/install-local.ps1
```
