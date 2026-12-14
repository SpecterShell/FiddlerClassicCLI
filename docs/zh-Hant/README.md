# Fiddler Classic CLI

[English](../../README.md) | [简体中文](../zh-Hans/README.md) | **繁體中文** | [日本語](../ja/README.md) | [한국어](../ko/README.md) | [Deutsch](../de/README.md) | [Français](../fr/README.md) | [Español](../es/README.md) | [Português (Brasil)](../pt-BR/README.md) | [Русский](../ru/README.md) | [Italiano](../it/README.md) | [Polski](../pl/README.md) | [Türkçe](../tr/README.md) | [Čeština](../cs/README.md)

適用於 Windows 上 Fiddler Classic 5.x 與 6.x 的命令列工具與 MCP 伺服器。可在指令碼或 AI 代理中檢視擷取流量、重送請求、編輯 AutoResponder 規則與控制中斷點。

本專案與 Progress Telerik 無關。Fiddler Classic 仍負責實際流量擷取。

![Fiddler Classic 與 Fiddler Classic CLI 列出並檢視擷取工作階段的截圖](../images/cli-sessions-preview.webp)

## 系統需求

- Windows x64
- Fiddler Classic 5.x 或 6.x

## 安裝

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

此指令碼會從最新的 GitHub Release 下載 `fiddler-classic-cli.exe`、驗證 SHA-256 摘要、安裝至 `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`、更新使用者 `PATH`、部署 Fiddler 擴充套件，並在偵測到 `pnpx`、`pnpm`、`npx` 或 `corepack` 時安裝 Agent Skill（可傳入 `-SkipSkills` 略過）。執行前請先檢閱 [install.ps1](../../scripts/install.ps1)。

安裝完成後請重新啟動 Fiddler Classic。首次啟動時，Fiddler 可能會提示確認兩個未驗證的擴充套件檔案（`FiddlerClassicCLI.Bridge.dll` 與 `FiddlerClassicCLI.Protocol.dll`）。允許載入後檢查連線狀態：

```powershell
# 檢查 Fiddler 安裝、擴充套件檔案與本機連線
fiddler-classic-cli doctor

# 顯示 Fiddler 擷取狀態與目前工作階段數量
fiddler-classic-cli status
```

離線安裝、自訂路徑與 `gh attestation verify` 驗證步驟，請參閱[安裝指南](./installation.md)。

## 快速開始

擷取並檢視流量：

```powershell
# 啟動 Fiddler Classic（啟動時不掛接系統代理）
fiddler-classic-cli app open

# 將 Fiddler Classic 掛接為 Windows 系統代理伺服器
fiddler-classic-cli capture start

# 列出符合指定主機的已擷取工作階段
fiddler-classic-cli sessions list --host example.test

# 顯示工作階段 1 的中繼資料與依原始順序排列的標頭
fiddler-classic-cli sessions show 1

# 將工作階段 1 的原始回應本文儲存至磁碟
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# 取消掛接 Fiddler Classic 的 Windows 系統代理伺服器
fiddler-classic-cli capture stop
```

篩選失敗請求並監看新流量：

```powershell
# 列出指定主機最多 20 筆中止或 HTTP 400+ 工作階段
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# 僅依中繼資料彙整筆數、大小與耗時，不讀取本文
fiddler-classic-cli sessions list --host api.example.test --summary

# 以 JSON Lines 串流監看接下來 5 筆完成的 POST 工作階段
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

重送、比較與匯出工作階段：

```powershell
# 移除條件式請求標頭後重送工作階段 42 並等待完成
fiddler-classic-cli sessions replay 42 --unconditional --wait

# 比較兩個工作階段的中繼資料、標頭、耗時與本文雜湊
fiddler-classic-cli sessions diff 41 42

# 將工作階段 42 匯出為 cURL 命令
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# 將符合條件的工作階段匯出為 HAR 1.2 封存檔
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

使用 AutoResponder 建立本機模擬端點：

```powershell
# 新增精確比對 URL 並回傳 HTTP 200 的規則
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Local stub"

# 啟用 AutoResponder，同時讓未匹配的請求繼續連網
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

使用中斷點暫停並修改即時請求：

```powershell
# 啟用一次性請求中斷點，最長暫停 60 秒
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# 最多等待 30 秒，直到匹配的請求進入暫停
fiddler-classic-cli breakpoints wait --timeout 30

# 為暫停中的中斷點 bp-1 新增標頭並替換本文
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# 繼續放行暫停中的中斷點 bp-1
fiddler-classic-cli breakpoints resume bp-1
```

更多範例請參閱 [CLI 參考](./cli.md)。

## 命令

不加引數直接執行 `fiddler-classic-cli` 或任何子命令即可顯示說明。加上 `--json` 可輸出機器可讀格式，或使用 `--locale <locale>`（支援 `system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、`cs`）覆寫單次呼叫語言。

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

主要行為：

- `sessions list` 預設回傳 100 筆工作階段（上限 1,000），`--summary` 僅依中繼資料彙整筆數、大小與耗時，不讀取標頭或本文。
- `sessions show` 依原始順序輸出中繼資料與標頭，不讀取本文。
- `sessions body` 與 `sessions websocket ... get` 串流輸出原始位元組；`--output -` 時 stdout 僅輸出承載位元組。
- `sessions export` 支援輸出 `curl`、`raw-http` 或 `har`。
- `app open` 以 `-noattach` 啟動 Fiddler；`app close` 與 `app restart` 在確認後請求正常關閉視窗。
- 破壞性命令需要確認（非互動環境請使用 `--yes`）。

完整旗標、篩選條件與結束代碼請參閱 [CLI 參考](./cli.md)。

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

執行前景回環伺服器（一律需要透過 `config token show` 取得 Bearer 權杖）：

```powershell
fiddler-classic-cli mcp http
```

或使用常駐背景監聽器（預設停用且僅綁定回環位址）：

```powershell
# 將受管理的 MCP HTTP 監聽器設定在回環連接埠 8877
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# 啟動受管理的 MCP HTTP 監聽器
fiddler-classic-cli mcp service enable

# 建立具名用戶端憑證並一次性輸出其 Bearer 權杖
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### 工具

- 檢視：`get_status`、`start_capture`、`stop_capture`、`list_network_requests`、`summarize_network_requests`、`wait_for_network_request`、`get_network_request`、`get_network_request_body`、`diff_network_requests`、`list_websocket_messages`、`get_websocket_message`
- 操作：`clear_network_requests`、`remove_network_requests`、`save_network_archive`、`load_network_archive`、`replay_network_request`、`send_request`
- AutoResponder：`get_autoresponder_status`、`configure_autoresponder`、`list_autoresponder_rules`、`add_autoresponder_rule`、`update_autoresponder_rule`、`move_autoresponder_rule`、`remove_autoresponder_rule`、`clear_autoresponder_rules`、`save_autoresponder_rules`、`load_autoresponder_rules`
- 中斷點：`list_network_breakpoint_arms`、`arm_network_breakpoint`、`disarm_network_breakpoint`、`list_pending_network_breakpoints`、`wait_for_network_breakpoint`、`get_network_breakpoint`、`update_network_breakpoint`、`resume_network_breakpoint`、`abort_network_breakpoint`

承載資料工具會以 64 KiB 分塊與中繼資料分開回傳。

## Fiddler 面板

擴充套件會在 Fiddler Classic 內新增 `Fiddler Classic CLI` 分頁（`Tools -> Fiddler Classic CLI`），用來管理常駐 MCP HTTP 監聽器、已授權用戶端、作用中連線、具名管道、語言以及背景程式關閉原則。

![Fiddler Classic CLI 面板中的 MCP 分頁](../images/gui-mcp-tab.webp)

![Fiddler Classic CLI 面板中的設定分頁](../images/gui-settings-tab.webp)

`MCP`、`具名管道` 與 `設定` 分頁的完整控制項說明，請參閱 [Fiddler 面板指南](./gui.md)。

## Skills

Agent Skill 位於 [skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md)。若 `PATH` 中包含 `pnpx`、`pnpm`、`npx` 或 `corepack`，`install.ps1` 會自動安裝（可使用 `-SkipSkills` 略過），也可以手動安裝：

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## 安全性

擷取的流量絕不會被遮蔽或修改，因此輸出可能包含密碼、Cookie 與權杖。請將 stdout、匯出檔案與 SAZ 檔案視為敏感資料。

- 本機 IPC 與已儲存的權杖僅限目前 Windows 使用者存取。
- 遠端 MCP HTTP 綁定與匿名 `none` 驗證模式皆需要明確確認。
- `capture start|stop` 僅切換 Windows 系統代理，絕不安裝或信任任何憑證。

安全原則請參閱 [SECURITY.md](./SECURITY.md)，隱私說明請參閱 [PRIVACY.md](./PRIVACY.md)，貢獻指南請參閱 [CONTRIBUTING.md](./CONTRIBUTING.md)。

## 文件

- [安裝指南](./installation.md)
- [Fiddler 面板](./gui.md)
- [CLI 參考](./cli.md)
- [功能類型](./feature-types.md)

## 建置

需要 .NET 10 SDK 與本機安裝的 Fiddler Classic（若未安裝於預設路徑，請傳入 `-p:FiddlerInstallDir="C:\path\to\Fiddler"`）：

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

使用 `./scripts/install-local.ps1` 安裝本機建置版本。

## 授權條款

Copyright 2026 SpecterShell. [Apache License 2.0](../../LICENSE)。
