# NewWRLDPI — Haftalık Analiz

Haftalık eksiklik bildirimi görevinin raporu. En yeni hafta en üstte; yalnızca son 8 hafta tutulur.
Madde ayrıntıları için [EKSIKLER.md](EKSIKLER.md).

## 2026-12-28 haftası

**İncelenen:** `main` `6fda841` (kod hâlâ v1.4.2; üç haftadır `main`'e yalnızca bu rapor girdi) · `gelistirme` `9d64e83` (29 commit önde, `src`+`tests`'te ~4.700 satır)

### Özet

Günlük ajan bu hafta yedi iş bitirdi: D9 düzeltmesi, U13, D14, M15, U14, M6 ve M7. Yedi gönderimde de CI yeşil, C# 5 dışı sözdizimi yok. Geçen haftanın tek engeli olan D9 gerilemesi giderildi. **En önemli bulgu:** `gelistirme` dalında artık birleştirmeyi bekleten bir hata kalmadı, ama dal `main`'den 29 commit ve ~4.700 satır önde ve hiçbiri kullanıcıya ulaşmadı. Yayımlanmış v1.4.3'teki M12 açığı (Roblox oturum çerezi) üçüncü haftasında. Birleştirip v1.5.0 çıkarmak, listedeki her yeni maddeden daha değerli.

### Bu hafta bildirilen eksikler

| ID | Öncelik | Kısa açıklama |
|---|---|---|
| U15 | ⚪ Düşük | "DNS'i geri al" ve "Servis olarak kur/kaldır" arayüz iş parçacığında çalışıyor. Kilit beklemesi ve `netsh`/`sc` dizileri pencereyi 20–50 sn dondurabiliyor. Kullanıcı "Yanıt vermiyor" penceresini kapatırsa DNS geri alma yarıda kalıyor. |
| U16 | ⚪ Düşük | `SaveUiToConfig`, `fake_method` / `reverse_frag` / `split_mode` değerlerini her kayıtta yazıyor. Bu yüzden "yoksa profil varsayılanı" tasarımı işlemiyor: sonraki sürümdeki profil düzeltmeleri, pencereyi bir kez açmış kullanıcıya ulaşmıyor. |

`main` değişmediği için taze okumada başka kanıtlanabilir eksik çıkmadı.

### Ne değişti

- **Kapanan:** yok (`main`'e kod birleşmedi).
- **Çözümü `gelistirme`'de bekleyenler (yeni):** U13, D14, M15, U14, M6, M7. D9 artık birleştirilebilir.
- **Öncelik değişikliği:** yok.

| Hafta | Açık | Kapanan (toplam) | Yeni | `gelistirme`'de bekleyen |
|---|---|---|---|---|
| 2026-12-07 | 33 | 10 | 10 | 1 |
| 2026-12-14 | 40 | 10 | 7 | 7 |
| 2026-12-21 | 41 | 10 | 1 | 14 |
| **2026-12-28** | **43** | **10** | **2** | **20** |

### gelistirme dalı incelemesi

CI: `d9888f0`'dan `9d64e83`'e kadar yedi gönderimin yedisi de başarılı. Yeni WinDivert filtresi (M7) de CI'da `WinDivertHelperCompileFilter` ile derleniyor. Günlükte her gün bir kayıt var.

| Commit | Madde | Hüküm |
|---|---|---|
| `d9888f0` | D9 düzeltmesi | **Birleştirilebilir.** Geçen haftaki öneri birebir uygulanmış. `RestorePlan(…, honorUserOurs)` var. `RecoverIfBroken` ve `Apply`'daki geri dönüş dalı `false` veriyor, yani işaretli 1.1.1.1 DHCP'ye dönüyor. "DNS'i geri al", `--reset-dns` ve Teardown `true` veriyor. Test üç durumu da sınıyor. |
| `40b808d` | U13 | **Birleştirilebilir.** Tarama sürerken Tanı ve "DNS'i geri al" kilitli. `_diagRunning` sayesinde Tanı ile tarama birbirini dışlıyor. |
| `f52fe04` | D14 | **Birleştirilebilir.** Mutex Administrators + SYSTEM ACL'iyle oluşturuluyor. Eski ACL'li nesne de en az `Synchronize` hakkıyla açılıyor. Kilit alınamazsa artık günlüğe uyarı düşüyor. |
| `70d83c9` | M15 | **Birleştirilebilir.** FIN ve PSH yalnızca en yüksek sıra numaralı parçada kalıyor (ters sırada da). SYN/RST bayraklı paket hiç bölünmüyor. |
| `f4c588e` | U14 | **Birleştirilebilir.** Bayat hosts bloğu yalnızca tek örnek kilidi alınabildiğinde temizleniyor, yani çalışan servisin bloğuna dokunulmuyor. Tanı, 127.0.0.1:443'te dinleyen yoksa "bayat blok" diyor; geçen haftaki U10 notu da böylece kapandı. |
| `d0ccdd5` | M6 | **Birleştirilebilir.** `only_handshake=1` iken port 80'de yalnızca istek satırıyla başlayan segment bölünüyor; gövde ve yükleme olduğu gibi gidiyor. `FindHttpHost` başlık bloğunun sonunda duruyor, sınırlar `PayloadLength` ve `packet.Length` ile kırpılmış. Host'a göre bölme varsayılan olarak kapalı. |
| `9d64e83` | M7 | **Birleştirilebilir (`drop_injected=0` varsayılanı korunduğu sürece); takip önerilir.** Kod sınır denetimli, açılamazsa motor yine çalışıyor. **Sorun:** Linux çekirdeği, soketi olmayan bağlantılara (sunucu kapattıktan sonra gelen veri, kapalı port) gönderdiği RST'lerde IP kimliğini **0** yazar. Cloudflare, nginx ve çoğu web sunucusu Linux'tur. Yani `ip.Id < 16` sezgisi gerçek RST'leri de yakalar. Seçenek açıkken tarayıcının yeniden kullandığı eski bir keep-alive bağlantısı RST almaz, saniyelerce asılı kalır. README bunu "küçük kimlik kullanan gerçek bir sunucu" diye nadir bir durum gibi anlatıyor. **Önerilen takip:** `DpiEngine` her akış için ClientHello/HTTP isteği gönderdiği anı kısa ömürlü bir tabloda tutsun (`AutoTtlTable` gibi kilitli ve boyut sınırlı; anahtar yerel/uzak adres + port). `InjectedLoop` yalnızca bu tablodaki akışa son ~3 sn içinde gelen RST/30x'i düşürsün, gerisini iletsin. Bu, enjeksiyonun gerçekleştiği pencereyi kapsar, sonradan gelen gerçek RST'lere dokunmaz. README satırı da "Linux sunucularının RST'leri genelde kimlik 0 taşır" diye düzeltilsin. Takip gelene kadar bu seçeneği kimseye önermeyin. |

**Proje sahibi için: `gelistirme`'yi `main`'e birleştirmeden önce Windows'ta denenecekler**

1. `test.ps1`: tüm testler geçmeli. Yeni filtre derleme testleri (M13, M7) de buna dahil.
2. Elle `8.8.8.8` yazılmış bir arayüzle DNS `Otomatik` → Başlat → Durdur → "DNS'i geri al". Arayüz yine `8.8.8.8` göstermeli, DHCP'ye düşmemeli (D9). Ayrıca `netsh dns show encryption server=1.1.1.1` Windows'un ilk değerini göstermeli (D11/D12).
3. Servis kuruluyken pencerede "DNS'i geri al". Günlükte "süreçler arası DNS kilidi açılamadı" uyarısı **çıkmamalı** (D14).
4. `roblox_relay=1` ile "Arka planda çalıştır", süreci Görev Yöneticisi'nden sonlandırın, pencereyi açın. Günlükte "kalan Roblox hosts yönlendirmesi temizlendi" yazmalı ve `www.roblox.com` açılmalı. "Otomatik bul" artık her satırda `roblox:BAGLANAMADI` vermemeli (U14).
5. Varsayılan ayarlarla (yeni seçenekler kapalı) normal gezinme ve port 80'de büyük bir yükleme v1.4.2 ile aynı çalışmalı (M6/M15). Sonra `main`'den v1.5.0 çıkarın; M12'yi v1.4.3 kullanıcılarında kapatmanın tek yolu bu.

### Riskler

- **Yayımlanmış v1.4.3 (M12):** Üçüncü hafta. Roblox erişimini açan kullanıcıların oturum çerezi, yoldaki geçerli herhangi bir sertifikayla okunabilir durumda.
- **Birleşmemiş iş yığını:** 29 commit, 20 madde, ~4.700 satır; DNS, sertifika ve artık gelen paket yolu da (M7) içinde. Her hafta ~1.000 satır ekleniyor. Birleştirme ne kadar gecikirse bir sorunun hangi commit'ten geldiğini bulmak o kadar zorlaşır. Bu yüzden "Önerilen sıra" yalnızca küçük işlerle sınırlandı.
- **M7 açılırsa:** Yukarıdaki takip gelmeden `drop_injected=1` önerilirse, Linux sunuculu sitelerde rastgele asılmalar görülür. Kullanıcı bunu "program interneti yavaşlatıyor" diye algılar.
- **M10:** Discord için proxy tipi güvenlik duvarında hâlâ yol yok.

## 2026-12-21 haftası

**İncelenen:** `main` `222f8cb` (kod hâlâ v1.4.2; iki haftadır `main`'e kod girmedi) · `gelistirme` `e95ea60` (21 commit önde, `src`+`tests`'te ~3.650 satır)

### Özet

Günlük ajan bu hafta yedi madde çözdü (D12, D13, M13, U12, U10, D9, D11). Yedi gönderimde de CI yeşil, C# 5 dışı sözdizimi yok. Altısı birleştirilebilir. **En önemli bulgu:** D9 çözümü, D7'nin (yurt ağında internetin kesilmesi) güvenlik ağında bir gerileme açıyor. v1.2 ve öncesinden kalan statik 1.1.1.1 ilk yedekte "kullanıcının ayarı" diye işaretleniyor. Dış DNS'i kesen bir ağda otomatik kurtarma, çalışmayan aynı 1.1.1.1'i geri yazıyor. Düzeltmesi küçük, ama birleştirmeden önce yapılmalı. Asıl sorun aynı kaldı: hiçbir düzeltme `main`'e ve kullanıcıya ulaşmadı. Yayımlanmış v1.4.3'teki M12 açığı ikinci haftasına girdi.

### Bu hafta bildirilen eksikler

| ID | Öncelik | Kısa açıklama |
|---|---|---|
| U14 | ⚪ Düşük | Arka plan süreci Görev Yöneticisi'nden kapatılınca Roblox hosts bloğu kalıyor. Pencere bunu açılışta, "Otomatik bul"dan, testten ya da Tanı'dan önce temizlemiyor. Tarama 20 adayın hepsinde `roblox:BAGLANAMADI` görüp "hiçbiri geçemedi" diyor. |

`main` bu hafta değişmediği için taze okumada başka kanıtlanabilir yeni eksik çıkmadı. Geçen haftanın maddeleri kodla hâlâ örtüşüyor.

### Ne değişti

- **Kapanan:** yok (`main`'e birleşme olmadı).
- **Çözümü `gelistirme`'de bekleyenler (yeni):** D12, D13, M13, U12, U10, D11 (birleştirilebilir), D9 (düzeltme gerekli). M14'ün takip notu (`GetLeaf` anahtarı) de `1e79a50`'de kapandı.
- **Öncelik değişikliği:** yok.

| Hafta | Açık | Kapanan (toplam) | Yeni | `gelistirme`'de bekleyen |
|---|---|---|---|---|
| 2026-12-07 | 33 | 10 | 10 | 1 |
| 2026-12-14 | 40 | 10 | 7 | 7 |
| **2026-12-21** | **41** | **10** | **1** | **14** |

### gelistirme dalı incelemesi

CI: `1e79a50`'den `e95ea60`'a kadar yedi gönderimin yedisi de başarılı. Günlükte her gün bir kayıt var, "bilinen riskler" bölümleri dürüst.

| Commit | Madde | Hüküm |
|---|---|---|
| `1e79a50` | D12 + M14 takibi | **Birleştirilebilir.** `RegisterDoh` önce add, sonra set dener ve `show encryption` ile doğrular. Doğrulanmayan ikincil ya da IPv6 sunucu arayüze yazılmıyor. Hiçbir arayüz yazılamazsa `ModeApplied=System` oluyor ve Teardown dokunmuyor. Birincil ile ikincil aynıysa (8.8.8.8 seçimi) çift kayıt da önlenmiş. `LeafKey` geçen haftanın takip notunu kapatıyor. |
| `092a8c4` | D13 | **Birleştirilebilir.** Kanıt sondası (`NetworkWorks`) bizim sunucularımızı kanıt saymıyor. `DnsApplyRetry`'de eşzamanlı deneme `Interlocked` ile engelleniyor. Servis durunca hem `Dispose` hem Teardown kuşağı gecikmiş denemeyi durduruyor. |
| `2a8ecbf` | M13 | **Birleştirilebilir.** Dört bayrak bileşimi gerçek `WinDivertHelperCompileFilter` ile CI'da derleniyor; v1.4.2'deki "hata 87" türü hata bir daha sessizce gelemez. |
| `777de9e` | U12 | **Birleştirilebilir.** Kök, parmak iziyle depoda doğrulanıyor. Kurulamazsa `_root` sıfırlanıyor (sonraki Başlat yeniden dener) ve hosts yazılmıyor. |
| `f794996` | U10 | **Birleştirilebilir.** Küçük not: hosts bloğu bayatsa (relay ölü) rapor yine "engel değil" diyor. Bunun düzeltmesi U14'e eklendi. |
| `f7910e5` | D9 | **Düzeltme gerekli.** `DnsBackup.FromFirstSnapshot`, yedeksiz ilk görüntüdeki statik 1.1.1.1/8.8.8.8'i `v4_user=1` ile saklıyor. `RestorePlan` de bu listeyi **her** geri almada yazıyor. Sorun şu: v1.2 ve öncesi (ve eski `dns-doh.ps1`) her açılışta 1.1.1.1'i statik yazıyordu, yani bu kullanıcıların ilk yedeği "kullanıcının 1.1.1.1'i" olur. Böyle biri dış DNS'i kesen bir yurt ağına girdiğinde `DnsHelper.RecoverIfBroken` "çözmüyor + ağ çalışıyor" görüp `ResetDnsLocked` çağırır. Bu da aynı çalışmayan 1.1.1.1'i geri yazar ve yedeği siler. İnternet bir sonraki açılışa (servis kullanıcısı için yeniden başlatmaya) kadar kesik kalır. `main`'de bu yol DHCP'ye döner. **Beklenen düzeltme:** `DnsBackup.RestorePlan`'a `bool honorUserOurs` parametresi eklensin. `false` iken `RestorableOurs` işaretli listeyi de DHCP'ye çevirsin. `ResetDnsLocked(bool honorUserOurs)` bunu geçirsin. Elle geri alma ("DNS'i geri al", `--reset-dns`, `dns-doh.ps1 -Reset`) ve `Teardown` `true` versin. Otomatik yollar, yani `RecoverIfBroken` ve `Apply` içindeki `ShouldRevertToBackup` dalı, `false` versin: bu yollar o sunucuların bu ağda çalışmadığını az önce gördü. `tests/DnsBackupTests.cs`'e "`honorUserOurs=false` iken `v4_user=1` 1.1.1.1 → DHCP" testi eklensin. |
| `e95ea60` | D11 | **Birleştirilebilir.** Önceki kayıt yalnızca ilk yedekte okunuyor. Yedekten gelen şablon `IsSafeDohTemplate` ile süzülüyor (boşluk, tırnak ve `|` yok), bu yüzden netsh argümanına başka bir şey giremiyor. Bilgi yoksa davranış eskisi gibi (kayıt siliniyor). |

**Proje sahibi için: `gelistirme`'yi `main`'e birleştirmeden önce Windows'ta denenecekler**

1. `test.ps1`: tüm testler geçmeli (M13'ün WinDivert filtre derleme testi dahil).
2. Windows 11'de (mümkünse Türkçe) DNS `Otomatik` ile Başlat. Günlükte "kayıt doğrulandı" yazmalı. `netsh dns show encryption server=1.1.1.1` otomatik yükseltmeyi **evet** göstermeli. "DNS'i geri al"dan sonra aynı komut kaydı **silinmemiş**, Windows'un ilk değerine (otomatik yükseltme hayır) dönmüş göstermeli (D12 + D11).
3. Servis kuruluyken Wi-Fi'yi kapatıp bilgisayarı yeniden başlatın, sonra Wi-Fi'yi açın. Olay Görüntüleyicisi'nde (Uygulama, kaynak NewWRLDPI) "ağ henüz hazır değil gibi" ve ardından ~1 dk içinde DoH'un uygulandığı görülmeli (D13).
4. `config.ini`'de `ipv6=1` ile `roblox_relay=1` birlikteyken Başlat: motor açılmalı ("Geçersiz filtre (87)" olmamalı), Roblox sitesi açılmalı (M13).
5. Birleştirmeden önce D9 düzeltmesi gelmiş olmalı. Ardından `main`'den yeni sürüm (v1.5.0) çıkarın: v1.4.3 kullanıcılarındaki M12 açığını kapatmanın tek yolu bu.

### Riskler

- **Yayımlanmış v1.4.3 (M12):** Düzeltme iki haftadır hazır ama yayımlanmadı. Roblox erişimini açan kullanıcıların oturum çerezi risk altında.
- **Birleşmemiş iş yığını:** 21 commit, 14 madde, ~3.650 satır, hepsi DNS ve sertifika gibi interneti kesebilecek yollarda. Ne kadar beklerse saha testi o kadar zorlaşır. Günlük ajanın bu yığının üstüne büyük iş (D1 + D8) eklememesi önerilir; sıradaki işler küçük tutuldu.
- **D9 gerilemesi:** Düzeltilmeden birleştirilirse eski sürümden gelen yurt kullanıcısında internet kesilmesi (D7) kısmen geri gelir.
- **M10:** Discord için proxy tipi güvenlik duvarında hâlâ yol yok.

## 2026-12-14 haftası

**İncelenen:** `main` `8c8f230` (v1.4.2 kodu; bu hafta `main`'e kod girmedi) · `gelistirme` `5bfe62f` (13 commit önde)

### Özet

`main` bir hafta boyunca yerinde saydı. Günlük ajan ise geçen haftanın güvenlik listesinin neredeyse tamamını `gelistirme`'de çözdü: M12, U9, U11, D10, U5 ve M14. Altısı da incelemede birleştirilebilir çıktı, CI son dört gönderimde yeşil. **En önemli bulgu:** bu düzeltmeler kullanıcıya hâlâ ulaşmadı. Yayımlanmış v1.4.3, `main`'de olmayan `6d3e6ba` commit'inden çıktı ve relay'in sertifika adını denetlememe açığını (M12) taşıyor. `gelistirme`'nin denenip birleştirilmesi ve yeni sürüm çıkarılması bu haftanın asıl işi. `main`'in taze okumasında 7 yeni eksik bulundu; en önemlisi D12: Windows DoH kurulumunda `netsh`'in sonucuna hiç bakılmıyor.

### Bu hafta bildirilen eksikler

| ID | Öncelik | Kısa açıklama |
|---|---|---|
| D12 | 🟠 Orta | `RegisterDoh`/`SetDohWindows` `netsh` çıktısını yok sayıyor, sonuçtan bağımsız olarak "şifreli" diyor. Kayıt başarısızsa DNS düz UDP ile 1.1.1.1'e gidiyor. |
| D13 | 🟠 Orta | `RecoverIfBroken` yedek varken ağın çalıştığına bakmadan DoH'u geri alıyor. Önyüklemede ağ hazır değilse servis kullanıcısı ISS DNS'ine düşüyor. |
| D14 | ⚪ Düşük | Servisin oluşturduğu `Global\NewWRLDPI.Dns` mutex'i GUI tarafından açılamıyor, süreçler arası kilit sessizce devre dışı kalıyor. |
| M15 | ⚪ Düşük | `PacketUtils.Split` FIN/PSH bayrağını her parçaya kopyalıyor. FIN'li veri paketi bölünürse sondaki veri kayboluyor. |
| U12 | ⚪ Düşük | Kök sertifika kurulamazsa hata yutuluyor, hosts yine de yazılıyor ve Roblox tamamen bozuluyor. |
| U13 | ⚪ Düşük | "Otomatik bul" sürerken Tanı ve "DNS'i geri al" düğmeleri açık; tarama sonucu bozulabiliyor. |
| K8 | ⚪ Düşük | Elle çalıştırılan `release.yml` dal adında (`main`) etiket açıyor; sürüm `AppVersion` ile karşılaştırılmıyor. |

### Ne değişti

- **Kapanan:** yok. `main`'e kod birleşmedi.
- **Çözümü `gelistirme`'de bekleyenler (yeni):** M12, U9, U11, D10, U5, M14. Bunlara geçen haftadan M3 ekleniyor.
- **K7:** Günlük ajan iş akışı dosyasına dokunamadığı için atladı. Release notunu proje sahibi düzeltmeli (K8 ile aynı dosya).
- **Öncelik değişikliği:** yok.

| Hafta | Açık | Kapanan (toplam) | Yeni | `gelistirme`'de bekleyen |
|---|---|---|---|---|
| 2026-12-07 | 33 | 10 | 10 | 1 (M3) |
| **2026-12-14** | **40** | **10** | **7** | **7** |

### gelistirme dalı incelemesi

CI: `4c60ea3`, `357b4d7` ve `fd30ff6` (U11 testi) kırmızıydı. `4c99b05`'ten bu yana dört gönderimin dördü de yeşil. C# 5 dışı sözdizimi bulunmadı. Günlükte v1.4.3 kaydı artık var.

| Commit | Madde | Hüküm |
|---|---|---|
| `7a5f802` | M12 + HostRewriter takibi | **Birleştirilebilir.** SAN, DER olarak ayrıştırılıyor (`ParseSanDnsNames` sınır denetimli). Joker yalnızca tek etiketi kapsıyor. Doğrulama `outHost`'a göre yapılıyor. `HostRewriter` artık yalnızca başlık bloğunu değiştiriyor ve gövdeyi `Content-Length` ile geçiriyor. Geçen haftanın iki takip notu da giderildi. |
| `eaf83b5` | U9 | **Birleştirilebilir.** Klasör korumalı DACL ile hazırlanıyor. Sahibi ya da ACL'i güvenilmeyen `root.pfx`/`dns-yedek.ini` siliniyor. Yedekteki adresler ve arayüz adı doğrulanıyor. |
| `4c60ea3`…`4c99b05` | U11 | **Birleştirilebilir.** `roblox_relay=0` ile başlarken kök kaldırılıyor (yalnızca tek örnek kilidi alındıktan sonra; çalışan servisin kökünü silmiyor). Kök Name Constraints taşıyor. Not: kök her kapat/aç döngüsünde yeniden üretildiği için Firefox'a elle aktarılan `.crt` geçersiz kalıyor. Günlük ajan README'ye bunu söyleyen bir cümle eklemeli. |
| `e6c42de` | D10 | **Birleştirilebilir.** Betik artık yalnızca `--set-dns`/`--reset-dns`'i çağırıyor. Çıkış kodu doğru, yönetici yükseltmesi var. |
| `c66e33a` | U5 | **Birleştirilebilir.** `sc` çıkış kodları denetleniyor ve 20 sn Running denetimi var. `failureflag` bilinçli olarak ayarlanmamış (OnStart hatası döngüye girmiyor). |
| `5bfe62f` | M14 | **Birleştirilebilir, küçük takip düzeltmesi gerekli.** `RelayPolicy.IsAllowedSni` adı küçük harfe çevirip karşılaştırıyor. Ama `CertAuthority.GetLeaf(sni)` önbelleği ham `sni` ile anahtarlıyor (`_leaves[host]`, büyük/küçük harfe duyarlı). Yerel bir süreç `WwW.roblox.com`, `wWw.roblox.com` gibi varyantlarla 64'lük `MaxLeaves` sınırını doldurabilir. Ondan sonra henüz önbellekte olmayan gerçek Roblox adları relay yeniden başlayana kadar "sertifika üretilemedi (sınır)" ile reddedilir. **Beklenen düzeltme:** `GetLeaf` başında `host = host.Trim().TrimEnd('.').ToLowerInvariant()` (ya da `Handle` normalleştirilmiş adı versin). Büyük harf varyantının aynı nesneyi döndürdüğünü sınayan bir test eklenmeli. |

**Proje sahibi için: `gelistirme`'yi `main`'e birleştirmeden önce Windows'ta denenecekler**

1. `test.ps1` → 217 testin tümü geçmeli (`CertificateRequest` testleri dahil; Linux'ta atlananlar Windows'ta koşar).
2. `roblox_relay=1` ile Başlat: `www.roblox.com`'da giriş yapın ve Roblox Player'ı açın. `certlm.msc` → Güvenilen Kök'te **tek** bir "NewWRLDPI Local Root" olmalı. Ayrıntılarında "Ad Kısıtlamaları" uzantısı görünmeli. Chrome/Edge sertifika hatası vermemeli (ad kısıtlamalı kökü kabul etmeyen istemci varsa burada çıkar).
3. Kutuyu kaldırıp yeniden Başlat: günlükte "Roblox erişimi kapalı: Yerel kök sertifika kaldırıldı" yazmalı, kök `certlm.msc`'den silinmiş olmalı.
4. `guncelle.ps1` ile kurun. Servis çalışıyorsa "TAMAM" demeli. GUI motoru açıkken `--install-service` deneyin: "kuruldu ama çalışmıyor" ve çıkış kodu 1 vermeli.
5. Yurt ağında `dns-doh.ps1`: "DNS DEĞİŞTİRİLMEDİ (kod 1)" demeli ve internet kesilmemeli.

Birleştirmeden sonra yeni bir sürüm (v1.4.4/v1.5.0) **`main`'den** çıkarılmalı. Bu, v1.4.3 kullanıcılarındaki M12 açığını kapatmanın tek yolu.

### Riskler

- **Yayımlanmış v1.4.3 (M12):** Roblox erişimini açan her kullanıcının oturum çerezi, yoldaki herhangi bir geçerli sertifikayla okunabilir. Düzeltme hazır ama yayımlanmadı. Her geçen gün risk sürüyor.
- **D12 + D13:** Windows 11 kullanıcısı "DNS şifreli" görürken düz ya da ISS DNS'inde kalabilir. Bu, aracın ana vaadini sessizce boşa çıkarır. D12'deki `netsh add` davranışı Windows'ta bir kez doğrulanmalı.
- **`gelistirme` ile `main` arasındaki fark büyüyor:** 13 commit ve ~2.800 satır. Birleştirme ne kadar gecikirse saha testi o kadar zorlaşır, günlük ajanın yeni işleri de birleşmemiş kodun üzerine yığılır.
- **M10:** Discord için proxy tipi güvenlik duvarında hâlâ hiçbir yol yok.

## 2026-12-07 haftası

**İncelenen:** `main` `abe1ce9` (v1.4.2, PR #2 ile birleşmiş) · `gelistirme` `fe18179` (v1.4.3 + M3)

### Özet

Proje bir haftada ~2.000 satırdan ~7.800 satıra çıktı: DNS güvenlik kapısı, Tanı, testler ve Roblox yerel TLS relay'i (M11) `main`'e birleşti. Yurt ağında interneti kesen asıl hata (D7) giderildi ve 8 madde kapandı. **En önemli bulgu:** relay, gerçek Roblox sunucusunun sertifikasının hangi alan adına ait olduğuna bakmıyor (M12). Bu yüzden ağdaki biri, kendi alan adı için alınmış herhangi bir geçerli sertifikayla araya girip Roblox şifresini ve oturum çerezini okuyabilir. Relay yeni kurulan kök sertifikaya da dayandığı için güvenlik maddeleri (M12, U9, U11) bu haftanın önceliği.

### Bu hafta bildirilen eksikler

| ID | Öncelik | Kısa açıklama |
|---|---|---|
| M12 | 🔴 Yüksek | Relay, sunucu sertifikasını gerçek adla (SAN) eşleştirmiyor; herhangi bir geçerli sertifika kabul ediliyor. |
| U9 | 🔴 Yüksek | `%ProgramData%\NewWRLDPI` korumasız: önceden bırakılan `root.pfx` güvenilen köke kurulur, `dns-yedek.ini` kullanıcı tarafından değiştirilebilir. |
| U11 | 🟠 Orta | Roblox erişimi kapatılınca kök CA (5 yıl, ad kısıtlamasız) güvenilen köklerde kalıyor. |
| D9 | 🟠 Orta | Elle yazılmış 1.1.1.1/8.8.8.8 "bizim" sayılıyor; geri alınca kullanıcı ISS DNS'ine düşüyor. |
| D10 | 🟠 Orta | `dns-doh.ps1` sınama ve yedek olmadan DNS'i değiştiriyor; README bunu ilk adım olarak öneriyor. |
| K7 | 🟠 Orta | Release notundaki Roblox adımları (önce servis, sonra Başlat) çalışmaz. |
| M13 | ⚪ Düşük | `ipv6=1` + `roblox_relay=1` birlikteyken filtre IPv6'yı tamamen dışlıyor. |
| M14 | ⚪ Düşük | Relay'de istemci zaman aşımı, SNI izin listesi, yaprak sertifika sınırı yok; ThreadPool bloke ediliyor. |
| D11 | ⚪ Düşük | DNS geri alma, Windows 11'in kendi DoH kayıtlarını da siliyor. |
| U10 | ⚪ Düşük | Relay açıkken Tanı, hosts'taki 127.0.0.1'i "DNS sinkhole" sanıyor. |

### Ne değişti

- **Kapandı (8):** U1, U2, K1 (`main`'e 12-03/04'te birleşmişti, liste geç kalmıştı), D2, D3, D7, U8 (PR #2), K4 (README artık koda uyuyor).
- **Önceliği düştü:** M1, M2 🔴→🟠. Çözümleri `main`'de ama varsayılan olarak kapalı (`ipv6=1`, `multi_segment=1`). Kalan iş saha doğrulaması.
- **Durumu değişti:** M3 → "çözüm gelistirme dalında". M11: temel çözüm `main`'de; saha testi ve M12 giderilene kadar açık.

| Hafta | Açık | Kapanan (toplam) | Yeni |
|---|---|---|---|
| 2026-12-02 (ilk liste) | 28 | 0 | 28 |
| 2026-12-07 öncesi (etkileşimli oturumlar) | 31 | 2 | 5 |
| **2026-12-07 (bu analiz)** | **33** | **10** | **10** |

Açık sayısının artması kod büyümesinden geliyor: yeni maddelerin 7'si bu hafta eklenen relay ve DNS kodunda bulundu.

### gelistirme dalı incelemesi

CI (build + test) `gelistirme`'deki son beş gönderimin hepsinde başarılı. C# 5 dışı sözdizimi bulunmadı.

| Commit | Madde | Hüküm |
|---|---|---|
| `fe18179` | M3 otomatik TTL (`auto_ttl=1`, varsayılan kapalı) | **Birleştirilebilir.** SYN-ACK'i yalnızca dinleyen (SNIFF) üçüncü tutamaç paket bekletmiyor. `AutoTtlTable` kilitli ve boyut sınırlı, dizi erişimleri sınır denetimli. Kapalıyken davranış değişmiyor. Not: TTL atlandığında ve tek yöntem `ttl` ise o bağlantıya hiç sahte paket gitmez. Bu bilinçli ve günlükte sayılıyor. |
| `6d3e6ba` | M11 v1.4.3: `clientsettingscdn` takma adı + Host yeniden yazma | **Birleştirilebilir, takip düzeltmesi önerilir.** `HostRewriter` yalnızca Host başlığını değil, istemci→sunucu akışının **tamamını** tarıyor. (1) Gövdede de geçen adı 3 bayt kısaltır, `Content-Length` bozulur. (2) Bir okuma parçası `clientsettingscdn…` adının ön ekiyle biterse (ör. gövdenin son baytı `c`) o baytlar bir sonraki okumaya kadar bekletilir ve istek askıda kalabilir. Bu API GET kullandığı için bugün sorun çıkması beklenmiyor. **Beklenen düzeltme:** `HostRewriter` her isteğin yalnızca başlık bloğunda (`\r\n\r\n`'e kadar) çalışsın ya da yalnızca `Host:` satırını değiştirsin; gövdeyi olduğu gibi geçirsin. Ayrıca M12 düzeltmesi bu yolda sertifikayı `sni` değil `outHost` (`clientsettings.roblox.com`) adına göre doğrulamalı. |
| — | Günlük | `GELISTIRME-GUNLUGU.md` tablosunda v1.4.3 (`6d3e6ba`) kaydı yok. Günlük ajan bir satır eklemeli. |

**Proje sahibi için: `gelistirme`'yi `main`'e birleştirmeden önce Windows'ta denenecekler**

1. `test.ps1` → tümü geçmeli (181 test).
2. `config.ini`'ye `auto_ttl=1` (Genel profil, `fake_method=ttl`): günlükte "Otomatik TTL aktif" görünmeli. Engelli siteler açılmalı. Durdurunca "kullanılan N" satırında N > 0 olmalı.
3. `roblox_relay=1` ile Roblox Player'ı kurup açın: "Critical Error" çıkmamalı. Günlükte `clientsettingscdn … -> clientsettings` satırı görünmeli.
4. Durdur ve "Servisi kaldır" sonrası: `C:\Windows\System32\drivers\etc\hosts` içinde `NewWRLDPI-Roblox` bloğu, `certlm.msc` → Güvenilen Kök'te "NewWRLDPI Local Root" kalmamalı.
5. Roblox kapalıyken (`roblox_relay=0`) normal sitelerde v1.4.2 ile fark olmamalı.

### Riskler

- **M12 + U9 + U11 (kök CA zinciri):** Relay makineye güvenilen bir kök sertifika kuruyor. Sunucu tarafı doğrulaması zayıf (M12), kök dosyası önceden bırakılabiliyor (U9) ve özellik kapatılınca kök kalıyor (U11). Roblox kullanıcılarının çoğu çocuk/genç; hesap ve oturum çalınması doğrudan zarar. Relay varsayılan kapalı olsa da yurtlar için önerilen yol bu olduğundan kullanıcı sayısı artacak.
- **D10:** README'nin ilk önerdiği betik, yurt ağında interneti kesen eski davranışı (D7) geri getiriyor.
- **D1:** Windows 10 kullanıcıları DNS kaçırmasına karşı hâlâ korumasız. Yerel DoH (D8) gelene kadar sürer.
- **M10:** Discord için proxy tipi güvenlik duvarında hiçbir yol yok. Kullanıcı beklentisi Discord yönünde büyüyor.
