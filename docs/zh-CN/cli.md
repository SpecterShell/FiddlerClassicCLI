# CLI 参考

[English](../en-US/cli.md) | **简体中文**

## 基础用法

直接运行 `fiddler-classic-cli` 或任意子命令即可查看帮助，传递 `--version` 可查看当前版本。

全局选项可用于任意命令：

- `--json`：向 stdout 输出结构化 JSON（错误信息保持英文 JSON）。
- `--locale system|en-US|zh-CN`：覆盖单次命令的人类可读输出语言。

输出流约定：

- stdout 仅输出声明的数据（人类可读表格、`--json`、`--output -` 的原始字节，或 `mcp stdio`）。
- stderr 输出错误和诊断信息。
- 以 `@` 开头的参数值保持字面含义（禁用响应文件展开）。
- 破坏性命令需要确认，脚本场景传 `--yes`（`-y`）。
- 重定向 stdout 或设置 `NO_COLOR` 时输出纯 ASCII 表格；窄终端自动切换为纵向记录排版。

## 语言

```powershell
fiddler-classic-cli config locale show
fiddler-classic-cli config locale set zh-CN
fiddler-classic-cli status --locale en-US
```

可选值为 `system`、`en-US` 和 `zh-CN`。保存后的偏好写入 `%LOCALAPPDATA%\FiddlerClassicCLI\locale.txt`，同时作用于 CLI 与 Fiddler 面板。

## 诊断

```powershell
fiddler-classic-cli doctor
fiddler-classic-cli doctor --output report.json
fiddler-classic-cli status
```

`doctor` 检查 Fiddler 安装、扩展文件、运行进程、本地连接和已保存配置。`--output` 将仅包含元数据的报告写入新文件，不包含抓包流量或令牌。

## Fiddler 应用

```powershell
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

`app open` 使用 `-noattach` 启动 Fiddler Classic，启动时不会修改 Windows 系统代理。`app close` 与 `app restart` 会校验进程归属并请求正常关闭窗口，不会强制结束进程或自动点掉原生弹窗。

## 抓包

```powershell
fiddler-classic-cli capture start
fiddler-classic-cli capture stop
```

`capture start` 与 `capture stop` 通过 Fiddler Classic 切换 Windows 系统代理，不会安装或信任任何证书。

## 会话

```powershell
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]
fiddler-classic-cli sessions show <session-id>
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->
fiddler-classic-cli sessions diff <left-id> <right-id>
fiddler-classic-cli sessions clear --yes
fiddler-classic-cli sessions remove --ids 1 2 --yes
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]
fiddler-classic-cli sessions load <absolute-path.saz>
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

示例：

```powershell
# 查找耗时超过 500ms 的异常 API 响应并查看其中一条
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500
fiddler-classic-cli sessions show 42
fiddler-classic-cli sessions body 42 --direction response --output response.json

# 将原始响应字节直接输出到 stdout
fiddler-classic-cli sessions body 42 --direction response --output -

# 以 JSON Lines 监听接下来 3 条 POST 请求
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# 去除条件请求头后重放，并对比前后两条会话
fiddler-classic-cli sessions replay 42 --unconditional --wait
fiddler-classic-cli sessions diff 42 43

# 将指定会话保存为 SAZ 归档
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# 查看 WebSocket 隧道中的帧列表并导出第 0 帧
fiddler-classic-cli sessions websocket 50 list --limit 20
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

说明：

- `sessions list` 默认返回 100 条会话（上限 1,000），不读取标头或正文。加 `--summary` 可按当前页汇总计数、大小和耗时。
- `sessions show` 按原始捕获顺序输出元数据与标头（保留重复标头），不读取正文。
- `sessions body` 与 `sessions websocket ... get` 直接输出原始字节，不解码也不脱敏。同时传 `--output <file> --json` 时，stdout 仅输出元数据。
- `sessions save` 和 `sessions load` 要求使用 `.saz` 绝对路径。

## 过滤器

适用于 `sessions list`、`sessions watch` 以及多会话 HAR `sessions export`：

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

```powershell
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

示例：

```powershell
# 将 cURL 命令输出到 stdout
fiddler-classic-cli sessions export 42 --format curl --output -

# 保存原始 HTTP 请求报文
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# 导出筛选后的 HAR 1.2 文件（省略 session-id；单条会话使用 --min-id/--max-id）
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

格式规则：

- `curl`：必须提供 `<session-id>`。使用 `--globoff --path-as-is --data-raw`，空值标头以 `Name;` 保留，结尾为 LF；拒绝 `CONNECT` 隧道、仅含空白的标头值和二进制正文。
- `raw-http`：必须提供 `<session-id>`。输出捕获的请求行、原始标头和原始正文字节。
- `har`：省略 `<session-id>` 并配合会话过滤器使用（HAR 1.2）。保留原始标头与字节计数，正文采用 Base64 编码，输出空 `cookies` 数组并省略空的 `postData`。

## 发送请求

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

示例：

```powershell
fiddler-classic-cli request send https://api.example.test/health --wait
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

通过 Fiddler Classic 发送 `http://` 或 `https://` 请求。`--body` 与 `--body-file` 互斥（正文上限 4 MiB）。

## AutoResponder

```powershell
fiddler-classic-cli autoresponder status
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]
fiddler-classic-cli autoresponder rules list
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]
fiddler-classic-cli autoresponder rules move <rule-id> <index>
fiddler-classic-cli autoresponder rules remove <rule-id> --yes
fiddler-classic-cli autoresponder rules clear --yes
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

示例：

```powershell
# 添加规则、开启 AutoResponder 并将规则备份为 FARX
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Local flags" --latency-ms 150
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency
fiddler-classic-cli autoresponder rules list
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

匹配表达式与动作直接交由 Fiddler Classic 执行。规则列表上限 5,000 条。

## 断点

```powershell
fiddler-classic-cli breakpoints status
fiddler-classic-cli breakpoints arms
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]
fiddler-classic-cli breakpoints disarm <arm-id>
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]
fiddler-classic-cli breakpoints show <breakpoint-id>
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]
fiddler-classic-cli breakpoints resume <breakpoint-id>
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

示例：

```powershell
# 暂停下一条发往 api.example.test 的 POST 请求，修改标头后放行
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60
fiddler-classic-cli breakpoints wait --timeout 30
fiddler-classic-cli breakpoints show bp-1
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match
fiddler-classic-cli breakpoints resume bp-1

# 在测试中改写 500 响应正文
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60
fiddler-classic-cli breakpoints wait --timeout 30
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'
fiddler-classic-cli breakpoints resume bp-2
```

断点默认触发一次后失效（传 `--persistent` 保持生效），默认暂停流量 30 秒后自动放行（上限 300 秒）。最多同时存在 128 个已布防断点和 128 个暂停中的会话。

## 后台进程

```powershell
fiddler-classic-cli daemon start
fiddler-classic-cli daemon status
fiddler-classic-cli daemon stop
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

后台进程承载持久 MCP HTTP 监听。自动关闭策略默认为 `never`；`idle` 支持 `1` 到 `10080` 分钟（默认 `30`）。

## MCP

供本地 MCP 客户端使用的前台 stdio 服务器：

```powershell
fiddler-classic-cli mcp stdio
```

前台回环 HTTP 服务器（始终需要 `config token show` 中的 Bearer 令牌）：

```powershell
fiddler-classic-cli mcp http [--port 8877]
fiddler-classic-cli config token show
fiddler-classic-cli config token rotate
```

MCP 工具分组（共 36 个）：

- 检查：`get_status`、`start_capture`、`stop_capture`、`list_network_requests`、`summarize_network_requests`、`wait_for_network_request`、`get_network_request`、`get_network_request_body`、`diff_network_requests`、`list_websocket_messages`、`get_websocket_message`
- 操作：`clear_network_requests`、`remove_network_requests`、`save_network_archive`、`load_network_archive`、`replay_network_request`、`send_request`
- AutoResponder：`get_autoresponder_status`、`configure_autoresponder`、`list_autoresponder_rules`、`add_autoresponder_rule`、`update_autoresponder_rule`、`move_autoresponder_rule`、`remove_autoresponder_rule`、`clear_autoresponder_rules`、`save_autoresponder_rules`、`load_autoresponder_rules`
- 断点：`list_network_breakpoint_arms`、`arm_network_breakpoint`、`disarm_network_breakpoint`、`list_pending_network_breakpoints`、`wait_for_network_breakpoint`、`get_network_breakpoint`、`update_network_breakpoint`、`resume_network_breakpoint`、`abort_network_breakpoint`

正文与 WebSocket 载荷工具每次最多返回 64 KiB。

## 后台 HTTP

由后台进程管理的持久 HTTP 监听，默认关闭且仅绑定回环地址：

```powershell
fiddler-classic-cli mcp service status
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]
fiddler-classic-cli mcp service enable [--yes]
fiddler-classic-cli mcp service disable [--yes]
fiddler-classic-cli mcp clients list
fiddler-classic-cli mcp clients authorize --name "Local agent"
fiddler-classic-cli mcp clients deauthorize <client-id> --yes
fiddler-classic-cli mcp connections list
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

示例：

```powershell
# 即使在回环地址也强制要求 Bearer 令牌，启动服务并授权一个客户端
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled
fiddler-classic-cli mcp service enable
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

安全默认值：

- `--authentication` 默认为 `non-loopback`，仅当连接两端均为回环地址时免令牌。在多用户共享主机上建议设为 `required`，防止其他本地账户无令牌访问。
- 绑定 `all` 或非回环 `selected` 地址，或将 `--authentication` 设为 `none`，均需要 `--yes` 确认。
- 携带浏览器 `Origin` 标头的请求一律拒绝。

## 脚本示例

在 PowerShell 中解析 `--json` 输出，自动排查最新一条失败请求：

```powershell
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    fiddler-classic-cli sessions show $id
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

结合 `breakpoints wait --json` 在脚本中动态获取断点 ID 并改写请求：

```powershell
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    fiddler-classic-cli breakpoints resume $id
}
```

## 退出码

| 退出码 | 含义 |
| --- | --- |
| `0` | 成功或输出帮助。 |
| `1` | 未预期的内部错误。 |
| `2` | 参数错误、非法请求或协议版本不匹配。 |
| `3` | 未安装 Fiddler Classic。 |
| `4` | Fiddler Classic、桥接扩展或后台进程不可用。 |
| `5` | 操作被拒绝、目标不存在、发生冲突或缺少确认。 |
| `6` | 操作超时。 |
