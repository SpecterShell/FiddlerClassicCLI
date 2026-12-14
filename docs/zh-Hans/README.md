# Fiddler Classic CLI

[English](../../README.md) | **简体中文** | [繁體中文](../zh-Hant/README.md) | [日本語](../ja/README.md) | [한국어](../ko/README.md) | [Deutsch](../de/README.md) | [Français](../fr/README.md) | [Español](../es/README.md) | [Português (Brasil)](../pt-BR/README.md) | [Русский](../ru/README.md) | [Italiano](../it/README.md) | [Polski](../pl/README.md) | [Türkçe](../tr/README.md) | [Čeština](../cs/README.md)

Windows 上适用于 Fiddler Classic 5.x 和 6.x 的命令行工具与 MCP 服务器。可在脚本或 AI Agent 中查看捕获流量、重放请求、管理 AutoResponder 规则以及控制断点。

本项目与 Progress Telerik 无关。Fiddler Classic 仍负责实际抓包。

![Fiddler Classic 与 Fiddler Classic CLI 列出并查看捕获会话的截图](../images/cli-sessions-preview.webp)

## 环境要求

- Windows x64
- Fiddler Classic 5.x 或 6.x

## 安装

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

脚本会从最新的 GitHub Release 下载 `fiddler-classic-cli.exe`，校验 SHA-256 摘要，安装到 `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`，更新当前用户 `PATH`，部署 Fiddler 扩展，并在检测到 `pnpx`、`pnpm`、`npx` 或 `corepack` 时安装 Agent Skill（传 `-SkipSkills` 可跳过）。运行前请先查看 [install.ps1](../../scripts/install.ps1)。

安装完成后重启 Fiddler Classic。首次启动时，Fiddler 可能会对两个未签名扩展文件（`FiddlerClassicCLI.Bridge.dll` 和 `FiddlerClassicCLI.Protocol.dll`）弹出确认提示。允许加载后检查连接状态：

```powershell
# 检查 Fiddler 安装、扩展文件和本地连接
fiddler-classic-cli doctor

# 查看 Fiddler 抓包状态与当前会话计数
fiddler-classic-cli status
```

离线安装、自定义路径以及 `gh attestation verify` 校验步骤见[安装指南](./installation.md)。

## 快速开始

抓取并查看流量：

```powershell
# 启动 Fiddler Classic（启动时不挂接系统代理）
fiddler-classic-cli app open

# 将 Fiddler Classic 挂接为 Windows 系统代理
fiddler-classic-cli capture start

# 列出匹配指定主机名的已捕获会话
fiddler-classic-cli sessions list --host example.test

# 查看会话 1 的元数据与按原始顺序排列的标头
fiddler-classic-cli sessions show 1

# 将会话 1 的原始响应正文保存到文件
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# 取消 Fiddler Classic 的 Windows 系统代理挂接
fiddler-classic-cli capture stop
```

筛选失败请求并监听新流量：

```powershell
# 列出指定主机最多 20 条中止或 HTTP 400+ 会话
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# 仅按元数据汇总计数、大小和耗时，不读取正文
fiddler-classic-cli sessions list --host api.example.test --summary

# 以 JSON Lines 监听接下来 5 条完成的 POST 会话
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

重放、对比与导出会话：

```powershell
# 去除条件请求头后重放会话 42 并等待完成
fiddler-classic-cli sessions replay 42 --unconditional --wait

# 对比两条会话的元数据、标头、耗时与正文哈希
fiddler-classic-cli sessions diff 41 42

# 将会话 42 导出为 cURL 命令
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# 将匹配的会话导出为 HAR 1.2 归档
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

使用 AutoResponder 拦截并返回本地桩响应：

```powershell
# 添加精确匹配 URL 并返回 HTTP 200 的规则
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Local stub"

# 启用 AutoResponder，同时允许未匹配请求继续访问网络
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

使用断点暂停并修改实时请求：

```powershell
# 布防一次性请求断点，最长保持 60 秒
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# 最多等待 30 秒，直到匹配的请求被暂停
fiddler-classic-cli breakpoints wait --timeout 30

# 为暂停中的断点 bp-1 添加标头并替换正文
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# 放行暂停中的断点 bp-1
fiddler-classic-cli breakpoints resume bp-1
```

更多示例见 [CLI 参考](./cli.md)。

## 命令

直接运行 `fiddler-classic-cli` 或任意子命令即可查看帮助。添加 `--json` 可输出结构化 JSON，使用 `--locale <locale>`（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、`cs`）可覆盖单次调用的语言。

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

主要行为：

- `sessions list` 默认返回 100 条会话（上限 1,000），`--summary` 仅按元数据汇总计数、大小和耗时，不读取标头或正文。
- `sessions show` 按原始顺序输出元数据与标头，不读取正文。
- `sessions body` 和 `sessions websocket ... get` 流式输出原始字节，`--output -` 时 stdout 仅输出载荷字节。
- `sessions export` 支持导出为 `curl`、`raw-http` 或 `har`。
- `app open` 使用 `-noattach` 启动 Fiddler；`app close` 与 `app restart` 在确认后请求正常关闭窗口。
- 破坏性操作需要确认（非交互场景传 `--yes`）。

完整选项、过滤器和退出码见 [CLI 参考](./cli.md)。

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

运行前台回环服务器（始终需要通过 `config token show` 获取 Bearer 令牌）：

```powershell
fiddler-classic-cli mcp http
```

或启用后台持久监听（默认关闭且仅绑定回环）：

```powershell
# 将后台 MCP HTTP 监听配置为回环端口 8877
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# 启用后台 MCP HTTP 监听
fiddler-classic-cli mcp service enable

# 创建命名客户端凭据并一次性输出 Bearer 令牌
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### 工具列表

- 检查：`get_status`、`start_capture`、`stop_capture`、`list_network_requests`、`summarize_network_requests`、`wait_for_network_request`、`get_network_request`、`get_network_request_body`、`diff_network_requests`、`list_websocket_messages`、`get_websocket_message`
- 操作：`clear_network_requests`、`remove_network_requests`、`save_network_archive`、`load_network_archive`、`replay_network_request`、`send_request`
- AutoResponder：`get_autoresponder_status`、`configure_autoresponder`、`list_autoresponder_rules`、`add_autoresponder_rule`、`update_autoresponder_rule`、`move_autoresponder_rule`、`remove_autoresponder_rule`、`clear_autoresponder_rules`、`save_autoresponder_rules`、`load_autoresponder_rules`
- 断点：`list_network_breakpoint_arms`、`arm_network_breakpoint`、`disarm_network_breakpoint`、`list_pending_network_breakpoints`、`wait_for_network_breakpoint`、`get_network_breakpoint`、`update_network_breakpoint`、`resume_network_breakpoint`、`abort_network_breakpoint`

正文和 WebSocket 载荷工具以 64 KiB 分块返回，与元数据分离。

## Fiddler 面板

扩展会在 Fiddler Classic 中添加 `Fiddler Classic CLI` 选项卡（`Tools -> Fiddler Classic CLI`），用于管理后台持久 MCP HTTP 监听服务、已授权客户端、活动连接、命名管道、界面语言以及守护进程关闭策略。

![Fiddler Classic CLI 面板中的 MCP 选项卡](../images/gui-mcp-tab.webp)

![Fiddler Classic CLI 面板中的设置选项卡](../images/gui-settings-tab.webp)

`MCP`、`命名管道` 和 `设置` 选项卡的全部控件说明见 [Fiddler 面板指南](./gui.md)。

## Skills

Agent Skill 位于 [skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md)。若 `PATH` 中有 `pnpx`、`pnpm`、`npx` 或 `corepack`，`install.ps1` 会自动调用它进行安装（传 `-SkipSkills` 可跳过）；也可以手动运行：

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## 安全

捕获的流量不会被脱敏或改写，输出可能包含密码、Cookie 和令牌。请妥善保管终端输出、导出文件和 SAZ 归档。

- 本地通信通道和保存的令牌仅限当前 Windows 用户访问。
- 远程 MCP HTTP 绑定与匿名 `none` 认证模式均需明确确认。
- `capture start|stop` 仅切换 Windows 系统代理，不会安装或信任任何证书。

安全策略见 [SECURITY.md](./SECURITY.md)，隐私说明见 [PRIVACY.md](./PRIVACY.md)。

## 文档

- [安装指南](./installation.md)
- [Fiddler 面板](./gui.md)
- [CLI 参考](./cli.md)
- [功能类型](./feature-types.md)

## 构建

从源码构建需要 .NET 10 SDK 和本机安装的 Fiddler Classic（若不在默认目录，可传 `-p:FiddlerInstallDir="C:\path\to\Fiddler"`）：

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

使用 `./scripts/install-local.ps1` 安装本地构建产物。

## 许可证

Copyright 2026 SpecterShell。本项目采用 [Apache License 2.0](../../LICENSE) 许可证。
