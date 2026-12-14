# 功能类型

[English](../en/feature-types.md) | **简体中文** | [繁體中文](../zh-Hant/feature-types.md) | [日本語](../ja/feature-types.md) | [한국어](../ko/feature-types.md) | [Deutsch](../de/feature-types.md) | [Français](../fr/feature-types.md) | [Español](../es/feature-types.md) | [Português (Brasil)](../pt-BR/feature-types.md) | [Русский](../ru/feature-types.md) | [Italiano](../it/feature-types.md) | [Polski](../pl/feature-types.md) | [Türkçe](../tr/feature-types.md) | [Čeština](../cs/feature-types.md)

Fiddler Classic CLI 中的每项公开功能都按其行为来源于 Fiddler Classic 原生能力还是宿主端代码进行分类。

## 类型定义

| 类型 | 含义 |
| --- | --- |
| `Native` | 直接调用 Fiddler Classic，将匹配、规则、重放、归档或代理行为交由 Fiddler 执行。 |
| `Native adapter` | 在不替换底层引擎的前提下，为 Fiddler Classic 功能补充稳定 ID、分块读取、超时控制或结构化输出。 |
| `Custom` | 基于 Fiddler Classic 捕获的原始数据实现只读分析或导出格式化。 |
| `Hybrid` | 结合 Fiddler 原生回调或操作与宿主端的过滤、编排或限时等待。 |
| `Host` | 运行在 Fiddler Classic 之外的功能（CLI、后台进程、MCP 服务、安装脚本、配置或进程控制）。 |

## 功能矩阵

| 功能范围 | 类型 | 说明 |
| --- | --- | --- |
| 系统代理抓包（`capture start`、`capture stop`） | `Native` | 直接切换 Fiddler Classic 的系统代理挂载状态。 |
| SAZ 归档（`sessions save`、`sessions load`） | `Native` | 调用 Fiddler Classic 原生 SAZ 读写能力。 |
| 请求重放与发送（`sessions replay`、`request send`） | `Native` | 通过 Fiddler Classic 排队发送请求；加 `--wait` 时属于 `Hybrid`。 |
| AutoResponder 规则与 `.farx` 文件 | `Native adapter` | 规则匹配与 `.farx` 读写由 Fiddler Classic 执行，对外提供稳定规则 ID。 |
| 断点（`breakpoints *`） | `Hybrid` | 基于 Fiddler Classic 请求/响应回调，附加超时放行、过滤条件与远程修改。 |
| 会话列表、详情、原始正文与 WebSocket | `Native adapter` | 对 Fiddler 会话状态做快照，提供分页和原始字节分块读取。 |
| 会话监听（`sessions watch`、`wait_for_network_request`） | `Hybrid` | 监听 Fiddler 会话完成事件并结合过滤条件与超时返回。 |
| 会话汇总、对比与导出（`curl`、`raw-http`、`har`） | `Custom` | 基于未经改写的捕获数据生成汇总、差异与导出文件。 |
| Fiddler 应用控制（`app detect`、`open`、`close`、`restart`） | `Host` | 检测、以 `-noattach` 启动并请求正常关闭当前用户的 Fiddler 进程。 |
| 扩展安装、后台进程、MCP stdio/HTTP、配置与 `doctor` | `Host` | 管理本地扩展文件、后台进程生命周期、MCP 传输、令牌、语言与诊断。 |
| Fiddler 面板（`MCP`、`命名管道`、`设置`） | `Hybrid` | 嵌入在 Fiddler Classic 界面中，并与本地后台进程交互状态与配置。 |

## 实机测试

默认执行 `dotnet test` 不会启动或修改 Fiddler Classic。实机集成测试需通过环境变量显式开启，并在结束后恢复原状：

| 环境变量 | 范围 |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | 针对正在运行的 Fiddler Classic 执行只读检查。 |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | 实机重放、发包、AutoResponder 与断点测试。 |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | 实机清空与删除会话测试。 |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | 实机切换系统代理测试。 |
| `FIDDLER_CLASSIC_PIPE_NAME` | 可选，用于隔离测试的自定义管道名。 |
