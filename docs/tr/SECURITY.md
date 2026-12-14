# Güvenlik ilkesi

[English](../../SECURITY.md) | [简体中文](../zh-Hans/SECURITY.md) | [繁體中文](../zh-Hant/SECURITY.md) | [日本語](../ja/SECURITY.md) | [한국어](../ko/SECURITY.md) | [Deutsch](../de/SECURITY.md) | [Français](../fr/SECURITY.md) | [Español](../es/SECURITY.md) | [Português (Brasil)](../pt-BR/SECURITY.md) | [Русский](../ru/SECURITY.md) | [Italiano](../it/SECURITY.md) | [Polski](../pl/SECURITY.md) | **Türkçe** | [Čeština](../cs/SECURITY.md)

## Bildirim

Güvenlik sorunlarını [GitHub Özel Güvenlik Açığı Bildirimi](https://github.com/SpecterShell/FiddlerClassicCLI/security/advisories/new) üzerinden gizli olarak bildirin.

Şüphelenilen güvenlik açıkları için herkese açık sorun açmayın ve hiçbir zaman gerçek yakalanan trafik, belirteç, çerez veya SAZ/FARX dosyası eklemeyin. Yapay verilerle en küçük yeniden üretim adımlarını paylaşın.

## Kapsam

Güvenlik düzeltmeleri, Windows x64 üzerinde Fiddler Classic 5.x ve 6.x ile Fiddler Classic CLI'ın en son sürümünü hedefler.

Fiddler Classic, uzantısı, CLI ve arka plan daemon'u geçerli Windows kullanıcısının ayrıcalıklarıyla çalışır. Yerel IPC kanalları, kayıtlı yapılandırma ve saklanan belirteçler bu kullanıcıyla sınırlıdır ve adlandırılmış istemci belirteçleri yalnızca SHA-256 özeti olarak saklanır. Aynı Windows kullanıcısı olarak çalışan başka bir işlem aynı dosyalara ve yerel uç noktalara erişebilir; bu proje aynı kullanıcıdaki kötü amaçlı yazılımları yalıtmaz.

## Yakalanan veriler

Fiddler oturumları genellikle parolalar, çerezler, API anahtarları ve kişisel veriler içerir. Fiddler Classic CLI yakalanan üstbilgileri, gövdeleri ve WebSocket çerçevelerini sansürlemeden veya değiştirmeden olduğu gibi döndürür.

- Terminal çıktısını, MCP dökümlerini, dışa aktarımları (`curl`, `raw-http`, `har`) ve SAZ/FARX dosyalarını hassas veri olarak ele alın.
- `sessions list --summary` üstbilgileri ve gövdeleri hariç tutar ancak yine de ana bilgisayar adlarını ve sayıları içerir.
- `doctor --output` trafik, belirteç, istemci adı, LAN IP'si veya yerel yol içermeyen yalnızca üstveri odaklı bir rapor (sürümler, yetenekler, dinleyici durumu ve sabit hata iletileri) yazar. Paylaşmadan önce inceleyin.

## MCP HTTP

İki HTTP dinleyicisi bulunur:

- `mcp http` (ön plan): her zaman yalnızca loopback üzerindedir ve her zaman taşıyıcı belirteç gerektirir.
- `mcp service` (daemon tarafından yönetilen): varsayılan olarak devre dışıdır, yalnızca loopback üzerindedir ve `--authentication non-loopback` kullanır.

`mcp service` için kimlik doğrulama modları:

| Mod | Davranış |
| --- | --- |
| `required` | Her istek geçerli bir taşıyıcı belirteç içermelidir. |
| `non-loopback` | Varsayılan. Yalnızca hem yerel hem de uzak yuva IP'leri loopback olduğunda taşıyıcı belirteç denetimini atlar. |
| `none` | Ulaşabilen tüm istemciler için taşıyıcı belirteç denetimini atlar. Onay gerektirir. |

Temel kurallar:

- `Host`, `Forwarded` ve `X-Forwarded-For` üstbilgileri asla `non-loopback` muafiyeti sağlamaz; bir LAN IP'sine yapılan istekler aynı makineden bile belirteç gerektirir.
- `non-loopback` veya `none` altında aynı makinedeki diğer Windows hesapları ve loopback üzerinden bağlanan yerel ters proxy'ler dinleyiciye tam MCP erişimiyle ulaşabilir. Paylaşılan makinelerde veya yerel aktarıcıların arkasında `required` kullanın.
- Uzak bağlamalar (`all` veya loopback dışı `selected` adresler) düz HTTP kullanır ve açık onay gerektirir. Ağ yolu üzerindeki herkes trafiği okuyabilir ve taşıyıcı belirteçleri yeniden kullanabilir.
- Her iki HTTP dinleyicisi de geçerli kimlik bilgileri olsa bile tarayıcı `Origin` üstbilgisi içeren her isteği reddeder (HTTP 403). Anonim istekler ayrıca DNS yeniden bağlamayı engellemek için alıcı yuva adresi ve bağlantı noktasıyla (veya loopback üzerinde `localhost` ile) eşleşen bir `Host` üstbilgisi gerektirir.
- Bağlama modunu, bağlantı noktasını veya kimlik doğrulama modunu değiştirmeden önce `mcp service` hizmetini durdurun. Bir istemci belirtecini iptal etmek yeni istekleri hemen reddeder ve o istemcinin etkin yönetilen HTTP bağlantılarını keser.
- İstemci üstverileri (`clientInfo` ve yetenekler) güvenilmezdir ve asla yetkilendirme sağlamaz.

## Yerel erişim

- `capture start` ve `capture stop` yalnızca Fiddler Classic'i Windows sistem proxy'sine bağlar veya ayırır. Yakalamayı durdurmak, doğrudan Fiddler proxy bağlantı noktasına yönlendirilen istemcileri engellemez.
- Bu proje hiçbir zaman TLS sertifikası oluşturmaz, kurmaz veya güvenilir yapmaz ve Windows Güvenlik Duvarı kurallarını ya da ağ rotalarını düzenlemez. HTTPS çözme yalnızca Fiddler Classic içinde yapılandırılır.
- `scripts/install.ps1`, `fiddler-classic-cli.exe` dosyasını çalıştırmadan önce GitHub SHA-256 öğe özetini doğrular (ve yerel ZIP kurulumları için eşleşen bir `SHA256SUMS` girdisi gerektirir). `-SkipSkills` ayarlanmadıkça aracı becerisini kurmak için `PATH` üzerindeki ilk uygun `pnpx`, `pnpm`, `npx` veya `corepack` aracını çağırır. Yalnızca güvendiğiniz kaynaklardan alınan sürümleri ve betikleri çalıştırın.

## Trafik değişiklikleri

- AutoResponder kuralları doğrudan Fiddler Classic'e iletilir. Yerel eylemler yönlendirme, geciktirme, düşürme, yanıt üretme veya geçerli Windows kullanıcısının erişebildiği dosyaları okuma yapabilir. Etkinleştirmeden önce aracı tarafından önerilen kuralları inceleyin.
- Kesme noktaları iletilmeden önce canlı istekleri veya yanıtları duraklatır ve düzenler. Yönetilen kurallar varsayılan olarak tek seferliktir ve duraklatılan trafiği sınırlı bir bekletme zaman aşımından sonra serbest bırakır; Fiddler'da elle konulan duraklatmaların köprü zaman aşımı yoktur.
- Yıkıcı işlemler (`app close|restart`, oturum veya kural temizleme, kural silme, SAZ/FARX/dışa aktarım üzerine yazma, kesme noktası iptali, belirteç iptali, istemci bağlantısı kesme ve uzak ya da kimlik doğrulamasız HTTP etkinleştirme) açık onay gerektirir (CLI'da `--yes` veya MCP'de onay argümanı).
- `app close` ve `app restart` geçerli kullanıcı işlem sahipliğini denetler, normal pencere kapatma ister ve Fiddler'ı asla zorla sonlandırmaz veya yerel iletişim kutularını kapatmaz.
- `daemon stop` ve boşta daemon kapatma belirteçleri iptal etmez veya kayıtlı HTTP başlangıç ilkelerini devre dışı bırakmaz; erişimi sonlandırmak için yönetilen hizmeti devre dışı bırakın veya kimlik bilgilerini iptal edin.
