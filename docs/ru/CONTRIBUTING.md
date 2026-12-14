# Участие в разработке

[English](../../CONTRIBUTING.md) | [简体中文](../zh-Hans/CONTRIBUTING.md) | [繁體中文](../zh-Hant/CONTRIBUTING.md) | [日本語](../ja/CONTRIBUTING.md) | [한국어](../ko/CONTRIBUTING.md) | [Deutsch](../de/CONTRIBUTING.md) | [Français](../fr/CONTRIBUTING.md) | [Español](../es/CONTRIBUTING.md) | [Português (Brasil)](../pt-BR/CONTRIBUTING.md) | **Русский** | [Italiano](../it/CONTRIBUTING.md) | [Polski](../pl/CONTRIBUTING.md) | [Türkçe](../tr/CONTRIBUTING.md) | [Čeština](../cs/CONTRIBUTING.md)

Спасибо за интерес к проекту. Перед созданием pull request ознакомьтесь с инженерными правилами репозитория в [AGENTS.md](../../AGENTS.md) и индексом документации в [docs/README.md](../README.md).

## Область проекта

- Поддерживаются только **Windows x64** и **Fiddler Classic 5.x / 6.x**.
- Fiddler Classic остается движком захвата; проект не запускает Fiddler автоматически (кроме явных `app open` и `app restart` с `-noattach`), не устанавливает службы/MSI и не создает или не добавляет сертификаты в доверенные.
- Файл `Fiddler.exe` и другие бинарные файлы Telerik никогда не распространяются.

## Сборка и тесты

Используйте версию .NET SDK из `global.json` и локальную установку Fiddler Classic для сборки (по умолчанию `%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe`, иначе передайте `-p:FiddlerInstallDir="C:\path\to\Fiddler"`):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

Интеграционные тесты с живым Fiddler запускаются только явно и восстанавливают исходное состояние; переменные среды `FIDDLER_CLASSIC_*_INTEGRATION` описаны в [AGENTS.md](../../AGENTS.md#build-verification-and-hygiene).

## Документация, локализация и безопасность

- При изменении публичного поведения или пользовательских строк поддерживайте синхронизацию документации (`README.md`, `docs/<locale>/`) и каталогов локализации (`locales/<locale>/`) для всех 14 поддерживаемых локалей (`en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`).
- Никогда не добавляйте в коммиты секреты, локальные токены, захваченный трафик, файлы экспорта `.saz`/`.farx`/`.har` и содержимое `artifacts/`.
- Сообщайте о проблемах безопасности приватно, как описано в [SECURITY.md](./SECURITY.md).
