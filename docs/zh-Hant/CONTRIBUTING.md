# 參與貢獻 Fiddler Classic CLI

[English](../../CONTRIBUTING.md) | [简体中文](../zh-Hans/CONTRIBUTING.md) | **繁體中文** | [日本語](../ja/CONTRIBUTING.md) | [한국어](../ko/CONTRIBUTING.md) | [Deutsch](../de/CONTRIBUTING.md) | [Français](../fr/CONTRIBUTING.md) | [Español](../es/CONTRIBUTING.md) | [Português (Brasil)](../pt-BR/CONTRIBUTING.md) | [Русский](../ru/CONTRIBUTING.md) | [Italiano](../it/CONTRIBUTING.md) | [Polski](../pl/CONTRIBUTING.md) | [Türkçe](../tr/CONTRIBUTING.md) | [Čeština](../cs/CONTRIBUTING.md)

感謝您有興趣參與貢獻。在提交 Pull Request 之前，請先閱讀 [AGENTS.md](../../AGENTS.md) 中的工程規範以及 [docs/README.md](../README.md) 中的文件索引。

## 專案範圍

- 僅支援 **Windows x64** 與 **Fiddler Classic 5.x / 6.x**。
- 以 Fiddler Classic 作為流量擷取引擎，不自動啟動 Fiddler（明確以 `-noattach` 執行 `app open` / `app restart` 除外）、不安裝 Windows 服務或 MSI，也不產生或信任憑證。
- 絕不重新散布 `Fiddler.exe` 或其他 Telerik 二進位檔案。

## 建置與測試

請使用 `global.json` 指定的 .NET SDK 與本機 Fiddler Classic 編譯參考（預設為 `%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe`，或透過 `-p:FiddlerInstallDir="C:\path\to\Fiddler"` 指定）：

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

實機 Fiddler 整合測試為選用啟用，且執行前後會保留並還原 Fiddler 狀態；`FIDDLER_CLASSIC_*_INTEGRATION` 環境變數請參閱 [AGENTS.md](../../AGENTS.md#build-verification-and-hygiene)。

## 文件、在地化與安全性

- 變更公開行為或使用者介面字串時，請同步維護全部 14 種支援語言（`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、`cs`）的文件（`README.md`、`docs/<locale>/`）與在地化目錄（`locales/<locale>/`）。
- 絕不可提交機密資訊、本機權杖、擷取流量、`.saz`/`.farx`/`.har` 匯出檔或 `artifacts/` 輸出。
- 安全性問題請依 [SECURITY.md](./SECURITY.md) 的說明私下回報。
