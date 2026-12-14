# Contribuir a Fiddler Classic CLI

[English](../../CONTRIBUTING.md) | [简体中文](../zh-Hans/CONTRIBUTING.md) | [繁體中文](../zh-Hant/CONTRIBUTING.md) | [日本語](../ja/CONTRIBUTING.md) | [한국어](../ko/CONTRIBUTING.md) | [Deutsch](../de/CONTRIBUTING.md) | [Français](../fr/CONTRIBUTING.md) | **Español** | [Português (Brasil)](../pt-BR/CONTRIBUTING.md) | [Русский](../ru/CONTRIBUTING.md) | [Italiano](../it/CONTRIBUTING.md) | [Polski](../pl/CONTRIBUTING.md) | [Türkçe](../tr/CONTRIBUTING.md) | [Čeština](../cs/CONTRIBUTING.md)

Gracias por su interés en contribuir. Antes de abrir una solicitud de extracción, revise las reglas de ingeniería del repositorio en [AGENTS.md](../../AGENTS.md) y el índice de documentación en [docs/README.md](../README.md).

## Alcance del proyecto

- Compatible únicamente con **Windows x64** y **Fiddler Classic 5.x / 6.x**.
- Mantiene a Fiddler Classic como motor de captura sin iniciar Fiddler automáticamente (fuera de `app open` / `app restart` explícitos con `-noattach`), sin instalar servicios ni MSI y sin generar ni confiar en certificados.
- Nunca redistribuye `Fiddler.exe` ni otros binarios de Telerik.

## Compilación y pruebas

Use el SDK de .NET fijado en `global.json` y una referencia local de compilación de Fiddler Classic (`%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe` por defecto, o pase `-p:FiddlerInstallDir="C:\path\to\Fiddler"`):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

Las pruebas de integración en vivo con Fiddler son opcionales y conservan/restauran el estado de Fiddler; consulte [AGENTS.md](../../AGENTS.md#build-verification-and-hygiene) para las variables de entorno `FIDDLER_CLASSIC_*_INTEGRATION`.

## Documentación, localización y seguridad

- Mantenga alineados la documentación (`README.md`, `CONTRIBUTING.md`, `PRIVACY.md`, `SECURITY.md`, `docs/<locale>/`) y los catálogos de localización (`locales/<locale>/`) en los 14 idiomas admitidos (`en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) cuando cambie el comportamiento público o los textos visibles.
- Nunca incluya secretos, tokens locales, tráfico capturado, exportaciones `.saz`/`.farx`/`.har` ni salidas de `artifacts/` en los commits.
- Informe los problemas de seguridad de forma privada como se describe en [SECURITY.md](./SECURITY.md).
