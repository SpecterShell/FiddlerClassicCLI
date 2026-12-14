# インストール

[English](../en/installation.md) | [简体中文](../zh-Hans/installation.md) | [繁體中文](../zh-Hant/installation.md) | **日本語** | [한국어](../ko/installation.md) | [Deutsch](../de/installation.md) | [Français](../fr/installation.md) | [Español](../es/installation.md) | [Português (Brasil)](../pt-BR/installation.md) | [Русский](../ru/installation.md) | [Italiano](../it/installation.md) | [Polski](../pl/installation.md) | [Türkçe](../tr/installation.md) | [Čeština](../cs/installation.md)

## 要件

- Windows x64
- Fiddler Classic 5.x または 6.x
- Windows PowerShell 5.1 または PowerShell 7 以上（インストール スクリプト実行用）

## インストール手順

[install.ps1](../../scripts/install.ps1) をダウンロードして実行します。

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

実行前にスクリプト内容を確認する場合は次のように実行します。

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

インストーラーは次の処理を行います。

1. 最新の GitHub リリースから `fiddler-classic-cli.exe` をダウンロードし、SHA-256 ダイジェストを検証します。
2. `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` に配置します。
3. そのディレクトリをユーザーの `PATH` に追加します。
4. 2 つの Fiddler 拡張機能アセンブリ（`FiddlerClassicCLI.Bridge.dll` と `FiddlerClassicCLI.Protocol.dll`）を `%USERPROFILE%\Documents\Fiddler2\Scripts` にコピーします。
5. `PATH` 上で最初に見つかったランナー（`pnpx`、`pnpm`、`npx`、または `corepack`）を使って `fiddler-classic-cli` エージェント スキルをインストールします。いずれもインストールされていない場合はメッセージを表示してスキップします。対話型ターミナルでは `skills` CLI を対話モードで実行し、`-Json` 指定時または入出力リダイレクト時は `--global --yes` を渡します。

Fiddler Classic の自動起動、Windows サービスの登録、証明書の操作は行いません。

インストール後に Fiddler Classic を再起動してください。初回起動時、未検証の拡張機能ファイル 2 件（`FiddlerClassicCLI.Bridge.dll` と `FiddlerClassicCLI.Protocol.dll`）の許可を求められる場合があります。承認した後、動作を確認します。

```powershell
# Fiddler の導入状態、拡張機能ファイル、ローカル接続を確認
fiddler-classic-cli doctor

# Fiddler のキャプチャ状態と現在のセッション数を表示
fiddler-classic-cli status
```

## オプション

特定のバージョン、インストール先、またはスクリプト向け出力が必要な場合は `install.ps1` にパラメーターを指定します。

| パラメーター | 既定値 | 説明 |
| --- | --- | --- |
| `-Version` | `latest` | ダウンロードするリリース タグ（例: `v0.1.0`）。 |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | インストール先ディレクトリ。 |
| `-PackagePath` | なし | ローカルの `fiddler-classic-cli.exe`、発行ディレクトリ、または `SHA256SUMS` を同じ場所に置いたリリース ZIP。 |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | ダウンロード元の GitHub `owner/name`。 |
| `-NoPathUpdate` | オフ | ユーザーおよびセッションの `PATH` 更新をスキップします。 |
| `-SkipBridge` | オフ | Fiddler 拡張機能を配置せず CLI のみインストールします。 |
| `-SkipSkills` | オフ | `pnpx`、`pnpm`、`npx`、または `corepack` によるエージェント スキルのインストールをスキップします。 |
| `-Json` | オフ | 単一の JSON 結果オブジェクトを標準出力に書き出します。 |
| `-Locale` | `system` | インストール実行時の出力言語（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、または `cs`）。 |

## 検証

ダウンロードした実行ファイルは、GitHub CLI を使って GitHub のビルド プロベナンス アテステーションで検証できます。

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

各リリースにはオフライン検証用の `SHA256SUMS` ファイルも添付されています。

## オフライン インストール

リリース ZIP と対応する `SHA256SUMS` ファイルを同じディレクトリに置き、`-PackagePath` に ZIP を指定します。

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

信頼できる `fiddler-classic-cli.exe` やローカルのビルド ディレクトリを直接 `-PackagePath` に指定することもできます。

## アップデート

`install.ps1` を再実行すると、実行ファイルが置き換えられ Fiddler 拡張機能も更新されます。Fiddler Classic が起動中の場合は、アップデート後にデーモンを停止（`fiddler-classic-cli daemon stop`）し、Fiddler を再起動して新しい拡張機能ファイルを読み込んでください。

## アンインストール

1. バックグラウンド デーモンが実行中の場合は停止します。

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. Fiddler 拡張機能を削除します。

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. 拡張機能が読み込まれないよう Fiddler Classic を再起動します。
4. `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` を削除し、ユーザー `PATH` から取り除きます。
5. 保存済みの設定、トークン、言語設定も削除したい場合は `%LOCALAPPDATA%\FiddlerClassicCLI` を削除します。

## Fiddler パネル

拡張機能が読み込まれると、Fiddler Classic 内に `Fiddler Classic CLI` タブが追加され、次の 3 つのサブタブを利用できます。

- `MCP`: 常駐 MCP HTTP リスナーの設定と有効化/無効化、承認済みクライアントの管理、アクティブ接続の確認と切断を行います。
- `名前付きパイプ`: ブリッジおよびデーモンの名前付きパイプ状態を確認します。
- `設定`: 言語（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、`cs`）の切り替え、MCP の起動と認証およびデーモン終了ポリシーの設定、インストール済みバージョンの表示、ドキュメントの表示を行います。

スクリーンショットと各コントロールの詳細は [Fiddler パネル ガイド](gui.md) を参照してください。

## ビルド

ソースからビルドするには .NET 10 SDK とローカルの Fiddler Classic が必要です。Fiddler を既定以外のパスにインストールしている場合は `-p:FiddlerInstallDir="C:\path\to\Fiddler"` を指定します。

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

ローカルの発行出力を現在のユーザー向けにインストールするには次を実行します。

```powershell
./scripts/install-local.ps1
```

## 関連ドキュメント

- [README](./README.md)
- [Fiddler パネル](./gui.md)
- [CLI リファレンス](./cli.md)
- [機能種別](./feature-types.md)
