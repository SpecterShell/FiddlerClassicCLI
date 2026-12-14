# CLI 參考

[English](../en/cli.md) | [简体中文](../zh-Hans/cli.md) | **繁體中文** | [日本語](../ja/cli.md) | [한국어](../ko/cli.md) | [Deutsch](../de/cli.md) | [Français](../fr/cli.md) | [Español](../es/cli.md) | [Português (Brasil)](../pt-BR/cli.md) | [Русский](../ru/cli.md) | [Italiano](../it/cli.md) | [Polski](../pl/cli.md) | [Türkçe](../tr/cli.md) | [Čeština](../cs/cli.md)

## 基本用法

不加引數直接執行 `fiddler-classic-cli` 或任何子命令即可顯示說明。傳入 `--version` 可查看已安裝版本。

全域選項適用於任何命令：

- `--json`：將結構化 JSON 輸出至 stdout（錯誤維持英文 JSON）。
- `--locale <locale>`：覆寫單次命令的人類可讀輸出語言（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr` 或 `cs`）。

輸出串流：

- stdout 僅承載宣告的輸出（人類可讀表格、`--json`、`--output -` 的原始位元組，或 `mcp stdio`）。
- stderr 承載錯誤與診斷資訊。
- 以 `@` 開頭的引數值維持字面意義（已停用回應檔展開）。
- 破壞性命令需要確認；在指令碼中請傳入 `--yes`（`-y`）。
- 重新導向 stdout 或設定 `NO_COLOR` 時會輸出純 ASCII 表格；窄終端機會切換為垂直堆疊記錄。

## 語言

設定 CLI 與 Fiddler 面板共用的顯示語言（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr` 或 `cs`），儲存於 `%LOCALAPPDATA%\FiddlerClassicCLI\config.json`（`Locale` 欄位）。

```powershell
# 顯示已儲存與目前生效的顯示語言
fiddler-classic-cli config locale show

# 將預設語言儲存為繁體中文
fiddler-classic-cli config locale set zh-Hant

# 僅在單次命令中覆寫顯示語言
fiddler-classic-cli status --locale en
```

## 診斷

檢查本機 Fiddler Classic 設定、連線健康狀態與擷取狀態。

```powershell
# 執行所有本機環境與連線檢查
fiddler-classic-cli doctor

# 寫出僅含中繼資料的診斷報告（不含流量或權杖）
fiddler-classic-cli doctor --output report.json

# 顯示即時擷取狀態、代理連接埠與工作階段數量
fiddler-classic-cli status
```

## Fiddler 應用程式

管理目前使用者的 Fiddler Classic 處理程序，絕不強制終止或自動關閉原生對話方塊。

```powershell
# 列出已安裝的 Fiddler Classic 執行檔與執行中的處理程序
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# 以 -noattach 啟動 Fiddler Classic
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# 請求正常關閉執行中的 Fiddler Classic 視窗
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# 正常關閉並以 -noattach 重新啟動 Fiddler Classic
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## 擷取

透過 Fiddler Classic 切換 Windows 系統代理擷取，不會安裝或信任任何憑證。

```powershell
# 將 Fiddler Classic 掛接為 Windows 系統代理伺服器
fiddler-classic-cli capture start

# 取消掛接 Fiddler Classic 的 Windows 系統代理伺服器
fiddler-classic-cli capture stop
```

## 工作階段

檢視、監看、重送、封存與管理已擷取的 HTTP(S) 工作階段與 WebSocket 訊框。承載資料絕不解碼或遮蔽，且 `.saz` 路徑必須為絕對路徑。

```powershell
# 列出已擷取的工作階段，或彙整筆數、大小與耗時（--summary）
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# 監看新完成的工作階段，直到逾時或達到筆數上限
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# 顯示工作階段中繼資料與依原始順序排列的標頭（不讀取本文）
fiddler-classic-cli sessions show <session-id>

# 將原始請求或回應本文寫入檔案或 stdout（-）
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# 比較兩個工作階段的中繼資料、標頭、耗時與本文雜湊
fiddler-classic-cli sessions diff <left-id> <right-id>

# 清除 Fiddler Classic 中的所有工作階段
fiddler-classic-cli sessions clear --yes

# 從 Fiddler Classic 移除指定的工作階段 ID
fiddler-classic-cli sessions remove --ids 1 2 --yes

# 將全部或指定的工作階段儲存為 SAZ 封存檔
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# 從 SAZ 封存檔載入工作階段至 Fiddler Classic
fiddler-classic-cli sessions load <absolute-path.saz>

# 透過 Fiddler Classic 重送已擷取的工作階段
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# 列出通道工作階段中擷取的 WebSocket 訊框
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# 將原始 WebSocket 訊框承載資料寫入檔案或 stdout（-）
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

範例：

```powershell
# 尋找耗時超過 500 毫秒的失敗 API 回應
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# 檢視工作階段 42 的中繼資料與標頭
fiddler-classic-cli sessions show 42

# 將工作階段 42 的原始回應本文儲存至磁碟
fiddler-classic-cli sessions body 42 --direction response --output response.json

# 將工作階段 42 的原始回應位元組串流輸出至 stdout
fiddler-classic-cli sessions body 42 --direction response --output -

# 以 JSON Lines 監看接下來 3 筆完成的 POST 請求
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# 移除條件式標頭後重送工作階段 42 並等待完成
fiddler-classic-cli sessions replay 42 --unconditional --wait

# 比較原始工作階段與重送後的工作階段
fiddler-classic-cli sessions diff 42 43

# 將指定的工作階段儲存為 SAZ 封存檔
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# 列出工作階段 50 的前 20 個 WebSocket 訊框
fiddler-classic-cli sessions websocket 50 list --limit 20

# 匯出工作階段 50 第 0 個訊框的承載資料
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## 篩選條件

`sessions list`、`sessions watch` 與 HAR `sessions export` 共用的篩選選項：

| 選項 | 說明 |
| --- | --- |
| `--min-id`、`--max-id` | 包含邊界的工作階段 ID 範圍（用於 `list` 與 HAR `export`）。 |
| `--method` | 精確匹配的 HTTP 方法。 |
| `--host` | 主機名稱子字串。 |
| `--url` | 完整 URL 子字串。 |
| `--status` | 精確匹配的 HTTP 狀態碼。 |
| `--content-type` | 回應 `Content-Type` 子字串。 |
| `--process` | 用戶端處理程序名稱子字串。 |
| `--header-name`、`--header-value` | 精確標頭名稱 / 標頭值子字串（請求或回應）。 |
| `--min-duration-ms`、`--max-duration-ms` | 耗時範圍（毫秒）。 |
| `--protocol` | 精確通訊協定字串（例如 `HTTP/1.1`）。 |
| `--min-body-bytes`、`--max-body-bytes` | 請求與回應合併本文位元組範圍。 |
| `--errors-only`、`--successful-only` | 僅包含中止或 HTTP 400+ 工作階段，或加以排除（兩者互斥）。 |
| `--body-contains` | 在限定本文前綴中精確比對 UTF-8 子字串。 |
| `--body-direction` | 本文搜尋方向：`request` 或 `response`（預設 `response`）。 |
| `--body-search-bytes` | 每個工作階段搜尋的最大前綴位元組數（預設 65,536，上限 1,048,576）。 |

## 匯出

將擷取流量匯出為 `curl`、`raw-http` 或 HAR 1.2，不遮蔽任何標頭或本文。

```powershell
# 將單一工作階段匯出為 cURL 命令或原始 HTTP 請求
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# 將篩選後的工作階段匯出為 HAR 1.2 檔案
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

範例：

```powershell
# 將工作階段 42 的 cURL 命令輸出至 stdout
fiddler-classic-cli sessions export 42 --format curl --output -

# 儲存工作階段 42 的原始線路請求封包
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# 將最多 50 筆符合的工作階段匯出為 HAR 1.2 檔案
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# 使用包含邊界的 ID 範圍將單一工作階段匯出為 HAR 1.2
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## 請求

透過 Fiddler Classic 傳送 `http://` 或 `https://` 請求（`--body` 與 `--body-file` 互斥，上限 4 MiB）。

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

範例：

```powershell
# 傳送 GET 請求並等待擷取完成
fiddler-classic-cli request send https://api.example.test/health --wait

# 傳送附帶內嵌 JSON 本文的 POST 請求
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# 使用 PUT 上傳二進位檔案
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

管理 Fiddler Classic AutoResponder 開關與有序規則（上限 5,000 條，直接由 Fiddler 執行比對）。

```powershell
# 顯示 AutoResponder 開關與規則數量
fiddler-classic-cli autoresponder status

# 更新 AutoResponder 全域開關
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# 依比對順序列出規則
fiddler-classic-cli autoresponder rules list

# 新增一條比對/動作規則
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# 更新現有規則的欄位
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# 將規則移至從 0 開始的索引位置
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# 移除單一規則
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# 清除所有 AutoResponder 規則
fiddler-classic-cli autoresponder rules clear --yes

# 將所有規則儲存至 FARX 檔案
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# 從 FARX 檔案載入或取代規則
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

範例：

```powershell
# 新增回傳本機檔案並附帶 150 毫秒延遲的規則
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Local flags" --latency-ms 150

# 啟用 AutoResponder、允許未匹配穿透並套用各規則延遲
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# 檢視作用中的規則與其 ID
fiddler-classic-cli autoresponder rules list

# 將所有 AutoResponder 規則備份至 FARX 檔案
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## 中斷點

在 Fiddler Classic 中暫停、修改、繼續或中止即時流量（預設一次性、預設暫停 30 秒 / 上限 300 秒，最多 128 個觸發規則與 128 個暫停工作階段）。

```powershell
# 顯示作用中的觸發規則與目前暫停的工作階段
fiddler-classic-cli breakpoints status

# 列出作用中的中斷點觸發規則
fiddler-classic-cli breakpoints arms

# 啟用請求或回應中斷點
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# 移除作用中的觸發規則，但不繼續已暫停的工作階段
fiddler-classic-cli breakpoints disarm <arm-id>

# 列出目前暫停中的中斷點
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# 等待指定序號游標之後新暫停的中斷點
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# 顯示暫停中斷點的中繼資料與標頭
fiddler-classic-cli breakpoints show <breakpoint-id>

# 在繼續前修改暫停中的請求或回應
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# 繼續暫停中的工作階段
fiddler-classic-cli breakpoints resume <breakpoint-id>

# 中止暫停中的工作階段
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

範例：

```powershell
# 為 POST 呼叫啟用一次性請求中斷點
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# 最多等待 30 秒，直到匹配的請求暫停
fiddler-classic-cli breakpoints wait --timeout 30

# 檢視已暫停的請求
fiddler-classic-cli breakpoints show bp-1

# 加入自訂標頭並移除 If-None-Match
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# 繼續放行修改後的請求
fiddler-classic-cli breakpoints resume bp-1

# 針對 HTTP 500 啟用回應中斷點
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# 等待 500 回應進入暫停
fiddler-classic-cli breakpoints wait --timeout 30

# 替換回應狀態碼與本文
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# 繼續放行修改後的回應
fiddler-classic-cli breakpoints resume bp-2
```

## 背景程式

控制負責請求中繼與託管受管理 HTTP 的背景程式（自動關閉預設為 `never`；`idle` 支援 `1` 至 `10080` 分鐘）。

```powershell
# 若背景程式未執行則啟動
fiddler-classic-cli daemon start

# 顯示背景程式處理程序、管道與關閉原則狀態
fiddler-classic-cli daemon status

# 停止背景程式及其 MCP HTTP 監聽器
fiddler-classic-cli daemon stop

# 設定閒置自動關閉原則
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

透過 stdio 或回環 HTTP 執行前景 MCP 伺服器（本文與 WebSocket 工具每次呼叫最多回傳 64 KiB）。

前景 stdio 伺服器：

```powershell
fiddler-classic-cli mcp stdio
```

前景回環 HTTP 伺服器與權杖管理：

```powershell
# 啟動前景回環 HTTP MCP 伺服器
fiddler-classic-cli mcp http [--port 8877]

# 輸出預設 HTTP Bearer 權杖
fiddler-classic-cli config token show

# 產生並儲存新的預設 HTTP Bearer 權杖
fiddler-classic-cli config token rotate
```

MCP 工具群組（共 36 個工具）：

- 檢視：`get_status`、`start_capture`、`stop_capture`、`list_network_requests`、`summarize_network_requests`、`wait_for_network_request`、`get_network_request`、`get_network_request_body`、`diff_network_requests`、`list_websocket_messages`、`get_websocket_message`
- 操作：`clear_network_requests`、`remove_network_requests`、`save_network_archive`、`load_network_archive`、`replay_network_request`、`send_request`
- AutoResponder：`get_autoresponder_status`、`configure_autoresponder`、`list_autoresponder_rules`、`add_autoresponder_rule`、`update_autoresponder_rule`、`move_autoresponder_rule`、`remove_autoresponder_rule`、`clear_autoresponder_rules`、`save_autoresponder_rules`、`load_autoresponder_rules`
- 中斷點：`list_network_breakpoint_arms`、`arm_network_breakpoint`、`disarm_network_breakpoint`、`list_pending_network_breakpoints`、`wait_for_network_breakpoint`、`get_network_breakpoint`、`update_network_breakpoint`、`resume_network_breakpoint`、`abort_network_breakpoint`

## 受管理 HTTP

管理由背景程式託管的 MCP HTTP 監聽器、用戶端與連線（預設停用且僅綁定回環、`--authentication non-loopback`，一律拒絕瀏覽器 `Origin` 標頭）。

```powershell
# 顯示已儲存與即時的受管理 HTTP 監聽器狀態
fiddler-classic-cli mcp service status

# 設定綁定模式、位址、連接埠、啟動原則與驗證模式
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# 啟用並啟動受管理 HTTP 監聽器
fiddler-classic-cli mcp service enable [--yes]

# 停用並停止受管理 HTTP 監聽器
fiddler-classic-cli mcp service disable [--yes]

# 列出已授權的具名用戶端（不輸出權杖）
fiddler-classic-cli mcp clients list

# 授權具名用戶端並一次性輸出其 Bearer 權杖
fiddler-classic-cli mcp clients authorize --name "Local agent"

# 撤銷具名用戶端並中斷其作用中連線
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# 列出作用中的受管理 HTTP 連線
fiddler-classic-cli mcp connections list

# 中斷單一作用中的受管理 HTTP 連線
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

範例：

```powershell
# 即使在回環介面也要求 Bearer 權杖並設為自動啟動
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# 啟動受管理 HTTP 監聽器
fiddler-classic-cli mcp service enable

# 為自動化作業授權具名用戶端
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## 指令碼範例

結合 `--json` 與 PowerShell 管線，自動化檢視工作階段與處理中斷點。

檢視最新的失敗工作階段：

```powershell
# 以 JSON 取得最新一筆錯誤工作階段
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # 輸出該失敗工作階段的標頭與中繼資料
    fiddler-classic-cli sessions show $id
    # 儲存其原始回應本文供後續分析
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

動態改寫暫停中的請求：

```powershell
# 啟用一次性請求中斷點
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# 等待下一筆暫停的請求並解析其中斷點 ID
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # 為暫停中的請求加入追蹤標頭
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # 繼續放行修改後的請求
    fiddler-classic-cli breakpoints resume $id
}
```

## 結束代碼

所有命令通用的處理程序結束代碼：

| 代碼 | 說明 |
| --- | --- |
| `0` | 成功或輸出說明。 |
| `1` | 非預期的內部錯誤。 |
| `2` | 引數無效、請求無效或通訊協定版本不符。 |
| `3` | 未安裝 Fiddler Classic。 |
| `4` | Fiddler Classic、橋接擴充或背景程式無法使用。 |
| `5` | 操作遭拒絕、找不到項目、發生衝突或缺少確認。 |
| `6` | 操作逾時。 |

## 相關文件

- [README](./README.md)
- [安裝指南](./installation.md)
- [功能類型](./feature-types.md)
