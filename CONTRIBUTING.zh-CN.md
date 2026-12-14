# 参与贡献 Fiddler Classic CLI

[English (en-US)](CONTRIBUTING.md) | **简体中文 (zh-CN)**

感谢你对本项目的关注。在提交拉取请求之前，请先阅读仓库工程规范 [AGENTS.md](AGENTS.md) 以及文档索引 [docs/README.md](docs/README.md)。

## 项目范围

- 仅面向 **Windows x64** 与 **Fiddler Classic 5.x / 6.x**。
- 保持 Fiddler Classic 作为抓包引擎，不自动启动 Fiddler（显式使用 `-noattach` 的 `app open` / `app restart` 除外），不安装系统服务或 MSI，不生成或信任证书。
- 绝不重新分发 `Fiddler.exe` 或其他 Telerik 二进制文件。

## 构建与测试

使用 `global.json` 固定的 .NET SDK 和本地 Fiddler Classic 编译引用（默认为 `%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe`，也可传入 `-p:FiddlerInstallDir="C:\path\to\Fiddler"`）：

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

实时 Fiddler 集成测试默认关闭，且会在清理阶段恢复 Fiddler 状态；相关的 `FIDDLER_CLASSIC_*_INTEGRATION` 环境变量见 [AGENTS.md](AGENTS.md#build-verification-and-hygiene)。

## 文档、本地化与安全

- 修改公开行为或面向用户的提示文案时，请保持英文（`README.md`、`docs/en-US/`、`locales/en-US/`）与简体中文（`README.zh-CN.md`、`docs/zh-CN/`、`locales/zh-CN/`）同步更新。
- 切勿提交密钥、本地令牌、真实抓包流量、`.saz`/`.farx`/`.har` 导出文件或 `artifacts/` 构建产物。
- 疑似安全漏洞请按 [SECURITY.zh-CN.md](SECURITY.zh-CN.md) 中的指引私下报告。
