# Справочник CLI

[English](../en/cli.md) | [简体中文](../zh-Hans/cli.md) | [繁體中文](../zh-Hant/cli.md) | [日本語](../ja/cli.md) | [한국어](../ko/cli.md) | [Deutsch](../de/cli.md) | [Français](../fr/cli.md) | [Español](../es/cli.md) | [Português (Brasil)](../pt-BR/cli.md) | **Русский** | [Italiano](../it/cli.md) | [Polski](../pl/cli.md) | [Türkçe](../tr/cli.md) | [Čeština](../cs/cli.md)

## Основы

Запустите `fiddler-classic-cli` или любую подкоманду без аргументов для показа справки. Передайте `--version`, чтобы увидеть установленную версию.

Глобальные параметры работают с любой командой:

- `--json`: вывести структурированный JSON в stdout (ошибки JSON остаются на английском).
- `--locale system|en|zh-Hans|zh-Hant|ja|ko|de|fr|es|pt-BR|ru|it|pl|tr|cs`: переопределить язык вывода для одной команды.

Потоки вывода:

- stdout содержит только объявленный вывод (таблицы, `--json`, сырые байты при `--output -` или `mcp stdio`).
- stderr содержит ошибки и диагностику.
- Значения аргументов с префиксом `@` передаются буквально (файлы ответов отключены).
- Деструктивные команды требуют подтверждения; в скриптах передавайте `--yes` (`-y`).
- При перенаправленном stdout и `NO_COLOR` выводятся простые ASCII-таблицы; в узких терминалах включается вертикальный формат записей.

## Язык

Настройка языка интерфейса (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), сохраняемого в поле `Locale` файла `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` для CLI и панели Fiddler.

```powershell
# Показать сохраненный и активный язык интерфейса
fiddler-classic-cli config locale show

# Сохранить русский язык по умолчанию
fiddler-classic-cli config locale set ru

# Переопределить язык интерфейса для одной команды
fiddler-classic-cli status --locale en
```

## Диагностика

Проверка локальной установки Fiddler Classic, состояния подключения и статуса захвата.

```powershell
# Выполнить все локальные проверки среды и подключений
fiddler-classic-cli doctor

# Записать диагностический отчет только с метаданными без трафика и токенов
fiddler-classic-cli doctor --output report.json

# Показать текущее состояние захвата, порт прокси и количество сессий
fiddler-classic-cli status
```

## Приложение Fiddler

Управление процессами Fiddler Classic текущего пользователя без принудительного завершения и без закрытия системных диалогов.

```powershell
# Показать установленные файлы Fiddler Classic и запущенные процессы
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# Запустить Fiddler Classic с флагом -noattach
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# Запросить штатное закрытие окна запущенного процесса Fiddler Classic
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# Закрыть и заново запустить Fiddler Classic с -noattach
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## Захват

Переключение системного прокси Windows через Fiddler Classic без установки и доверия сертификатам.

```powershell
# Подключить Fiddler Classic к системному прокси Windows
fiddler-classic-cli capture start

# Отключить Fiddler Classic от системного прокси Windows
fiddler-classic-cli capture stop
```

## Сессии

Просмотр, отслеживание, повтор, архивирование и управление захваченными сессиями HTTP(S) и фреймами WebSocket. Полезные нагрузки не декодируются и не маскируются, а пути `.saz` должны быть абсолютными.

```powershell
# Вывести захваченные сессии или агрегировать счетчики, размеры и тайминги (--summary)
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# Отслеживать новые завершенные сессии до тайм-аута или счетчика
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# Показать метаданные и заголовки сессии в исходном порядке без чтения тел
fiddler-classic-cli sessions show <session-id>

# Записать сырое тело запроса или ответа в файл или stdout (-)
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# Сравнить метаданные, заголовки, тайминги и хеши тел двух сессий
fiddler-classic-cli sessions diff <left-id> <right-id>

# Очистить все сессии в Fiddler Classic
fiddler-classic-cli sessions clear --yes

# Удалить указанные ID сессий из Fiddler Classic
fiddler-classic-cli sessions remove --ids 1 2 --yes

# Сохранить все или выбранные сессии в архив SAZ
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# Загрузить сессии из архива SAZ в Fiddler Classic
fiddler-classic-cli sessions load <absolute-path.saz>

# Повторить захваченную сессию через Fiddler Classic
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# Показать захваченные фреймы WebSocket для туннельной сессии
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# Записать сырую полезную нагрузку фрейма WebSocket в файл или stdout (-)
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

Примеры:

```powershell
# Найти медленные ошибочные ответы API
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# Посмотреть метаданные и заголовки сессии 42
fiddler-classic-cli sessions show 42

# Сохранить сырое тело ответа сессии 42 на диск
fiddler-classic-cli sessions body 42 --direction response --output response.json

# Вывести сырые байты ответа сессии 42 в stdout
fiddler-classic-cli sessions body 42 --direction response --output -

# Отслеживать следующие 3 завершенных POST-запроса в формате JSON Lines
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# Повторить сессию 42 без условных заголовков и дождаться завершения
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Сравнить исходную и повторенную сессии
fiddler-classic-cli sessions diff 42 43

# Сохранить выбранные сессии в архив SAZ
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# Показать первые 20 фреймов WebSocket сессии 50
fiddler-classic-cli sessions websocket 50 list --limit 20

# Экспортировать полезную нагрузку фрейма 0 сессии 50
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## Фильтры

Общие параметры фильтрации для `sessions list`, `sessions watch` и экспорта HAR через `sessions export`:

| Параметр | Значение |
| --- | --- |
| `--min-id`, `--max-id` | Включенные границы ID сессии (`list` и экспорт HAR). |
| `--method` | Точный HTTP-метод. |
| `--host` | Подстрока хоста. |
| `--url` | Подстрока полного URL. |
| `--status` | Точный код состояния HTTP. |
| `--content-type` | Подстрока `Content-Type` ответа. |
| `--process` | Подстрока имени процесса клиента. |
| `--header-name`, `--header-value` | Точное имя заголовка / подстрока значения заголовка (запрос или ответ). |
| `--min-duration-ms`, `--max-duration-ms` | Диапазон длительности в миллисекундах. |
| `--protocol` | Точная строка протокола (например `HTTP/1.1`). |
| `--min-body-bytes`, `--max-body-bytes` | Диапазон суммарного размера тел запроса и ответа в байтах. |
| `--errors-only`, `--successful-only` | Только прерванные сессии и HTTP 400+, либо их исключение (взаимоисключающие). |
| `--body-contains` | Точная подстрока UTF-8 в ограниченном префиксе тела. |
| `--body-direction` | Сторона поиска по телу: `request` или `response` (по умолчанию `response`). |
| `--body-search-bytes` | Максимум байт префикса для поиска на сессию (по умолчанию 65 536, максимум 1 048 576). |

## Экспорт

Экспорт захваченного трафика в `curl`, `raw-http` или HAR 1.2 без маскирования заголовков и тел.

```powershell
# Экспортировать одну сессию как команду cURL или сырой HTTP-запрос
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# Экспортировать отфильтрованные сессии в файл HAR 1.2
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

Примеры:

```powershell
# Вывести команду cURL для сессии 42 в stdout
fiddler-classic-cli sessions export 42 --format curl --output -

# Сохранить точный перехваченный HTTP-запрос сессии 42
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# Экспортировать до 50 подходящих сессий в файл HAR 1.2
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# Экспортировать одну сессию в HAR 1.2 с границами ID
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## Запросы

Отправка запросов `http://` и `https://` через Fiddler Classic (`--body` и `--body-file` взаимоисключающие, максимум 4 MiB).

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

Примеры:

```powershell
# Отправить GET-запрос и дождаться захваченной сессии
fiddler-classic-cli request send https://api.example.test/health --wait

# Отправить JSON POST-запрос со встроенным телом
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# Отправить бинарный файл методом PUT
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

Управление переключателями и упорядоченными правилами Fiddler Classic AutoResponder (максимум 5000 правил, обработка выполняется самим Fiddler).

```powershell
# Показать переключатели AutoResponder и количество правил
fiddler-classic-cli autoresponder status

# Обновить глобальные переключатели AutoResponder
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# Показать правила в порядке проверки
fiddler-classic-cli autoresponder rules list

# Добавить правило соответствия и действия
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# Обновить поля существующего правила
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# Переместить правило на индекс с отсчетом от нуля
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# Удалить одно правило
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# Очистить все правила AutoResponder
fiddler-classic-cli autoresponder rules clear --yes

# Сохранить все правила в файл FARX
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# Загрузить или заменить правила из файла FARX
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

Примеры:

```powershell
# Добавить правило ответа из локального файла с задержкой 150 мс
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Local flags" --latency-ms 150

# Включить AutoResponder с пропуском несовпавших запросов и задержками правил
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# Посмотреть активные правила и их идентификаторы
fiddler-classic-cli autoresponder rules list

# Сохранить резервную копию всех правил AutoResponder в FARX
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## Точки останова

Приостановка, изменение, возобновление и прерывание живого трафика в Fiddler Classic (однократные по умолчанию, удержание 30 с / максимум 300 с, до 128 правил и 128 пауз).

```powershell
# Показать активные правила и приостановленные сейчас сессии
fiddler-classic-cli breakpoints status

# Показать активные правила точек останова
fiddler-classic-cli breakpoints arms

# Настроить точку останова запроса или ответа
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# Удалить активное правило без возобновления уже приостановленных сессий
fiddler-classic-cli breakpoints disarm <arm-id>

# Показать приостановленные сейчас точки останова
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# Ожидать новую приостановленную точку останова после курсора последовательности
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# Показать метаданные и заголовки приостановленной точки останова
fiddler-classic-cli breakpoints show <breakpoint-id>

# Изменить приостановленный запрос или ответ перед возобновлением
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# Возобновить приостановленную сессию
fiddler-classic-cli breakpoints resume <breakpoint-id>

# Прервать приостановленную сессию
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

Примеры:

```powershell
# Настроить однократную точку останова для POST-запросов
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Ждать до 30 секунд срабатывания точки останова
fiddler-classic-cli breakpoints wait --timeout 30

# Просмотреть приостановленный запрос
fiddler-classic-cli breakpoints show bp-1

# Добавить заголовок и удалить If-None-Match
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# Возобновить измененный запрос
fiddler-classic-cli breakpoints resume bp-1

# Настроить точку останова ответа при HTTP 500
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# Дождаться паузы на ответе 500
fiddler-classic-cli breakpoints wait --timeout 30

# Заменить код состояния и тело ответа
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# Возобновить измененный ответ
fiddler-classic-cli breakpoints resume bp-2
```

## Демон

Управление фоновым демоном, который пересылает запросы и обслуживает управляемый HTTP (автозавершение по умолчанию `never`; для `idle` допустимо от `1` до `10080` минут).

```powershell
# Запустить фоновый демон, если он не запущен
fiddler-classic-cli daemon start

# Показать процесс демона, канал и политику завершения
fiddler-classic-cli daemon status

# Остановить фоновый демон и его прослушиватель MCP HTTP
fiddler-classic-cli daemon stop

# Настроить политику автозавершения по простою
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

Запуск серверов MCP на переднем плане через stdio или loopback HTTP (инструменты тел и WebSocket возвращают не более 64 KiB за вызов).

Сервер stdio на переднем плане:

```powershell
fiddler-classic-cli mcp stdio
```

Локальный HTTP-сервер на переднем плане и управление токеном:

```powershell
# Запустить локальный HTTP MCP сервер на переднем плане
fiddler-classic-cli mcp http [--port 8877]

# Показать HTTP Bearer-токен по умолчанию
fiddler-classic-cli config token show

# Сгенерировать и сохранить новый HTTP Bearer-токен по умолчанию
fiddler-classic-cli config token rotate
```

Группы инструментов MCP (всего 36 инструментов):

- Просмотр: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- Действия: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Точки останова: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

## Управляемый HTTP

Управление прослушивателем MCP HTTP в демоне, клиентами и подключениями (по умолчанию отключен и слушает только loopback, `--authentication non-loopback`, заголовки браузера `Origin` всегда отклоняются).

```powershell
# Показать сохраненное и текущее состояние управляемого HTTP-прослушивателя
fiddler-classic-cli mcp service status

# Настроить режим привязки, адреса, порт, политику запуска и аутентификацию
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# Включить и запустить управляемый HTTP-прослушиватель
fiddler-classic-cli mcp service enable [--yes]

# Отключить и остановить управляемый HTTP-прослушиватель
fiddler-classic-cli mcp service disable [--yes]

# Показать авторизованных клиентов без вывода токенов
fiddler-classic-cli mcp clients list

# Авторизовать именованного клиента и однократно вывести его Bearer-токен
fiddler-classic-cli mcp clients authorize --name "Local agent"

# Отозвать доступ именованного клиента и разорвать его активные подключения
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# Показать активные подключения управляемого HTTP
fiddler-classic-cli mcp connections list

# Разорвать одно активное подключение управляемого HTTP
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

Пример:

```powershell
# Требовать Bearer-токены даже на loopback и запускать автоматически
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# Запустить управляемый HTTP-прослушиватель
fiddler-classic-cli mcp service enable

# Авторизовать именованного клиента для автоматизации
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## Примеры скриптов

Сочетайте `--json` с конвейерами PowerShell для автоматизации анализа сессий и работы с точками останова.

Анализ последней ошибочной сессии:

```powershell
# Получить последнюю сессию с ошибкой в формате JSON
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # Вывести заголовки и метаданные ошибочной сессии
    fiddler-classic-cli sessions show $id
    # Сохранить сырое тело ответа для анализа
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

Динамическое изменение приостановленного запроса:

```powershell
# Настроить однократную точку останова запроса
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# Дождаться следующей паузы и получить ID точки останова
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # Добавить заголовок трассировки к приостановленному запросу
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # Возобновить измененный запрос
    fiddler-classic-cli breakpoints resume $id
}
```

## Коды выхода

Коды завершения процесса для всех команд:

| Код | Значение |
| --- | --- |
| `0` | Успех или вывод справки. |
| `1` | Непредвиденная внутренняя ошибка. |
| `2` | Неверные аргументы, некорректный запрос или несовпадение протоколов. |
| `3` | Fiddler Classic не установлен. |
| `4` | Fiddler Classic, мост или демон недоступен. |
| `5` | Операция отклонена, объект не найден, конфликт или отсутствует подтверждение. |
| `6` | Истек тайм-аут операции. |

---

Смотрите также: [README](./README.md) | [Установка](./installation.md) | [Типы функций](./feature-types.md)
