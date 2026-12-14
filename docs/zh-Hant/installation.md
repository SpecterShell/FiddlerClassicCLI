# 安裝指南

[English](../en/installation.md) | [简体中文](../zh-Hans/installation.md) | **繁體中文** | [日本語](../ja/installation.md) | [한국어](../ko/installation.md) | [Deutsch](../de/installation.md) | [Français](../fr/installation.md) | [Español](../es/installation.md) | [Português (Brasil)](../pt-BR/installation.md) | [Русский](../ru/installation.md) | [Italiano](../it/installation.md) | [Polski](../pl/installation.md) | [Türkçe](../tr/installation.md) | [Čeština](../cs/installation.md)

## 系統需求

- Windows x64
- Fiddler Classic 5.x 或 6.x
- Windows PowerShell 5.1 或 PowerShell 7+（用於執行安裝指令碼）

## 安裝

下載並執行 [install.ps1](../../scripts/install.ps1)：

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

若想先檢閱指令碼內容再執行：

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

安裝程式會執行以下步驟：

1. 從最新的 GitHub Release 下載 `fiddler-classic-cli.exe` 並驗證其 SHA-256 摘要。
2. 將執行檔放置於 `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`。
3. 將該目錄加入使用者 `PATH`。
4. 將兩個 Fiddler 擴充組件（`FiddlerClassicCLI.Bridge.dll` 與 `FiddlerClassicCLI.Protocol.dll`）複製到 `%USERPROFILE%\Documents\Fiddler2\Scripts`。
5. 使用 `PATH` 中第一個可用的執行器（`pnpx`、`pnpm`、`npx` 或 `corepack`）安裝 `fiddler-classic-cli` Agent Skill。若皆未安裝，則顯示提示並略過此步驟。在互動式終端機中會以互動模式執行 `skills` CLI；在 `-Json` 或重新導向 I/O 時會自動傳入 `--global --yes`。

安裝程式不會啟動 Fiddler Classic、不會安裝 Windows 服務，也不會更動憑證。

安裝完成後請重新啟動 Fiddler Classic。首次啟動時，Fiddler 可能會提示允許兩個未驗證的擴充套件檔案（`FiddlerClassicCLI.Bridge.dll` 與 `FiddlerClassicCLI.Protocol.dll`）。確認後檢查安裝狀態：

```powershell
# 檢查本機安裝與橋接連線
fiddler-classic-cli doctor

# 顯示 Fiddler 擷取與工作階段狀態
fiddler-classic-cli status
```

## 選項

若需指定版本、安裝目錄或可解析輸出，可向 `install.ps1` 傳入參數：

| 參數 | 預設值 | 說明 |
| --- | --- | --- |
| `-Version` | `latest` | 要下載的發行標籤（例如 `v0.1.0`）。 |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | 目標安裝目錄。 |
| `-PackagePath` | 無 | 本機 `fiddler-classic-cli.exe`、發行目錄，或附帶同目錄 `SHA256SUMS` 的發行 ZIP。 |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | 下載來源的 GitHub `owner/name`。 |
| `-NoPathUpdate` | 關閉 | 略過更新使用者與目前工作階段的 `PATH`。 |
| `-SkipBridge` | 關閉 | 僅安裝 CLI，不部署 Fiddler 擴充套件。 |
| `-SkipSkills` | 關閉 | 略過透過 `pnpx`、`pnpm`、`npx` 或 `corepack` 安裝 Agent Skill。 |
| `-Json` | 關閉 | 向 stdout 輸出單一 JSON 安裝回執。 |
| `-Locale` | `system` | 本次安裝執行的輸出語言（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr` 或 `cs`）。 |

## 驗證

使用 GitHub CLI 驗證已下載執行檔的 GitHub 建置來源證明：

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

每個發行版本亦附帶 `SHA256SUMS` 檔案，供離線檢查碼驗證使用。

## 離線安裝

將發行 ZIP 與對應的 `SHA256SUMS` 檔案放在同一目錄，再將 ZIP 傳入 `-PackagePath`：

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

也可以將 `-PackagePath` 直接指向受信任的 `fiddler-classic-cli.exe` 或本機建置目錄。

## 更新

重新執行 `install.ps1` 即可取代執行檔並更新 Fiddler 擴充套件。若 Fiddler Classic 正在執行，請先停止背景程式（`fiddler-classic-cli daemon stop`），並在更新後重新啟動 Fiddler 以載入新版擴充檔案。

## 解除安裝

1. 若背景程式正在執行，請先停止：

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. 移除 Fiddler 擴充套件：

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. 重新啟動 Fiddler Classic，使其不再載入擴充套件。
4. 刪除 `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` 並將其從使用者 `PATH` 移除。
5. 若要一併移除已儲存的設定、權杖與語言偏好，請刪除 `%LOCALAPPDATA%\FiddlerClassicCLI`。

## Fiddler 面板

載入後，擴充套件會在 Fiddler Classic 內新增 `Fiddler Classic CLI` 分頁，包含三個子分頁：

- `MCP`：設定並切換常駐 MCP HTTP 監聽器、管理已授權用戶端，以及檢視或中斷作用中連線。
- `具名管道`：檢視橋接擴充與背景程式的管道狀態。
- `設定`：切換語言（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、`cs`）、設定 MCP 啟動與驗證以及背景程式關閉原則、檢視已安裝版本並開啟說明文件。

畫面截圖與詳細控制項說明請參閱 [Fiddler 面板指南](gui.md)。

## 建置

從原始碼建置需要 .NET 10 SDK 與本機安裝的 Fiddler Classic。若 Fiddler 未安裝在預設路徑，請傳入 `-p:FiddlerInstallDir="C:\path\to\Fiddler"`。

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

為目前使用者安裝本機發行輸出：

```powershell
./scripts/install-local.ps1
```

## 相關文件

- [README](./README.md)
- [Fiddler 面板](./gui.md)
- [CLI 參考](./cli.md)
- [功能類型](./feature-types.md)
