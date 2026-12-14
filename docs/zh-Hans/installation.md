# 安装指南

[English](../en/installation.md) | **简体中文** | [繁體中文](../zh-Hant/installation.md) | [日本語](../ja/installation.md) | [한국어](../ko/installation.md) | [Deutsch](../de/installation.md) | [Français](../fr/installation.md) | [Español](../es/installation.md) | [Português (Brasil)](../pt-BR/installation.md) | [Русский](../ru/installation.md) | [Italiano](../it/installation.md) | [Polski](../pl/installation.md) | [Türkçe](../tr/installation.md) | [Čeština](../cs/installation.md)

## 环境要求

- Windows x64
- Fiddler Classic 5.x 或 6.x
- Windows PowerShell 5.1 或 PowerShell 7+（用于运行安装脚本）

## 安装

下载并运行 [install.ps1](../../scripts/install.ps1)：

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

如需先查看脚本内容再运行：

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

安装脚本会执行以下操作：

1. 从最新的 GitHub Release 下载 `fiddler-classic-cli.exe` 并校验 SHA-256 摘要。
2. 将程序放入 `%LOCALAPPDATA%\Programs\FiddlerClassicCLI`。
3. 将该目录加入当前用户的 `PATH`。
4. 将两个 Fiddler 扩展文件（`FiddlerClassicCLI.Bridge.dll` 和 `FiddlerClassicCLI.Protocol.dll`）复制到 `%USERPROFILE%\Documents\Fiddler2\Scripts`。
5. 使用 `PATH` 中最先找到的运行器（`pnpx`、`pnpm`、`npx` 或 `corepack`）安装 `fiddler-classic-cli` Agent Skill；若均未安装则输出提示并跳过。在交互式终端中以交互方式运行 `skills` CLI；在 `-Json` 或重定向 I/O 场景下自动传递 `--global --yes`。

脚本不会启动 Fiddler Classic、安装 Windows 服务或改动证书。

安装完成后重启 Fiddler Classic。首次启动时，Fiddler 可能会提示确认两个未签名扩展文件（`FiddlerClassicCLI.Bridge.dll` 和 `FiddlerClassicCLI.Protocol.dll`）。允许加载后检查安装状态：

```powershell
fiddler-classic-cli doctor
fiddler-classic-cli status
```

## 安装选项

如需指定版本、目录或机器可读输出，可向 `install.ps1` 传递参数：

| 参数 | 默认值 | 说明 |
| --- | --- | --- |
| `-Version` | `latest` | 指定要下载的 Release 标签（例如 `v0.1.0`）。 |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | 目标安装目录。 |
| `-PackagePath` | 无 | 本地 `fiddler-classic-cli.exe`、发布目录，或附带同目录 `SHA256SUMS` 的 Release ZIP。 |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | 下载来源的 GitHub `owner/name`。 |
| `-NoPathUpdate` | 关闭 | 不修改当前用户与当前会话的 `PATH`。 |
| `-SkipBridge` | 关闭 | 仅安装 CLI，不部署 Fiddler 扩展。 |
| `-SkipSkills` | 关闭 | 跳过通过 `pnpx`、`pnpm`、`npx` 或 `corepack` 安装 Agent Skill。 |
| `-Json` | 关闭 | 向 stdout 输出单条 JSON 安装结果。 |
| `-Locale` | `system` | 本次安装的提示语言（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr` 或 `cs`）。 |

## 校验

使用 GitHub CLI 验证已下载可执行文件的构建来源证明：

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

每次发布同时提供 `SHA256SUMS` 文件，供离线校验使用。

## 离线安装

将 Release ZIP 与对应的 `SHA256SUMS` 文件放在同一目录，然后通过 `-PackagePath` 指定该 ZIP：

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

也可以将 `-PackagePath` 直接指向受信任的 `fiddler-classic-cli.exe` 或本地构建目录。

## 更新

重新运行 `install.ps1` 即可替换可执行文件并刷新 Fiddler 扩展。如果 Fiddler Classic 正在运行，请先停止后台进程（`fiddler-classic-cli daemon stop`），更新后再重启 Fiddler 以加载新版扩展。

## 卸载

1. 若后台进程正在运行，先停止：

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. 移除 Fiddler 扩展：

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. 重启 Fiddler Classic，使扩展不再加载。
4. 删除 `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` 并将其从当前用户 `PATH` 中移除。
5. 如需一并清除已保存的配置、令牌和语言偏好，删除 `%LOCALAPPDATA%\FiddlerClassicCLI`。

## Fiddler 面板

加载后，扩展会在 Fiddler Classic 内添加 `Fiddler Classic CLI` 选项卡，包含三个子页：

- `MCP`：配置并启停后台 MCP HTTP 监听，管理已授权客户端，查看或断开当前连接。
- `命名管道`：查看桥接扩展与后台进程的管道状态。
- `设置`：切换语言（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、`cs`）、配置 MCP 启动与身份验证以及守护进程关闭策略、查看已安装版本并打开文档。

界面截图和详细控件说明见 [Fiddler 面板指南](gui.md)。

## 从源码构建

从源码构建需要 .NET 10 SDK 和本机安装的 Fiddler Classic。若 Fiddler 不在默认目录，可传 `-p:FiddlerInstallDir="C:\path\to\Fiddler"`。

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

为当前用户安装本地构建产物：

```powershell
./scripts/install-local.ps1
```
