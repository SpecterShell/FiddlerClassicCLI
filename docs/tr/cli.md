# CLI başvurusu

[English](../en/cli.md) | [简体中文](../zh-Hans/cli.md) | [繁體中文](../zh-Hant/cli.md) | [日本語](../ja/cli.md) | [한국어](../ko/cli.md) | [Deutsch](../de/cli.md) | [Français](../fr/cli.md) | [Español](../es/cli.md) | [Português (Brasil)](../pt-BR/cli.md) | [Русский](../ru/cli.md) | [Italiano](../it/cli.md) | [Polski](../pl/cli.md) | **Türkçe** | [Čeština](../cs/cli.md)

[Genel bakış](./README.md) | [Kurulum](./installation.md) | [Özellik türleri](./feature-types.md)

## Temel bilgiler

Yardım görmek için `fiddler-classic-cli` veya herhangi bir alt komutu argümansız çalıştırın. Kurulu sürüm için `--version` geçin.

Genel seçenekler tüm komutlarda çalışır:

- `--json`: stdout'a yapılandırılmış JSON yazar (hatalar İngilizce JSON olarak kalır).
- `--locale system|en|zh-Hans|zh-Hant|ja|ko|de|fr|es|pt-BR|ru|it|pl|tr|cs`: tek bir komut için insan tarafından okunabilir çıktı dilini geçersiz kılar.

Çıktı akışları:

- stdout yalnızca bildirilen çıktıyı taşır (tablolar, `--json`, `--output -` ile ham baytlar veya `mcp stdio`).
- stderr hataları ve tanılamaları taşır.
- `@` önekli argüman değerleri olduğu gibi kalır (yanıt dosyaları devre dışıdır).
- Yıkıcı komutlar onay gerektirir; betiklerde `--yes` (`-y`) kullanın.
- Yönlendirilmiş stdout ve `NO_COLOR` düz ASCII tablolar üretir; dar terminaller dikey yığınlanmış kayıtlara geçer.

## Dil

Hem CLI hem de Fiddler paneli için `%LOCALAPPDATA%\FiddlerClassicCLI\config.json` içindeki `Locale` alanında saklanan görüntüleme dilini (`system` veya 14 desteklenen dilden biri: `en`, `zh-Hans`, `zh-Hant`, `ja`, `ko`, `de`, `fr`, `es`, `pt-BR`, `ru`, `it`, `pl`, `tr`, `cs`) yapılandırın.

```powershell
# Kaydedilmiş ve etkin görüntüleme dilini göster
fiddler-classic-cli config locale show

# Varsayılan dil olarak Türkçeyi kaydet
fiddler-classic-cli config locale set tr

# Tek bir komut için görüntüleme dilini geçersiz kıl
fiddler-classic-cli status --locale en
```

## Tanılama

Yerel Fiddler Classic kurulumunu, bağlantı sağlığını ve yakalama durumunu inceleyin.

```powershell
# Tüm yerel ortam ve bağlantı denetimlerini çalıştır
fiddler-classic-cli doctor

# Trafik veya belirteç olmadan yalnızca üstveri içeren bir tanılama raporu yaz
fiddler-classic-cli doctor --output report.json

# Canlı yakalama durumunu, proxy bağlantı noktasını ve oturum sayılarını göster
fiddler-classic-cli status
```

## Fiddler uygulaması

Geçerli kullanıcıya ait Fiddler Classic işlemlerini zorla sonlandırmadan veya yerel iletişim kutularını kapatmadan yönetin.

```powershell
# Kurulu Fiddler Classic yürütülebilir dosyalarını ve çalışan işlemleri listele
fiddler-classic-cli app detect [--path C:\path\to\Fiddler.exe]

# Fiddler Classic'i -noattach ile başlat
fiddler-classic-cli app open [--path C:\path\to\Fiddler.exe] [--timeout 30]

# Çalışan bir Fiddler Classic işlemi için normal pencere kapatma iste
fiddler-classic-cli app close [--pid 1234] [--timeout 30] --yes

# Fiddler Classic'i kapat ve -noattach ile yeniden başlat
fiddler-classic-cli app restart [--path C:\path\to\Fiddler.exe] [--pid 1234] [--timeout 30] --yes
```

## Yakalama

Sertifika kurmadan veya güvenilir yapmadan Fiddler Classic üzerinden Windows sistem proxy yakalamasını açıp kapatın.

```powershell
# Fiddler Classic'i Windows sistem proxy'sine bağla
fiddler-classic-cli capture start

# Fiddler Classic'i Windows sistem proxy'sinden ayır
fiddler-classic-cli capture stop
```

## Oturumlar

Yakalanan HTTP(S) oturumlarını ve WebSocket çerçevelerini inceleyin, izleyin, yeniden oynatın, arşivleyin ve yönetin. Yükler asla çözülmez veya sansürlenmez ve `.saz` yolları mutlak olmalıdır.

```powershell
# Yakalanan oturumları listele veya sayıları, boyutları ve süreleri özetle (--summary)
fiddler-classic-cli sessions list [filters] [--limit 100] [--oldest-first] [--summary]

# Zaman aşımı veya sayıya kadar yeni tamamlanan oturumları izle
fiddler-classic-cli sessions watch [filters] [--after-id N] [--count 0] [--timeout 10] [--jsonl]

# Gövdeleri okumadan oturum üstverilerini ve sıralı üstbilgileri göster
fiddler-classic-cli sessions show <session-id>

# Ham istek veya yanıt gövdesini bir dosyaya veya stdout'a (-) yaz
fiddler-classic-cli sessions body <session-id> --direction request|response --output <path|->

# İki oturumun üstverilerini, üstbilgilerini, zamanlamalarını ve gövde özetlerini karşılaştır
fiddler-classic-cli sessions diff <left-id> <right-id>

# Fiddler Classic'teki tüm oturumları temizle
fiddler-classic-cli sessions clear --yes

# Fiddler Classic'ten belirli oturum kimliklerini kaldır
fiddler-classic-cli sessions remove --ids 1 2 --yes

# Tüm veya seçili oturumları bir SAZ arşivine kaydet
fiddler-classic-cli sessions save <absolute-path.saz> [--ids 1 2] [--overwrite --yes]

# Bir SAZ arşivindeki oturumları Fiddler Classic'e yükle
fiddler-classic-cli sessions load <absolute-path.saz>

# Yakalanan bir oturumu Fiddler Classic üzerinden yeniden oynat
fiddler-classic-cli sessions replay <session-id> [--unconditional] [--wait] [--timeout 10]

# Bir tünel oturumu için yakalanan WebSocket çerçevelerini listele
fiddler-classic-cli sessions websocket <session-id> list [--offset 0] [--limit 100]

# Ham bir WebSocket çerçeve yükünü dosyaya veya stdout'a (-) yaz
fiddler-classic-cli sessions websocket <session-id> get <message-id> [--offset 0] --output <path|->
```

Örnekler:

```powershell
# Yavaş ve başarısız API yanıtlarını bul
fiddler-classic-cli sessions list --host api.example.test --errors-only --min-duration-ms 500

# 42 numaralı oturumun üstverilerini ve üstbilgilerini incele
fiddler-classic-cli sessions show 42

# 42 numaralı oturumun ham yanıt gövdesini diske kaydet
fiddler-classic-cli sessions body 42 --direction response --output response.json

# 42 numaralı oturumun ham yanıt baytlarını stdout'a akışla yazdır
fiddler-classic-cli sessions body 42 --direction response --output -

# Sonraki 3 tamamlanan POST isteğini JSON Lines olarak izle
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 3 --timeout 30 --jsonl

# 42 numaralı oturumu koşullu üstbilgiler olmadan yeniden oynat ve tamamlanmasını bekle
fiddler-classic-cli sessions replay 42 --unconditional --wait

# Özgün ve yeniden oynatılan oturumları karşılaştır
fiddler-classic-cli sessions diff 42 43

# Seçili oturumları bir SAZ arşivine kaydet
fiddler-classic-cli sessions save C:\temp\incident.saz --ids 42 43

# 50 numaralı oturumdaki ilk 20 WebSocket çerçevesini listele
fiddler-classic-cli sessions websocket 50 list --limit 20

# 50 numaralı oturumdan 0 numaralı çerçeve yükünü dışa aktar
fiddler-classic-cli sessions websocket 50 get 0 --output frame-0.bin
```

## Filtreler

`sessions list`, `sessions watch` ve HAR `sessions export` tarafından paylaşılan filtre seçenekleri:

| Seçenek | Anlamı |
| --- | --- |
| `--min-id`, `--max-id` | Dahil oturum kimliği sınırları (`list` ve HAR `export`). |
| `--method` | Tam HTTP yöntemi. |
| `--host` | Ana bilgisayar alt dizesi. |
| `--url` | Tam URL alt dizesi. |
| `--status` | Tam HTTP durum kodu. |
| `--content-type` | Yanıt `Content-Type` alt dizesi. |
| `--process` | İstemci işlemi alt dizesi. |
| `--header-name`, `--header-value` | Tam üstbilgi adı / üstbilgi değeri alt dizesi (istek veya yanıt). |
| `--min-duration-ms`, `--max-duration-ms` | Milisaniye cinsinden süre aralığı. |
| `--protocol` | Tam protokol dizesi (örneğin `HTTP/1.1`). |
| `--min-body-bytes`, `--max-body-bytes` | Birleşik istek ve yanıt gövdesi bayt aralığı. |
| `--errors-only`, `--successful-only` | Yalnızca iptal edilen veya HTTP 400+ oturumlar ya da bunları hariç tutma (birlikte kullanılamaz). |
| `--body-contains` | Sınırlı bir gövde önekinde tam UTF-8 alt dizesi. |
| `--body-direction` | Gövde arama tarafı: `request` veya `response` (varsayılan `response`). |
| `--body-search-bytes` | Oturum başına aranan en fazla önek baytı (varsayılan 65.536, en fazla 1.048.576). |

## Dışa aktarma

Yakalanan trafiği üstbilgileri veya gövdeleri sansürlemeden `curl`, `raw-http` veya HAR 1.2 biçiminde dışa aktarın.

```powershell
# Tek bir oturumu cURL komutu veya ham HTTP isteği olarak dışa aktar
fiddler-classic-cli sessions export <session-id> --format curl|raw-http --output <path|-> [--overwrite --yes]

# Filtrelenmiş oturumları HAR 1.2 dosyası olarak dışa aktar
fiddler-classic-cli sessions export --format har [filters] [--limit 100] --output <path|-> [--overwrite --yes]
```

Örnekler:

```powershell
# 42 numaralı oturum için bir cURL komutunu stdout'a yazdır
fiddler-classic-cli sessions export 42 --format curl --output -

# 42 numaralı oturumun yakalanan tam ağ isteğini kaydet
fiddler-classic-cli sessions export 42 --format raw-http --output request.http

# Eşleşen en fazla 50 oturumu HAR 1.2 dosyasına dışa aktar
fiddler-classic-cli sessions export --format har --host api.example.test --limit 50 --output trace.har

# Dahil kimlik sınırlarını kullanarak tek bir oturumu HAR 1.2 olarak dışa aktar
fiddler-classic-cli sessions export --format har --min-id 42 --max-id 42 --output single.har
```

## İstekler

Fiddler Classic üzerinden `http://` veya `https://` istekleri gönderin (`--body` ve `--body-file` birlikte kullanılamaz, en fazla 4 MiB).

```powershell
fiddler-classic-cli request send <url> [--method GET] [-H "Name: Value"] [--body "..."] [--body-file path] [--wait] [--timeout 10]
```

Örnekler:

```powershell
# Bir GET isteği gönder ve yakalanan oturumu bekle
fiddler-classic-cli request send https://api.example.test/health --wait

# Satır içi gövdeyle bir JSON POST isteği gönder
fiddler-classic-cli request send https://api.example.test/items --method POST -H "Content-Type: application/json" --body '{"name":"demo"}' --wait

# PUT ile ikili bir dosya yükle
fiddler-classic-cli request send https://api.example.test/upload --method PUT -H "Content-Type: application/octet-stream" --body-file .\payload.bin --wait
```

## AutoResponder

Fiddler Classic AutoResponder anahtarlarını ve sıralı kurallarını yönetin (en fazla 5.000 kural, doğrudan Fiddler tarafından değerlendirilir).

```powershell
# AutoResponder anahtarlarını ve kural sayısını göster
fiddler-classic-cli autoresponder status

# AutoResponder genel anahtarlarını güncelle
fiddler-classic-cli autoresponder configure [--enable|--disable] [--permit-fallthrough|--block-unmatched] [--accept-connects|--reject-connects] [--use-latency|--ignore-latency]

# Kuralları değerlendirme sırasına göre listele
fiddler-classic-cli autoresponder rules list

# Bir eşleşme/eylem kuralı ekle
fiddler-classic-cli autoresponder rules add <match> <action> [--disabled] [--comment "..."] [--disable-on-match] [--latency-ms 0]

# Mevcut bir kuraldaki alanları güncelle
fiddler-classic-cli autoresponder rules update <rule-id> [--match ...] [--action ...] [--enable|--disable] [--comment ...|--clear-comment] [--disable-on-match|--keep-enabled] [--latency-ms N]

# Bir kuralı sıfır tabanlı bir dizine taşı
fiddler-classic-cli autoresponder rules move <rule-id> <index>

# Tek bir kuralı kaldır
fiddler-classic-cli autoresponder rules remove <rule-id> --yes

# Tüm AutoResponder kurallarını temizle
fiddler-classic-cli autoresponder rules clear --yes

# Tüm kuralları bir FARX dosyasına kaydet
fiddler-classic-cli autoresponder rules save <absolute-path.farx> [--overwrite --yes]

# Bir FARX dosyasından kuralları yükle veya değiştir
fiddler-classic-cli autoresponder rules load <absolute-path.farx> [--replace --yes]
```

Örnekler:

```powershell
# 150 ms gecikmeli yerel dosya yanıt kuralı ekle
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/feature-flags" "C:\temp\flags.json" --comment "Local flags" --latency-ms 150

# Eşleşmeyene izin ve kural başına gecikmeyle AutoResponder'ı etkinleştir
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough --use-latency

# Etkin kuralları ve kimliklerini incele
fiddler-classic-cli autoresponder rules list

# Tüm AutoResponder kurallarını bir FARX dosyasına yedekle
fiddler-classic-cli autoresponder rules save C:\temp\rules.farx
```

## Kesme noktaları

Fiddler Classic'te canlı trafiği duraklatın, düzenleyin, sürdürün veya iptal edin (varsayılan olarak tek seferlik, varsayılan 30 sn / en fazla 300 sn bekletme, en fazla 128 kural ve 128 bekleyen duraklatma).

```powershell
# Etkin kuralları ve şu anda duraklatılmış oturumları göster
fiddler-classic-cli breakpoints status

# Etkin kesme noktası kurallarını listele
fiddler-classic-cli breakpoints arms

# Bir istek veya yanıt kesme noktası kur
fiddler-classic-cli breakpoints arm request|response [--method ...] [--host ...] [--url ...] [--status N] [--content-type ...] [--process ...] [--header-name ...] [--header-value ...] [--persistent] [--hold 30]

# Zaten duraklatılmış oturumları sürdürmeden etkin bir kuralı kaldır
fiddler-classic-cli breakpoints disarm <arm-id>

# Şu anda duraklatılmış kesme noktalarını listele
fiddler-classic-cli breakpoints list [--stage request|response] [--session-id N]

# Bir sıra imlecinden sonra yeni duraklatılan bir kesme noktasını bekle
fiddler-classic-cli breakpoints wait [--after-sequence 0] [--timeout 10] [--stage request|response] [--session-id N]

# Duraklatılan bir kesme noktasının üstverilerini ve üstbilgilerini göster
fiddler-classic-cli breakpoints show <breakpoint-id>

# Sürdürmeden önce duraklatılan bir isteği veya yanıtı değiştir
fiddler-classic-cli breakpoints update <breakpoint-id> [--method ...] [--url ...] [--status N] [--reason ...] [-H "Name: Value"] [--remove-header Name] [--body "..."] [--body-file path]

# Duraklatılan bir oturumu sürdür
fiddler-classic-cli breakpoints resume <breakpoint-id>

# Duraklatılan bir oturumu iptal et
fiddler-classic-cli breakpoints abort <breakpoint-id> --yes
```

Örnekler:

```powershell
# POST çağrıları için tek seferlik bir istek kesme noktası kur
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Eşleşen bir isteğin duraklatılmasını en fazla 30 saniye bekle
fiddler-classic-cli breakpoints wait --timeout 30

# Duraklatılan isteği incele
fiddler-classic-cli breakpoints show bp-1

# Üstbilgi ekle ve If-None-Match üstbilgisini kaldır
fiddler-classic-cli breakpoints update bp-1 -H "X-Test: true" --remove-header If-None-Match

# Değiştirilen isteği sürdür
fiddler-classic-cli breakpoints resume bp-1

# HTTP 500 üzerinde bir yanıt kesme noktası kur
fiddler-classic-cli breakpoints arm response --host api.example.test --status 500 --hold 60

# 500 yanıtının duraklatılmasını bekle
fiddler-classic-cli breakpoints wait --timeout 30

# Durum kodunu ve yanıt gövdesini değiştir
fiddler-classic-cli breakpoints update bp-2 --status 200 --reason OK --body '{"recovered":true}'

# Değiştirilen yanıtı sürdür
fiddler-classic-cli breakpoints resume bp-2
```

## Daemon

İstekleri aktaran ve yönetilen HTTP'yi barındıran arka plan daemon'unu denetleyin (otomatik kapatma varsayılan olarak `never`; `idle` için `1` ile `10080` dakika arası değer verilir).

```powershell
# Çalışmıyorsa arka plan daemon'unu başlat
fiddler-classic-cli daemon start

# Daemon işlem, kanal ve kapatma ilkesi durumunu göster
fiddler-classic-cli daemon status

# Arka plan daemon'unu ve MCP HTTP dinleyicisini durdur
fiddler-classic-cli daemon stop

# Otomatik boşta kapatma ilkesini yapılandır
fiddler-classic-cli daemon configure [--shutdown never|idle] [--idle-minutes 30]
```

## MCP

Stdio veya loopback HTTP üzerinden ön plan MCP sunucuları çalıştırın (gövde ve WebSocket araçları çağrı başına en fazla 64 KiB döndürür).

Ön plan stdio sunucusu:

```powershell
fiddler-classic-cli mcp stdio
```

Ön plan loopback HTTP sunucusu ve belirteç yönetimi:

```powershell
# Ön plan loopback HTTP MCP sunucusunu başlat
fiddler-classic-cli mcp http [--port 8877]

# Varsayılan HTTP taşıyıcı belirtecini yazdır
fiddler-classic-cli config token show

# Yeni bir varsayılan HTTP taşıyıcı belirteci oluştur ve sakla
fiddler-classic-cli config token rotate
```

MCP araç grupları (toplam 36 araç):

- İnceleme: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- İşlemler: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Kesme noktaları: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

## Yönetilen HTTP

Daemon tarafından yönetilen MCP HTTP dinleyicisini, istemcilerini ve bağlantılarını yönetin (varsayılan olarak devre dışı ve yalnızca loopback, `--authentication non-loopback`, tarayıcı `Origin` üstbilgilerini her zaman reddeder).

```powershell
# Kaydedilmiş ve canlı yönetilen HTTP dinleyici durumunu göster
fiddler-classic-cli mcp service status

# Bağlama modunu, adresleri, portu, başlangıç ilkesini ve kimlik doğrulamayı yapılandır
fiddler-classic-cli mcp service configure [--bind loopback|all|selected] [--address IPv4...] [--port 8877] [--startup last-state|enabled|disabled] [--authentication required|non-loopback|none] [--yes]

# Yönetilen HTTP dinleyicisini etkinleştir ve başlat
fiddler-classic-cli mcp service enable [--yes]

# Yönetilen HTTP dinleyicisini devre dışı bırak ve durdur
fiddler-classic-cli mcp service disable [--yes]

# Yetkili adlandırılmış istemcileri belirteçleri yazdırmadan listele
fiddler-classic-cli mcp clients list

# Adlandırılmış bir istemciyi yetkilendir ve taşıyıcı belirtecini bir kez yazdır
fiddler-classic-cli mcp clients authorize --name "Local agent"

# Adlandırılmış bir istemcinin yetkisini iptal et ve etkin bağlantılarını kes
fiddler-classic-cli mcp clients deauthorize <client-id> --yes

# Etkin yönetilen HTTP bağlantılarını listele
fiddler-classic-cli mcp connections list

# Etkin bir yönetilen HTTP bağlantısını kes
fiddler-classic-cli mcp connections disconnect <connection-id> --yes
```

Örnek:

```powershell
# Loopback üzerinde bile taşıyıcı belirteç iste ve otomatik başlat
fiddler-classic-cli mcp service configure --bind loopback --port 8877 --authentication required --startup enabled

# Yönetilen HTTP dinleyicisini başlat
fiddler-classic-cli mcp service enable

# Otomasyon için adlandırılmış bir istemciyi yetkilendir
fiddler-classic-cli mcp clients authorize --name "CI runner"
```

## Betik örnekleri

Oturum incelemesini ve kesme noktalarını otomatikleştirmek için `--json` çıktısını PowerShell ardışık düzenleriyle birleştirin.

En son başarısız oturumu inceleyin:

```powershell
# En yeni hatalı oturumu JSON olarak al
$page = fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 1 --json | ConvertFrom-Json
if ($page.sessions.Count -gt 0) {
    $id = $page.sessions[0].id
    # Başarısız oturumun üstbilgilerini ve üstverilerini yazdır
    fiddler-classic-cli sessions show $id
    # Analiz için ham yanıt gövdesini kaydet
    fiddler-classic-cli sessions body $id --direction response --output "error-$id.bin"
}
```

Duraklatılan bir isteği dinamik olarak yeniden yazın:

```powershell
# Tek seferlik bir istek kesme noktası kur
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60 | Out-Null

# Sonraki duraklatılan isteği bekle ve kesme noktası kimliğini ayrıştır
$bp = fiddler-classic-cli breakpoints wait --timeout 30 --json | ConvertFrom-Json
if ($bp.matched) {
    $id = $bp.breakpoint.breakpointId
    # Duraklatılan isteğe izleme üstbilgisi ekle
    fiddler-classic-cli breakpoints update $id -H "X-Trace: script"
    # Değiştirilen isteği sürdür
    fiddler-classic-cli breakpoints resume $id
}
```

## Çıkış kodları

Tüm komutlar tarafından döndürülen işlem çıkış kodları:

| Kod | Anlamı |
| --- | --- |
| `0` | Başarılı veya yardım çıktısı. |
| `1` | Beklenmeyen dahili hata. |
| `2` | Geçersiz argümanlar, geçersiz istek veya protokol uyuşmazlığı. |
| `3` | Fiddler Classic kurulu değil. |
| `4` | Fiddler Classic, köprü veya daemon kullanılamıyor. |
| `5` | İşlem reddedildi, öğe bulunamadı, çakışma veya eksik onay. |
| `6` | İşlem zaman aşımına uğradı. |
