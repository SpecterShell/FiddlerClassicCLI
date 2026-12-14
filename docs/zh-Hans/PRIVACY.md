# 隐私说明

[English](../../PRIVACY.md) | **简体中文** | [繁體中文](../zh-Hant/PRIVACY.md) | [日本語](../ja/PRIVACY.md) | [한국어](../ko/PRIVACY.md) | [Deutsch](../de/PRIVACY.md) | [Français](../fr/PRIVACY.md) | [Español](../es/PRIVACY.md) | [Português (Brasil)](../pt-BR/PRIVACY.md) | [Русский](../ru/PRIVACY.md) | [Italiano](../it/PRIVACY.md) | [Polski](../pl/PRIVACY.md) | [Türkçe](../tr/PRIVACY.md) | [Čeština](../cs/PRIVACY.md)

## 遥测

Fiddler Classic CLI 不收集任何遥测数据、统计分析、使用指标或崩溃报告。

## 本地数据

Fiddler Classic CLI 写入的所有文件均保存在当前 Windows 用户目录内：

| 路径 | 内容 |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | MCP HTTP 配置、默认 Bearer 令牌、命名客户端令牌的 SHA-256 哈希、后台进程自动退出策略以及已保存的 `Locale` 语言偏好（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr` 或 `cs`）。 |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | 供 Fiddler 面板读取的已安装 CLI 路径与版本。 |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | 已安装的 `fiddler-classic-cli.exe`。 |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | 部署的 `FiddlerClassicCLI.Bridge.dll` 和 `FiddlerClassicCLI.Protocol.dll`。 |

导出文件（`sessions export`、`sessions body`、`sessions websocket ... get`）、归档（`sessions save`）、规则备份（`autoresponder rules save`）和诊断报告（`doctor --output`）仅在明确执行对应命令时写入你指定的路径。

## 抓包流量

捕获的会话仅保存在 Fiddler Classic 中，直到你主动查看、导出或保存。

- Fiddler Classic CLI 不会对捕获的标头、正文、Cookie、令牌或 WebSocket 帧做脱敏或改写。
- 后台进程仅在内存中维护必要的活动连接元数据，不会持久化捕获的 URL、标头、令牌或正文。
- 当你接入 MCP 客户端（例如 AI 编程 Agent）时，MCP 工具返回的会话元数据、标头或正文分块会发送给该客户端及其所连接的模型服务。

## 网络请求

Fiddler Classic CLI 自身不会发起任何后台网络请求。仅在以下场景会产生外部连接：

- 运行 `scripts/install.ps1` 会从 GitHub 下载 `fiddler-classic-cli.exe`（独立运行时还会拉取安装器本地化文本）。除非传入 `-SkipSkills`，脚本还会通过 `pnpx`、`pnpm`、`npx` 或 `corepack` 调用第三方 `skills` CLI，它会访问 npm 与 GitHub 并受其自身隐私策略约束。
- 运行 `request send` 或 `sessions replay` 会经由 Fiddler Classic 向你指定的目标 URL 发送流量。
- 启用远程 `mcp service` 绑定会在你配置的网卡上开放 HTTP 监听。
- Fiddler Classic 本身属于 Progress Telerik 的独立产品，适用其自身的隐私政策和更新检查机制。

## 诊断报告

`doctor --output` 仅写入包含版本号、支持能力、监听状态和固定错误信息的 JSON 元数据文件，不包含抓包流量、令牌、客户端名称、局域网地址、本地路径或原始异常文本。公开分享前请先检查文件内容。

## 清除数据

1. 停止后台进程（`fiddler-classic-cli daemon stop`）并卸载扩展（`fiddler-classic-cli bridge uninstall --yes`）。
2. 删除 `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` 和 `%LOCALAPPDATA%\FiddlerClassicCLI`。
3. 删除你自行保存的 `.saz`、`.farx`、导出文件或诊断报告。

## 联系方式

如有隐私或安全相关问题，可提交 [GitHub Issue](https://github.com/SpecterShell/FiddlerClassicCLI/issues)；涉及敏感信息时请使用 [GitHub 私有漏洞报告](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new)。
