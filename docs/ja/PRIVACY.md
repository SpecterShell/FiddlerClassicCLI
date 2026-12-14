# プライバシー通知

[English](../../PRIVACY.md) | [简体中文](../zh-Hans/PRIVACY.md) | [繁體中文](../zh-Hant/PRIVACY.md) | **日本語** | [한국어](../ko/PRIVACY.md) | [Deutsch](../de/PRIVACY.md) | [Français](../fr/PRIVACY.md) | [Español](../es/PRIVACY.md) | [Português (Brasil)](../pt-BR/PRIVACY.md) | [Русский](../ru/PRIVACY.md) | [Italiano](../it/PRIVACY.md) | [Polski](../pl/PRIVACY.md) | [Türkçe](../tr/PRIVACY.md) | [Čeština](../cs/PRIVACY.md)

## テレメトリ

Fiddler Classic CLI は、テレメトリ、アナリティクス、利用統計、クラッシュ レポートを一切収集しません。

## ローカル データ

Fiddler Classic CLI が書き込むファイルはすべて、現在の Windows ユーザー プロファイル配下のローカル端末内に保存されます。

| パス | 内容 |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | MCP HTTP 設定、既定の Bearer トークン、名前付きクライアント トークンの SHA-256 ハッシュ、デーモン終了ポリシー、および保存済みの言語設定（`Locale` フィールド: `system`、`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、または `cs`）。 |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | Fiddler パネルが使用するインストール済み CLI のパスとバージョン。 |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | インストール済みの `fiddler-classic-cli.exe`。 |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | 配置済みの `FiddlerClassicCLI.Bridge.dll` および `FiddlerClassicCLI.Protocol.dll`。 |

エクスポート（`sessions export`、`sessions body`、`sessions websocket ... get`）、アーカイブ（`sessions save`）、ルール バックアップ（`autoresponder rules save`）、診断レポート（`doctor --output`）は、明示的に指定したパスにのみ書き出されます。

## キャプチャ済みトラフィック

キャプチャされたセッションは、検査、エクスポート、または保存を行うまで Fiddler Classic 内に留まります。

- Fiddler Classic CLI は、キャプチャされたヘッダー、ボディ、Cookie、トークン、WebSocket フレームをマスクしたり改変したりしません。
- バックグラウンド デーモンは最小限のライブ接続メタデータのみをメモリ上に保持し、キャプチャされた URL、ヘッダー、トークン、ボディをディスクに永続化しません。
- MCP クライアント（AI コーディング エージェントなど）を接続すると、MCP ツールが返すセッション メタデータ、ヘッダー、ペイロード チャンクはそのクライアントおよび利用先のモデル プロバイダーやサービスと共有されます。

## ネットワーク通信

Fiddler Classic CLI が独自にバックグラウンド ネットワーク リクエストを送信することはありません。外部接続は次の場合にのみ発生します。

- `scripts/install.ps1` を実行すると、GitHub から `fiddler-classic-cli.exe`（単体実行時はローカライズ済みインストーラー メッセージを含む）をダウンロードします。`-SkipSkills` を指定しない限り、`pnpx`、`pnpm`、`npx`、または `corepack` を通じてサードパーティの `skills` CLI も実行され、npm および GitHub に接続します（各サービスのプライバシー ポリシーが適用されます）。
- `request send` または `sessions replay` を実行すると、指定した対象 URL へ Fiddler Classic 経由でトラフィックを送信します。
- リモートの `mcp service` バインドを有効にすると、設定したインターフェイス上で HTTP リスナーを公開します。
- Fiddler Classic 本体は Progress Telerik の別製品であり、独自のプライバシー ポリシーと更新確認を行います。

## 診断

`doctor --output` は、バージョン、機能、リスナー状態、固定エラー メッセージのみを含むメタデータ専用の JSON ファイルを書き出します。キャプチャ済みトラフィック、トークン、クライアント名、LAN アドレス、ローカル パス、生の例外テキストは含まれません。公開共有する前にファイル内容を確認してください。

## データの削除

1. デーモンを停止し（`fiddler-classic-cli daemon stop`）、拡張機能をアンインストールします（`fiddler-classic-cli bridge uninstall --yes`）。
2. `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` と `%LOCALAPPDATA%\FiddlerClassicCLI` を削除します。
3. 保存した `.saz`、`.farx`、エクスポート ファイル、診断ファイルを削除します。

## お問い合わせ

プライバシーやセキュリティに関する質問は [GitHub Issue](https://github.com/SpecterShell/FiddlerClassicCLI/issues) を作成してください。機密性の高い報告には [GitHub Private Vulnerability Reporting](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new) を使用してください。
