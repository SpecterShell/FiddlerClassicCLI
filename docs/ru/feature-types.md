# Типы функций

[English](../en/feature-types.md) | [简体中文](../zh-Hans/feature-types.md) | [繁體中文](../zh-Hant/feature-types.md) | [日本語](../ja/feature-types.md) | [한국어](../ko/feature-types.md) | [Deutsch](../de/feature-types.md) | [Français](../fr/feature-types.md) | [Español](../es/feature-types.md) | [Português (Brasil)](../pt-BR/feature-types.md) | **Русский** | [Italiano](../it/feature-types.md) | [Polski](../pl/feature-types.md) | [Türkçe](../tr/feature-types.md) | [Čeština](../cs/feature-types.md)

Каждая публичная возможность Fiddler Classic CLI классифицируется по тому, какая часть ее поведения выполняется самим Fiddler Classic, а какая кодом на стороне хоста.

## Типы

| Тип | Значение |
| --- | --- |
| `Native` | Вызывает Fiddler Classic напрямую, передавая ему сопоставление, правила, повтор, архивирование и работу прокси. |
| `Native adapter` | Оборачивает функцию Fiddler Classic со стабильными ID, чтением фрагментами, тайм-аутами или структурированным выводом без замены движка. |
| `Custom` | Выполняет анализ только для чтения или форматирование экспорта поверх необработанных данных из Fiddler Classic. |
| `Hybrid` | Сочетает нативный перехват или действие Fiddler с оркестрацией, фильтрацией или ограниченным ожиданием на стороне хоста. |
| `Host` | Работает вне Fiddler Classic (CLI, демон, серверы MCP, установщик, конфигурация или управление процессом). |

## Матрица

| Область | Тип | Примечания |
| --- | --- | --- |
| Захват прокси (`capture start`, `capture stop`) | `Native` | Напрямую переключает системный прокси Fiddler Classic. |
| Архивы SAZ (`sessions save`, `sessions load`) | `Native` | Использует встроенную поддержку чтения и записи SAZ в Fiddler Classic. |
| Повтор и отправка запросов (`sessions replay`, `request send`) | `Native` | Ставит запросы в очередь через Fiddler Classic; `--wait` добавляет ограниченное ожидание (`Hybrid`). |
| Правила AutoResponder и файлы `.farx` | `Native adapter` | Передает проверку правил и работу с `.farx` в Fiddler Classic, предоставляя стабильные ID правил. |
| Точки останова (`breakpoints *`) | `Hybrid` | Использует перехватчики запросов/ответов Fiddler Classic с тайм-аутами удержания, фильтрами и удаленным изменением. |
| Список сессий, детали, сырые тела, WebSocket | `Native adapter` | Делает снимки состояния сессий Fiddler с ограниченной пагинацией и фрагментным чтением сырых байтов. |
| Наблюдение за сессиями (`sessions watch`, `wait_for_network_request`) | `Hybrid` | Ожидает события завершения сессий Fiddler с фильтрацией и тайм-аутами. |
| Сводки, сравнение и экспорт (`curl`, `raw-http`, `har`) | `Custom` | Вычисляет агрегаты, отличия и файлы экспорта из неизмененных захваченных данных. |
| Управление приложением Fiddler (`app detect`, `open`, `close`, `restart`) | `Host` | Обнаруживает, запускает (`-noattach`) и штатно закрывает процессы Fiddler текущего пользователя. |
| Установка моста, демон, MCP stdio/HTTP, конфигурация, `doctor` | `Host` | Управляет файлами расширения, жизненным циклом демона, транспортами MCP, токенами, языком и диагностикой. |
| Панель Fiddler (`MCP`, `Каналы`, `Настройки`) | `Hybrid` | Встроена в Fiddler Classic и взаимодействует с локальным демоном для статуса и настроек. |

## Живые тесты

По умолчанию `dotnet test` выполняется без запуска и изменения Fiddler Classic. Интеграционные тесты с живым Fiddler включаются явно через переменные среды и восстанавливают исходное состояние после выполнения:

| Переменная среды | Область |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | Проверки только для чтения против запущенного экземпляра Fiddler Classic. |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | Живые тесты повтора, отправки, AutoResponder и точек останова. |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | Живые тесты очистки и удаления сессий. |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | Живые тесты переключения системного прокси. |
| `FIDDLER_CLASSIC_PIPE_NAME` | Необязательное переопределение имени канала для изолированного тестирования. |

---

Смотрите также: [README](./README.md) | [Установка](./installation.md) | [Справочник CLI](./cli.md)
