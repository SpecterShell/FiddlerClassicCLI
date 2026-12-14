# 機能種別

[English](../en/feature-types.md) | [简体中文](../zh-Hans/feature-types.md) | [繁體中文](../zh-Hant/feature-types.md) | **日本語** | [한국어](../ko/feature-types.md) | [Deutsch](../de/feature-types.md) | [Français](../fr/feature-types.md) | [Español](../es/feature-types.md) | [Português (Brasil)](../pt-BR/feature-types.md) | [Русский](../ru/feature-types.md) | [Italiano](../it/feature-types.md) | [Polski](../pl/feature-types.md) | [Türkçe](../tr/feature-types.md) | [Čeština](../cs/feature-types.md)

Fiddler Classic CLI のすべての公開機能は、Fiddler Classic 本体の挙動に委譲する割合とホスト側コードの役割によって分類されています。

## 種別

| 種別 | 意味 |
| --- | --- |
| `Native` | Fiddler Classic を直接呼び出し、一致判定、ルール、リプレイ、アーカイブ、またはプロキシ動作を Fiddler に委譲します。 |
| `Native adapter` | 基盤エンジンを置き換えずに、安定した ID、チャンク読み取り、タイムアウト、または構造化出力で Fiddler Classic の機能をラップします。 |
| `Custom` | Fiddler Classic がキャプチャした生データに対して、読み取り専用の分析やエクスポート整形を実装します。 |
| `Hybrid` | ネイティブの Fiddler フックまたは操作と、ホスト側の制御、フィルタリング、または上限付き待機を組み合わせます。 |
| `Host` | Fiddler Classic の外部で動作します（CLI、デーモン、MCP サーバー、インストーラー、設定、またはプロセス制御）。 |

## 機能一覧

| 領域 | 種別 | 補足 |
| --- | --- | --- |
| プロキシ キャプチャ (`capture start`, `capture stop`) | `Native` | Fiddler Classic のシステム プロキシ接続を直接切り替えます。 |
| SAZ アーカイブ (`sessions save`, `sessions load`) | `Native` | Fiddler Classic の SAZ 読み書き機能を使用します。 |
| リクエストのリプレイと送信 (`sessions replay`, `request send`) | `Native` | Fiddler Classic 経由でリクエストをキューに追加します。`--wait` は上限付き待機を追加します（`Hybrid`）。 |
| AutoResponder ルールと `.farx` ファイル | `Native adapter` | 安定したルール ID を提供しつつ、ルール評価と `.farx` 入出力を Fiddler Classic に委譲します。 |
| ブレークポイント (`breakpoints *`) | `Hybrid` | Fiddler Classic のリクエスト/レスポンス フックに、上限付き保持タイムアウト、アーム フィルター、リモート書き換えを組み合わせます。 |
| セッション一覧、詳細、生ボディ、WebSocket | `Native adapter` | 上限付きページングとチャンク生バイト読み取りで Fiddler のセッション状態をスナップショット取得します。 |
| セッション監視 (`sessions watch`, `wait_for_network_request`) | `Hybrid` | フィルター一致とタイムアウト付きで Fiddler のセッション完了イベントを待機します。 |
| セッション集計、差分比較、エクスポート (`curl`, `raw-http`, `har`) | `Custom` | 未改変のキャプチャ証跡から集計、差分、エクスポート ファイルを生成します。 |
| Fiddler アプリ制御 (`app detect`, `open`, `close`, `restart`) | `Host` | 現在のユーザーの Fiddler プロセスを検出し、`-noattach` で起動し、通常終了を要求します。 |
| ブリッジ導入、デーモン、MCP stdio/HTTP、設定、`doctor` | `Host` | ローカル拡張機能ファイル、デーモンのライフサイクル、MCP トランスポート、トークン、ロケール、診断を管理します。 |
| Fiddler パネル (`MCP`, `Named pipes`, `Settings`) | `Hybrid` | Fiddler Classic 内でホストされ、ローカル デーモンと通信して状態と設定を扱います。 |

## 実機テスト

既定の `dotnet test` は Fiddler Classic を起動・変更せずに実行されます。実機の Fiddler 統合テストは環境変数で明示的に有効化し、実行後に元の状態を復元します。

| 環境変数 | 対象範囲 |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | 実行中の Fiddler Classic インスタンスに対する読み取り専用チェック。 |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | 実機でのリプレイ、送信、AutoResponder、ブレークポイントのテスト。 |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | 実機でのセッション消去および削除のテスト。 |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | 実機でのシステム プロキシ切り替えテスト。 |
| `FIDDLER_CLASSIC_PIPE_NAME` | 分離テスト用の任意のパイプ名上書き。 |

## 関連ドキュメント

- [README](./README.md)
- [インストール](./installation.md)
- [CLI リファレンス](./cli.md)
