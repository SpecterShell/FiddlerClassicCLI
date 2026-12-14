# Fiddler paneli

[English](../en/gui.md) | [简体中文](../zh-Hans/gui.md) | [繁體中文](../zh-Hant/gui.md) | [日本語](../ja/gui.md) | [한국어](../ko/gui.md) | [Deutsch](../de/gui.md) | [Français](../fr/gui.md) | [Español](../es/gui.md) | [Português (Brasil)](../pt-BR/gui.md) | [Русский](../ru/gui.md) | [Italiano](../it/gui.md) | [Polski](../pl/gui.md) | **Türkçe** | [Čeština](../cs/gui.md)

[Genel bakış](./README.md) | [Kurulum](./installation.md) | [CLI başvurusu](./cli.md) | [Özellik türleri](./feature-types.md)

Kurulumdan sonra uzantı, Fiddler Classic içine bir `Fiddler Classic CLI` sekmesi ekler (`Tools -> Fiddler Classic CLI` menüsünden de açılabilir). Kalıcı daemon ve MCP HTTP dinleyicisini üç alt sekme üzerinden yönetir: `MCP`, `Adlandırılmış kanallar` ve `Ayarlar`.

## MCP

![Fiddler Classic CLI panelindeki MCP sekmesi](../images/gui-mcp-tab.webp)

Yönetilen MCP HTTP dinleyicisini yapılandırın, uç nokta URL'lerini kopyalayın ve istemcilerle etkin bağlantıları yönetin:

- **MCP HTTP'yi etkinleştir**: daemon tarafından barındırılan MCP HTTP dinleyicisini başlatır veya durdurur. Uzak erişim, kimlik doğrulamayı devre dışı bırakma ve etkin istemcilerin bağlantısını kesme onay ister.
- **Bağla**: dinleyicinin hangi yerel adreslere bağlanacağını seçer:
  - `loopback`: yalnızca `127.0.0.1` adresine bağlanır (varsayılan).
  - `tümü`: loopback ve tüm etkin yerel IPv4 arayüzlerine bağlanır.
  - `seçili`: listeden en fazla 16 yerel IPv4 bağdaştırıcısı seçmenizi sağlar (kayıtlı adresler, bağdaştırıcı kullanılamadığında da listelenmeye devam eder).
- **Port**: dinleyici için TCP bağlantı noktası (`1` ile `65535` arası, varsayılan `8877`).
- **Uygula / Vazgeç / Yenile**: bekleyen dinleyici değişikliklerini kaydeder (dinleyici etkinse yeniden başlatır), kaydedilmemiş düzenlemeleri geri alır veya durum, istemci ve bağlantıları yeniler. MCP HTTP'yi etkinleştirmeden önce bekleyen düzenlemeler uygulanmalı veya bunlardan vazgeçilmelidir.
- **MCP adresleri**: kopyalanabilir loopback URL'sini ve loopback dışına bağlandığında kopyalanabilir LAN IPv4 URL'lerini gösterir.
- **Yetkili istemciler**: varsayılan CLI belirtecini ve adlandırılmış istemcileri oluşturma zamanı, son görülme zamanı ve etkin bağlantı sayısıyla listeler.
  - `İstemci yetkilendir`: adlandırılmış bir istemci oluşturur (`1` ile `64` karakter) ve taşıyıcı belirtecini bir kez gösterir.
  - `Yetkiyi kaldır`: seçili istemcinin yetkisini iptal eder ve etkin bağlantılarını keser.
  - `Varsayılanı yenile`: varsayılan CLI taşıyıcı belirtecini değiştirir ve onu kullanan istemcilerin bağlantısını keser.
- **Etkin bağlantılar**: açık HTTP aktarım bağlantılarını uzak uç nokta, yetkilendirme durumu (`yetkili`, `anonim`, `beklemede`, `reddedildi` veya `karma`), istemci adları, zaman damgaları, istek sayıları ve `Bağlantıyı kes` eylemiyle listeler.

## Adlandırılmış kanallar

![Fiddler Classic CLI panelindeki Adlandırılmış kanallar sekmesi](../images/gui-named-pipes-tab.webp)

Yerel IPC için salt okunur tanılama bilgileri:

- **Köprü**: köprü dinleyicisinin durumunu (`Dinliyor`, `Başlatılıyor`, `Yeniden deneniyor`, `Durduruldu` veya `Kullanılamıyor`) ve kopyalanabilir adlandırılmış kanal yolunu gösterir.
- **Daemon**: CLI daemon kanalının yanıt verip vermediğini, kopyalanabilir adlandırılmış kanal yolunu ve daemon işlem kimliğini (`PID`) gösterir.
- **Protokoller**: köprü ve daemon adlandırılmış kanal protokol sürümlerini gösterir.
- **Erişim**: adlandırılmış kanalların yalnızca geçerli Windows kullanıcısıyla sınırlı olduğunu doğrular.
- **Kanalları yenile**: daemon'u başlatmadan veya dinleyici ayarlarını değiştirmeden kanal durumunu denetler.

## Ayarlar

![Fiddler Classic CLI panelindeki Ayarlar sekmesi](../images/gui-settings-tab.webp)

Dili, MCP başlangıç ve kimlik doğrulama varsayılanlarını ve daemon yaşam döngüsünü yapılandırın:

- **Dil**: `Sistem` veya desteklenen 14 dilden birini (`English`, `简体中文`, `繁體中文`, `日本語`, `한국어`, `Deutsch`, `Français`, `Español`, `Português (Brasil)`, `Русский`, `Italiano`, `Polski`, `Türkçe`, `Čeština`) seçer. `Dili uygula`, `Locale` ayarını `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` dosyasına kaydeder ve Fiddler Classic'in kendi arayüz dilini değiştirmeden paneli hemen günceller.
- **MCP ayarları**:
  - `Başlangıç`: Fiddler yüklendiğinde veya daemon başladığında MCP HTTP'nin `etkin`, `devre dışı` veya `son durum` halinde başlamasını seçer.
  - `Kimlik doğrulama`: `Loopback dışı` (varsayılan: her iki uçta da loopback kullanan bağlantılar taşıyıcı belirteç olmadan bağlanır, diğer bağlantılar belirteç gerektirir), `Tümü için zorunlu` (loopback bağlantılarını da doğrular) veya `Doğrulama yok` (erişebilen her istemciye tam MCP erişimi verir) seçeneğini belirler. Kimlik doğrulama modunu değiştirmeden önce MCP HTTP'yi devre dışı bırakın.
  - `Ayarları kaydet` / `Ayarlardan vazgeç`: başlangıç ve kimlik doğrulama değişikliklerini kaydeder veya geri alır.
- **Daemon**:
  - Canlı daemon durumunu, boşta kalma süresini ve etkin işlem sayısını gösterir.
  - `Kapatma`: `asla` (elle durdurulana kadar çalışır durumda kalır) veya `boşta` (etkin CLI işi veya MCP isteği yokken yapılandırılan etkinlik dışı kalma süresinin ardından durur) seçeneğini belirler.
  - `Boşta (dk)`: `boşta` moduyla kullanılan dakika cinsinden etkinlik dışı kalma zaman aşımı (`1` ile `10080` arası, varsayılan `30`).
  - `İlkeyi kaydet` / `İlkeden vazgeç`: kapatma ilkesi değişikliklerini kaydeder veya geri alır.
  - `Daemon'u başlat` / `Daemon'u durdur`: daemon'u başlatır ya da yeniden bağlanır veya onaydan sonra Fiddler'ı açık ve kayıtlı ayarları koruyarak daemon'u ve MCP HTTP'yi durdurur.
- **Sürümler**: Fiddler Classic, köprü uzantısı, aktarım protokolleri, yapılandırılan CLI ana uygulaması ve çalışan daemon için kurulu sürümleri gösterir.
- **Belgeler**: GitHub deposunu ve etkin panel dili için yerelleştirilmiş belgeleri açar.
