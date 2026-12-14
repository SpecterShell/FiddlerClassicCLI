# Fiddler Classic CLI'a katkıda bulunma

[English](../../CONTRIBUTING.md) | [简体中文](../zh-Hans/CONTRIBUTING.md) | [繁體中文](../zh-Hant/CONTRIBUTING.md) | [日本語](../ja/CONTRIBUTING.md) | [한국어](../ko/CONTRIBUTING.md) | [Deutsch](../de/CONTRIBUTING.md) | [Français](../fr/CONTRIBUTING.md) | [Español](../es/CONTRIBUTING.md) | [Português (Brasil)](../pt-BR/CONTRIBUTING.md) | [Русский](../ru/CONTRIBUTING.md) | [Italiano](../it/CONTRIBUTING.md) | [Polski](../pl/CONTRIBUTING.md) | **Türkçe** | [Čeština](../cs/CONTRIBUTING.md)

Katkıda bulunmaya gösterdiğiniz ilgi için teşekkür ederiz. Çekme isteği açmadan önce [AGENTS.md](../../AGENTS.md) içindeki depo mühendislik kurallarını ve [docs/README.md](../README.md) içindeki belge dizinini inceleyin.

## Proje kapsamı

- Yalnızca **Windows x64** ve **Fiddler Classic 5.x / 6.x** sürümlerini hedefler.
- Fiddler Classic'i yakalama motoru olarak tutar; açık `app open` / `app restart` (`-noattach`) komutları dışında Fiddler'ı otomatik başlatmaz, hizmet veya MSI kurmaz ve sertifika oluşturmaz veya güvenilir yapmaz.
- `Fiddler.exe` veya diğer Telerik ikili dosyalarını hiçbir zaman yeniden dağıtmaz.

## Derleme ve test

`global.json` dosyasında sabitlenen .NET SDK'sını ve yerel bir Fiddler Classic derleme başvurusunu kullanın (varsayılan olarak `%LOCALAPPDATA%\Programs\Fiddler\Fiddler.exe` veya `-p:FiddlerInstallDir="C:\path\to\Fiddler"` geçin):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/package.ps1
```

Canlı Fiddler tümleştirme testleri isteğe bağlıdır ve Fiddler durumunu koruyup geri yükler; `FIDDLER_CLASSIC_*_INTEGRATION` ortam değişkenleri için [AGENTS.md](../../AGENTS.md#build-verification-and-hygiene) bölümüne bakın.

## Belgeler, yerelleştirme ve güvenlik

- Genel davranış veya kullanıcıya görünen metinler değiştiğinde, desteklenen 14 dil (`en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) genelinde belgeleri (kök dizindeki İngilizce dosyalar ve `docs/<locale>/`) ve yerelleştirme kataloglarını (`locales/<locale>/`) uyumlu tutun.
- Gizli bilgileri, yerel belirteçleri, yakalanan trafiği, `.saz`/`.farx`/`.har` dışa aktarımlarını veya `artifacts/` çıktılarını asla commit etmeyin.
- Güvenlik sorunlarını [SECURITY.md](./SECURITY.md) dosyasında açıklandığı şekilde gizli olarak bildirin.
