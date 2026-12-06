# NewWRLDPI

**Türkçe** · Windows için açık kaynaklı, sade bir **DPI (Derin Paket İnceleme) engel aşma aracı.**

İnternet servis sağlayıcılarının (Turkcell/Superonline, Türk Telekom/TTNET, Vodafone, Turknet)
**SNI/Host tabanlı** engellemelerini, giden TLS/HTTP istek paketlerini birden fazla geçerli TCP
segmentine **bölerek** aşmayı hedefler. Böylece "paketin tek başına içinde sunucu adını arayan"
basit DPI eşleştiricileri engellenen alan adını göremez ve bağlantı kurulabilir.

> Amaç; Discord, Roblox gibi **meşru servislere erişimdeki sansürü aşmaktır.** Bu araç trafiği
> şifrelemez, kimliğinizi gizlemez ve bir VPN/proxy değildir; yalnızca TCP akış sınırlarını
> yeniden çizer. GoodbyeDPI, zapret gibi araçlarla aynı sınıfta, **zararsız** bir tekniktir.

---

## Özellikler

- **Grafik arayüz (GUI)** — sağlayıcı seç, başlat/durdur, canlı günlük.
- **Üç çalışma modu:**
  1. **Arayüz (varsayılan):** `NewWRLDPI.exe`
  2. **Arka planda tek sefer (penceresiz):** `NewWRLDPI.exe --background`
  3. **Windows servisi (açılışta otomatik):** `--install-service` / `--uninstall-service`
     — Servis SYSTEM yetkisiyle çalıştığı için kurulumda `NewWRLDPI.exe`, `WinDivert.dll`,
     `WinDivert64.sys` ve `config.ini` yalnızca yöneticilerin yazabildiği
     `C:\Program Files\NewWRLDPI` klasörüne kopyalanır ve servis oradan çalışır.
     Kaldırırken bu klasör de silinir.
- **Tek örnek kilidi** — Motor aynı anda yalnızca bir yerde (arayüz, arka plan ya da servis)
  çalışır; ikincisi başlatılmak istenirse uyarı verilir. (Servis kurulurken veya "Arka planda
  çalıştır" denince penceredeki motor kendiliğinden durdurulur.)
- **Hazır ISP profilleri:** Genel, Turkcell, Türk Telekom, Vodafone, Turknet.
- **SNI farkında bölme** — TLS ClientHello içindeki sunucu adının tam üzerinden böler;
  bulunamazsa sabit pozisyonlara (örn. `1`) düşer.
- **Sahte paket desync (TTL)** — İnatçı DPI'lar (TTNET/Türk Telekom gibi) segmentleri birleştirip
  yine de SNI'yı görebilir. Bu teknikte, gerçek ClientHello'dan **önce** aynı TCP sıra numarasıyla
  ama **SNI'si değiştirilmiş, düşük TTL'li** sahte bir ClientHello gönderilir. Sahte paket yoldaki
  DPI'a ulaşır ama düşük TTL yüzünden sunucuya varmaz; DPI akışı yanlış SNI ile işaretler ve
  ardından gelen gerçek paketi engellemez. (GoodbyeDPI'ın `--set-ttl` tekniğinin eşdeğeri.)
- **TTL'siz sahte paket yöntemleri** — Sabit TTL her hatta güvenli değildir: sunucu yakınsa sahte
  paket sunucuya **ulaşır** ve bağlantıyı bozar (tarayıcı açılır ama uygulama açılmaz). Bunun için
  iki alternatif vardır; ikisinde de sahte paketi sunucu kendisi atar, mesafe önemli değildir:
  **hatalı SEQ** (geçmiş sıra numarası) ve **hatalı sağlama toplamı** (GoodbyeDPI `--wrong-seq` /
  `--wrong-chksum`). **Vodafone profili** bunları varsayılan kullanır.
  Ek olarak **MD5 imzalı** (TCP MD5 seçeneği) ve **ACK'siz** sahte paket yöntemleri de vardır.
- **Ters sıralı bölme** — Parçalar sondan başa gönderilir; sunucu yine doğru birleştirir.
- **Bölme yeri seçimi** — SNI'nin başı, sabit pozisyon ya da "1. bayt + alan adının ortası".
- **Otomatik bul (strateji taraması)** — Hangi yöntemin işe yaradığı sağlayıcıya ve hatta göre
  değişir. Bu düğme 20 yöntemi **sırayla dener** (her biri için motoru o ayarla başlatıp Discord ve
  Roblox'a gerçek TLS el sıkışması yapar), sonucu tablo olarak yazar, çalışan ilk yöntemi ayarlara
  uygular ve tabloyu exe yanına `tarama-sonucu.txt` olarak kaydeder.
- **Bağlantı testi** — Discord/Roblox adreslerine gerçek TLS el sıkışması dener ve çalışan motorun
  (pencere, servis ya da arka plan) o hatta işe yarayıp yaramadığını uygulamayı açmadan gösterir.
- **QUIC engelleme (UDP 443)** — Discord, Roblox gibi **uygulamalar** önce QUIC dener; QUIC'te
  SNI engeli varsa bağlanamazlar. UDP 443 düşürülünce uygulama TCP+TLS'e geri döner ve bölme
  tekniği devreye girer. (Sesli sohbet farklı UDP portlarını kullandığı için etkilenmez.)
- **Opsiyonel DNS değiştirme** — DNS zehirlemesi tabanlı engeller için (1.1.1.1 / 8.8.8.8 / 9.9.9.9),
  tamamen geri alınabilir.
- **Bağımlılık yok** — Windows ile gelen .NET Framework 4.x ile derlenir; harici paket gerekmez.

---

## ⚠️ Önce DNS (çoğu engelin asıl sebebi)

Türkiye'de Discord/Roblox engelinin **büyük kısmı DNS kaçırmasıdır:** ISP, `discord.com`
gibi alan adlarını sahte bir IP'ye (ör. `195.175.254.2`) yönlendirir ve düz DNS (port 53)
sorgularını da keser. Bu yüzden sadece paket bölme yetmez — **DNS'i şifreli (DoH) yapmak gerekir.**

Tek komutla (yönetici gerekmez, kendisi sorar):
```powershell
powershell -ExecutionPolicy Bypass -File dns-doh.ps1
```
Bu, Windows 11'in yerleşik DoH desteğini açar; DNS artık Cloudflare/Google'a **şifreli** gider,
ISP göremez. Geri almak için `dns-doh.ps1 -Reset`. (GUI'deki "DNS değiştir" seçeneği de artık
DoH kullanır.) Ardından uygulamaları tepsiden tamamen kapatıp yeniden açın.

## Nasıl çalışır?

1. [WinDivert](https://github.com/basil00/WinDivert) ile yalnızca şu paketler yakalanır:
   `outbound and ip and tcp and tcp.PayloadLength > 0 and (tcp.DstPort == 80 or tcp.DstPort == 443)`.
   Burada `ip` yalnızca IPv4 demektir; IPv6 bağlantılar ancak `config.ini`'de `ipv6=1` ile
   işlenir (filtre `(ip or ipv6)` olur, bkz. aşağıdaki tablo).
2. Paket TLS ClientHello / HTTP isteği ise, yük içinde bir veya birkaç pozisyonda **bölünür.**
3. Her parça; IP toplam uzunluğu ve TCP sıra numarası düzeltilip, sağlama toplamları
   WinDivert yardımcısıyla yeniden hesaplanarak **ayrı birer geçerli TCP segmenti** olarak gönderilir.
4. Sunucu bunları standart TCP ile sorunsuz birleştirir; arada duran DPI ise ilk segmentte
   tam alan adını göremediği için eşleşmeyi kaçırır.

> Gerçek istek değiştirilmez — yalnızca segment sınırları değişir. Sahte paket desync açıksa,
> ek olarak sunucuya ulaşmayan/sunucunun attığı bir aldatmaca paketi gönderilir.

---

## Derleme (.NET SDK gerekmez)

```powershell
powershell -ExecutionPolicy Bypass -File build.ps1
```

Çıktı: `build\NewWRLDPI.exe` + `WinDivert.dll` + `WinDivert64.sys`.
Betik, Windows'ta hazır bulunan C# derleyicisini
(`%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe`) kullanır.

### Testler

```powershell
powershell -ExecutionPolicy Bypass -File test.ps1
```

`tests\` klasöründeki birim testleri (paket ayrıştırma, SNI bulma, segment bölme, sahte
ClientHello, filtre metni ve ISP profilleri) harici bir test çerçevesi olmadan aynı `csc.exe` ile
`build\tests\NewWRLDPI.Tests.exe` olarak derlenip çalıştırılır. Yönetici hakkı gerekmez;
sürücü yüklenmez (yalnızca `WinDivert.dll` içindeki sağlama toplamı yardımcısı kullanılır).
GitHub Actions derlemesi de her gönderimde bu testleri çalıştırır.

## Çalıştırma

`build` klasöründeki **`NewWRLDPI.exe` dosyasına sağ tık → Yönetici olarak çalıştır.**
(WinDivert sürücüsü yönetici hakkı ister; uygulama bunu manifest ile talep eder.)

```powershell
# Arka planda, penceresiz
.\NewWRLDPI.exe --background

# Servis olarak kur / kaldır
.\NewWRLDPI.exe --install-service
.\NewWRLDPI.exe --uninstall-service
```

### Komut satırı seçenekleri

| Argüman | Açıklama |
|---|---|
| *(yok)* | Grafik arayüzü açar |
| `--background` | Penceresiz çalışır (Görev Yöneticisi'nden sonlandırılana kadar) |
| `--service` | Windows servisi olarak çalışır (SCM çağırır) |
| `--install-service` / `--uninstall-service` | Servisi kurar / kaldırır |
| `--set-dns <ip>` / `--reset-dns` | DNS sunucusunu ayarlar / otomatiğe döndürür |
| `--help` | Yardım |

Ayarlar `build\config.ini` dosyasında saklanır (profil, bölme pozisyonları, DNS tercihi).
Servis ise kendi kopyasını, `C:\Program Files\NewWRLDPI\config.ini` dosyasını okur: arayüzde
ayar değiştirdikten sonra **"Servis olarak kur"** düğmesine yeniden basın (ayarlar kopyalanır,
servis yeniden başlar) ya da o dosyayı düzenleyip `Restart-Service NewWRLDPI` çalıştırın.

| `config.ini` anahtarı | Değer |
|---|---|
| `fake_method` | `ttl`, `seq`, `chksum`, `md5`, `noack` — virgülle birleştirilebilir (örn. `seq,chksum`). Yoksa profil varsayılanı. |
| `split_mode` | `both` (önce SNI, yoksa sabit), `sni`, `fixed`, `snimid` (1. bayt + SNI ortası). Yoksa profil varsayılanı. |
| `fake_ttl` | `ttl` yöntemi için TTL (varsayılan `5`). |
| `reverse_frag` | `1` = parçaları ters sırada gönder. Yoksa profil varsayılanı. |
| `ipv6` | `1` = IPv6 TCP bağlantılarını da işle (deneysel, varsayılan `0`). Kapalıyken IPv6 üzerinden giden bağlantılara hiçbir teknik uygulanmaz; hattınızda IPv6 varsa ve bazı siteler hâlâ açılmıyorsa deneyin. Uzantı başlığı taşıyan IPv6 paketleri değiştirilmeden geçer. |
| `multi_segment` | `1` = çok segmentli ClientHello takibi (deneysel, varsayılan `0`). Chrome/Edge'in büyük (ML-KEM'li, ~1,7 KB) ClientHello'su tek TCP segmentine sığmaz ve sunucu adı (SNI) ikinci segmentte kalabilir; kapalıyken bu durumda yalnızca sabit pozisyonda bölme yapılır, sahte paket gönderilmez. Açıkken akış kısa süre izlenir, SNI'yi taşıyan devam segmenti de SNI üzerinden bölünür ve ona da sahte paket gönderilir. Otomatik tarama bu ayarı kullanmaz. |

---

## Sorun giderme

| Belirti | Çözüm |
|---|---|
| **Erişim engellendi (5)** | Programı **Yönetici** olarak çalıştırın. |
| **Sürücü dosyası bulunamadı (2)** | `WinDivert.dll` ve `WinDivert64.sys` exe ile aynı klasörde olmalı. |
| **Base Filtering Engine devre dışı (1753)** | `services.msc` → **Base Filtering Engine** servisini başlatın. |
| **"Windows Filtreleme Platformu hatası 0x8032…"** (WinDivert açılamadı) | Program önce kendisi yeniden dener ve boşta kalan eski sürücüyü sıfırlar. Yine olursa: GoodbyeDPI / zapret gibi başka bir DPI aracını kapatın (servisini kaldırın) ve **bilgisayarı yeniden başlatın**. |
| **Sürücü engellendi (1275)** | Güvenlik yazılımı WinDivert'i engelliyor; istisna ekleyin. |
| **"Uygulama Denetimi ilkesi engelledi"** | Makinede WDAC/AppLocker imzasız exe'yi engelliyor. Exe'yi imzalayın veya ilkeye istisna ekleyin. |
| **Web sitesi açılıyor ama uygulama açılmıyor** (Discord/Roblox app) | Uygulama QUIC kullanıyor. **"QUIC engelle (UDP 443)"** seçeneğini açık tutun; uygulama TCP'ye döner. |
| **"Motor zaten çalışıyor" uyarısı** | Servis ya da arka plan süreci zaten çalışıyor. Önce onu durdurun ("Servisi kaldır" ya da Görev Yöneticisi), sonra yeniden deneyin. |
| **Tarayıcıda açılıyor, uygulama açılmıyor** ya da **"Bağlantıyı test et" BAŞARISIZ** | Seçili yöntem o hatta işe yaramıyor. Servis kuruluysa önce **"Servisi kaldır"**, sonra **"Otomatik bul"**a basın (1-3 dk). Çalışan yöntem bulunursa ayarlara uygulanır; ardından **"Servis olarak kur"**. Hiçbiri geçmezse exe yanındaki `tarama-sonucu.txt` dosyasını bir [issue](https://github.com/orpasayigit-sketch/NewWRLDPI/issues) ile paylaşın. |
| Bir site hâlâ açılmıyor | Profili değiştirin ya da bölme pozisyonunu deneyin (örn. `1`, `1,3`, `2`). |

## Güncelleme / yeniden kurulum

Kodda değişiklik sonrası (veya ilk kurulumda), **yönetici PowerShell** ile:
```powershell
powershell -ExecutionPolicy Bypass -File guncelle.ps1
```
Bu betik: eski servisi/süreçleri durdurur → yeniden derler → dosyaları `C:\Program Files\NewWRLDPI`
klasörüne kopyalayıp servisi oradan kurar ve başlatır.

---

## Yasal uyarı

Bu araç; kullanıcının **kendi internet bağlantısı** üzerinde, erişim hakkı olan servislere
erişimdeki teknik engelleri aşmak için sağlanmıştır. Bulunduğunuz ülkenin ve sağlayıcınızın
kullanım şartlarına uymak kullanıcının sorumluluğundadır. Yazar, kötüye kullanımdan sorumlu değildir.

## Lisans

- Bu projenin kaynak kodu: **MIT** (bkz. [LICENSE](LICENSE)).
- Birlikte dağıtılan **WinDivert** (`native/`): **LGPLv3 / GPLv2** — Basil00
  (bkz. [native/LICENSE-WinDivert.txt](native/LICENSE-WinDivert.txt)).
  WinDivert değiştirilmeden, resmî 2.2.2 sürümünden olduğu gibi kullanılır.
