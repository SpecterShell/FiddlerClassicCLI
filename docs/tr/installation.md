# Kurulum

[English](../en/installation.md) | [简体中文](../zh-Hans/installation.md) | [繁體中文](../zh-Hant/installation.md) | [日本語](../ja/installation.md) | [한국어](../ko/installation.md) | [Deutsch](../de/installation.md) | [Français](../fr/installation.md) | [Español](../es/installation.md) | [Português (Brasil)](../pt-BR/installation.md) | [Русский](../ru/installation.md) | [Italiano](../it/installation.md) | [Polski](../pl/installation.md) | **Türkçe** | [Čeština](../cs/installation.md)

[Genel bakış](./README.md) | [Fiddler paneli](./gui.md) | [CLI başvurusu](./cli.md) | [Özellik türleri](./feature-types.md)

## Gereksinimler

- Windows x64
- Fiddler Classic 5.x veya 6.x
- Windows PowerShell 5.1 veya PowerShell 7+ (kurulum betiği için)

## Kurulum

[install.ps1](../../scripts/install.ps1) betiğini indirin ve çalıştırın:

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Çalıştırmadan önce betiği incelemek için:

```powershell
Invoke-WebRequest https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 -OutFile install.ps1
Get-Content .\install.ps1
.\install.ps1
```

Kurulum betiği şu adımları uygular:

1. En son GitHub sürümünden `fiddler-classic-cli.exe` dosyasını indirir ve SHA-256 özetini doğrular.
2. Dosyayı `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` dizinine yerleştirir.
3. Bu dizini kullanıcı `PATH` değişkeninize ekler.
4. İki Fiddler uzantı derlemesini (`FiddlerClassicCLI.Bridge.dll` ve `FiddlerClassicCLI.Protocol.dll`) `%USERPROFILE%\Documents\Fiddler2\Scripts` dizinine kopyalar.
5. `PATH` üzerindeki ilk uygun çalıştırıcıyla (`pnpx`, `pnpm`, `npx` veya `corepack`) `fiddler-classic-cli` aracı becerisini kurar. Hiçbiri kurulu değilse bu adımı bir notla atlar. Etkileşimli terminalde `skills` CLI'ını etkileşimli çalıştırır; `-Json` veya yönlendirilmiş G/Ç ile `--global --yes` geçirir.

Fiddler Classic'i başlatmaz, Windows hizmetleri kurmaz ve sertifikalara dokunmaz.

Kurulumdan sonra Fiddler Classic'i yeniden başlatın. İlk açılışta Fiddler iki doğrulanmamış uzantı dosyasını (`FiddlerClassicCLI.Bridge.dll` ve `FiddlerClassicCLI.Protocol.dll`) onaylamanızı isteyebilir. Onaylayın, ardından kurulumu doğrulayın:

```powershell
# Fiddler kurulumunu, köprüyü ve bağlantıyı denetle
fiddler-classic-cli doctor

# Canlı yakalama durumunu ve oturum sayılarını göster
fiddler-classic-cli status
```

## Seçenekler

Belirli bir sürüm, dizin veya betiklenebilir çıktı gerektiğinde `install.ps1` betiğine parametre geçin:

| Parametre | Varsayılan | Açıklama |
| --- | --- | --- |
| `-Version` | `latest` | İndirilecek sürüm etiketi (örneğin `v0.1.0`). |
| `-InstallDirectory` | `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` | Hedef kurulum dizini. |
| `-PackagePath` | yok | Yerel `fiddler-classic-cli.exe`, yayım dizini veya yanında `SHA256SUMS` bulunan sürüm ZIP dosyası. |
| `-Repository` | `SpecterShell/FiddlerClassicCLI` | İndirme yapılacak GitHub `owner/name` deposu. |
| `-NoPathUpdate` | kapalı | Kullanıcı ve oturum `PATH` güncellemesini atlar. |
| `-SkipBridge` | kapalı | Fiddler uzantısını dağıtmadan yalnızca CLI'ı kurar. |
| `-SkipSkills` | kapalı | `pnpx`, `pnpm`, `npx` veya `corepack` ile aracı becerisi kurulumunu atlar. |
| `-Json` | kapalı | Stdout'a tek bir JSON çıktısı yazar. |
| `-Locale` | `system` | Kurulum çalıştırması için çıktı dili (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`). |

## Doğrulama

İndirilen yürütülebilir dosyayı GitHub CLI ile GitHub derleme kaynağı doğrulamalarına karşı kontrol edin:

```powershell
gh attestation verify fiddler-classic-cli.exe --owner SpecterShell
```

Her sürüm çevrimdışı sağlama toplamı denetimleri için bir `SHA256SUMS` dosyası da içerir.

## Çevrimdışı kurulum

Sürüm ZIP dosyasını ve eşleşen `SHA256SUMS` dosyasını aynı dizine koyun, ardından ZIP dosyasını `-PackagePath` parametresine verin:

```powershell
.\scripts\install.ps1 -PackagePath .\fiddler-classic-cli-win-x64.zip
```

`-PackagePath` ile doğrudan güvenilir bir `fiddler-classic-cli.exe` dosyasını veya yerel derleme dizinini de gösterebilirsiniz.

## Güncelleme

Yürütülebilir dosyayı değiştirmek ve Fiddler uzantısını yenilemek için `install.ps1` betiğini yeniden çalıştırın. Fiddler Classic çalışıyorsa daemon'u durdurun (`fiddler-classic-cli daemon stop`) ve güncelleme sonrasında yeni uzantı dosyalarını yüklemesi için Fiddler'ı yeniden başlatın.

## Kaldırma

1. Çalışıyorsa arka plan daemon'unu durdurun:

   ```powershell
   fiddler-classic-cli daemon stop
   ```

2. Fiddler uzantısını kaldırın:

   ```powershell
   fiddler-classic-cli bridge uninstall --yes
   ```

3. Uzantının artık yüklenmemesi için Fiddler Classic'i yeniden başlatın.
4. `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` dizinini silin ve kullanıcı `PATH` değişkeninizden kaldırın.
5. Kayıtlı yapılandırmayı, belirteçleri ve dil tercihini de kaldırmak istiyorsanız `%LOCALAPPDATA%\FiddlerClassicCLI` dizinini silin.

## Fiddler paneli

Yüklendikten sonra uzantı, Fiddler Classic içine üç alt sekmeli bir `Fiddler Classic CLI` sekmesi ekler:

- `MCP`: kalıcı MCP HTTP dinleyicisini yapılandırır ve açıp kapatır, yetkili istemcileri yönetir ve etkin bağlantıları inceler veya keser.
- `Adlandırılmış kanallar`: köprü ve daemon kanal durumunu inceler.
- `Ayarlar`: dili değiştirir (`system`, `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`), MCP başlangıç/kimlik doğrulama ayarlarını ve daemon kapatma ilkesini yapılandırır, kurulu sürümleri gösterir ve belgeleri açar.

Ekran görüntüleri ve ayrıntılı denetim açıklamaları için [Fiddler paneli kılavuzuna](gui.md) bakın.

## Derleme

Kaynaktan derlemek için .NET 10 SDK ve yerel bir Fiddler Classic kurulumu gerekir. Fiddler varsayılan yol dışındaysa `-p:FiddlerInstallDir="C:\path\to\Fiddler"` geçin.

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Yerel yayım çıktısını geçerli kullanıcı için kurun:

```powershell
./scripts/install-local.ps1
```
