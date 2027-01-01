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
     Kaldırırken bu klasör de silinir. Kurulum `sc` sonucunu ve servisin gerçekten çalışmaya
     başladığını denetler; başarısızsa sebebi (hata kodu + ipucu) gösterir. Servis çökerse
     Windows onu 5 sn, 10 sn ve 60 sn sonra kendiliğinden yeniden başlatır (`sc failure`).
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
  uygular ve tabloyu exe yanına `tarama-sonucu.txt` olarak kaydeder. Tarama sürerken sonucu
  bozmamak için "Tanı (rapor)" ve "DNS'i geri al" kilitlidir; Tanı sürerken de tarama başlatılamaz.
  "DNS'i geri al", "Servis olarak kur" ve "Servisi kaldır" arka planda çalışır (pencere donmaz);
  bitene kadar bu düğmeler, "Başlat", "Otomatik bul", "Arka planda çalıştır" ve "Tanı" kilitlidir,
  pencere de kapatılamaz (yarıda kalan DNS geri alması bir arayüzü eski ayarda bırakabilirdi).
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

**Önerilen yol: arayüzdeki DNS: `Otomatik`** (varsayılan). Program Windows 11'in yerleşik DoH
desteğini açmadan önce DoH sunucusuna gerçekten ulaşılıp ulaşılamadığını **sınar**; ulaşılıyorsa
eski ayarı yedekleyip DNS'i şifreli yapar (Cloudflare/Google'a **şifreli** gider, ISP göremez),
ulaşılamıyorsa DNS'e **dokunmaz** — yurt/kurum ağında internet kesilmez (aşağıya bakın).
**DNS'i geri al** düğmesi yedeği geri yükler. Listede ayrıca `Değiştirme` / `Windows DoH` /
`Yerel DNS (DoH)` seçenekleri var. Windows DoH yalnızca **Windows 11**'de vardır; Windows 10'da DNS
değiştirilmez. Ardından uygulamaları tepsiden tamamen kapatıp yeniden açın.

Programı açmadan yalnızca DNS'i ayarlamak isterseniz `dns-doh.ps1` aynı işi komut satırından yapar.
Betik kendisi DNS'e dokunmaz; yanındaki `NewWRLDPI.exe --set-dns` / `--reset-dns` komutunu çağırır,
yani aynı sınama ve yedek geçerlidir. **Yönetici gerekir** (betik UAC ile kendisi ister):
```powershell
powershell -ExecutionPolicy Bypass -File dns-doh.ps1            # sına, uygunsa 1.1.1.1 DoH
powershell -ExecutionPolicy Bypass -File dns-doh.ps1 -Server 9.9.9.9
powershell -ExecutionPolicy Bypass -File dns-doh.ps1 -Reset     # yedekten geri al
```
DoH sınaması geçmezse betik "DNS DEĞİŞTİRİLMEDİ" yazar ve çıkış kodu 1 olur
(`NewWRLDPI.exe --set-dns` de değişiklik yapmadığında 1 döndürür).

## Yurt / kurum ağları (dış DNS engelli, VPN yok)

Üniversite yurdu, okul ya da iş yeri ağlarında durum ISS'den farklıdır: güvenlik duvarı
(FortiGate, Sophos vb.) dış DNS sunucularını kesebilir, VPN'i tanıyıp düşürebilir ve TLS
bağlantılarını alan adına (SNI) bakarak sıfırlayabilir. Böyle bir ağda DNS'i elle 1.1.1.1 yapmak
**interneti tamamen keser**; eski sürümler de başlarken bunu yaptığı için aynı sonucu veriyordu.

v1.3.0'dan itibaren program **DNS'i değiştirmeden önce sınar; sınama geçmezse DNS'e dokunmaz:**

- **Sınama:** `Otomatik` ve `Windows DoH` modlarında önce seçili çözümleyiciye (ör. 1.1.1.1)
  Windows'un yapacağı DoH isteğinin aynısı gönderilir. Yanıt gelmiyorsa DNS'e dokunulmaz;
  günlükte `DNS değiştirilmedi: …` satırı görünür ve internet olduğu gibi kalır.
- **Kayıt doğrulaması:** Windows DoH kaydı (`netsh dns add encryption … autoupgrade=yes`)
  `netsh dns show encryption` ile okunup doğrulanır. Windows 11'de 1.1.1.1/8.8.8.8/9.9.9.9
  otomatik yükseltme kapalı olarak hazır gelir; `add` başarısızsa kayıt `set` ile güncellenir.
  Şablon kayıtlı görünmüyorsa ya da otomatik yükseltme kapalı kalıyorsa arayüzlerin DNS'ine
  dokunulmaz ve günlükte `DNS değiştirilmedi: Windows DoH kaydı yapılamadı …` yazar (aksi hâlde
  sorgular düz UDP 53 ile gider, ekranda ise "şifreli" görünürdü). İkincil ya da IPv6 sunucunun
  kaydı doğrulanamazsa yalnızca o sunucu kullanılmaz (`Uyarı: …`). Başarılı satır
  `DNS şifreli (Windows DoH) olarak ayarlandı ve kayıt doğrulandı: … (n/m arayüz)` biçimindedir.
- **Yedek:** DNS değiştirilecekse mevcut ayar (arayüz başına, DHCP/statik)
  `%ProgramData%\NewWRLDPI\dns-yedek.ini` dosyasına yazılır (arayüz, servis ve komut satırı aynı
  yedeği görür). Program bir arayüzü değiştirdikten sonra yedekteki eski ayar korunur; programın
  yerel çözümleyici adresi (127.0.0.1 / ::1) asla "orijinal ayar" diye kaydedilmez. Kendiniz
  elle yazdığınız genel DNS (ör. 8.8.8.8, 1.1.1.1, 9.9.9.9) ise ilk yedekte olduğu gibi saklanır
  (`v4_user=1` / `v6_user=1`) ve elle geri almada ("DNS'i geri al", `--reset-dns`, `dns-doh.ps1 -Reset`)
  ya da program kapanırken yeniden yazılır. Açılıştaki otomatik kurtarma ise bu sunucuların o ağda
  çalışmadığını gördüğü için onları yazmaz, DHCP'ye döner (eski sürümden kalan statik 1.1.1.1 yurt
  ağında interneti yine kesmesin). Yedek yazılamazsa DNS değiştirilmez. **"DNS'i geri al"** / `--reset-dns` bu
  yedeği geri yükler. `%ProgramData%\NewWRLDPI` klasörü yalnızca yöneticilerin yazabileceği
  şekilde korunur; yönetici olmayan bir hesabın bıraktığı ya da değiştirebildiği yedek dosyası
  yok sayılıp silinir (günlükte `Güvenlik: DNS yedeği … yok sayıldı` satırı) ve yedekteki adresler
  yalnızca geçerli IP ise geri yüklenir.
- **Windows DoH kayıtları:** Windows 11'de 1.1.1.1, 8.8.8.8, 9.9.9.9 ve 2606:4700:4700::1111 için
  Windows'un kendi DoH kayıtları hazır gelir (Ayarlar'daki "Şifreli DNS (HTTPS)" bunlara dayanır).
  İlk yedekte bu dört sunucunun mevcut kaydı (`netsh dns show encryption`) de saklanır
  (`doh=<ip>|<şablon>|<otomatik yükseltme>|<UDP geri düşme>`, kayıt yoksa `doh=<ip>|-`). Geri
  almada önceden var olan kayıtlar eski şablon ve ayarlarıyla geri yazılır, yalnızca programın
  eklediği kayıtlar silinir: `… DoH kayıtları önceki hâline döndürüldü (n önceden var olan kayıt
  korundu)`. Bu bilgiyi taşımayan eski (v1.4.x) yedeklerde ya da yedek yokken kayıtlar eskisi gibi
  silinir.
- **Kurtarma:** Program açılırken (arayüz, arka plan, servis) önceki çalıştırmadan bozuk DNS
  kaldığını görürse (bizim yazdığımız sunucular var ama ad çözülmüyor) yedeği kendiliğinden geri
  yükler: `Önceki çalıştırmadan kalan bozuk DNS ayarı geri alındı`. Yedek yoksa (v1.2 ve
  öncesi yazmazdı) ağın DHCP ile verdiği DNS yanıt veriyorsa DHCP'ye döner. Geri alma yalnızca
  ağın çalıştığı doğrulanınca yapılır (DHCP'nin verdiği ya da yedekteki eski DNS sunucusu yanıt
  veriyor); doğrulanamazsa (ör. bilgisayar yeni açıldı, ağ henüz bağlanmadı) DoH ayarına
  dokunulmaz: `… ağın çalıştığı doğrulanamadı (ağ henüz hazır olmayabilir)`.
- **Servis ve geç gelen ağ:** Servis açılışta ağ henüz yokken DNS kararını veremezse kararı
  60 sn'de bir ve ağ bağlandığında yeniden dener (en çok 30 kez; Olay Görüntüleyicisi'nde
  `DNS: ağ henüz hazır değil gibi …`). Böylece önyüklemeden sonra da DoH uygulanır.
- **Durdururken:** Windows DoH motor açıkken sınanmıştı (parçalama DoH'un kendi bağlantısını da
  geçiriyor olabilir). **Durdur** / pencere kapatma / servis durdurma sırasında motor kapalıyken
  bir kez daha sınanır: geçiyorsa DoH kalıcı kalır, geçmiyorsa DNS yedekten geri alınır.
- **Motor önce:** DNS sınaması motor başladıktan sonra yapılır; böylece DoH'un kendi TLS
  bağlantısı da parçalamadan geçer.

**Tanı:** Ağın neyi nasıl engellediğini ölçmek için arayüzde **"Tanı (rapor)"** düğmesine basın
ya da `NewWRLDPI.exe --tani` çalıştırın (~30 s, motor kapalıyken). Exe yanına
`tani-raporu.txt` yazılır (yazılamazsa `%TEMP%`). Rapor şunları içerir: sistem DNS ayarları,
düz DNS (UDP 53) ile yurt DNS'i ve genel sunuculardan `example.com`/`discord.com`/
`www.roblox.com` sonuçları ve sinkhole etiketi, 8 DoH ucunun durumu, Discord/Roblox'a gerçek IP
ile TCP 443 (SNI) ve HTTP 80 sonucu, engel sayfası / SSL denetimi sertifikasından güvenlik duvarı
imzası, UDP çıkışı (STUN), kısa yol izi ve motor/sürücü durumu; sonunda `ÖZET` bölümünde
`ozet.engel_turu` ve `ozet.oneri`. Rapor **LAN/yurt/genel IP adresleri içerir**, kullanıcı adı ya
da bilgisayar adı içermez; paylaşmadan önce göz atın.

Roblox erişimi (`roblox_relay=1`) açıkken hosts dosyası Roblox adlarını `127.0.0.1`'e yönlendirir.
Tanı bunu tanır: `www.roblox.com` satırında `hosts → yerel relay (engel değil)` yazar, DNS
sinkhole hükmü vermez, TCP 443'ü DoH'tan alınan gerçek adresle ölçer ve özete `ozet.relay`
satırını ekler.
Blok duruyor ama `127.0.0.1:443`'te dinleyen yoksa (önceki çalışmadan kalmış, relay çalışmıyor)
satırda `bayat hosts bloğu (relay çalışmıyor)` yazar ve özete `ozet.hosts_bayat` eklenir.

Sonuca göre:

| `ozet.engel_turu` | Ne yapmalı |
|---|---|
| `TLS RST/düşürme (SNI engeli)` — DNS temiz, TLS el sıkışması sıfırlanıyor | ISS engeliyle aynı yol: **"Bağlantıyı test et"**, geçmiyorsa **"Otomatik bul"**, bulunan yöntemle **"Servis olarak kur"**. |
| `DNS sinkhole` — yurt DNS'i sahte/özel IP veriyor, en az bir DoH ucu çalışıyor | DNS modunu `Otomatik` bırakın (Windows 11: Windows DoH). Windows 10'da ya da Windows DoH sınaması geçmiyorsa bu sürümde çözüm yok: raporu gönderin (bkz. aşağı). |
| `TCP bağlanamıyor (IP engeli olabilir)` — gerçek IP'ye TCP bile bağlanmıyor | Paket bölme işe yaramaz; `tani-raporu.txt` dosyasını issue ile gönderin (Aşama 2). |

> `Yerel DNS (DoH)` modu (127.0.0.1:53 → DoH) bu sürümde henüz yok: seçilse de günlükte
> `DNS değiştirilmedi: yerel DNS (DoH) bu sürümde henüz yok` yazar. Yurt ağında DNS engeli raporla
> doğrulanırsa eklenecek.

### Roblox erişimi (deneysel, v1.4.0)

Engel **proxy tipi** bir güvenlik duvarıysa (FortiGate gibi; `ozet.engel_turu` "SNI engeli",
imza `FortiGate` ve "Otomatik bul" tüm yöntemlerde başarısız), paket bölme çalışmaz: güvenlik
duvarı TLS akışını kendisi sonlandırıp yalnızca ClientHello'daki SNI'ye bakar. Bunun için
Roblox'a özel bir yol eklendi — **"Roblox erişimi (deneysel)"** onay kutusu (veya
`config.ini` → `roblox_relay=1`):

- Program bu makinede yerel bir **kök sertifika** oluşturur (`%ProgramData%\NewWRLDPI\ca`,
  yalnızca yöneticiler ve SYSTEM erişebilir; Windows güvenilen köke kurulur) ve `127.0.0.1:443`'te
  bir yerel aracı (relay) dinletir. Bu klasörde sahibi yönetici olmayan ya da başkasının
  yazabildiği bir anahtar dosyası bulunursa kullanılmaz, silinir ve yeni kök üretilir; aynı adlı
  eski kökler güvenilen köklerden kaldırılır. Kök **ad kısıtlamalıdır** (X.509 Name Constraints):
  yalnızca `roblox.com` ve alt adları için sertifika imzalayabilir, IP adresleri için hiç
  imzalayamaz; anahtar sızsa bile başka siteler için kullanılamaz. Bu kısıtlamadan önce (v1.4.3 ve
  öncesi) üretilmiş kök ilk açılışta bir kez yenilenir. Kurulumdan sonra kökün güvenilen köklerde
  gerçekten bulunduğu (parmak iziyle) denetlenir; antivirüs ya da grup ilkesi sertifika deposunu
  kilitlediği için kurulamadıysa `hosts` **yazılmaz**, Roblox olduğu gibi kalır ve günlüğe
  "yerel kök sertifika hazırlanamadı: kök sertifika Windows güvenilen kök deposuna kurulamadı" yazar
  (servis modunda Olay Görüntüleyicisi → Uygulama, kaynak NewWRLDPI).
- Roblox alan adları `hosts` dosyasında `127.0.0.1`'e yönlendirilir. Aracı, bağlantıyı yerelde
  karşılar, gerçek Roblox sunucusuna **sahte bir SNI** ile çıkar (güvenlik duvarı geçer), sunucunun
  **gerçek** sertifikasını doğrular (zincir güvenilir olmalı ve sertifikadaki adlar gerçek Roblox
  adını kapsamalı; uyuşmazsa bağlantı kesilir ve günlüğe "sertifika adı uyuşmuyor" yazılır) ve
  içeriği aktarır. Sunucu içeriği `Host` başlığına göre verir. Aracı yalnızca `hosts`'a yazdığı
  Roblox adlarına hizmet eder (başka bir adla gelen bağlantı kapatılır, günlüğe "Roblox listesinde
  değil" yazılır); 10 sn içinde el sıkışmayan bağlantıyı keser ve aynı anda en fazla 256 bağlantı
  kabul eder.
- **"Servisi kaldır"** bu kök sertifikayı ve `hosts` yönlendirmesini kaldırır. Kutu **işaretsizken**
  Başlat'a basıldığında (ya da servis/arka plan `roblox_relay=0` ile başladığında) da kalan kök
  sertifika, anahtar dosyası ve `hosts` kaydı kaldırılır; günlükte "Roblox erişimi kapalı: Yerel kök
  sertifika kaldırıldı" yazar. Aracı durursa yalnızca Roblox açılmaz; internetin geri kalanı
  etkilenmez (güvenli taraf).
- Arka plan süreci Görev Yöneticisi'nden kapatılırsa `hosts` kaydı kalır. Pencere açılınca ve
  "Otomatik bul", "Bağlantıyı test et" ya da Tanı başlamadan önce, başka motor (servis / arka plan)
  çalışmıyorsa bu kalan kayıt temizlenir; günlükte "Önceki çalışmadan kalan Roblox hosts
  yönlendirmesi temizlendi" yazar. Motor başka yerde çalışıyorsa `hosts`'a dokunulmaz.

Yönetici hakkı gerekir (443 portu + `hosts`); en iyisi **"Servis olarak kur"**. Web sitesi
büyük olasılıkla açılır; Roblox oyun istemcisi (Player) sertifika sabitliyorsa oyun içi bağlantı
çalışmayabilir — bu sahada denenecek. Discord ECH gerektirdiği için bu yolun kapsamında değildir.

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
Derlemeden önce `native\x64\WinDivert.dll` ve `WinDivert64.sys` dosyalarının SHA256 değeri,
resmî WinDivert 2.2.2-A arşivindeki değerlerle karşılaştırılır. Uyuşmazsa ya da dosya eksikse
derleme (ve `paketle.ps1` / `guncelle.ps1`) durur.

### Testler

```powershell
powershell -ExecutionPolicy Bypass -File test.ps1
```

`tests\` klasöründeki birim testleri (paket ayrıştırma, SNI bulma, segment bölme, sahte
ClientHello, filtre metni ve ISP profilleri; DNS mesaj biçimi, DNS yedeği, STUN, DoH HTTP
ayrıştırma, DNS modu kararı, sinkhole/engel sayfası imzaları, Tanı raporu özeti) harici bir test çerçevesi olmadan aynı `csc.exe` ile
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
| `--install-service` / `--uninstall-service` | Servisi kurar ve başlatır / kaldırır. Çıkış kodu: `0` = servis kuruldu ve çalışıyor / kaldırıldı (ya da zaten yoktu), `1` = başarısız (ileti standart çıkışa yazılır, ör. `> sonuc.txt`) |
| `--set-dns <ip>` / `--reset-dns` | DNS'i Windows DoH olarak ayarlar (önce erişim sınanır, eski ayar `%ProgramData%\NewWRLDPI\dns-yedek.ini`'ye yedeklenir); değişmezse çıkış kodu 1 / yedekten ya da otomatiğe geri alır |
| `--tani` | Ağ tanısı yapar, exe yanına `tani-raporu.txt` yazar ve özeti mesaj kutusunda gösterir (bkz. "Yurt / kurum ağları") |
| `--help` | Yardım |

Ayarlar `build\config.ini` dosyasında saklanır (profil, bölme pozisyonları, DNS tercihi).
Servis ise kendi kopyasını, `C:\Program Files\NewWRLDPI\config.ini` dosyasını okur: arayüzde
ayar değiştirdikten sonra **"Servis olarak kur"** düğmesine yeniden basın (ayarlar kopyalanır,
servis yeniden başlar) ya da o dosyayı düzenleyip `Restart-Service NewWRLDPI` çalıştırın.

`fake_method`, `split_mode` ve `reverse_frag` yalnızca seçtiğiniz değer profilin varsayılanından
farklıysa (ya da "Otomatik bul" bulduysa) `config.ini`'ye yazılır. Böylece profil varsayılanını
kullanan herkes, sonraki sürümdeki profil düzeltmelerini kendiliğinden alır. Eski sürümün yazdığı ve
profil varsayılanına eşit olan değerler pencerede bir sonraki kayıtta (Başlat, kapatma) silinir.

| `config.ini` anahtarı | Değer |
|---|---|
| `fake_method` | `ttl`, `seq`, `chksum`, `md5`, `noack` — virgülle birleştirilebilir (örn. `seq,chksum`). Yoksa profil varsayılanı. |
| `split_mode` | `both` (önce SNI, yoksa sabit), `sni`, `fixed`, `snimid` (1. bayt + SNI ortası). Yoksa profil varsayılanı. |
| `fake_ttl` | `ttl` yöntemi için TTL (varsayılan `5`). |
| `auto_ttl` | `1` = `ttl` yöntemli sahte paketin TTL'ini sunucuya göre otomatik seç (deneysel, varsayılan `0`). Sunucunun SYN-ACK paketinin TTL'inden aradaki atlama sayısı tahmin edilir (başlangıç 64/128/255) ve sahte paket TTL'i `atlama − 2` olur (en fazla `10`); sunucu 3 atlamadan yakınsa TTL'li sahte paket hiç gönderilmez (sunucuya ulaşıp bağlantıyı bozmasın). SYN-ACK görülmemişse `fake_ttl` kullanılır. Yalnızca dinleyen (paketi bekletmeyen) ek bir WinDivert tutamacı açar. Diğer yöntemleri (`seq`, `chksum` …) etkilemez. |
| `reverse_frag` | `1` = parçaları ters sırada gönder. Yoksa profil varsayılanı. |
| `ipv6` | `1` = IPv6 TCP bağlantılarını da işle (deneysel, varsayılan `0`). Kapalıyken IPv6 üzerinden giden bağlantılara hiçbir teknik uygulanmaz; hattınızda IPv6 varsa ve bazı siteler hâlâ açılmıyorsa deneyin. Uzantı başlığı taşıyan IPv6 paketleri değiştirilmeden geçer. `roblox_relay=1` ile birlikte de çalışır: relay'in kendi trafiği (127/8, 128.116/16) yalnızca IPv4 tarafında dışlanır, IPv6'da yalnızca `::1` dışlanır. |
| `dns_mode` | `auto` (varsayılan: Windows 11 ve DoH erişilebiliyorsa Windows DoH, değilse DNS'e dokunma), `system` (hiç değiştirme), `doh_windows` (Windows 11 DoH; erişim sınanır, yoksa değiştirilmez), `local_stub` (yerel DNS, henüz yok → değiştirilmez). Eski `set_dns=0/1` anahtarı `system`/`auto` olarak okunur. |
| `doh_endpoints` | Boş = gömülü DoH ucu listesi (cloudflare-dns.com, dns.adguard-dns.com, dns.mullvad.net, dns.quad9.net, dns.google, doh.opendns.com, SNI'siz 1.1.1.1 / 8.8.8.8). Tanı raporu hepsini sınar. |
| `stub_fallback`, `stub_local_to_upstream`, `stub_cache_max` | Yerel DNS (`local_stub`) ayarları; o mod gelince kullanılır (varsayılan `1`, `1`, `2000`). |
| `roblox_relay` | `1` = Roblox erişimi (deneysel, varsayılan `0`). Yerel kök sertifika + `127.0.0.1:443` TLS aracı + `hosts` yönlendirme ile proxy tipi SNI engelini aşar (bkz. "Roblox erişimi"). Yönetici hakkı gerekir; `Servisi kaldır` ve `roblox_relay=0` ile başlatma kök sertifikayı ve `hosts` kaydını temizler. |
| `multi_segment` | `1` = çok segmentli ClientHello takibi (deneysel, varsayılan `0`). Chrome/Edge'in büyük (ML-KEM'li, ~1,7 KB) ClientHello'su tek TCP segmentine sığmaz ve sunucu adı (SNI) ikinci segmentte kalabilir; kapalıyken bu durumda yalnızca sabit pozisyonda bölme yapılır, sahte paket gönderilmez. Açıkken akış kısa süre izlenir, SNI'yi taşıyan devam segmenti de SNI üzerinden bölünür ve ona da sahte paket gönderilir. Otomatik tarama bu ayarı kullanmaz. |
| `http_host_split` | `1` = HTTP (port 80) isteğini `Host:` başlığındaki alan adının başından ve ortasından böl (deneysel, varsayılan `0`); TLS'deki SNI bölmesinin HTTP karşılığı, `split_mode=sni` iken de HTTP isteğini böler. Kapalıyken ya da `Host` bulunamazsa eski davranış (sabit pozisyonlar). Not: "yalnızca el sıkışma / istek paketleri" (`only_handshake=1`, varsayılan) açıkken port 80'de artık yalnızca istek satırıyla (`GET `, `POST ` …) başlayan paket bölünür; istek gövdesi ve yükleme verisi olduğu gibi gider. |
| `drop_injected` | `1` = gelen sahte RST ve HTTP 30x yönlendirmelerini düşür (deneysel, varsayılan `0`). Yalnızca IPv4; kaynak portu 80/443 olan, yerel/özel olmayan bir adresten gelen ve IP kimlik alanı 0–15 olan RST paketleri ile port 80'deki `HTTP/1.x 30…` yanıtları düşürülür (DPI'ın sunucu adına enjekte ettiği paketlerin tipik imzası) — ama **yalnızca** program o bağlantıda son 3 saniye içinde TLS ClientHello ya da HTTP isteği gönderdiyse; DPI paketi tam bu anda enjekte eder. Bağlantının sonraki aşamalarında gelen RST'ler (ör. Linux sunucularının — Cloudflare, nginx — kapanmış bağlantıya gönderdiği RST'ler genelde kimlik 0 taşır) olduğu gibi iletilir. Gerçek sunucu yanıtı gelirse bağlantı sürer. Kalan risk: sunucu isteği hemen RST ile reddederse (ör. port 80'de yeniden kullanılan bir keep-alive bağlantısına yeni istek gönderildiği anda kapanmışsa) o RST de düşer ve bağlantı zaman aşımına kadar bekler. Günlükte "Strateji:" satırı `rst-suz` ile biter; durdurunca düşürülen paket sayısı ve imzaya uyup yakın zamanda istek gönderilmediği için iletilen paket sayısı yazılır. |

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
| **Program başlayınca internet tamamen kesildi** (yurt/okul/iş ağı) | Eski sürüm DNS'i sınamadan 1.1.1.1'e çevirmişti. Programı yeniden açın (açılışta bozuk DNS'i kendisi geri alır: yedek varsa yedekten, yoksa DHCP DNS'i yanıt veriyorsa DHCP'ye) ya da **"DNS'i geri al"** / `--reset-dns` çalıştırın. v1.3.0+ DNS'i değiştirmeden önce sınar. |
| **Günlükte `DNS değiştirilmedi: …`** | Hata değil: ağ DoH çözümleyicisine erişimi kesiyor, program da interneti kesmemek için DNS'e dokunmadı. **"Tanı (rapor)"** ile engel türünü ölçün. |
| **Günlükte `DNS değiştirilmedi: Windows DoH kaydı yapılamadı`** | `netsh` DoH şablonunu kaydedemedi ya da otomatik yükseltmeyi açamadı; DNS bilerek değiştirilmedi. Yönetici komut isteminde `netsh dns show encryption server=1.1.1.1` çıktısını issue ile gönderin. |
| **Yurt/okul ağında Discord/Roblox açılmıyor** | Önce **"Tanı (rapor)"**. `ozet.engel_turu` "SNI engeli" ise **"Otomatik bul"**; "DNS sinkhole" ise `Otomatik` modu; "IP engeli" ise raporu issue ile gönderin. Satırın sonundaki `[imza: …]` güvenlik duvarının markasıdır (ör. FortiGate). |

## Güncelleme / yeniden kurulum

Kodda değişiklik sonrası (veya ilk kurulumda), **yönetici PowerShell** ile:
```powershell
powershell -ExecutionPolicy Bypass -File guncelle.ps1
```
Bu betik: eski servisi/süreçleri durdurur → yeniden derler → dosyaları `C:\Program Files\NewWRLDPI`
klasörüne kopyalayıp servisi oradan kurar ve başlatır. Servis kurulamaz ya da çalışmaya
başlamazsa sebebini yazar ve "TAMAM" demeden çıkış kodu 1 ile durur.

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
