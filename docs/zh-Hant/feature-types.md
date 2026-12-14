# 功能類型

[English](../en/feature-types.md) | [简体中文](../zh-Hans/feature-types.md) | **繁體中文** | [日本語](../ja/feature-types.md) | [한국어](../ko/feature-types.md) | [Deutsch](../de/feature-types.md) | [Français](../fr/feature-types.md) | [Español](../es/feature-types.md) | [Português (Brasil)](../pt-BR/feature-types.md) | [Русский](../ru/feature-types.md) | [Italiano](../it/feature-types.md) | [Polski](../pl/feature-types.md) | [Türkçe](../tr/feature-types.md) | [Čeština](../cs/feature-types.md)

Fiddler Classic CLI 的每項公開功能都會依其行為源自 Fiddler Classic 本身或主程式端程式碼的比例進行分類。

## 類型

| 類型 | 說明 |
| --- | --- |
| `Native` | 直接呼叫 Fiddler Classic，將比對、規則、重送、封存或代理行為交由 Fiddler 執行。 |
| `Native adapter` | 在不取代底層引擎的前提下，為 Fiddler Classic 功能提供穩定 ID、分塊讀取、逾時控制或結構化輸出。 |
| `Custom` | 針對 Fiddler Classic 擷取的原始資料實作唯讀分析或匯出格式化。 |
| `Hybrid` | 結合原生 Fiddler 掛鉤或動作，以及主程式端的編排、篩選或限時等待。 |
| `Host` | 在 Fiddler Classic 之外執行（CLI、背景程式、MCP 伺服器、安裝程式、設定或處理程序控制）。 |

## 矩陣

| 領域 | 類型 | 備註 |
| --- | --- | --- |
| 代理擷取（`capture start`、`capture stop`） | `Native` | 直接切換 Fiddler Classic 的系統代理掛接狀態。 |
| SAZ 封存檔（`sessions save`、`sessions load`） | `Native` | 使用 Fiddler Classic 原生 SAZ 讀寫支援。 |
| 請求重送與傳送（`sessions replay`、`request send`） | `Native` | 透過 Fiddler Classic 排程傳送請求；加上 `--wait` 會加入限時等待（`Hybrid`）。 |
| AutoResponder 規則與 `.farx` 檔案 | `Native adapter` | 將規則比對與 `.farx` I/O 委派給 Fiddler Classic，同時提供穩定規則 ID。 |
| 中斷點（`breakpoints *`） | `Hybrid` | 使用 Fiddler Classic 請求/回應掛鉤，並加上限時暫停、觸發篩選與遠端修改。 |
| 工作階段清單、詳情、原始本文、WebSocket | `Native adapter` | 建立 Fiddler 工作階段狀態快照，並提供分頁與原始位元組分塊讀取。 |
| 工作階段監看（`sessions watch`、`wait_for_network_request`） | `Hybrid` | 等待 Fiddler 工作階段完成事件，並結合篩選比對與逾時控制。 |
| 工作階段摘要、比較與匯出（`curl`、`raw-http`、`har`） | `Custom` | 根據未修改的擷取證據計算彙整統計、差異與匯出檔案。 |
| Fiddler 應用程式控制（`app detect`、`open`、`close`、`restart`） | `Host` | 偵測、以 `-noattach` 啟動並正常關閉目前使用者的 Fiddler 處理程序。 |
| 橋接安裝、背景程式、MCP stdio/HTTP、設定、`doctor` | `Host` | 管理本機擴充檔案、背景程式生命週期、MCP 傳輸、權杖、語言與診斷。 |
| Fiddler 面板（`MCP`、`具名管道`、`設定`） | `Hybrid` | 託管於 Fiddler Classic 內部，並與本機背景程式通訊以同步狀態與設定。 |

## 實機測試

預設的 `dotnet test` 不會啟動或修改 Fiddler Classic。實機 Fiddler 整合測試須透過環境變數明確啟用，並會在執行後還原原始狀態：

| 環境變數 | 範圍 |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | 針對執行中的 Fiddler Classic 執行唯讀檢查。 |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | 實機重送、發送、AutoResponder 與中斷點測試。 |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | 實機清除與移除工作階段測試。 |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | 實機系統代理切換測試。 |
| `FIDDLER_CLASSIC_PIPE_NAME` | 選用，用於隔離測試的自訂管道名稱。 |

## 相關文件

- [README](./README.md)
- [安裝指南](./installation.md)
- [CLI 參考](./cli.md)
