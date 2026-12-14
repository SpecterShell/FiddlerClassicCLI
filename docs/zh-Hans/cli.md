# CLI 参考

[English](../en/cli.md) | **简体中文** | [繁體中文](../zh-Hant/cli.md) | [日本語](../ja/cli.md) | [한국어](../ko/cli.md) | [Deutsch](../de/cli.md) | [Français](../fr/cli.md) | [Español](../es/cli.md) | [Português (Brasil)](../pt-BR/cli.md) | [Русский](../ru/cli.md) | [Italiano](../it/cli.md) | [Polski](../pl/cli.md) | [Türkçe](../tr/cli.md) | [Čeština](../cs/cli.md)

## 基础用法

直接运行 `fiddler-classic-cli` 或任意子命令即可查看帮助，传递 `--version` 可查看当前版本。

全局选项可用于任意命令：

- `--json`：向 stdout 输出结构化 JSON（错误信息保持英文 JSON）。
- `--locale <locale>`：覆盖单次命令的人类可读输出语言（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、`cs`）。

输出流约定：

- stdout 仅输出声明的数据（人类可读表格、`--json`、`--output -` 的原始字节，或 `mcp stdio`）。
- stderr 输出错误和诊断信息。
- 以 `@` 开头的参数值保持字面含义（禁用响应文件展开）。
- 破坏性命令需要确认，脚本场景传 `--yes`（`-y`）。
- 重定向 stdout 或设置 `NO_COLOR` 时输出纯 ASCII 表格；窄终端自动切换为纵向记录排版。

## 语言

配置 CLI 与 Fiddler 面板共用的显示语言（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr` 或 `cs`），保存于 `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` 的 `Locale` 字段中。

```powershell
# 查看已保存及当前生效的显示语言
fiddler-classic-cli config locale show

# 将默认语言保存为简体中文
fiddler-classic-cli config locale set zh-Hans

# 仅对单次命令覆盖显示语言
fiddler-classic-cli status --locale en
```

## 诊断

检查本地 Fiddler Classic 环境、连接状态与当前抓包情况。

```powershell
# 执行全部本地环境与连接检查
fiddler-classic-cli doctor

# 将仅含元数据的诊断报告写入新文件（不含流量或令牌）
fiddler-classic-cli doctor --output report.json

# 查看当前抓包状态、代理端口与会话计数
fiddler-classic-cli status
```

## Fiddler 应用

管理当前用户的 Fiddler Classic 进程，不会强制结束进程或自动点掉原生弹窗。

```powershell
# 列出已安装的 Fiddler Classic 程序与运行中的进程
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# 以 -noattach 方式启动 Fiddler Classic
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# 请求正常关闭运行中的 Fiddler Classic 窗口
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# 正常关闭并以 -noattach 重新启动 Fiddler Classic
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## 抓包

通过 Fiddler Classic 切换 Windows 系统代理抓包，不会安装或信任任何证书。

```powershell
# 将 Fiddler Classic 挂接为 Windows 系统代理
fiddler-classic-cli capture start

# 取消 Fiddler Classic 的 Windows 系统代理挂接
fiddler-classic-cli capture stop
```

## 会话

查看、监听、重放、归档与管理捕获的 HTTP(S) 会话和 WebSocket 帧。载荷不做解码或脱敏，`.saz` 路径须为绝对路径。

```powershell
# 列出捕获会话，或按当前页汇总计数、大小与耗时（--summary）
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# 监听新完成的会话直到超时或达到条数上限
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# 查看会话元数据与原始顺序标头（不读取正文）
fiddler-classic-cli sessions show <session-id>

# 将原始请求或响应正文写入文件或 stdout（-）
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# 对比两条会话的元数据、标头、耗时与正文哈希
fiddler-classic-cli sessions diff <left-id> <right-id>

# 清空 Fiddler Classic 中的全部会话
fiddler-classic-cli sessions clear --yes

# 从 Fiddler Classic 中删除指定会话 ID
fiddler-classic-cli sessions remove --ids 1 2 --yes

# 将全部或指定会话保存为 SAZ 归档
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# 从 SAZ 归档加载会话到 Fiddler Classic
fiddler-classic-cli sessions load <absolute-path.saz>

# 通过 Fiddler Classic 重放指定会话
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# 列出指定 WebSocket 隧道会话的帧列表
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# 将原始 WebSocket 帧载荷写入文件或 stdout（-）
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

示例：

```powershell
# 查找耗时超过 500ms 的异常 API 响应
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# 查看会话 42 的元数据与标头
fiddler-classic-cli sessions show 42

# 将会话 42 的原始响应正文保存到文件
fiddler-classic-cli sessions body 42 --direction response --output response.json

# 将会话 42 的原始响应字节直接输出到 stdout
fiddler-classic-cli sessions body 42 --direction response --output -

# 以 JSON Lines 监听接下来 3 条完成的 POST 请求
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# 去除条件请求头后重放会话 42 并等待完成
fiddler-classic-cli sessions replay 42 --unconditional --wait

# 对比原会话与重放后的新会话
fiddler-classic-cli sessions diff 42 43

# 将指定会话保存为 SAZ 归档
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# 列出隧道会话 50 的前 20 个 WebSocket 帧
fiddler-classic-cli sessions websocket 50 list --limit 20

# 导出会话 50 第 0 帧的原始载荷
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## 过滤器

`sessions list`、`sessions watch` 与 HAR `sessions export` 共用的过滤选项：

| 选项 | 含义 |
| --- | --- |
| `--min-id`、`--max-id` | 包含边界的会话 ID 范围（用于 `list` 和 HAR `export`）。 |
| `--method` | 精确匹配 HTTP 方法。 |
| `--host` | 主机名子串。 |
| `--url` | 完整 URL 子串。 |
| `--status` | 精确匹配 HTTP 状态码。 |
| `--content-type` | 响应 `Content-Type` 子串。 |
| `--process` | 客户端进程名子串。 |
| `--header-name`、`--header-value` | 精确标头名 / 标头值子串（请求或响应均可匹配）。 |
| `--min-duration-ms`、`--max-duration-ms` | 耗时范围（毫秒）。 |
| `--protocol` | 精确协议字符串（例如 `HTTP/1.1`）。 |
| `--min-body-bytes`、`--max-body-bytes` | 请求与响应合并正文字节范围。 |
| `--errors-only`、`--successful-only` | 仅包含中止或 HTTP 400+ 会话，或排除它们（二者互斥）。 |
| `--body-contains` | 在限定正文前缀中精确查找 UTF-8 子串。 |
| `--body-direction` | 正文搜索方向：`request` 或 `response`（默认 `response`）。 |
| `--body-search-bytes` | 每条会话搜索的最大前缀字节数（默认 65,536，上限 1,048,576）。 |

## 导出

将捕获流量导出为 `curl`、`raw-http` 或 HAR 1.2，不对标头或正文做脱敏处理。

```powershell
# 将单条会话导出为 cURL 命令或原始 HTTP 报文
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# 将筛选后的会话集合导出为 HAR 1.2 文件
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

示例：

```powershell
# 将会话 42 的 cURL 命令输出到 stdout
fiddler-classic-cli sessions export 42 --format curl --output -

# 保存会话 42 的原始 HTTP 请求报文
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# 导出最多 50 条匹配会话到 HAR 1.2 文件
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# 使用包含边界的 ID 范围导出单条会话到 HAR 1.2
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## 发送请求

通过 Fiddler Classic 发送 `http://` 或 `https://` 请求（`--body` 与 `--body-file` 互斥，上限 4 MiB）。

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

示例：

```powershell
# 发送 GET 请求并等待捕获完成
fiddler-classic-cli request send https://api.example.test/health --wait

# 发送带内联 JSON 正文的 POST 请求
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# 使用 PUT 上传二进制文件
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

管理 Fiddler Classic 的 AutoResponder 开关与有序规则（上限 5,000 条，直接由 Fiddler 执行）。

```powershell
# 查看 AutoResponder 开关与规则数量
fiddler-classic-cli autoresponder status

# 更新 AutoResponder 全局开关
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# 按匹配顺序查看规则列表
fiddler-classic-cli autoresponder rules list

# 追加一条匹配与动作规则
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# 修改指定规则的字段
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# 将规则移动到指定的从 0 开始位置
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# 删除单条规则
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# 清空全部 AutoResponder 规则
fiddler-classic-cli autoresponder rules clear --yes

# 将全部规则保存为 FARX 文件
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# 从 FARX 文件导入或替换规则
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

示例：

```powershell
# 添加返回本地文件并附带 150ms 延迟的规则
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Local flags" --latency-ms 150

# 开启 AutoResponder，允许未匹配流量直通并启用规则延迟
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# 查看当前生效的规则及其 ID
fiddler-classic-cli autoresponder rules list

# 将所有 AutoResponder 规则备份到 FARX 文件
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## 断点

在 Fiddler Classic 中暂停、修改、放行或中止实时流量（默认一次性，默认暂停 30 秒 / 上限 300 秒，最多 128 个已布防断点与 128 个暂停会话）。

```powershell
# 查看当前已布防断点与暂停中的会话
fiddler-classic-cli breakpoints status

# 列出已布防的断点触发器
fiddler-classic-cli breakpoints arms

# 布防请求或响应断点
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# 移除已布防断点（不放行已暂停会话）
fiddler-classic-cli breakpoints disarm <arm-id>

# 列出当前暂停中的断点
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# 等待序号游标之后新触发的断点
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# 查看暂停断点的元数据与标头
fiddler-classic-cli breakpoints show <breakpoint-id>

# 在放行前修改暂停的请求或响应
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# 放行暂停中的会话
fiddler-classic-cli breakpoints resume <breakpoint-id>

# 中止暂停中的会话
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

示例：

```powershell
# 针对 POST 请求布防一次性请求断点
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# 最多等待 30 秒直到匹配请求暂停
fiddler-classic-cli breakpoints wait --timeout 30

# 查看暂停请求的标头与元数据
fiddler-classic-cli breakpoints show bp-1

# 注入自定义标头并移除 If-None-Match
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# 放行修改后的请求
fiddler-classic-cli breakpoints resume bp-1

# 针对 HTTP 500 响应布防响应断点
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# 等待 500 响应触发暂停
fiddler-classic-cli breakpoints wait --timeout 30

# 改写响应状态码与正文
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# 放行修改后的响应
fiddler-classic-cli breakpoints resume bp-2
```

## 后台进程

控制负责请求中继与托管 HTTP 的后台进程（自动关闭默认为 `never`；`idle` 支持 `1` 到 `10080` 分钟）。

```powershell
# 若后台进程未运行则启动
fiddler-classic-cli daemon start

# 查看后台进程、管道与自动关闭策略状态
fiddler-classic-cli daemon status

# 停止后台进程及其 MCP HTTP 监听
fiddler-classic-cli daemon stop

# 配置空闲自动关闭策略
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

通过 stdio 或回环 HTTP 运行前台 MCP 服务器（正文与 WebSocket 工具每次最多返回 64 KiB）。

前台 stdio 服务器：

```powershell
fiddler-classic-cli mcp stdio
```

前台回环 HTTP 服务器与令牌管理：

```powershell
# 启动前台回环 HTTP MCP 服务器
fiddler-classic-cli mcp http [--port 8877]

# 查看默认 HTTP Bearer 令牌
fiddler-classic-cli config token show

# 生成并保存新的默认 HTTP Bearer 令牌
fiddler-classic-cli config token rotate
```

MCP 工具分组（共 36 个）：

- 检查：`get_status`、`start_capture`、`stop_capture`、`list_network_requests`、`summarize_network_requests`、`wait_for_network_request`、`get_network_request`、`get_network_request_body`、`diff_network_requests`、`list_websocket_messages`、`get_websocket_message`
- 操作：`clear_network_requests`、`remove_network_requests`、`save_network_archive`、`load_network_archive`、`replay_network_request`、`send_request`
- AutoResponder：`get_autoresponder_status`、`configure_autoresponder`、`list_autoresponder_rules`、`add_autoresponder_rule`、`update_autoresponder_rule`、`move_autoresponder_rule`、`remove_autoresponder_rule`、`clear_autoresponder_rules`、`save_autoresponder_rules`、`load_autoresponder_rules`
- 断点：`list_network_breakpoint_arms`、`arm_network_breakpoint`、`disarm_network_breakpoint`、`list_pending_network_breakpoints`、`wait_for_network_breakpoint`、`get_network_breakpoint`、`update_network_breakpoint`、`resume_network_breakpoint`、`abort_network_breakpoint`

## 后台 HTTP

管理由后台进程承载的 MCP HTTP 监听、客户端与连接（默认关闭且仅绑定回环，`--authentication non-loopback`，始终拒绝浏览器 `Origin` 标头）。

```powershell
# 查看已保存与运行中的后台 HTTP 监听状态
fiddler-classic-cli mcp service status

# 配置绑定模式、监听地址、端口、启动策略与认证模式
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# 启用并启动后台 HTTP 监听
fiddler-classic-cli mcp service enable [--yes]

# 停用并关闭后台 HTTP 监听
fiddler-classic-cli mcp service disable [--yes]

# 列出已授权的命名客户端（不显示令牌）
fiddler-classic-cli mcp clients list

# 授权命名客户端并一次性输出其 Bearer 令牌
fiddler-classic-cli mcp clients authorize --name "Local agent"

# 撤销命名客户端并断开其活动连接
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# 列出当前活动的后台 HTTP 连接
fiddler-classic-cli mcp connections list

# 断开指定活动连接
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

示例：

```powershell
# 即使在回环地址也强制要求令牌并设为自动启动
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# 启动后台 HTTP 监听
fiddler-classic-cli mcp service enable

# 为自动化脚本授权一个命名客户端
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## 脚本示例

结合 `--json` 与 PowerShell 管道自动化排查会话与处理断点。

排查最新一条失败请求：

```powershell
# 以 JSON 获取最新一条错误会话
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # 输出该失败会话的标头与元数据
    fiddler-classic-cli sessions show $id
    # 将原始响应正文保存到本地文件
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

动态改写暂停中的请求：

```powershell
# 布防一次性请求断点
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# 等待下一条暂停请求并解析其断点 ID
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # 为暂停中的请求添加追踪标头
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # 放行修改后的请求
    fiddler-classic-cli breakpoints resume $id
}
```

## 退出码

所有命令通用的进程退出码：

| 退出码 | 含义 |
| --- | --- |
| `0` | 成功或输出帮助。 |
| `1` | 未预期的内部错误。 |
| `2` | 参数错误、非法请求或协议版本不匹配。 |
| `3` | 未安装 Fiddler Classic。 |
| `4` | Fiddler Classic、桥接扩展或后台进程不可用。 |
| `5` | 操作被拒绝、目标不存在、发生冲突或缺少确认。 |
| `6` | 操作超时。 |
