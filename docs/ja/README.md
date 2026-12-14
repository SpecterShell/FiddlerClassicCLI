# Fiddler Classic CLI

[English](../../README.md) | [简体中文](../zh-Hans/README.md) | [繁體中文](../zh-Hant/README.md) | **日本語** | [한국어](../ko/README.md) | [Deutsch](../de/README.md) | [Français](../fr/README.md) | [Español](../es/README.md) | [Português (Brasil)](../pt-BR/README.md) | [Русский](../ru/README.md) | [Italiano](../it/README.md) | [Polski](../pl/README.md) | [Türkçe](../tr/README.md) | [Čeština](../cs/README.md)

Windows 上の Fiddler Classic 5.x および 6.x 向けコマンド ライン インターフェイスおよび MCP サーバーです。スクリプトや AI エージェントから、キャプチャ済みトラフィックの検査、リクエストのリプレイ、AutoResponder ルールの編集、ブレークポイントの制御を行えます。

Progress Telerik とは無関係です。キャプチャ エンジンは引き続き Fiddler Classic 本体が担います。

![Fiddler Classic と Fiddler Classic CLI でキャプチャ済みセッションを一覧表示・検査している画面](../images/cli-sessions-preview.webp)

## 要件

- Windows x64
- Fiddler Classic 5.x または 6.x

## インストール

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

このコマンドは最新の GitHub リリースから `fiddler-classic-cli.exe` をダウンロードして SHA-256 ダイジェストを検証し、`%LOCALAPPDATA%\Programs\FiddlerClassicCLI` に配置してユーザー `PATH` を更新し、Fiddler 拡張機能を導入します。また、`pnpx`、`pnpm`、`npx`、または `corepack` が利用可能な場合はエージェント スキルもインストールします（不要な場合は `-SkipSkills` を指定してください）。実行前に [install.ps1](../../scripts/install.ps1) を確認してください。

インストール後に Fiddler Classic を再起動してください。初回起動時に、未検証の拡張機能ファイル 2 件（`FiddlerClassicCLI.Bridge.dll` と `FiddlerClassicCLI.Protocol.dll`）の許可を求められる場合があります。許可したあと、接続を確認してください。

```powershell
# Fiddler の導入状態、拡張機能ファイル、ローカル接続を確認
fiddler-classic-cli doctor

# Fiddler のキャプチャ状態と現在のセッション数を表示
fiddler-classic-cli status
```

オフライン インストール、カスタム パス、`gh attestation verify` による検証については [インストール ガイド](./installation.md) を参照してください。

## クイック スタート

トラフィックをキャプチャして検査する例です。

```powershell
# システム プロキシへ接続せずに Fiddler Classic を起動
fiddler-classic-cli app open

# Fiddler Classic を Windows システム プロキシに接続
fiddler-classic-cli capture start

# 指定ホストに一致するキャプチャ済みセッションを一覧表示
fiddler-classic-cli sessions list --host example.test

# セッション 1 のメタデータと順序保持ヘッダーを表示
fiddler-classic-cli sessions show 1

# セッション 1 の生レスポンス ボディをファイルに保存
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# Fiddler Classic を Windows システム プロキシから切り離し
fiddler-classic-cli capture stop
```

失敗したリクエストを絞り込み、新規トラフィックを監視する例です。

```powershell
# 指定ホストの中止または HTTP 400 以上のセッションを最大 20 件表示
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# ボディを読まずにセッション件数、サイズ、所要時間を集計
fiddler-classic-cli sessions list --host api.example.test --summary

# 次に完了する POST セッション 5 件を JSON Lines でストリーム出力
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

セッションのリプレイ、比較、エクスポートの例です。

```powershell
# 条件付きヘッダーを除いてセッション 42 をリプレイし、完了まで待機
fiddler-classic-cli sessions replay 42 --unconditional --wait

# 2 つのセッションのメタデータ、ヘッダー、所要時間、ボディ ハッシュを比較
fiddler-classic-cli sessions diff 41 42

# セッション 42 を cURL コマンドとしてエクスポート
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# 条件に一致するセッションを HAR 1.2 アーカイブとしてエクスポート
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

AutoResponder でエンドポイントをスタブ化する例です。

```powershell
# 完全一致 URL に対して HTTP 200 を返すルールを追加
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Local stub"

# 一致しないリクエストはネットワークへ通しつつ AutoResponder を有効化
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

ブレークポイントで通信中のリクエストを一時停止して書き換える例です。

```powershell
# 最大 60 秒間保持する 1 回限りのリクエスト ブレークポイントを設定
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# 一致するリクエストが一時停止するまで最大 30 秒間待機
fiddler-classic-cli breakpoints wait --timeout 30

# 一時停止中のブレークポイント bp-1 にヘッダーを追加しボディを置換
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# 一時停止中のブレークポイント bp-1 を再開
fiddler-classic-cli breakpoints resume bp-1
```

さらに詳しい例は [CLI リファレンス](./cli.md) を参照してください。

## コマンド一覧

`fiddler-classic-cli` または任意のサブコマンドを引数なしで実行するとヘルプが表示されます。機械向け出力には `--json` を、1 回の実行のみ表示言語を上書きするには `--locale <locale>`（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、`cs`）を指定してください。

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

主な動作:

- `sessions list` は既定で 100 件（最大 1,000 件）を返し、`--summary` はヘッダーやボディを読まずに件数、サイズ、所要時間を集計します。
- `sessions show` はボディを読まずにメタデータと元の順序のヘッダーを表示します。
- `sessions body` と `sessions websocket ... get` は生バイトをストリーム出力し、`--output -` ではペイロード バイトのみを標準出力へ書き出します。
- `sessions export` は `curl`、`raw-http`、または `har` 形式で書き出します。
- `app open` は `-noattach` 付きで Fiddler を起動し、`app close` と `app restart` は確認後に通常のウィンドウ終了を要求します。
- 破壊的なコマンドには確認が必要です（非対話実行時は `--yes` を指定します）。

フラグ、フィルター、終了コードの詳細は [CLI リファレンス](./cli.md) を参照してください。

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

フォアグラウンドのループバック サーバーを起動します（常に `config token show` の Bearer トークンが必要です）。

```powershell
fiddler-classic-cli mcp http
```

または常駐デーモン リスナーを使用します（既定では無効かつループバック限定です）。

```powershell
# ループバック ポート 8877 でマネージド MCP HTTP リスナーを設定
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# マネージド MCP HTTP リスナーを起動
fiddler-classic-cli mcp service enable

# 名前付きクライアントの資格情報を作成し、Bearer トークンを一度だけ表示
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### ツール

- 検査: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- 操作: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- ブレークポイント: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

ペイロード系ツールはメタデータとは別に 64 KiB チャンクでデータを返します。

## Fiddler パネル

拡張機能により Fiddler Classic 内に `Fiddler Classic CLI` タブ（`Tools -> Fiddler Classic CLI`）が追加され、常駐 MCP HTTP リスナー、承認済みクライアント、アクティブ接続、名前付きパイプ、表示言語、デーモンの終了ポリシーを管理できます。

![Fiddler Classic CLI パネルの MCP タブ](../images/gui-mcp-tab.webp)

![Fiddler Classic CLI パネルの設定タブ](../images/gui-settings-tab.webp)

`MCP`、`名前付きパイプ`、`設定` の各タブのコントロール詳細は [Fiddler パネル ガイド](./gui.md) を参照してください。

## スキル

エージェント スキルは [skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md) にあります。`PATH` に `pnpx`、`pnpm`、`npx`、または `corepack` がある場合は `install.ps1` が自動で導入します（省略するには `-SkipSkills` を指定）。直接インストールすることもできます。

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## セキュリティ

キャプチャしたトラフィックはマスクや改変を行わないため、出力にはパスワード、Cookie、トークンが含まれる場合があります。標準出力、エクスポート ファイル、SAZ ファイルは機密データとして扱ってください。

- ローカル IPC と保存済みトークンは現在の Windows ユーザーのみに制限されます。
- リモート MCP HTTP バインドと認証なし `none` モードには明示的な確認が必要です。
- `capture start|stop` は Windows システム プロキシの切り替えのみを行い、証明書のインストールや信頼登録は行いません。

セキュリティ ポリシーは [SECURITY.md](./SECURITY.md)、プライバシーの詳細は [PRIVACY.md](./PRIVACY.md)、コントリビューション ガイドは [CONTRIBUTING.md](./CONTRIBUTING.md) を参照してください。

## ドキュメント

- [インストール](./installation.md)
- [Fiddler パネル](./gui.md)
- [CLI リファレンス](./cli.md)
- [機能種別](./feature-types.md)

## ビルド

.NET 10 SDK とローカルの Fiddler Classic が必要です（既定パス以外にインストールしている場合は `-p:FiddlerInstallDir="C:\path\to\Fiddler"` を指定します）。

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

ローカル ビルドのインストールには `./scripts/install-local.ps1` を使用します。

## ライセンス

Copyright 2026 SpecterShell. [Apache License 2.0](../../LICENSE).
