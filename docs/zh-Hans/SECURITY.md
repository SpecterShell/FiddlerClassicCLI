# 安全策略

[English](../../SECURITY.md) | **简体中文** | [繁體中文](../zh-Hant/SECURITY.md) | [日本語](../ja/SECURITY.md) | [한국어](../ko/SECURITY.md) | [Deutsch](../de/SECURITY.md) | [Français](../fr/SECURITY.md) | [Español](../es/SECURITY.md) | [Português (Brasil)](../pt-BR/SECURITY.md) | [Русский](../ru/SECURITY.md) | [Italiano](../it/SECURITY.md) | [Polski](../pl/SECURITY.md) | [Türkçe](../tr/SECURITY.md) | [Čeština](../cs/SECURITY.md)

## 漏洞报告

请通过 [GitHub 私有漏洞报告](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new)私下提交安全问题。

请勿为疑似漏洞公开提交 Issue，也不要附带真实抓包流量、令牌、Cookie 或 SAZ/FARX 文件。请使用合成数据提供最小复现步骤。

## 适用范围

安全修复面向 Windows x64 上搭配 Fiddler Classic 5.x 和 6.x 使用的最新版本 Fiddler Classic CLI。

Fiddler Classic、扩展、CLI 及后台进程均以当前 Windows 用户权限运行。本地 IPC 通道、保存的配置和令牌仅限该用户访问，命名客户端令牌仅存储 SHA-256 哈希。以同一 Windows 用户运行的其它进程同样可以访问这些文件和本地端点；本项目不提供针对同用户恶意软件的沙箱隔离。

## 抓包数据

Fiddler 会话常包含密码、Cookie、API 密钥和个人信息。Fiddler Classic CLI 会原样返回捕获的标头、正文和 WebSocket 帧，不做脱敏或改写。

- 请将终端输出、MCP 对话记录、导出文件（`curl`、`raw-http`、`har`）及 SAZ/FARX 归档视为敏感数据。
- `sessions list --summary` 不包含标头和正文，但仍包含主机名和请求计数。
- `doctor --output` 仅导出元数据报告（版本号、支持能力、监听状态和固定错误信息），不包含流量、令牌、客户端名称、局域网 IP 或本地路径。公开分享前请先检查。

## MCP HTTP

提供两种 HTTP 监听方式：

- `mcp http`（前台）：始终仅绑定回环地址，且始终要求 Bearer 令牌。
- `mcp service`（后台管理）：默认关闭、仅绑定回环地址，认证模式默认为 `non-loopback`。

`mcp service` 支持的认证模式：

| 模式 | 行为 |
| --- | --- |
| `required` | 每个请求都必须携带有效 Bearer 令牌。 |
| `non-loopback` | 默认模式。仅当连接两端的本地和远端套接字 IP 均为回环地址时免令牌。 |
| `none` | 对所有可达客户端免令牌。需要显式确认。 |

安全规则：

- `Host`、`Forwarded` 和 `X-Forwarded-For` 标头不会触发 `non-loopback` 免令牌；即使从本机访问局域网 IP，也必须携带令牌。
- 在 `non-loopback` 或 `none` 模式下，同一主机上的其他 Windows 账户以及通过回环连接的本地反向代理均可无令牌访问完整 MCP 能力。在共享主机或使用本地中继时，请设置为 `required`。
- 远程绑定（`all` 或非回环 `selected` 地址）使用明文 HTTP 且需要显式确认，网络路径上的监听者可以读取流量并复用 Bearer 令牌。
- 两种 HTTP 监听都会对携带浏览器 `Origin` 标头的请求返回 HTTP 403，即使凭据有效也会拒绝。匿名请求还要求 `Host` 标头与接收套接字的实际地址和端口匹配（回环连接允许 `localhost`），以防止 DNS 重绑定。
- 修改 `mcp service` 的绑定模式、端口或认证模式前需先停用服务。撤销客户端令牌会立即拒绝后续请求，并断开该客户端在后台服务上的活动连接。
- 客户端元数据（`clientInfo` 和能力声明）视为不可信输入，不用于授权判断。

## 本地边界

- `capture start` 和 `capture stop` 仅将 Fiddler Classic 设为或取消 Windows 系统代理。停止系统代理抓包不会阻断直接指向 Fiddler 代理端口的客户端。
- 本项目不生成、安装或信任 TLS 证书，也不修改 Windows 防火墙规则或网络路由。HTTPS 解密仅在 Fiddler Classic 内自行配置。
- `scripts/install.ps1` 在运行 `fiddler-classic-cli.exe` 前会校验 GitHub 文件的 SHA-256 摘要（本地 ZIP 安装要求同目录 `SHA256SUMS` 校验匹配）。除非指定 `-SkipSkills`，脚本会调用 `PATH` 中最先找到的 `pnpx`、`pnpm`、`npx` 或 `corepack` 安装 Agent Skill。请仅运行可信来源的脚本与发布包。

## 流量修改

- AutoResponder 规则原样交给 Fiddler Classic 执行。原生动作可重定向、延迟、丢弃、伪造响应，或读取当前 Windows 用户有权访问的本地文件。启用 Agent 提议的规则前请先检查。
- 断点会在放行前暂停并修改实时请求或响应。托管断点默认触发一次且在限时后自动放行；在 Fiddler 中手动设置的暂停不受桥接超时限制。
- 破坏性操作（`app close|restart`、清空会话或规则、删除规则、覆盖 SAZ/FARX/导出文件、中止断点、撤销令牌、断开连接，以及启用远程或无认证 HTTP）均需要显式确认（CLI 传 `--yes`，MCP 传对应确认参数）。
- `app close` 和 `app restart` 会校验当前用户的进程归属并请求正常关闭窗口，不会强制结束进程或自动关闭原生弹窗。
- `daemon stop` 与空闲自动退出不会撤销令牌，也不会停用已保存的 HTTP 启动策略；如需终止访问，请停用后台服务或撤销凭据。
