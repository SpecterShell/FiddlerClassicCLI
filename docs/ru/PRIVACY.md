# Конфиденциальность

[English](../../PRIVACY.md) | [简体中文](../zh-Hans/PRIVACY.md) | [繁體中文](../zh-Hant/PRIVACY.md) | [日本語](../ja/PRIVACY.md) | [한국어](../ko/PRIVACY.md) | [Deutsch](../de/PRIVACY.md) | [Français](../fr/PRIVACY.md) | [Español](../es/PRIVACY.md) | [Português (Brasil)](../pt-BR/PRIVACY.md) | **Русский** | [Italiano](../it/PRIVACY.md) | [Polski](../pl/PRIVACY.md) | [Türkçe](../tr/PRIVACY.md) | [Čeština](../cs/PRIVACY.md)

## Телеметрия

Fiddler Classic CLI не собирает телеметрию, аналитику, метрики использования и отчеты о сбоях.

## Локальные данные

Все файлы, создаваемые Fiddler Classic CLI, остаются на вашем компьютере в профиле текущего пользователя Windows:

| Путь | Содержимое |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | Настройки MCP HTTP, Bearer-токен по умолчанию, хеши SHA-256 токенов именованных клиентов, политика завершения демона и сохраненный язык (`Locale`). |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | Путь к установленному CLI и версия, используемые панелью Fiddler. |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | Установленный файл `fiddler-classic-cli.exe`. |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | Развернутые сборки `FiddlerClassicCLI.Bridge.dll` и `FiddlerClassicCLI.Protocol.dll`. |

Файлы экспорта (`sessions export`, `sessions body`, `sessions websocket ... get`), архивы (`sessions save`), резервные копии правил (`autoresponder rules save`) и отчеты диагностики (`doctor --output`) записываются только по явно указанным вами путям.

## Захваченный трафик

Захваченные сессии остаются внутри Fiddler Classic, пока вы не просмотрите, не экспортируете или не сохраните их.

- Fiddler Classic CLI никогда не маскирует и не изменяет захваченные заголовки, тела, cookie, токены и фреймы WebSocket.
- Фоновый демон хранит в памяти только минимальные метаданные активных подключений и никогда не сохраняет на диск захваченные URL, заголовки, токены или тела.
- При подключении клиента MCP (например ИИ-агента) любые метаданные сессий, заголовки или фрагменты полезной нагрузки, возвращенные инструментами MCP, передаются этому клиенту и используемому им провайдеру модели или сервису.

## Сетевые запросы

Fiddler Classic CLI не выполняет фоновые сетевые запросы самостоятельно. Внешние подключения происходят только в следующих случаях:

- Запуск `scripts/install.ps1` скачивает `fiddler-classic-cli.exe` (и локализованные строки установщика при автономном запуске) с GitHub. Если не передан `-SkipSkills`, скрипт также вызывает `pnpx`, `pnpm`, `npx` или `corepack` для запуска стороннего `skills` CLI, который обращается к npm и GitHub в соответствии со своей политикой конфиденциальности.
- Команды `request send` и `sessions replay` отправляют трафик через Fiddler Classic на выбранные вами URL.
- Включение удаленных привязок `mcp service` открывает HTTP-прослушиватель на выбранных сетевых интерфейсах.
- Сам Fiddler Classic является отдельным продуктом Progress Telerik со своей политикой конфиденциальности и проверкой обновлений.

## Диагностика

Команда `doctor --output` записывает JSON-файл только с метаданными: версиями, возможностями, состоянием прослушивателя и фиксированными сообщениями об ошибках. В него не попадают трафик, токены, имена клиентов, адреса LAN, локальные пути и сырой текст исключений. Проверьте файл перед публикацией.

## Удаление данных

1. Остановите демон (`fiddler-classic-cli daemon stop`) и удалите расширение (`fiddler-classic-cli bridge uninstall --yes`).
2. Удалите каталоги `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` и `%LOCALAPPDATA%\FiddlerClassicCLI`.
3. Удалите сохраненные вами файлы `.saz`, `.farx`, файлы экспорта и диагностики.

## Контакты

По вопросам конфиденциальности или безопасности откройте [GitHub issue](https://github.com/SpecterShell/FiddlerClassicCLI/issues) или воспользуйтесь [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new) для конфиденциальных сообщений.
