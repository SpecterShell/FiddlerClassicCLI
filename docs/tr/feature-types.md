# Özellik türleri

[English](../en/feature-types.md) | [简体中文](../zh-Hans/feature-types.md) | [繁體中文](../zh-Hant/feature-types.md) | [日本語](../ja/feature-types.md) | [한국어](../ko/feature-types.md) | [Deutsch](../de/feature-types.md) | [Français](../fr/feature-types.md) | [Español](../es/feature-types.md) | [Português (Brasil)](../pt-BR/feature-types.md) | [Русский](../ru/feature-types.md) | [Italiano](../it/feature-types.md) | [Polski](../pl/feature-types.md) | **Türkçe** | [Čeština](../cs/feature-types.md)

[Genel bakış](./README.md) | [Kurulum](./installation.md) | [CLI başvurusu](./cli.md)

Fiddler Classic CLI'daki her genel özellik, davranışının ne kadarının doğrudan Fiddler Classic'ten ne kadarının ana uygulama kodundan geldiğine göre sınıflandırılır.

## Türler

| Tür | Anlamı |
| --- | --- |
| `Native` | Doğrudan Fiddler Classic'i çağırır; eşleştirme, kurallar, yeniden oynatma, arşivleme veya proxy davranışını Fiddler'a bırakır. |
| `Native adapter` | Temel motoru değiştirmeden bir Fiddler Classic özelliğini kararlı kimlikler, parçalı okumalar, zaman aşımları veya yapılandırılmış çıktıyla sarar. |
| `Custom` | Fiddler Classic tarafından yakalanan ham veriler üzerinde salt okunur analiz veya dışa aktarma biçimlendirmesi uygular. |
| `Hybrid` | Yerel bir Fiddler kancasını veya eylemini ana uygulama tarafındaki orkestrasyon, filtreleme veya sınırlı beklemeyle birleştirir. |
| `Host` | Fiddler Classic dışında çalışır (CLI, daemon, MCP sunucuları, kurulum, yapılandırma veya işlem denetimi). |

## Matris

| Alan | Tür | Notlar |
| --- | --- | --- |
| Proxy yakalama (`capture start`, `capture stop`) | `Native` | Fiddler Classic sistem proxy bağlantısını doğrudan açıp kapatır. |
| SAZ arşivleri (`sessions save`, `sessions load`) | `Native` | Fiddler Classic'in SAZ okuma/yazma desteğini kullanır. |
| İstek yeniden oynatma ve gönderme (`sessions replay`, `request send`) | `Native` | İstekleri Fiddler Classic üzerinden kuyruğa alır; `--wait` sınırlı bekleme ekler (`Hybrid`). |
| AutoResponder kuralları ve `.farx` dosyaları | `Native adapter` | Kararlı kural kimlikleri sunarken kural değerlendirmesini ve `.farx` G/Ç işlemlerini Fiddler Classic'e devreder. |
| Kesme noktaları (`breakpoints *`) | `Hybrid` | Sınırlı bekletme zaman aşımları, kural filtreleri ve uzaktan değiştirmeyle Fiddler Classic istek/yanıt kancalarını kullanır. |
| Oturum listeleme, ayrıntılar, ham gövdeler, WebSocket'ler | `Native adapter` | Sınırlı sayfalar ve parçalı ham bayt okumalarıyla Fiddler oturum durumunun anlık görüntüsünü alır. |
| Oturum izleme (`sessions watch`, `wait_for_network_request`) | `Hybrid` | Filtre eşleştirme ve zaman aşımlarıyla Fiddler oturum tamamlanma olaylarını bekler. |
| Oturum özeti, fark ve dışa aktarımlar (`curl`, `raw-http`, `har`) | `Custom` | Değiştirilmemiş yakalanan kanıtlardan özetler, farklar ve dışa aktarım dosyaları hesaplar. |
| Fiddler uygulama denetimi (`app detect`, `open`, `close`, `restart`) | `Host` | Geçerli kullanıcıya ait Fiddler işlemlerini inceler, `-noattach` ile başlatır ve nazikçe kapatır. |
| Köprü kurulumu, daemon, MCP stdio/HTTP, config, `doctor` | `Host` | Yerel uzantı dosyalarını, daemon yaşam döngüsünü, MCP aktarımlarını, belirteçleri, dili ve tanılamaları yönetir. |
| Fiddler paneli (`MCP`, `Adlandırılmış kanallar`, `Ayarlar`) | `Hybrid` | Fiddler Classic içinde barındırılır ve durum ile ayarlar için yerel daemon ile konuşur. |

## Canlı testler

Varsayılan `dotnet test`, Fiddler Classic'i başlatmadan veya değiştirmeden çalışır. Canlı Fiddler tümleştirme testleri ortam değişkenleriyle isteğe bağlı etkinleştirilir ve çalıştıktan sonra özgün durumu geri yükler:

| Ortam değişkeni | Kapsam |
| --- | --- |
| `FIDDLER_CLASSIC_INTEGRATION=1` | Çalışan bir Fiddler Classic örneğine karşı salt okunur denetimler. |
| `FIDDLER_CLASSIC_AUTOMATION_INTEGRATION=1` | Canlı yeniden oynatma, gönderme, AutoResponder ve kesme noktası testleri. |
| `FIDDLER_CLASSIC_DESTRUCTIVE_INTEGRATION=1` | Canlı oturum temizleme ve kaldırma testleri. |
| `FIDDLER_CLASSIC_PROXY_INTEGRATION=1` | Canlı sistem proxy değiştirme testleri. |
| `FIDDLER_CLASSIC_PIPE_NAME` | Yalıtılmış test için isteğe bağlı kanal adı geçersiz kılması. |
