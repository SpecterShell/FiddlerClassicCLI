# Contribuir com o Fiddler Classic CLI

[English](../../CONTRIBUTING.md) | [简体中文](../zh-Hans/CONTRIBUTING.md) | [繁體中文](../zh-Hant/CONTRIBUTING.md) | [日本語](../ja/CONTRIBUTING.md) | [한국어](../ko/CONTRIBUTING.md) | [Deutsch](../de/CONTRIBUTING.md) | [Français](../fr/CONTRIBUTING.md) | [Español](../es/CONTRIBUTING.md) | **Português (Brasil)** | [Русский](../ru/CONTRIBUTING.md) | [Italiano](../it/CONTRIBUTING.md) | [Polski](../pl/CONTRIBUTING.md) | [Türkçe](../tr/CONTRIBUTING.md) | [Čeština](../cs/CONTRIBUTING.md)

Obrigado pelo interesse em contribuir. Antes de abrir um pull request, revise as regras de engenharia do repositório em [AGENTS.md](../../AGENTS.md) e o índice de documentação em [docs/README.md](../README.md).

## Escopo do projeto

- Compatível apenas com **Windows x64** e **Fiddler Classic 5.x / 6.x**.
- Mantém o Fiddler Classic como motor de captura sem iniciar o Fiddler automaticamente (fora de `app open` / `app restart` explícitos com `-noattach`), sem instalar serviços ou MSIs e sem gerar ou confiar em certificados.
- Nunca redistribui `Fiddler.exe` nem outros binários da Telerik.

## Compilação e testes

Use o SDK .NET fixado em `global.json` e uma referência local de compilação do Fiddler Classic (`%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe` por padrão, ou passe `-p:FiddlerInstallDir="C:\path\to\Fiddler"`):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

Os testes de integração ao vivo com o Fiddler são opcionais e preservam/restauram o estado do Fiddler; consulte [AGENTS.md](../../AGENTS.md#build-verification-and-hygiene) para as variáveis de ambiente `FIDDLER_CLASSIC_*_INTEGRATION`.

## Documentação, localização e segurança

- Mantenha a documentação (`README.md`, `CONTRIBUTING.md`, `PRIVACY.md`, `SECURITY.md`, `docs/<locale>/`) e os catálogos de localização (`locales/<locale>/`) alinhados em todos os 14 idiomas suportados (`en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) quando o comportamento público ou os textos visíveis mudarem.
- Nunca faça commit de segredos, tokens locais, tráfego capturado, exportações `.saz`/`.farx`/`.har` ou saídas de `artifacts/`.
- Relate problemas de segurança de forma privada conforme descrito em [SECURITY.md](./SECURITY.md).
