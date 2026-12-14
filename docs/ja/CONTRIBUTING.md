# Fiddler Classic CLI へのコントリビューション

[English](../../CONTRIBUTING.md) | [简体中文](../zh-Hans/CONTRIBUTING.md) | [繁體中文](../zh-Hant/CONTRIBUTING.md) | **日本語** | [한국어](../ko/CONTRIBUTING.md) | [Deutsch](../de/CONTRIBUTING.md) | [Français](../fr/CONTRIBUTING.md) | [Español](../es/CONTRIBUTING.md) | [Português (Brasil)](../pt-BR/CONTRIBUTING.md) | [Русский](../ru/CONTRIBUTING.md) | [Italiano](../it/CONTRIBUTING.md) | [Polski](../pl/CONTRIBUTING.md) | [Türkçe](../tr/CONTRIBUTING.md) | [Čeština](../cs/CONTRIBUTING.md)

コントリビューションに関心をお持ちいただきありがとうございます。プル リクエストを作成する前に、[AGENTS.md](../../AGENTS.md) のエンジニアリング規約および [docs/README.md](../README.md) のドキュメント一覧を確認してください。

## 対象範囲

- **Windows x64** および **Fiddler Classic 5.x / 6.x** のみを対象とします。
- Fiddler Classic をキャプチャ エンジンとして維持し、明示的な `-noattach` 付き `app open` / `app restart` 以外での自動起動、Windows サービスや MSI のインストール、証明書の生成や信頼登録は行いません。
- `Fiddler.exe` やその他の Telerik バイナリは再配布しません。

## ビルドとテスト

`global.json` で指定された .NET SDK とローカルの Fiddler Classic コンパイル参照（既定は `%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe`、別の場所にある場合は `-p:FiddlerInstallDir="C:\path\to\Fiddler"` を指定）を使用します。

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

実機の Fiddler 統合テストはオプトイン方式で、実行後に Fiddler の状態を復元します。`FIDDLER_CLASSIC_*_INTEGRATION` 環境変数については [AGENTS.md](../../AGENTS.md#build-verification-and-hygiene) を参照してください。

## ドキュメント、ローカライズ、セキュリティ

- 公開動作やユーザー向け文字列を変更した場合は、対応する全 14 ロケール（`en`、`zh-Hans`、`zh-Hant`、`ja`、`ko`、`de`、`fr`、`es`、`pt-BR`、`ru`、`it`、`pl`、`tr`、`cs`）のドキュメント（`README.md`、`docs/<locale>/`）とローカライズ カタログ（`locales/<locale>/`）を揃えて更新してください。
- シークレット、ローカル トークン、キャプチャ済みトラフィック、`.saz`/`.farx`/`.har` エクスポート、`artifacts/` 出力はコミットしないでください。
- セキュリティ上の問題は [SECURITY.md](./SECURITY.md) に従って非公開で報告してください。
