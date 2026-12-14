# Установка

[English](../en/installation.md) | [简体中文](../zh-Hans/installation.md) | [繁體中文](../zh-Hant/installation.md) | [日本語](../ja/installation.md) | [한국어](../ko/installation.md) | [Deutsch](../de/installation.md) | [Français](../fr/installation.md) | [Español](../es/installation.md) | [Português (Brasil)](../pt-BR/installation.md) | **Русский** | [Italiano](../it/installation.md) | [Polski](../pl/installation.md) | [Türkçe](../tr/installation.md) | [Čeština](../cs/installation.md)

## Требования

- Windows x64
- Fiddler Classic 5.x или 6.x
- Windows PowerShell 5.1 или PowerShell 7+ (для скрипта установки)

## Установка

Скачайте и запустите [install.ps1](../../scripts/install.ps1):

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Чтобы просмотреть скрипт перед запуском:

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

Действия установщика:

1. Скачивает `fiddler-classic-cli.exe` из последнего релиза GitHub и проверяет SHA-256.
2. Размещает его в `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`.
3. Добавляет этот каталог в пользовательский `PATH`.
4. Копирует две сборки расширения Fiddler (`FiddlerClassicCLI.Bridge.dll` и `FiddlerClassicCLI.Protocol.dll`) в `%USERPROFILE%\Documents\Fiddler2\Scripts`.
5. Устанавливает навык агента `fiddler-classic-cli` с помощью первого доступного инструмента в `PATH` (`pnpx`, `pnpm`, `npx` или `corepack`). Если ни один не найден, шаг пропускается с уведомлением. В интерактивном терминале `skills` запускается интерактивно; при `-Json` или перенаправленном I/O передаются `--global --yes`.

Установщик не запускает Fiddler Classic, не устанавливает службы Windows и не изменяет сертификаты.

После установки перезапустите Fiddler Classic. При первом запуске Fiddler может попросить разрешить два неподписанных файла расширения (`FiddlerClassicCLI.Bridge.dll` и `FiddlerClassicCLI.Protocol.dll`). Подтвердите их и проверьте установку:

```powershell
# Проверить установку Fiddler, расширение и локальное подключение
fiddler-classic-cli doctor

# Показать состояние захвата и количество сессий
fiddler-classic-cli status
```

## Параметры

Передавайте параметры в `install.ps1`, если нужна конкретная версия, каталог или вывод для скриптов:

| Параметр | По умолчанию | Описание |
| --- | --- | --- |
| `-Version` | `latest` | Тег релиза для загрузки (например `v0.1.0`). |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | Целевой каталог установки. |
| `-PackagePath` | нет | Локальный `fiddler-classic-cli.exe`, каталог публикации или ZIP релиза с файлом `SHA256SUMS` рядом. |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | Репозиторий GitHub `owner/name` для загрузки. |
| `-NoPathUpdate` | выкл | Не обновлять пользовательский и сессионный `PATH`. |
| `-SkipBridge` | выкл | Установить только CLI без развертывания расширения Fiddler. |
| `-SkipSkills` | выкл | Пропустить установку навыка агента через `pnpx`, `pnpm`, `npx` или `corepack`. |
| `-Json` | выкл | Вывести единый JSON-отчет в stdout. |
| `-Locale` | `system` | Язык вывода установщика (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`). |

## Проверка

Проверьте скачанный исполняемый файл по аттестациям сборки GitHub с помощью GitHub CLI:

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

В каждом релизе также есть файл `SHA256SUMS` для автономной проверки контрольных сумм.

## Автономная установка

Поместите ZIP релиза и соответствующий файл `SHA256SUMS` в один каталог и передайте ZIP в `-PackagePath`:

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

В `-PackagePath` также можно напрямую указать доверенный `fiddler-classic-cli.exe` или каталог локальной сборки.

## Обновление

Запустите `install.ps1` снова, чтобы заменить исполняемый файл и обновить расширение Fiddler. Если Fiddler Classic запущен, остановите демон (`fiddler-classic-cli daemon stop`) и перезапустите Fiddler после обновления для загрузки новых файлов расширения.

## Удаление

1. Остановите фоновый демон, если он запущен:

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. Удалите расширение Fiddler:

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. Перезапустите Fiddler Classic, чтобы расширение больше не загружалось.
4. Удалите `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` и уберите этот путь из пользовательского `PATH`.
5. Удалите `%LOCALAPPDATA%\FiddlerClassicCLI`, если нужно также стереть настройки, токены и выбор языка.

## Панель Fiddler

После загрузки расширение добавляет вкладку `Fiddler Classic CLI` внутри Fiddler Classic с тремя разделами:

- `MCP`: настройка и переключение постоянного прослушивателя MCP HTTP, управление авторизованными клиентами, просмотр и отключение активных соединений.
- `Каналы`: проверка состояния именованных каналов моста и демона.
- `Настройки`: переключение языка (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), настройка запуска/аутентификации MCP и политики завершения демона, просмотр версий и переход к документации.

Скриншоты и подробное описание элементов управления смотрите в [руководстве по панели Fiddler](gui.md).

## Сборка

Для сборки из исходников требуются .NET 10 SDK и локальный Fiddler Classic. Если Fiddler установлен вне стандартного пути, передайте `-p:FiddlerInstallDir="C:\path\to\Fiddler"`.

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Установить локальную публикацию для текущего пользователя:

```powershell
./scripts/install-local.ps1
```

---

Смотрите также: [README](./README.md) | [Панель Fiddler](./gui.md) | [Справочник CLI](./cli.md) | [Типы функций](./feature-types.md)
