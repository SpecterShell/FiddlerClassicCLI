# Fiddler Classic CLI

[English](../../README.md) | [简体中文](../zh-Hans/README.md) | [繁體中文](../zh-Hant/README.md) | [日本語](../ja/README.md) | [한국어](../ko/README.md) | [Deutsch](../de/README.md) | [Français](../fr/README.md) | [Español](../es/README.md) | [Português (Brasil)](../pt-BR/README.md) | [Русский](../ru/README.md) | [Italiano](../it/README.md) | [Polski](../pl/README.md) | **Türkçe** | [Čeština](../cs/README.md)

Windows üzerinde Fiddler Classic 5.x ve 6.x için komut satırı arayüzü ve MCP sunucusu. Betiklerden veya yapay zeka aracılarından yakalanan trafiği inceleyin, istekleri yeniden oynatın, AutoResponder kurallarını düzenleyin ve kesme noktalarını yönetin.

Progress Telerik ile bağlantılı değildir. Yakalama motoru Fiddler Classic olmaya devam eder.

![Yakalanan bir oturumu listeleyen ve inceleyen Fiddler Classic ve Fiddler Classic CLI](../images/cli-sessions-preview.webp)

## Gereksinimler

- Windows x64
- Fiddler Classic 5.x veya 6.x

## Kurulum

```powershell
irm https://raw.githubusercontent.com/SpecterShell/FiddlerClassicCLI/main/scripts/install.ps1 | iex
```

Bu komut, en son GitHub sürümünden `fiddler-classic-cli.exe` dosyasını indirir, SHA-256 özetini doğrular, `%LOCALAPPDATA%\Programs\FiddlerClassicCLI` dizinine kurar, kullanıcı `PATH` değişkenini günceller, Fiddler uzantısını kurar ve `pnpx`, `pnpm`, `npx` veya `corepack` mevcutsa aracı becerisini kurar (atlamak için `-SkipSkills` kullanın). Çalıştırmadan önce [install.ps1](../../scripts/install.ps1) betiğini inceleyin.

Kurulumdan sonra Fiddler Classic'i yeniden başlatın. İlk açılışta Fiddler iki doğrulanmamış uzantı dosyasını (`FiddlerClassicCLI.Bridge.dll` ve `FiddlerClassicCLI.Protocol.dll`) onaylamanızı isteyebilir. İzin verin, ardından bağlantıyı kontrol edin:

```powershell
# Fiddler kurulumunu, uzantı dosyalarını ve yerel bağlantıyı denetle
fiddler-classic-cli doctor

# Fiddler yakalama durumunu ve mevcut oturum sayılarını göster
fiddler-classic-cli status
```

Çevrimdışı kurulumlar, özel yollar ve `gh attestation verify` ile doğrulama için [kurulum kılavuzuna](./installation.md) bakın.

## Hızlı başlangıç

Trafiği yakalayın ve inceleyin:

```powershell
# Fiddler Classic'i sistem proxy'sine bağlamadan aç
fiddler-classic-cli app open

# Fiddler Classic'i Windows sistem proxy'sine bağla
fiddler-classic-cli capture start

# Belirli bir ana bilgisayarla eşleşen yakalanan oturumları listele
fiddler-classic-cli sessions list --host example.test

# 1 numaralı oturumun üstverilerini ve sıralı üstbilgilerini göster
fiddler-classic-cli sessions show 1

# 1 numaralı oturumun ham yanıt gövdesini diske kaydet
fiddler-classic-cli sessions body 1 --direction response --output response.bin

# Fiddler Classic'i Windows sistem proxy'sinden ayır
fiddler-classic-cli capture stop
```

Başarısız çağrıları filtreleyin ve yeni trafiği izleyin:

```powershell
# Bir ana bilgisayar için en fazla 20 iptal edilen veya HTTP 400+ oturumu listele
fiddler-classic-cli sessions list --host api.example.test --errors-only --limit 20

# Gövdeleri okumadan oturum sayılarını, boyutlarını ve sürelerini özetle
fiddler-classic-cli sessions list --host api.example.test --summary

# Sonraki 5 tamamlanan POST oturumunu JSON Lines olarak akışla yazdır
fiddler-classic-cli sessions watch --host api.example.test --method POST --count 5 --jsonl
```

Oturumları yeniden oynatın, karşılaştırın ve dışa aktarın:

```powershell
# 42 numaralı oturumu koşullu üstbilgiler olmadan yeniden oynat ve tamamlanmasını bekle
fiddler-classic-cli sessions replay 42 --unconditional --wait

# İki oturumun üstverilerini, üstbilgilerini, zamanlamalarını ve gövde özetlerini karşılaştır
fiddler-classic-cli sessions diff 41 42

# 42 numaralı oturumu cURL komutu olarak dışa aktar
fiddler-classic-cli sessions export 42 --format curl --output request.sh

# Eşleşen oturumları HAR 1.2 arşivi olarak dışa aktar
fiddler-classic-cli sessions export --format har --host api.example.test --output trace.har
```

AutoResponder ile bir uç noktayı taklit edin:

```powershell
# Tam bir URL için HTTP 200 döndüren bir kural ekle
fiddler-classic-cli autoresponder rules add "EXACT:https://api.example.test/health" "200" --comment "Local stub"

# Eşleşmeyen isteklerin ağa ulaşmasına izin vererek AutoResponder'ı etkinleştir
fiddler-classic-cli autoresponder configure --enable --permit-fallthrough
```

Canlı bir isteği kesme noktasıyla duraklatın ve değiştirin:

```powershell
# En fazla 60 saniye bekletilen tek seferlik bir istek kesme noktası kur
fiddler-classic-cli breakpoints arm request --host api.example.test --method POST --hold 60

# Eşleşen bir isteğin duraklatılmasını en fazla 30 saniye bekle
fiddler-classic-cli breakpoints wait --timeout 30

# Duraklatılan bp-1 kesme noktasına üstbilgi ekle ve gövdesini değiştir
fiddler-classic-cli breakpoints update bp-1 -H "X-Debug: 1" --body '{"override":true}'

# Duraklatılan bp-1 kesme noktasını sürdür
fiddler-classic-cli breakpoints resume bp-1
```

Daha fazla örnek için [CLI başvurusuna](./cli.md) bakın.

## Komutlar

Yardım yazdırmak için `fiddler-classic-cli` veya herhangi bir alt komutu argümansız çalıştırın. Makine çıktısı için `--json`, tek bir çağrının dilini geçersiz kılmak için `--locale system|en|zh-Hans|zh-Hant|ja|ko|de|fr|es|pt-BR|ru|it|pl|tr|cs` ekleyin.

```text
doctor | status
app detect|open|close|restart
capture start|stop
sessions list|watch|show|body|clear|remove|save|load|replay|export|diff|websocket
request send
autoresponder status|configure|rules
breakpoints status|arms|arm|disarm|list|wait|show|update|resume|abort
bridge install|uninstall
daemon start|status|stop|configure
mcp stdio|http|service|clients|connections
config token|locale
```

Temel davranışlar:

- `sessions list` varsayılan olarak 100 oturum döndürür (en fazla 1.000) ve `--summary` üstbilgileri veya gövdeleri okumadan sayıları, boyutları ve zamanlamaları özetler.
- `sessions show` gövdeleri okumadan üstverileri ve üstbilgileri özgün sırayla yazdırır.
- `sessions body` ve `sessions websocket ... get` ham baytları akışla yazar; `--output -` stdout'a yalnızca yük baytlarını yazar.
- `sessions export` çıktıyı `curl`, `raw-http` veya `har` olarak yazar.
- `app open` Fiddler'ı `-noattach` ile başlatır; `app close` ve `app restart` onaydan sonra normal pencere kapatma ister.
- Yıkıcı komutlar onay gerektirir (etkileşimsiz kullanımda `--yes`).

Bayraklar, filtreler ve çıkış kodları için [CLI başvurusuna](./cli.md) bakın.

## MCP

### Stdio

```json
{
  "mcpServers": {
    "fiddler-classic-cli": {
      "command": "C:\\path\\to\\fiddler-classic-cli.exe",
      "args": ["mcp", "stdio"]
    }
  }
}
```

### HTTP

Ön planda loopback sunucusu çalıştırın (`config token show` ile alınan taşıyıcı belirteç her zaman gerekir):

```powershell
fiddler-classic-cli mcp http
```

Veya kalıcı daemon dinleyicisini kullanın (varsayılan olarak devre dışı ve yalnızca loopback):

```powershell
# Yönetilen MCP HTTP dinleyicisini loopback 8877 portunda yapılandır
fiddler-classic-cli mcp service configure --bind loopback --port 8877

# Yönetilen MCP HTTP dinleyicisini başlat
fiddler-classic-cli mcp service enable

# Adlandırılmış bir istemci kimliği oluştur ve taşıyıcı belirtecini bir kez yazdır
fiddler-classic-cli mcp clients authorize --name "Local agent"
```

### Araçlar

- İnceleme: `get_status`, `start_capture`, `stop_capture`, `list_network_requests`, `summarize_network_requests`, `wait_for_network_request`, `get_network_request`, `get_network_request_body`, `diff_network_requests`, `list_websocket_messages`, `get_websocket_message`
- İşlemler: `clear_network_requests`, `remove_network_requests`, `save_network_archive`, `load_network_archive`, `replay_network_request`, `send_request`
- AutoResponder: `get_autoresponder_status`, `configure_autoresponder`, `list_autoresponder_rules`, `add_autoresponder_rule`, `update_autoresponder_rule`, `move_autoresponder_rule`, `remove_autoresponder_rule`, `clear_autoresponder_rules`, `save_autoresponder_rules`, `load_autoresponder_rules`
- Kesme noktaları: `list_network_breakpoint_arms`, `arm_network_breakpoint`, `disarm_network_breakpoint`, `list_pending_network_breakpoints`, `wait_for_network_breakpoint`, `get_network_breakpoint`, `update_network_breakpoint`, `resume_network_breakpoint`, `abort_network_breakpoint`

Yük araçları 64 KiB parçaları üstverilerden ayrı döndürür.

## Fiddler paneli

Uzantı, kalıcı MCP HTTP dinleyicisini, yetkili istemcileri, etkin bağlantıları, adlandırılmış kanalları, dili ve daemon kapatma ilkesini yönetmek için Fiddler Classic içine bir `Fiddler Classic CLI` sekmesi (`Tools -> Fiddler Classic CLI`) ekler.

![Fiddler Classic CLI panelindeki MCP sekmesi](../images/gui-mcp-tab.webp)

![Fiddler Classic CLI panelindeki Ayarlar sekmesi](../images/gui-settings-tab.webp)

`MCP`, `Adlandırılmış kanallar` ve `Ayarlar` sekmelerindeki tüm denetimler için [Fiddler paneli kılavuzuna](./gui.md) bakın.

## Beceriler

[skills/fiddler-classic-cli](../../skills/fiddler-classic-cli/SKILL.md) konumunda bir Aracı Becerisi bulunur. `PATH` üzerinde `pnpx`, `pnpm`, `npx` veya `corepack` varsa `install.ps1` bunu otomatik kurar (`-SkipSkills` ile atlayın) veya doğrudan kurabilirsiniz:

```powershell
npx skills add SpecterShell/FiddlerClassicCLI --skill fiddler-classic-cli
```

## Güvenlik

Yakalanan trafik hiçbir zaman sansürlenmez veya değiştirilmez; bu nedenle çıktılar parola, çerez ve belirteç içerebilir. Stdout, dışa aktarımlar ve SAZ dosyalarını hassas veri olarak ele alın.

- Yerel IPC ve kayıtlı belirteçler geçerli Windows kullanıcısıyla sınırlıdır.
- Uzak MCP HTTP bağlamaları ve anonim `none` kimlik doğrulaması açık onay gerektirir.
- `capture start|stop` yalnızca Windows sistem proxy'sini değiştirir; asla sertifika kurmaz veya güvenilir yapmaz.

Güvenlik ilkesi için [SECURITY.md](./SECURITY.md), gizlilik ayrıntıları için [PRIVACY.md](./PRIVACY.md) ve katkı kuralları için [CONTRIBUTING.md](./CONTRIBUTING.md) dosyalarına bakın.

## Belgeler

- [Kurulum](./installation.md)
- [Fiddler paneli](./gui.md)
- [CLI başvurusu](./cli.md)
- [Özellik türleri](./feature-types.md)

## Derleme

.NET 10 SDK ve yerel bir Fiddler Classic kurulumu gerektirir (varsayılan yol dışındaysa `-p:FiddlerInstallDir="C:\path\to\Fiddler"` kullanın):

```powershell
dotnet build ./FiddlerClassicCLI.slnx
dotnet test --solution ./FiddlerClassicCLI.slnx
./scripts/build.ps1
./scripts/package.ps1
```

Yerel derlemeyi `./scripts/install-local.ps1` ile kurun.

## Lisans

Telif Hakkı 2026 SpecterShell. [Apache License 2.0](../../LICENSE).
