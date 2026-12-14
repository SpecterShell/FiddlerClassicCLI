# CLI リファレンス

[English](../en/cli.md) | [简体中文](../zh-Hans/cli.md) | [繁體中文](../zh-Hant/cli.md) | **日本語** | [한국어](../ko/cli.md) | [Deutsch](../de/cli.md) | [Français](../fr/cli.md) | [Español](../es/cli.md) | [Português (Brasil)](../pt-BR/cli.md) | [Русский](../ru/cli.md) | [Italiano](../it/cli.md) | [Polski](../pl/cli.md) | [Türkçe](../tr/cli.md) | [Čeština](../cs/cli.md)

## 基本

`fiddler-classic-cli` または任意のサブコマンドを引数なしで実行するとヘルプが表示されます。バージョン確認には `--version` を指定してください。

すべてのコマンドで使えるグローバル オプション:

- `--json`: 構造化 JSON を標準出力に書き出します（エラー JSON は英語のまま出力されます）。
- `--locale <locale>`: 1 回の実行のみ人向け出力の言語を上書きします（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、`cs`）。

出力ストリーム:

- 標準出力（stdout）には宣言された出力のみを書き出します（人向け表、`--json`、`--output -` の生バイト、または `mcp stdio`）。
- 標準エラー出力（stderr）にはエラーと診断情報を出力します。
- `@` で始まる引数値はそのまま文字列として扱われます（レスポンス ファイルは無効です）。
- 破壊的なコマンドには確認が必要です。スクリプトでは `--yes`（`-y`）を指定してください。
- 標準出力のリダイレクト時および `NO_COLOR` 設定時はプレーン ASCII 表で出力され、幅の狭い端末では縦積みレコード表示に切り替わります。

## 言語設定

CLI と Fiddler パネルの両方で使用する表示言語（`system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、または `cs`）を `%LOCALAPPDATA%\FiddlerClassicCLI\config.json`（`Locale` フィールド）に保存して設定します。

```powershell
# 保存済みおよび現在有効な表示言語を確認
fiddler-classic-cli config locale show

# 日本語を既定の表示言語として保存
fiddler-classic-cli config locale set ja

# 1 回のコマンド実行のみ表示言語を上書き
fiddler-classic-cli status --locale en
```

## 診断

ローカルの Fiddler Classic の導入状態、接続の健全性、キャプチャ状態を確認します。

```powershell
# ローカル環境と接続の全チェックを実行
fiddler-classic-cli doctor

# トラフィックやトークンを含まないメタデータのみの診断レポートを出力
fiddler-classic-cli doctor --output report.json

# 現在のキャプチャ状態、プロキシ ポート、セッション数を表示
fiddler-classic-cli status
```

## Fiddler アプリ制御

強制終了やネイティブ ダイアログの自動操作を行わず、現在のユーザーの Fiddler Classic プロセスを管理します。

```powershell
# インストール済みの Fiddler Classic 実行ファイルと実行中プロセスを一覧表示
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# -noattach 付きで Fiddler Classic を起動
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# 実行中の Fiddler Classic プロセスに通常のウィンドウ終了を要求
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# Fiddler Classic を通常終了し -noattach 付きで再起動
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## キャプチャ

証明書のインストールや信頼登録を行わず、Fiddler Classic の Windows システム プロキシ接続を切り替えます。

```powershell
# Fiddler Classic を Windows システム プロキシに接続
fiddler-classic-cli capture start

# Fiddler Classic を Windows システム プロキシから切り離し
fiddler-classic-cli capture stop
```

## セッション

キャプチャ済みの HTTP(S) セッションと WebSocket フレームを検査、監視、リプレイ、アーカイブ、管理します。ペイロードは復号やマスクを行わず、`.saz` パスは絶対パスで指定する必要があります。

```powershell
# キャプチャ済みセッションを一覧表示、または件数・サイズ・所要時間を集計 (--summary)
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# タイムアウトまたは件数到達まで新規完了セッションを監視
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# ボディを読まずにセッションのメタデータと順序保持ヘッダーを表示
fiddler-classic-cli sessions show <session-id>

# 生のリクエストまたはレスポンス ボディをファイルまたは標準出力 (-) に書き出し
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# 2 つのセッションのメタデータ、ヘッダー、所要時間、ボディ ハッシュを比較
fiddler-classic-cli sessions diff <left-id> <right-id>

# Fiddler Classic から全セッションを消去
fiddler-classic-cli sessions clear --yes

# 指定したセッション ID のみを Fiddler Classic から削除
fiddler-classic-cli sessions remove --ids 1 2 --yes

# 全セッションまたは指定セッションを SAZ アーカイブに保存
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# SAZ アーカイブから Fiddler Classic にセッションを読み込み
fiddler-classic-cli sessions load <absolute-path.saz>

# キャプチャ済みセッションを Fiddler Classic 経由でリプレイ
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# トンネル セッションのキャプチャ済み WebSocket フレームを一覧表示
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# 生の WebSocket フレーム ペイロードをファイルまたは標準出力 (-) に書き出し
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

例:

```powershell
# 遅くて失敗している API レスポンスを検索
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# セッション 42 のメタデータとヘッダーを検査
fiddler-classic-cli sessions show 42

# セッション 42 の生レスポンス ボディをファイルに保存
fiddler-classic-cli sessions body 42 --direction response --output response.json

# セッション 42 の生レスポンス バイトを標準出力へストリーム出力
fiddler-classic-cli sessions body 42 --direction response --output -

# 次に完了する POST リクエスト 3 件を JSON Lines で監視
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# 条件付きヘッダーを除いてセッション 42 をリプレイし完了を待機
fiddler-classic-cli sessions replay 42 --unconditional --wait

# 元のセッションとリプレイ後のセッションを比較
fiddler-classic-cli sessions diff 42 43

# 選択したセッションを SAZ アーカイブに保存
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# セッション 50 の先頭 20 件の WebSocket フレームを一覧表示
fiddler-classic-cli sessions websocket 50 list --limit 20

# セッション 50 のフレーム 0 のペイロードをエクスポート
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## フィルター

`sessions list`、`sessions watch`、および HAR 形式の `sessions export` で共通のフィルター オプションです。

| オプション | 意味 |
| --- | --- |
| `--min-id`, `--max-id` | セッション ID の範囲（境界値を含む。`list` と HAR `export` で使用）。 |
| `--method` | 完全一致する HTTP メソッド。 |
| `--host` | ホスト名の部分文字列。 |
| `--url` | 完全 URL の部分文字列。 |
| `--status` | 完全一致する HTTP ステータス コード。 |
| `--content-type` | レスポンス `Content-Type` の部分文字列。 |
| `--process` | クライアント プロセス名の部分文字列。 |
| `--header-name`, `--header-value` | 完全一致するヘッダー名 / ヘッダー値の部分文字列（リクエストまたはレスポンス）。 |
| `--min-duration-ms`, `--max-duration-ms` | 所要時間の範囲（ミリ秒）。 |
| `--protocol` | 完全一致するプロトコル文字列（例: `HTTP/1.1`）。 |
| `--min-body-bytes`, `--max-body-bytes` | リクエストとレスポンスの合計ボディ バイト数範囲。 |
| `--errors-only`, `--successful-only` | 中止または HTTP 400 以上のみ抽出、またはそれらを除外（併用不可）。 |
| `--body-contains` | 上限付きボディ先頭範囲内の完全一致 UTF-8 部分文字列。 |
| `--body-direction` | ボディ検索対象: `request` または `response`（既定は `response`）。 |
| `--body-search-bytes` | セッションごとに検索する先頭最大バイト数（既定 65,536、最大 1,048,576）。 |

## エクスポート

キャプチャしたトラフィックを、ヘッダーやボディをマスクせずに `curl`、`raw-http`、または HAR 1.2 としてエクスポートします。

```powershell
# 単一セッションを cURL コマンドまたは生 HTTP リクエストとしてエクスポート
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# 絞り込んだセッションを HAR 1.2 ファイルとしてエクスポート
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

例:

```powershell
# セッション 42 の cURL コマンドを標準出力に表示
fiddler-classic-cli sessions export 42 --format curl --output -

# セッション 42 でキャプチャされた生リクエストをそのまま保存
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# 一致するセッションを最大 50 件 HAR 1.2 ファイルに出力
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# ID 範囲を指定して単一セッションを HAR 1.2 に出力
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## リクエスト送信

Fiddler Classic 経由で `http://` または `https://` リクエストを送信します（`--body` と `--body-file` は併用不可、最大 4 MiB）。

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

例:

```powershell
# GET リクエストを送信し、キャプチャされたセッションの完了を待機
fiddler-classic-cli request send https://api.example.test/health --wait

# インライン ボディ付きで JSON POST リクエストを送信
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# PUT でバイナリ ファイルをアップロード
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

Fiddler Classic の AutoResponder スイッチと順序付きルールを管理します（最大 5,000 ルール、評価は Fiddler 本体が直接実行）。

```powershell
# AutoResponder のスイッチとルール件数を表示
fiddler-classic-cli autoresponder status

# AutoResponder の全体スイッチを更新
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# 評価順にルールを一覧表示
fiddler-classic-cli autoresponder rules list

# 一致式とアクションのルールを末尾に追加
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# 既存ルールの指定項目を更新
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# ルールを 0 始まりの評価位置へ移動
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# 単一ルールを削除
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# すべての AutoResponder ルールを消去
fiddler-classic-cli autoresponder rules clear --yes

# 全ルールを FARX ファイルに保存
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# FARX ファイルからルールを読み込み、または置換
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

例:

```powershell
# 150 ミリ秒遅延付きでローカル ファイルを返すルールを追加
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Local flags" --latency-ms 150

# フォールスルーとルールごとの遅延を有効にして AutoResponder をオン
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# 現在のルールとルール ID を確認
fiddler-classic-cli autoresponder rules list

# 全 AutoResponder ルールを FARX ファイルにバックアップ
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## ブレークポイント

Fiddler Classic で通過中のトラフィックを一時停止、編集、再開、または中止します（既定は 1 回限り、保持時間は既定 30 秒 / 最大 300 秒、最大 128 アームおよび 128 件の一時停止）。

```powershell
# 有効なアームと現在一時停止中のセッションを表示
fiddler-classic-cli breakpoints status

# 有効なブレークポイント アームを一覧表示
fiddler-classic-cli breakpoints arms

# リクエストまたはレスポンスのブレークポイントを設定
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# 一時停止中のセッションを再開せずに有効なアームを削除
fiddler-classic-cli breakpoints disarm <arm-id>

# 現在一時停止中のブレークポイントを一覧表示
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# 指定シーケンス以降に新しく一時停止したブレークポイントを待機
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# 一時停止中ブレークポイントのメタデータとヘッダーを表示
fiddler-classic-cli breakpoints show <breakpoint-id>

# 再開前に一時停止中のリクエストまたはレスポンスを変更
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# 一時停止中のセッションを再開
fiddler-classic-cli breakpoints resume <breakpoint-id>

# 一時停止中のセッションを中止
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

例:

```powershell
# POST リクエストに対する 1 回限りのリクエスト ブレークポイントを設定
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# 一致するリクエストが一時停止するまで最大 30 秒間待機
fiddler-classic-cli breakpoints wait --timeout 30

# 一時停止中のリクエストを検査
fiddler-classic-cli breakpoints show bp-1

# ヘッダーを追加し If-None-Match を削除
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# 変更したリクエストを再開
fiddler-classic-cli breakpoints resume bp-1

# HTTP 500 に対するレスポンス ブレークポイントを設定
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# HTTP 500 レスポンスが一時停止するまで待機
fiddler-classic-cli breakpoints wait --timeout 30

# ステータスとレスポンス ボディを置換
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# 変更したレスポンスを再開
fiddler-classic-cli breakpoints resume bp-2
```

## デーモン

リクエスト中継とマネージド HTTP を担うバックグラウンド デーモンを制御します（自動終了の既定は `never`、`idle` は `1` から `10080` 分を指定可能）。

```powershell
# バックグラウンド デーモンが停止中なら起動
fiddler-classic-cli daemon start

# デーモンのプロセス、パイプ、終了ポリシーの状態を表示
fiddler-classic-cli daemon status

# バックグラウンド デーモンと MCP HTTP リスナーを停止
fiddler-classic-cli daemon stop

# アイドル時の自動終了ポリシーを設定
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

標準入出力またはループバック HTTP でフォアグラウンド MCP サーバーを実行します（ボディおよび WebSocket ツールは 1 回の呼び出しにつき最大 64 KiB を返します）。

フォアグラウンド stdio サーバー:

```powershell
fiddler-classic-cli mcp stdio
```

フォアグラウンドのループバック HTTP サーバーとトークン管理:

```powershell
# フォアグラウンドのループバック HTTP MCP サーバーを起動
fiddler-classic-cli mcp http [--port 8877]

# デフォルト HTTP Bearer トークンを表示
fiddler-classic-cli config token show

# 新しいデフォルト HTTP Bearer トークンを生成して保存
fiddler-classic-cli config token rotate
```

MCP ツール グループ（全 36 ツール）:

- 検査: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- 操作: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- ブレークポイント: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

## マネージド HTTP

デーモンが管理する MCP HTTP リスナー、クライアント、接続を制御します（既定は無効・ループバック限定・`--authentication non-loopback` で、ブラウザーの `Origin` ヘッダーは常に拒否します）。

```powershell
# マネージド HTTP リスナーの保存済みおよび実行中状態を表示
fiddler-classic-cli mcp service status

# バインド モード、アドレス、ポート、起動ポリシー、認証を設定
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# マネージド HTTP リスナーを有効にして起動
fiddler-classic-cli mcp service enable [--yes]

# マネージド HTTP リスナーを無効にして停止
fiddler-classic-cli mcp service disable [--yes]

# トークンを表示せずに承認済みの名前付きクライアントを一覧表示
fiddler-classic-cli mcp clients list

# 名前付きクライアントを承認し Bearer トークンを一度だけ表示
fiddler-classic-cli mcp clients authorize --name "Local agent"

# 名前付きクライアントの承認を取り消し、アクティブ接続を切断
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# アクティブなマネージド HTTP 接続を一覧表示
fiddler-classic-cli mcp connections list

# アクティブなマネージド HTTP 接続を 1 件切断
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

例:

```powershell
# ループバック接続でも Bearer トークンを必須にし自動起動を設定
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# マネージド HTTP リスナーを起動
fiddler-classic-cli mcp service enable

# 自動化用の名前付きクライアントを承認
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## スクリプト例

`--json` と PowerShell パイプラインを組み合わせてセッション検査やブレークポイントを自動化できます。

最新の失敗セッションを検査する例:

```powershell
# 最新のエラー セッションを JSON で取得
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # 失敗セッションのヘッダーとメタデータを表示
    fiddler-classic-cli sessions show $id
    # 解析用に生レスポンス ボディを保存
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

一時停止したリクエストを動的に書き換える例:

```powershell
# 1 回限りのリクエスト ブレークポイントを設定
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# 次に一時停止したリクエストを待機しブレークポイント ID を取得
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # 一時停止中のリクエストにトレース ヘッダーを追加
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # 変更したリクエストを再開
    fiddler-classic-cli breakpoints resume $id
}
```

## 終了コード

すべてのコマンドが返すプロセス終了コードです。

| コード | 意味 |
| --- | --- |
| `0` | 成功またはヘルプ出力。 |
| `1` | 予期しない内部エラー。 |
| `2` | 引数エラー、無効なリクエスト、またはプロトコル不一致。 |
| `3` | Fiddler Classic がインストールされていません。 |
| `4` | Fiddler Classic、ブリッジ、またはデーモンが利用できません。 |
| `5` | 操作の拒否、対象が見つからない、競合、または確認の不足。 |
| `6` | 操作のタイムアウト。 |

## 関連ドキュメント

- [README](./README.md)
- [インストール](./installation.md)
- [機能種別](./feature-types.md)
