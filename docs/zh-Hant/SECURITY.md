# 安全性原則

[English](../../SECURITY.md) | [简体中文](../zh-Hans/SECURITY.md) | **繁體中文** | [日本語](../ja/SECURITY.md) | [한국어](../ko/SECURITY.md) | [Deutsch](../de/SECURITY.md) | [Français](../fr/SECURITY.md) | [Español](../es/SECURITY.md) | [Português (Brasil)](../pt-BR/SECURITY.md) | [Русский](../ru/SECURITY.md) | [Italiano](../it/SECURITY.md) | [Polski](../pl/SECURITY.md) | [Türkçe](../tr/SECURITY.md) | [Čeština](../cs/SECURITY.md)

## 弱點回報

請透過 [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new) 私下回報安全性問題。

請勿針對疑似弱點建立公開 Issue，也切勿附上真實的擷取流量、權杖、Cookie 或 SAZ/FARX 檔案。請使用合成資料提供最小重現步驟。

## 支援範圍

安全性修補以 Windows x64 搭配 Fiddler Classic 5.x 與 6.x 的最新版 Fiddler Classic CLI 為對象。

Fiddler Classic、其擴充套件、CLI 與背景程式皆以目前 Windows 使用者的權限執行。本機 IPC 通道、已儲存設定與權杖皆限制為該使用者存取，且具名用戶端權杖僅儲存為 SHA-256 雜湊值。以相同 Windows 使用者身分執行的其他處理程序可存取相同的檔案與本機端點；本專案不針對同使用者的惡意軟體提供沙箱隔離。

## 擷取資料

Fiddler 工作階段常包含密碼、Cookie、API 金鑰與個人資料。Fiddler Classic CLI 會原樣回傳擷取的標頭、本文與 WebSocket 訊框，不進行遮蔽或修改。

- 請將終端機輸出、MCP 對話紀錄、匯出檔（`curl`、`raw-http`、`har`）與 SAZ/FARX 檔案視為敏感資料。
- `sessions list --summary` 會省略標頭與本文，但仍包含主機名稱與計數。
- `doctor --output` 會寫出僅含中繼資料的報告（版本、功能、監聽器狀態與固定錯誤訊息），不含流量、權杖、用戶端名稱、區域網路 IP 或本機路徑。分享前請先檢閱。

## MCP HTTP

系統提供兩種 HTTP 監聽器：

- `mcp http`（前景）：一律僅限回環介面，且一律需要 Bearer 權杖。
- `mcp service`（背景程式管理）：預設停用且僅限回環介面，驗證模式為 `--authentication non-loopback`。

`mcp service` 的驗證模式：

| 模式 | 行為 |
| --- | --- |
| `required` | 每個請求都必須提供有效的 Bearer 權杖。 |
| `non-loopback` | 預設值。僅在連線的本機與遠端通訊端 IP 皆為回環位址時略過權杖檢查。 |
| `none` | 對所有可連線的用戶端略過權杖檢查。需要明確確認。 |

重要規則：

- `Host`、`Forwarded` 與 `X-Forwarded-For` 標頭絕不會授予 `non-loopback` 豁免；即使從本機發送至區域網路 IP 的請求仍需要權杖。
- 在 `non-loopback` 或 `none` 模式下，同一部電腦上的其他 Windows 帳戶與透過回環介面連線的本機反向代理伺服器皆可取得完整 MCP 權限。在共用機器或本機中繼環境下，請使用 `required`。
- 遠端綁定（`all` 或非回環的 `selected` 位址）使用明文 HTTP 並需要明確確認。網路路徑上的任何人都可能讀取流量並重複使用 Bearer 權杖。
- 兩個 HTTP 監聽器一律拒絕包含瀏覽器 `Origin` 標頭的請求（HTTP 403），即使憑證有效亦同。匿名請求也必須提供符合接收通訊端位址與連接埠（或回環上的 `localhost`）的 `Host` 標頭，以防範 DNS Rebinding 攻擊。
- 變更綁定模式、連接埠或驗證模式前，請先停止 `mcp service`。撤銷用戶端權杖會立即拒絕新請求，並中斷該用戶端所有作用中的受管理 HTTP 連線。
- 用戶端中繼資料（`clientInfo` 與 capabilities）不受信任，絕不會作為授權依據。

## 本機存取

- `capture start` 與 `capture stop` 僅會掛接或取消掛接 Fiddler Classic 作為 Windows 系統代理。停止擷取不會阻擋直接導向 Fiddler 代理連接埠的用戶端。
- 本專案絕不產生、安裝或信任 TLS 憑證，也不修改 Windows 防火牆規則或網路路由。HTTPS 解密完全由 Fiddler Classic 自行設定。
- `scripts/install.ps1` 在執行 `fiddler-classic-cli.exe` 前會驗證 GitHub 的 SHA-256 資產摘要（本機 ZIP 安裝則要求相符的 `SHA256SUMS` 項目）。除非指定 `-SkipSkills`，否則會呼叫 `PATH` 上第一個可用的 `pnpx`、`pnpm`、`npx` 或 `corepack` 安裝 Agent Skill。請僅執行來自受信任來源的發行版本與指令碼。

## 流量修改

- AutoResponder 規則會直接交由 Fiddler Classic 處理。原生動作可重新導向、延遲、丟棄、合成回應，或讀取目前 Windows 使用者可存取的檔案。啟用前請先檢閱代理程式建議的規則。
- 中斷點會在轉發前暫停並修改即時請求或回應。受管理的觸發規則預設為一次性，並於有限的暫停逾時後自動放行；在 Fiddler 中手動設定的暫停沒有橋接逾時限制。
- 破壞性操作（`app close|restart`、清除工作階段或規則、刪除規則、覆寫 SAZ/FARX/匯出檔、中止中斷點、撤銷權杖、中斷用戶端連線，以及啟用遠端或未驗證 HTTP）皆需明確確認（CLI 中使用 `--yes`，MCP 中提供確認參數）。
- `app close` 與 `app restart` 會驗證目前使用者的處理程序擁有權、請求正常關閉視窗，絕不強制終止 Fiddler 或自動關閉原生對話方塊。
- `daemon stop` 與背景程式閒置關閉不會撤銷權杖，也不會停用已儲存的 HTTP 啟動原則；若要終止存取，請停用受管理服務或撤銷憑證。
