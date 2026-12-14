# Fiddler Classic CLI

[English](../../README.md) | [简体中文](../zh-Hans/README.md) | [繁體中文](../zh-Hant/README.md) | [日本語](../ja/README.md) | [한국어](../ko/README.md) | [Deutsch](../de/README.md) | [Français](../fr/README.md) | [Español](../es/README.md) | [Português (Brasil)](../pt-BR/README.md) | **Русский** | [Italiano](../it/README.md) | [Polski](../pl/README.md) | [Türkçe](../tr/README.md) | [Čeština](../cs/README.md)

Утилита командной строки и сервер MCP для Fiddler Classic 5.x и 6.x на Windows. Просматривайте захваченный трафик, повторяйте запросы, редактируйте правила AutoResponder и управляйте точками останова из скриптов или ИИ-агентов.

Проект не связан с Progress Telerik. Захват трафика по-прежнему выполняет Fiddler Classic.

![Fiddler Classic и Fiddler Classic CLI при просмотре списка и деталей захваченной сессии](../images/cli-sessions-preview.webp)

## Требования

- Windows x64
- Fiddler Classic 5.x или 6.x

## Установка

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Скрипт скачивает `fiddler-classic-cli.exe` из последнего релиза GitHub, проверяет SHA-256, устанавливает файл в `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`, обновляет пользовательский `PATH`, устанавливает расширение Fiddler и ставит навык агента при наличии `pnpx`, `pnpm`, `npx` или `corepack` (передайте `-SkipSkills`, чтобы пропустить). Перед запуском просмотрите [install.ps1](../../scripts/install.ps1).

После установки перезапустите Fiddler Classic. При первом запуске Fiddler может запросить подтверждение двух неподписанных файлов расширения (`FiddlerClassicCLI.Bridge.dll` и `FiddlerClassicCLI.Protocol.dll`). Разрешите их и проверьте подключение:

```powershell
# Проверить установку Fiddler, файлы расширения и локальное подключение
fiddler-classic-cli doctor

# Показать состояние захвата Fiddler и количество сессий
fiddler-classic-cli status
```

Автономная установка, нестандартные пути и проверка через `gh attestation verify` описаны в руководстве по [установке](./installation.md).

## Быстрый старт

Захват и просмотр трафика:

```powershell
# Запустить Fiddler Classic без подключения к системному прокси
fiddler-classic-cli app open

# Подключить Fiddler Classic к системному прокси Windows
fiddler-classic-cli capture start

# Вывести захваченные сессии для указанного хоста
fiddler-classic-cli sessions list --host example.test

# Показать метаданные и исходный порядок заголовков сессии 1
fiddler-classic-cli sessions show 1

# Сохранить необработанное тело ответа сессии 1 на диск
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# Отключить Fiddler Classic от системного прокси Windows
fiddler-classic-cli capture stop
```

Фильтрация ошибок и наблюдение за новым трафиком:

```powershell
# Показать до 20 прерванных сессий или HTTP 400+ для хоста
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# Показать сводку по количеству, размерам и времени без чтения тел
fiddler-classic-cli sessions list --host api.example.test --summary

# Вывести следующие 5 завершенных POST-сессий в формате JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

Повтор, сравнение и экспорт сессий:

```powershell
# Повторить сессию 42 без условных заголовков и дождаться завершения
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Сравнить метаданные, заголовки, тайминги и хеши тел двух сессий
fiddler-classic-cli sessions diff 41 42

# Экспортировать сессию 42 в виде команды cURL
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# Экспортировать подходящие сессии в архив HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

Локальная заглушка через AutoResponder:

```powershell
# Добавить правило с ответом HTTP 200 для точного URL
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Local stub"

# Включить AutoResponder с пропуском несовпавших запросов в сеть
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

Пауза и изменение живого запроса через точку останова:

```powershell
# Настроить однократную точку останова запроса с удержанием до 60 секунд
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Ждать до 30 секунд срабатывания точки останова
fiddler-classic-cli breakpoints wait --timeout 30

# Добавить заголовок и заменить тело в приостановленной точке bp-1
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# Возобновить приостановленную точку останова bp-1
fiddler-classic-cli breakpoints resume bp-1
```

Больше примеров смотрите в [справочнике CLI](./cli.md).

## Команды

Запустите `fiddler-classic-cli` или любую подкоманду без аргументов, чтобы открыть справку. Добавьте `--json` для машинного вывода или `--locale` для переопределения языка одного вызова (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`).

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

Основные особенности:

- `sessions list` по умолчанию возвращает 100 сессий (максимум 1000), а `--summary` агрегирует счетчики, размеры и тайминги без чтения заголовков и тел.
- `sessions show` выводит метаданные и заголовки в исходном порядке без чтения тел.
- `sessions body` и `sessions websocket ... get` передают сырые байты; при `--output -` в stdout попадают только байты данных.
- `sessions export` поддерживает форматы `curl`, `raw-http` и `har`.
- `app open` запускает Fiddler с `-noattach`; `app close` и `app restart` запрашивают штатное закрытие окна после подтверждения.
- Деструктивные команды требуют подтверждения (передайте `--yes` в неинтерактивном режиме).

Все флаги, фильтры и коды выхода описаны в [справочнике CLI](./cli.md).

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

Запуск локального сервера на переднем плане (всегда требует Bearer-токен из `config token show`):

```powershell
fiddler-classic-cli mcp http
```

Либо запуск постоянного прослушивателя в демоне (по умолчанию отключен и слушает только loopback):

```powershell
# Настроить управляемый прослушиватель MCP HTTP на loopback и порту 8877
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# Запустить управляемый прослушиватель MCP HTTP
fiddler-classic-cli mcp service enable

# Создать именованного клиента и однократно вывести его Bearer-токен
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### Инструменты

- Просмотр: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Действия: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Точки останова: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

Инструменты для тел и WebSocket возвращают фрагменты по 64 KiB отдельно от метаданных.

## Панель Fiddler

Расширение добавляет вкладку `Fiddler Classic CLI` внутри Fiddler Classic (`Tools -> Fiddler Classic CLI`) для управления постоянным прослушивателем MCP HTTP, авторизованными клиентами, активными подключениями, именованными каналами, языком и политикой завершения демона.

![Вкладка MCP в панели Fiddler Classic CLI](../images/gui-mcp-tab.webp)

![Вкладка Настройки в панели Fiddler Classic CLI](../images/gui-settings-tab.webp)

Описание всех элементов вкладок `MCP`, `Каналы` и `Настройки` смотрите в [руководстве по панели Fiddler](./gui.md).

## Навыки

Навык агента расположен в [skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md). Скрипт `install.ps1` устанавливает его автоматически при наличии `pnpx`, `pnpm`, `npx` или `corepack` в `PATH` (можно пропустить через `-SkipSkills`), либо установите его вручную:

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## Безопасность

Захваченный трафик никогда не редактируется и не маскируется, поэтому вывод может содержать пароли, cookie и токены. Относитесь к stdout, файлам экспорта и архивам SAZ как к конфиденциальным данным.

- Локальный IPC и сохраненные токены ограничены текущим пользователем Windows.
- Удаленные привязки MCP HTTP и анонимный режим `none` требуют явного подтверждения.
- `capture start|stop` только переключает системный прокси Windows и никогда не устанавливает сертификаты.

Подробности смотрите в [SECURITY.md](./SECURITY.md), [PRIVACY.md](./PRIVACY.md) и [CONTRIBUTING.md](./CONTRIBUTING.md).

## Документация

- [Установка](./installation.md)
- [Панель Fiddler](./gui.md)
- [Справочник CLI](./cli.md)
- [Типы функций](./feature-types.md)

## Сборка

Требуется .NET 10 SDK и локальная установка Fiddler Classic (если Fiddler установлен в нестандартный каталог, укажите `-p:FiddlerInstallDir="C:\path\to\Fiddler"`):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Для установки локальной сборки выполните `./scripts/install-local.ps1`.

## Лицензия

Copyright 2026 SpecterShell. [Apache License 2.0](../../LICENSE).
