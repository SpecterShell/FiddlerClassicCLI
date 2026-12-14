# Gizlilik bildirimi

[English](../../PRIVACY.md) | [简体中文](../zh-Hans/PRIVACY.md) | [繁體中文](../zh-Hant/PRIVACY.md) | [日本語](../ja/PRIVACY.md) | [한국어](../ko/PRIVACY.md) | [Deutsch](../de/PRIVACY.md) | [Français](../fr/PRIVACY.md) | [Español](../es/PRIVACY.md) | [Português (Brasil)](../pt-BR/PRIVACY.md) | [Русский](../ru/PRIVACY.md) | [Italiano](../it/PRIVACY.md) | [Polski](../pl/PRIVACY.md) | **Türkçe** | [Čeština](../cs/PRIVACY.md)

## Telemetri

Fiddler Classic CLI telemetri, analitik, kullanım ölçümü veya çökme raporu toplamaz.

## Yerel veriler

Fiddler Classic CLI tarafından yazılan tüm dosyalar makinenizde geçerli Windows kullanıcı profili altında kalır:

| Yol | İçerik |
| --- | --- |
| `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` | MCP HTTP ayarları, varsayılan taşıyıcı belirteç, adlandırılmış istemci belirteçlerinin SHA-256 özetleri, daemon kapatma ilkesi ve kayıtlı dil tercihi (`Locale`: `system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr` veya `cs`). |
| `%LOCALAPPDATA%\FiddlerClassicCLI\bridge-host.json` | Fiddler paneli tarafından kullanılan kurulu CLI yolu ve sürümü. |
| `%LOCALAPPDATA%\Programs\FiddlerClassicCLI\` | Kurulu `fiddler-classic-cli.exe`. |
| `%USERPROFILE%\Documents\Fiddler2\Scripts\` | Dağıtılan `FiddlerClassicCLI.Bridge.dll` ve `FiddlerClassicCLI.Protocol.dll`. |

Dışa aktarımlar (`sessions export`, `sessions body`, `sessions websocket ... get`), arşivler (`sessions save`), kural yedekleri (`autoresponder rules save`) ve tanılama raporları (`doctor --output`) yalnızca açıkça belirttiğiniz yollara yazılır.

## Yakalanan trafik

Yakalanan oturumlar siz onları inceleyene, dışa aktarana veya kaydedene kadar Fiddler Classic içinde kalır.

- Fiddler Classic CLI yakalanan üstbilgileri, gövdeleri, çerezleri, belirteçleri veya WebSocket çerçevelerini hiçbir zaman sansürlemez veya değiştirmez.
- Arka plan daemon'u bellekte yalnızca en az düzeyde canlı bağlantı üstverisi tutar ve yakalanan URL'leri, üstbilgileri, belirteçleri veya gövdeleri diske yazmaz.
- Bir MCP istemcisi (örneğin bir yapay zeka kodlama aracısı) bağladığınızda, MCP araçlarının döndürdüğü tüm oturum üstverileri, üstbilgiler veya yük parçaları o istemciyle ve kullandığı model sağlayıcısı ya da hizmetle paylaşılır.

## Ağ çağrıları

Fiddler Classic CLI kendi başına arka plan ağ isteği yapmaz. Dış bağlantılar yalnızca şu durumlarda gerçekleşir:

- `scripts/install.ps1` çalıştırıldığında GitHub'dan `fiddler-classic-cli.exe` (ve tek başına çalıştırıldığında yerelleştirilmiş kurulum metinleri) indirilir. `-SkipSkills` geçilmediği sürece, üçüncü taraf `skills` CLI'ını çağırmak için `pnpx`, `pnpm`, `npx` veya `corepack` de çalıştırılır; bu araç npm ve GitHub ile iletişim kurar ve kendi gizlilik politikasına tabidir.
- `request send` veya `sessions replay` çalıştırıldığında seçtiğiniz hedef URL'lere Fiddler Classic üzerinden trafik gönderilir.
- Uzak `mcp service` bağlamalarını etkinleştirmek, yapılandırdığınız arayüzlerde bir HTTP dinleyicisi açar.
- Fiddler Classic, kendi gizlilik politikasına ve güncelleme denetimlerine sahip ayrı bir Progress Telerik ürünüdür.

## Tanılama

`doctor --output` sürümleri, yetenekleri, dinleyici durumunu ve sabit hata iletilerini içeren yalnızca üstveri odaklı bir JSON dosyası yazar. Yakalanan trafiği, belirteçleri, istemci adlarını, LAN adreslerini, yerel yolları ve ham özel durum metinlerini hariç tutar. Herkese açık paylaşmadan önce dosyayı inceleyin.

## Veri kaldırma

1. Daemon'u durdurun (`fiddler-classic-cli daemon stop`) ve uzantıyı kaldırın (`fiddler-classic-cli bridge uninstall --yes`).
2. `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` ve `%LOCALAPPDATA%\FiddlerClassicCLI` dizinlerini silin.
3. Kaydettiğiniz `.saz`, `.farx`, dışa aktarım veya tanılama dosyalarını silin.

## İletişim

Gizlilik veya güvenlik soruları için bir [GitHub sorunu](https://github.com/SpecterShell/FiddlerClassicCLI/issues) açın veya hassas bildirimler için [GitHub Özel Güvenlik Açığı Bildirimi](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new) kullanın.
