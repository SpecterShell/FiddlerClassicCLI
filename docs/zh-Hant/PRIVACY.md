# 隱私權聲明

[English](../../PRIVACY.md) | [简体中文](../zh-Hans/PRIVACY.md) | **繁體中文** | [日本語](../ja/PRIVACY.md) | [한국어](../ko/PRIVACY.md) | [Deutsch](../de/PRIVACY.md) | [Français](../fr/PRIVACY.md) | [Español](../es/PRIVACY.md) | [Português (Brasil)](../pt-BR/PRIVACY.md) | [Русский](../ru/PRIVACY.md) | [Italiano](../it/PRIVACY.md) | [Polski](../pl/PRIVACY.md) | [Türkçe](../tr/PRIVACY.md) | [Čeština](../cs/PRIVACY.md)

## 遙測

Fiddler Classic CLI 不會收集任何遙測、分析資料、使用量指標或當機報告。

## 本機資料

Fiddler Classic CLI 寫入的所有檔案皆保留在本機目前 Windows 使用者設定檔之下：

| 路徑 | 內容 |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | MCP HTTP 設定、預設 Bearer 權杖、具名用戶端權杖的 SHA-256 雜湊、背景程式關閉原則，以及已儲存的語言偏好（`Locale` 欄位：`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr` 或 `cs`）。 |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | 供 Fiddler 面板使用的已安裝 CLI 路徑與版本資訊。 |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | 已安裝的 `fiddler-classic-cli.exe`。 |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | 已部署的 `FiddlerClassicCLI.Bridge.dll` 與 `FiddlerClassicCLI.Protocol.dll`。 |

匯出檔案（`sessions export`、`sessions body`、`sessions websocket ... get`）、封存檔（`sessions save`）、規則備份（`autoresponder rules save`）以及診斷報告（`doctor --output`）僅會寫入您明確指定的路徑。

## 擷取的流量

已擷取的工作階段會留在 Fiddler Classic 內部，直到您主動檢視、匯出或儲存。

- Fiddler Classic CLI 絕不遮蔽或修改擷取的標頭、本文、Cookie、權杖或 WebSocket 訊框。
- 背景程式僅在記憶體中保留最精簡的即時連線中繼資料，絕不將擷取的 URL、標頭、權杖或本文寫入磁碟。
- 當您連線 MCP 用戶端（例如 AI 程式開發代理）時，MCP 工具回傳的任何工作階段中繼資料、標頭或承載資料分塊都會傳送給該用戶端及其所使用的模型供應商或服務。

## 網路呼叫

Fiddler Classic CLI 本身不會在背景發起任何網路請求。外部連線只會發生在以下情況：

- 執行 `scripts/install.ps1` 時，會從 GitHub 下載 `fiddler-classic-cli.exe`（單獨執行時也會下載在地化安裝訊息）。除非傳入 `-SkipSkills`，否則也會透過 `pnpx`、`pnpm`、`npx` 或 `corepack` 執行第三方 `skills` CLI，該工具會連線至 npm 與 GitHub 並遵循其自身的隱私權政策。
- 執行 `request send` 或 `sessions replay` 會透過 Fiddler Classic 向您指定的目標 URL 發送流量。
- 啟用遠端 `mcp service` 綁定會在您設定的網路介面上開放 HTTP 監聽器。
- Fiddler Classic 本身是 Progress Telerik 的獨立產品，遵循其自身的隱私權政策與更新檢查機制。

## 診斷

`doctor --output` 會寫出僅含中繼資料的 JSON 檔案，內容包含版本、功能、監聽器狀態與固定錯誤訊息，不包含擷取流量、權杖、用戶端名稱、區域網路位址、本機路徑或原始例外文字。公開分享前請先檢閱該檔案。

## 移除資料

1. 停止背景程式（`fiddler-classic-cli daemon stop`）並解除安裝擴充套件（`fiddler-classic-cli bridge uninstall --yes`）。
2. 刪除 `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` 與 `%LOCALAPPDATA%\FiddlerClassicCLI`。
3. 刪除任何您自行儲存的 `.saz`、`.farx`、匯出檔或診斷檔案。

## 聯絡方式

如有隱私或安全性相關問題，請開啟 [GitHub Issue](https://github.com/SpecterShell/FiddlerClassicCLI/issues)，若為敏感弱點回報請使用 [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new)。
