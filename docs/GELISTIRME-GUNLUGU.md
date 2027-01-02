# NewWRLDPI — Geliştirme Günlüğü

Günlük ajanın `gelistirme` dalında [EKSIKLER.md](EKSIKLER.md) maddeleri için yaptığı işler.
En yeni kayıt en üsttedir.

| Madde | Durum | Tarih | Commit |
|---|---|---|---|
| M9 | Kısmen (kısmi gönderim + `Interlocked` sayaçlar; paket başına tampon ayırma kaldı) | 2027-01-02 | M9: kismi gonderimde orijinali yeniden gonderme, sayaclar Interlocked |
| K3 (betik kısmı) | Kısmen (`build.ps1` SHA256 denetimi; `/warn:2` iş akışı tarafı proje sahibinde) | 2027-01-01 | K3: build.ps1 WinDivert 2.2.2 SHA256 denetimi |
| U16 | Çözüldü | 2026-12-31 | U16: profil varsayilanini config.ini'ye kilitleme |
| U15 | Çözüldü | 2026-12-30 | U15: DNS geri alma ve servis kur/kaldir is parcaciginda |
| M7 takibi (haftalık inceleme) | Çözüldü (yalnızca son 3 sn'de istek gönderilen akış) | 2026-12-29 | M7: RST suzmeyi yakin zamanda istek gonderilen akislarla sinirla |
| M7 | Çözüldü (varsayılan kapalı, `drop_injected=1`) | 2026-12-28 | M7: gelen sahte RST ve HTTP 30x suzme |
| M6 | Çözüldü (istek tespiti doğrudan; Host bölmesi varsayılan kapalı, `http_host_split=1`) | 2026-12-27 | M6: port 80'de yalnizca HTTP istegini bol, Host'a gore bolme |
| U14 | Çözüldü | 2026-12-26 | U14: bayat Roblox hosts blogunu pencere, tarama, test ve Tanida temizle |
| M15 | Çözüldü | 2026-12-25 | M15: bolmede FIN ve PSH yalnizca son parcada |
| D14 | Çözüldü | 2026-12-24 | D14: DNS kilidini Administrators ve SYSTEM ACL ile olustur |
| U13 | Çözüldü | 2026-12-23 | U13: tarama surerken Tani ve DNS geri almayi kilitle |
| D9 (haftalık inceleme düzeltmesi) | Çözüldü | 2026-12-22 | D9: otomatik kurtarmada isaretli genel DNS'i geri yazma |
| D11 | Çözüldü | 2026-12-21 | D11: geri almada Windows DoH kayitlarini koru |
| D9 | Çözüldü | 2026-12-20 | D9: elle yazilan genel DNS yedekte korunur ve geri yazilir |
| U10 | Çözüldü | 2026-12-19 | U10: Tani relay yonlendirmesini sinkhole saymasin |
| U12 | Çözüldü | 2026-12-18 | U12: kok kurulamazsa hosts yazma |
| M13 | Çözüldü | 2026-12-17 | M13: ipv6 ve relay birlikteyken IPv6'yi filtreden dusurme |
| D13 | Çözüldü | 2026-12-16 | D13: ag kaniti olmadan DoH'u geri alma, serviste yeniden dene |
| D12 (+ M14 takibi: `GetLeaf` anahtarı) | Çözüldü | 2026-12-15 | D12: netsh DoH kaydini dogrula, GetLeaf anahtarini normallestir |
| M14 | Çözüldü | 2026-12-14 | M14: relay istemci zaman asimi, SNI izin listesi, yaprak siniri |
| U5 | Çözüldü | 2026-12-13 | U5: sc cikisini denetle, servis cikis kodu, sc failure |
| D10 | Çözüldü | 2026-12-12 | D10: dns-doh.ps1 exe --set-dns sarmalayicisi, README Once DNS |
| U11 (CI düzeltmesi) | Çözüldü (test; 3 commit) | 2026-12-11 | U11: ad kisitlamasi testini yalnizca koke guvenen zincir motoruyla dogrula |
| U11 | Çözüldü | 2026-12-10 | U11: relay kapaliyken kok CA'yi kaldir, kok ad kisitlamali |
| K7 | Atlandı (yalnızca `release.yml` değişikliği; günlük ajana yasak) | 2026-12-10 | — |
| U9 | Çözüldü | 2026-12-09 | U9: ProgramData klasorunu koru, guvenilmeyen pfx/yedegi reddet |
| M12 (+ M11 v1.4.3 HostRewriter düzeltmesi) | Çözüldü | 2026-12-08 | M12: relay sunucu sertifikasini SAN adiyla esle |
| M11 v1.4.3 (clientsettingscdn takma adı) | Kuruldu (proje sahibi, saha testi bekliyor) | 2026-12-07 | `6d3e6ba` |
| M3 | Çözüldü (varsayılan kapalı, `auto_ttl=1`) | 2026-12-07 | M3: otomatik sahte paket TTL'i |
| M11 (Roblox relay, Aşama 2) | Kuruldu (`roblox_relay=1`; saha testi bekliyor) | 2026-12-07 | `ea26764` … `e7efe3d` (sürüm 1.4.0) |
| D7, D2, D3, U8 (D1/D5/U6 kısmen) | Çözüldü (`dns_mode=auto` varsayılan; Tanı) | 2026-12-06 | `f991011` … `4b9394c` (sürüm 1.3.0) |
| M2 | Çözüldü (varsayılan kapalı, `multi_segment=1`) | 2026-12-06 | M2: cok segmentli ClientHello takibi |
| M1 | Çözüldü (varsayılan kapalı, `ipv6=1`) | 2026-12-05 | M1: IPv6 TCP islemeyi ayarla ac |
| K1 | Çözüldü | 2026-12-04 | K1: test altyapisi ve PacketUtils testleri |
| U2 | Çözüldü | 2026-12-03 | U2: servisi Program Files'tan calistir |
| U1 | Çözüldü | 2026-12-02 | U1: tek ornek kilidi ekle |

---

## 2027-01-02 — M9 (kısmi): yarım kalan bölünmüş gönderim ve sayaçlar

**Değişenler**
- `src/PacketUtils.cs`: yeni saf yardımcı `SendUntilFailure<T>(IList<T>, Func<T,bool>)` — parçaları sırayla
  gönderir, ilk hatada durur, başarıyla gönderilen parça sayısını döndürür.
- `src/DpiEngine.cs`:
  - Yeni `SendSegments`: `TrySplitAndSend` ve `SendContinuation` bölünmüş segmentleri artık bununla gönderiyor.
    Hiçbir parça gidemezse `false` (eskisi gibi `Loop` orijinali değiştirmeden yollar). En az bir parça
    gittiyse `true`: orijinal **yeniden gönderilmez** (aynı baytlar bölünmemiş hâlde ikinci kez çıkıp DPI'a
    tam ClientHello göstermesin); eksik kısmı istemcinin TCP'si yeniden iletir, yeniden iletilen paket yine
    motordan geçip bölünür. İlk olay günlüğe bir kez "UYARI: bölünmüş paketin x/y parçası gönderildi…"
    olarak yazılır; toplam sayı `Stop`'ta "Yarım kalan bölünmüş gönderim: N" satırıyla (yalnızca N > 0 ise).
  - Tüm sayaçlar (`_processed`, `_modified`, `_faked`, `_multiSeg`, `_quicDropped`, `_autoTtl*`,
    `_injected*`) `Interlocked.Increment` ile artırılıp `Interlocked.Read` ile okunuyor (`Stop`, `Stats`).
- `tests/PacketUtilsTests.cs`: 4 yeni `SendUntilFailure` testi (hepsi gider, ilk hatada durur ve sonrakini
  denemez, ilk parça gidemezse 0, null/boş liste).
- Yeni `config.ini` anahtarı yok. Normal yolda (tüm gönderimler başarılı) davranış değişmedi.

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama ve testler derlendi, hata yok. 285 testten 270
geçti, 9 atlandı (WinDivert.dll), 6 başarısız (öncekiyle aynı `CertAuthority` / mono
`PlatformNotSupportedException`); yeni 4 test geçti.

**Windows'ta deneme**
1. `test.ps1`: tüm testler geçmeli (4 yeni `SendUntilFailure` testi dahil).
2. Varsayılan ayarlarla Başlat → birkaç site gezin → Durdur. "Motor durdu. İşlenen … bölünen …" satırı
   eskisi gibi çıkmalı, sayılar sıfırdan büyük olmalı; normal koşulda "Yarım kalan" satırı **çıkmamalı**.
3. Gönderim hatası elle üretilemiyor; gerçek hatada günlükte tek bir UYARI satırı görülmeli, sayfa birkaç
   yüz ms gecikmeyle (TCP yeniden iletimi) yine açılmalı.

**Riskler:** Kısmi hatada bağlantı, istemcinin yeniden iletim süresi (RTO, ~200 ms–1 sn) kadar bekler;
eskiden orijinalin hemen yeniden gönderilmesi bunu önlüyordu ama bölünmemiş ClientHello'yu DPI'a gösteriyordu.
`WinDivertSend`'in bir pakette başarısız olması zaten nadir.

**Kalan iş (M9):** her pakette yeni tampon ayrılması (`Split`, `BuildFake*`) değişmedi; paket yolunda
tampon havuzu daha riskli bir değişiklik, ayrı bir dilim olarak bırakıldı.

## 2027-01-01 — K3 (betik kısmı): WinDivert ikililerinin SHA256 denetimi

**Değişenler**
- `build.ps1`: `csc.exe` bulunduktan hemen sonra, derlemeden önce `native\x64\WinDivert.dll` ve
  `native\x64\WinDivert64.sys` için `Get-FileHash -Algorithm SHA256` alınır ve betiğe sabit yazılmış
  resmî 2.2.2-A değerleriyle karşılaştırılır. Dosya yoksa ya da değer uyuşmazsa `throw` (çıkış kodu 1):
  derleme durur; `paketle.ps1`, `guncelle.ps1` ve CI bu çıkış kodunu zaten denetliyor.
  Beklenen değerler: `WinDivert.dll` `C1E060EE…D7D9A2`, `WinDivert64.sys` `8DA08533…90DDC2`.
  Değerler `github.com/basil00/WinDivert/releases/download/v2.2.2/WinDivert-2.2.2-A.zip` arşivinden
  hesaplandı ve depodaki dosyalarla birebir aynı (x86 klasöründeki üç dosya da arşivle aynı; onlar
  dağıtılmadığı için denetlenmiyor).
- `README.md`: "Derleme" bölümüne denetim notu.
- Yeni `config.ini` anahtarı yok. C# değişikliği yok; `native/` ve iş akışı dosyalarına dokunulmadı.

**Derleme:** C# değişmedi. Betik yerelde PowerShell 7.4 ile ayrıştırıldı (0 hata); denetim bloğu
ayrıca çalıştırıldı: depodaki dosyalarla geçiyor, bir bayt eklenmiş DLL'de ve eksik `.sys`'de duruyor.
Windows PowerShell 5.1'de çalıştırılmadı (`[ordered]` ve `Get-FileHash` 4.0+ ile var).

**Windows'ta deneme**
1. `build.ps1`: "WinDivert 2.2.2 ikilileri doğrulandı (SHA256)." satırı görünmeli, derleme eskisi gibi bitmeli.
2. `native\x64\WinDivert.dll`'in bir kopyasını alıp dosyanın sonuna bir bayt ekleyin, `build.ps1`'i
   çalıştırın: "resmi WinDivert 2.2.2 dosyasi degil … Derleme durduruldu." ile durmalı. Dosyayı geri koyun
   (`git checkout native`).
3. CI'da "Derle (csc.exe)" adımının günlüğünde aynı doğrulama satırı görünmeli.

**Bilinen riskler / kalan iş:** `.gitattributes` yok; biri `core.autocrlf` ile ikilileri bozarsa artık
derleme durur (istenen davranış). K3'ün kalan kısmı `/warn:2` uyarı düzeyi. Bayrak `build.ps1`'de, ama
düzeyi yükseltmek CI'ı mevcut uyarılarla kırabilir ve bu ortamda csc yok; haftalık incelemeye bırakıldı.
Sıradaki madde: M9.

## 2026-12-31 — U16: profil varsayılanı config.ini'ye kilitlenmesin

**Değişenler**
- `src/AppConfig.cs`: `ExplicitOrNull<T>(value, profileDefault)` (saf; eşitse `null`) ve
  `SetStrategy(method, mode, reverse, pin)`. `pin=false` iken yöntem / bölme türü / ters sıra, seçili
  profilin `EngineOptions.ForProfile` varsayılanına eşitse `null` kalır (`ToLines` yazmaz); `pin=true`
  iken her durumda açık değer. `method`/`mode` `null` ise alan değişmez (eski "seçim yoksa dokunma").
- `src/MainForm.cs`: `SaveUiToConfig` üç alanı artık `_cfg.SetStrategy(..., _pinStrategy)` ile yazar.
  `_pinStrategy` (yeni alan) `FinishScan` çalışan yöntemi uygularken `true` olur (tarama sonucu açıkça
  yazılmaya devam eder); kullanıcı profili değiştirince (`ApplyProfileDefaults`) `false` olur.
- `README.md`: config.ini tablosunun üstüne bu üç anahtarın ne zaman yazıldığı notu.
- `tests/AppConfigTests.cs`: 3 yeni test (eşit → yazılmaz, eski dosyadaki eşit değer temizlenir, farklı →
  yazılır + gidiş-dönüş, `pin=true`, `null` seçim eski değeri korur).
- Yeni `config.ini` anahtarı yok.

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama ve testler derlendi, hata yok. 281 testten 266
geçti, 9 atlandı (WinDivert.dll), 6 başarısız (öncekiyle aynı `CertAuthority` / mono
`PlatformNotSupportedException`); yeni 3 test geçti.

**Windows'ta deneme**
1. `test.ps1`: tüm testler geçmeli.
2. `build\config.ini`'yi silin, pencereyi açıp profili "Vodafone" seçin, kapatın. Dosyada `fake_method`,
   `split_mode`, `reverse_frag` satırları **olmamalı**; yeniden açınca arayüz yine Vodafone varsayılanını
   (`seq,chksum`, ters sıra açık) göstermeli.
3. Yöntemi elle `ttl` yapıp kapatın: `fake_method=ttl` yazılmalı (varsayılandan farklı).
4. Eski sürümün yazdığı `split_mode=both` / `reverse_frag=0` içeren bir dosyayla (profil Genel) pencereyi
   açıp kapatın: iki satır silinmeli.
5. "Otomatik bul" bir yöntem bulduğunda üç satır da (varsayılana eşit olsa bile) yazılmalı.

**Bilinen riskler / kalan iş:** Sabitleme yalnızca o pencere oturumunda geçerli: tarama sonucu profil
varsayılanına eşitse, sonraki açılıştaki ilk kayıtta satırlar silinir. Etkin davranış aynı kalır; yalnızca
ileride o profilin varsayılanı değişirse kullanıcı tarama sonucu yerine yeni varsayılanı alır (U16'nın
amacıyla uyumlu). `split` (sabit pozisyonlar) hâlâ her kayıtta yazılıyor; maddenin kapsamı dışında.
Sıradaki madde: K3 (betik kısmı, `build.ps1` SHA256 denetimi).

## 2026-12-30 — U15: DNS geri alma ve servis kur/kaldır arayüzü dondurmasın

**Değişenler** (yalnızca `src/MainForm.cs` ve `README.md`)
- `_busyOp` alanı (UI iş parçacığında okunur/yazılır).
- `ResetDnsAsync` (yeni): "DNS'i geri al" `DnsHelper.ResetDns()`'i artık `ThreadPool`'da çağırır.
  Başarıda eskisi gibi yalnızca günlüğe yazar; hata olursa ayrıca hata penceresi açılır.
- `ServiceAction`: `SaveUiToConfig` ve gerekiyorsa `StopEngine` UI iş parçacığında (eskisi gibi,
  senkron) çalışır, sonra `ServiceControl.Install/Uninstall` `ThreadPool`'a gider. Sonuç penceresi ve
  günlük satırı eskisi gibi. Tarama sürerken çağrılırsa reddeder (düğme zaten kilitliydi, ikinci kontrol).
- `BeginBusy` / `EndBusyAsync` (yeni): işlem süresince `_btnDnsReset`, `_btnServiceInstall`,
  `_btnServiceRemove`, `_btnStart`, `_btnScan`, `_btnBackground`, `_btnDiag` kilitli, durum satırı
  "DNS geri alınıyor…" / "servis kuruluyor…" / "servis kaldırılıyor…". Bitince `BeginInvoke` ile
  düğmeler o anki duruma (motor açık mı, Tanı sürüyor mu) göre açılır, sonuç `AppendLog` + `MessageBox`.
- `FormClosing`: işlem sürerken kullanıcı kapatırsa (`CloseReason.UserClosing`) kapanma iptal edilir ve
  günlüğe "İşlem sürüyor" yazılır; Windows kapanışı gibi diğer nedenler engellenmez.
- `StartEngine`, `RunDiag`, `RunScan` `_busyOp` iken başlamaz; `StopEngine` ve Tanı bitişi işlem
  sürerken Başlat / Otomatik bul / Tanı'yı yeniden açmaz.
- `README.md`: "Otomatik bul" maddesinin altına kilit ve kapanma davranışı eklendi.
- Yeni `config.ini` anahtarı yok. Test eklenmedi (yalnızca WinForms kodu; saf fonksiyon yok).

**Derleme:** yerelde mono `mcs -langversion:5` ile tüm `src/*.cs` derlendi, hata yok.

**Windows'ta deneme**
1. Pencerede "DNS'i geri al": pencere donmamalı, durum satırı "DNS geri alınıyor…" yazmalı, düğmeler
   kilitlenmeli; bitince günlükte sonuç satırı çıkmalı ve düğmeler açılmalı.
2. Hemen ardından (işlem sürerken) pencereyi X ile kapatmayı deneyin: kapanmamalı, günlükte
   "İşlem sürüyor" görünmeli; bitince kapanabilmeli.
3. "Servis olarak kur" (motor açıkken de): motor durmalı, pencere 20 sn'ye kadar yanıt vermeye devam
   etmeli, sonunda "Servis kuruldu ve baslatildi" penceresi çıkmalı. "Servisi kaldır" için aynısı.
4. Motor açıkken "DNS'i geri al" ve işlem sürerken "Durdur": Başlat işlem bitene kadar kilitli kalmalı.

**Bilinen riskler / kalan iş:** Motor açıkken istatistik olayı durum satırını "çalışıyor — …" ile
üzerine yazabilir (yalnızca görüntü). Tanı sürerken "DNS'i geri al" eskisi gibi serbest (DnsHelper'ın
kilidi korur). Sıradaki madde: U16.

## 2026-12-29 — M7 takibi: RST süzmeyi istek penceresiyle sınırla

**Neden:** HAFTALIK-ANALIZ 2026-12-28, `9d64e83` için "takip önerilir" dedi: Linux sunucuları soketi
olmayan bağlantıya gönderdikleri RST'de IP kimliğini 0 yazar, yani `ip.Id < 16` sezgisi tek başına gerçek
RST'leri de düşürüp eski keep-alive bağlantılarını saniyelerce asılı bırakıyordu.

**Değişenler**
- `src/RecentRequests.cs` (yeni): `RecentRequestTable` — kilitli, 4096 kayıtla sınırlı tablo; anahtar
  IPv4 uzak adres + uzak port + yerel port (`FlowKey`, giden/gelen yönüne göre). `Remember` (giden),
  `IsRecent` (gelen, `WindowMs = 3000`, TickCount taşmasına dayanıklı; süresi dolan kayıt silinir,
  dolunca önce budanır, yine doluysa temizlenir).
- `src/DpiEngine.cs`: RST işleyicisi açılınca `_injectWatch=true`. `TrySplitAndSend` ClientHello (443) ya da
  HTTP isteği (80) gördüğünde, bölme/sahte paket uygulansın uygulanmasın, akışı tabloya yazar (hata paketi
  etkilemez). `InjectedLoop` artık imzaya uyan paketi yalnızca `IsRecent` doğruysa düşürür, değilse iletir;
  bu sayı `_injectedNoRequest` olarak durdurma satırına eklendi. Başlatma günlüğü pencereyi yazıyor.
- `README.md`: `drop_injected` satırı yeni davranış ve kalan riskle güncellendi.
- `tests/RecentRequestsTests.cs` (yeni, 4 test), `tests/TestRunner.cs`, `test.ps1` (`RecentRequests.cs` test
  kaynaklarına eklendi).

**config.ini:** yeni anahtar yok; `drop_injected=0` varsayılanı değişmedi.

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama ve testler derlendi, hata yok. 278 testten 263
geçti, 9 atlandı (WinDivert.dll), 6 başarısız (öncekiyle aynı `CertAuthority` /
`PlatformNotSupportedException`); yeni 4 test geçti.

**Windows'ta test**
1. `test.ps1`: tüm testler geçmeli.
2. `drop_injected=1` ile Başlat: günlükte "…yalnizca son 3 sn icinde istek gonderilen baglantilar" yazmalı.
3. Normal gezinme (Cloudflare'li siteler dahil) birkaç dakika: sekmeler asılmamalı. Durdurunca
   "Sahte RST / HTTP 30x: dusurulen N, … iletilen M (bunlarin K tanesi …)" satırına bakın; K, eski sürümde
   yanlışlıkla düşürülecek gerçek RST sayısıdır.
4. Engelli siteyi (`fake_desync=0`) `drop_injected=0/1` ile karşılaştırın: 1 iken anında RST yerine bağlantı
   kuruluyor ya da zaman aşımına gidiyorsa enjeksiyon hâlâ yakalanıyor demektir (N > 0).

**Bilinen riskler / kalan iş:** Port 80'de yeniden kullanılan keep-alive bağlantısına yeni istek gönderildiği
anda sunucu RST'lerse o RST de düşer (README'de yazıyor). Yerel adres anahtarda yok (aynı uzak adres+port
çiftine iki yerel arayüzden aynı yerel portla bağlantı pratikte olmaz). DPI enjeksiyonu 3 sn'den geç gelirse
düşürülmez (eski davranışa göre daha az agresif, güvenli taraf). IPv6 yine kapsam dışı.

## 2026-12-28 — M7: gelen sahte RST / HTTP 30x süzme (günlük ajan)

**Madde:** M7 (Önerilen sıra 6, "kalan orta"nın ilki). Sıra 4 (M1/M2 varsayılanı) saha doğrulaması,
sıra 5 (D1 + D8) `gelistirme` `main`'e birleşmeden başlanmamalı → atlandı. Önceki CI (`d0ccdd5`, M6)
**başarılı**; HAFTALIK-ANALIZ'de `gelistirme` için bekleyen düzeltme yok.

**Ne değişti**
- `src/PacketUtils.cs`: yeni saf `LooksLikeInjectedBlock(packet, len)` ve `IsLocalIPv4(a, b)`, sabit
  `MaxInjectedIpId = 15`. Koşulların hepsi gerekir: IPv4 + TCP, IP kimliği 0–15, kaynak port 80/443,
  kaynak yerel/özel değil (0/8, 10/8, 127/8, 169.254/16, 172.16/12, 192.168/16), ve RST bayrağı ya da
  (yalnızca port 80) yük `HTTP/1.x 30` ile başlıyor. Tüm erişimler IP toplam uzunluğu / `len` ile sınırlı.
- `src/EngineOptions.cs`: `DropInjected` (varsayılan `false`), `BuildInjectedFilter()` (aynı koşullar
  WinDivert diliyle; `>=`/`<=`/`not (`/CIDR yok, aralıklar De Morgan biçiminde, yük baytları
  `tcp.Payload[i]` ondalık), `Describe()` sonuna `  rst-suz`.
- `src/DpiEngine.cs`: dördüncü isleyici `_rstHandle` + `InjectedLoop`. Filtreye uyan paket kullanıcı
  modunda bir kez daha `LooksLikeInjectedBlock` ile denetlenir; uyarsa yeniden gönderilmez (düşer),
  uymazsa / hata olursa değiştirilmeden iletilir. İşleyici açılamazsa yalnızca uyarı (QUIC gibi), motor
  çalışmaya devam eder. `Stop` kapatır ve "düşürülen / iletilen" sayısını yazar.
- `src/AppConfig.cs`: `drop_injected` okuma/yazma, `ToEngineOptions` aktarımı. README config tablosu.
- Testler: yeni `tests/InjectedBlockTests.cs` (10 test: kimlik sınırı, yerel kaynaklar, portlar, 302/301
  düşer 200/404 geçer, 443'te yük bakılmaz, bozuk/kısa/IPv6/UDP paket, rastgele bayt, filtre metni);
  `tests/AppConfigTests.cs` 1 yeni; `tests/EngineOptionsTests.cs` WinDivert derleme testine yeni filtre.

**config.ini:** yeni `drop_injected=0` (varsayılan kapalı). Otomatik tarama bu ayarı kullanmaz.

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi, hata yok.
Mono'da 274 testten 259 geçti, 9 atlandı (WinDivert.dll), 6 başarısız (öncekiyle aynı `CertAuthority`
/ `PlatformNotSupportedException`); yeni 11 test geçti. Yeni filtrenin WinDivert'çe derlendiği (özellikle
`tcp.Payload[i]` ve `ip.Id <` sözdizimi) yalnızca CI / `test.ps1` ile doğrulanır.

**Windows'ta test**
1. `test.ps1`: tüm testler geçmeli ("tüm bayrak bileşimleri WinDivert ile derlenir" testi yeni filtreyi de
   derliyor; başarısızsa motor yine açılır ama "Gelen sahte RST süzme başlatılamadı (87)" uyarısı çıkar).
2. `config.ini`'ye `drop_injected=1` ekleyip Başlat: günlükte "Gelen sahte RST / HTTP 30x süzme aktif"
   ve "Strateji:" satırı `rst-suz` ile bitmeli. Normal siteler ve Discord açılmalı.
3. Engelli bir siteye yalnızca bölme kapalıyken (`fake_desync=0`, `split=` ile) bağlanıp sonucu
   `drop_injected=0` ile karşılaştırın: RST ile anında kopma yerine bağlantı kuruluyor ya da zaman aşımına
   gidiyorsa DPI RST'si düşürülüyor demektir. Durdurunca günlükte "düşürülen N" sayısına bakın.
4. Wireshark (`tcp.flags.reset==1 and ip.id < 16`): görülen RST'ler tarayıcıya ulaşmamalı.

**Riskler / kalan iş:** Linux sunucuların bir kısmı DF'li paketlerde IP kimliği 0 kullanır; böyle bir
sunucunun gerçek RST'si düşer ve bağlantı uygulamanın zaman aşımına kadar asılı kalır (internet kesilmez,
tek bağlantı yavaş kapanır). IPv6 süzülmez (IPv6'da kimlik alanı yok). DPI kimliği 15'ten büyük seçiyorsa
etkisiz. HTTP 200 ile gönderilen uyarı sayfaları süzülmez. Sıradaki: kalan orta maddeler (D4, U3, M5, K3).

## 2026-12-27 — M6: port 80'de yalnızca HTTP istekleri, Host'a göre bölme (günlük ajan)

**Madde:** M6 (Önerilen sıra 3; sıra 0-2 bitti). Önceki CI (`f4c588e`, U14) **başarılı**;
HAFTALIK-ANALIZ'de `gelistirme` için bekleyen başka düzeltme yok.

**Ne değişti**
- `src/PacketUtils.cs`: yeni saf `LooksLikeHttpRequest(packet, p)`: yük büyük harf bir HTTP
  yöntemi + boşlukla (`GET `, `POST `, `HEAD `, `PUT `, `DELETE `, `OPTIONS `, `PATCH `, `CONNECT `,
  `TRACE `) başlıyor mu. Yeni saf `FindHttpHost(packet, p, out nameLen)`: başlıklar bölümünde
  (ilk satırdan sonra, boş satıra kadar) büyük/küçük harf duyarsız `Host:` satırını bulur, boşluk/sekme
  atlar, değerin yük-içi ofsetini ve bu paketteki uzunluğunu verir (CR/LF ya da paket sonunda biter);
  yoksa -1. Tüm erişimler `packet.Length` ve yük sonuyla sınırlı.
- `src/DpiEngine.cs` `TrySplitAndSend`: `isHttp80` artık `DstPort == 80 && LooksLikeHttpRequest`.
  `only_handshake=1` (varsayılan) iken port 80'de istek gövdesi / yükleme verisi / devam segmentleri
  bölünmez, olduğu gibi gider (hata düzeltmesi, doğrudan). `only_handshake=0` davranışı değişmedi.
  `HttpHostSplit` açıksa ve istekte Host bulunursa kesimler Host değerinin başı + ortası olur; SNI ve
  sabit pozisyon aranmaz. Bulunamazsa eski yol (sabit pozisyonlar; `sni` modunda bölme yok).
- `src/EngineOptions.cs`: yeni `HttpHostSplit` (varsayılan `false`), `Describe()` sonuna `  http-host`.
  `src/AppConfig.cs`: `http_host_split` okuma/yazma, `ToEngineOptions` aktarımı.
- Testler: `tests/PacketUtilsTests.cs` 7 yeni (istek tespiti, Host ofseti/uzunluğu, harf/sekme,
  gövdedeki/ilk satırdaki Host sayılmaz, kesik değer, rastgele yükte çökmeme);
  `tests/AppConfigTests.cs` 1 yeni (varsayılan, okuma, motora geçiş, gidiş-dönüş). README config tablosu.

**config.ini:** yeni `http_host_split=0` (varsayılan kapalı). Otomatik tarama bu ayarı kullanmaz.

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi, hata yok.
Mono'da 263 testten 248 geçti, 9 atlandı (WinDivert.dll), 6 başarısız (öncekiyle aynı `CertAuthority`
/ `PlatformNotSupportedException`); yeni 8 test geçti.

**Windows'ta test**
1. `test.ps1`: tüm testler geçmeli.
2. Motoru varsayılan ayarlarla başlatın; `http://` bir siteye (örn. engelli bir HTTP adresi) gidin:
   eskisi gibi açılmalı. Durdurunca günlükteki "bolunen" sayısı, büyük bir dosyayı HTTP ile yüklerken
   (ya da indirirken) eskisine göre artmamalı — yalnızca istek paketleri bölünür.
3. `config.ini`'ye `http_host_split=1` ekleyip yeniden başlatın: günlükteki "Strateji:" satırı
   `http-host` ile bitmeli; HTTP siteleri açılmalı. Wireshark'ta (`tcp.port==80`) istek paketinin
   alan adı ortasından iki (Host başı + ortası → üç) segmente bölündüğü görülmeli.
4. `split_mode=sni` + `http_host_split=1`: HTTP isteği de bölünmeli (önceden bölünmüyordu).

**Riskler / kalan iş:** Küçük harf yöntemle (`get /`) ya da istek satırı ikinci segmentte başlayan
(ardışık/pipelined isteklerin sonrakiler) istekler artık "istek" sayılmaz ve `only_handshake=1` iken
bölünmez; HTTP/1.1 istemcileri yöntemi büyük harf yazar. Host bölmesi sahte paket göndermez (sahte
paket hâlâ yalnızca TLS için). Sıradaki: **M1**, **M2** varsayılanı açmak saha doğrulaması bekliyor
(proje sahibinin işi); **D1 + D8** `gelistirme` `main`'e birleşmeden başlanmamalı → sonraki kodlanabilir
iş "Kalan orta" grubundan **M7** (gelen RST/302 süzme).

## 2026-12-26 — U14: bayat Roblox hosts bloğu temizliği (günlük ajan)

**Madde:** U14 (Önerilen sıra 2; sıra 0-1 bitti). Önceki CI (`70d83c9`, M15) **başarılı**;
HAFTALIK-ANALIZ'de `gelistirme` için bekleyen başka düzeltme yok (D9 düzeltmesi 12-22'de yapıldı).

**Ne değişti**
- `src/RobloxRelayHost.cs`: yeni `RecoverStaleHosts(log)`: yalnızca hosts bloğunu kaldırır (kök
  sertifikaya dokunmaz), kaldırdıysa `true`; hata günlüğe yazılır, yutulur. `RecoverIfBroken` artık
  bunu çağırıyor (davranışı aynı). Çağıranın tek örnek kilidini tutması gerekir.
- `src/MainForm.cs`: `Shown` önce (UI iş parçacığında, kilit iş parçacığında tutulup Başlat'la yarışmasın
  diye) yeni `RecoverStaleRelayHosts()`'u çağırır: pencerede motor yoksa ve `InstanceLock.TryAcquire()`
  başarılıysa bloğu kaldırır, kilidi bırakır. `RunScan` kilidi aldıktan hemen sonra; `RunConnTest` ve
  `RunDiag` kilit yoklaması başarılıysa (başka motor yok) bırakmadan önce aynı temizliği yapar. Kilit
  doluysa (servis/arka plan relay'i çalışıyor olabilir) hosts'a dokunulmaz.
- `src/NetDiag.cs`, `src/SinkholeDetector.cs`: yeni `Sinkhole.HostsStale`. `Run`, blok uygulanmışsa
  `IPGlobalProperties.GetActiveTcpListeners()` ile 127.0.0.1/0.0.0.0:443'te dinleyen arar (yeni saf
  `IsRelayListening`; liste okunamazsa "dinleyen var" sayılır, eski U10 davranışı). Dinleyen yoksa satır
  "bayat hosts bloğu (relay çalışmıyor)", sinkhole sayılmaz, TCP 443 DoH adresiyle ölçülür; özete
  `ozet.hosts_bayat` satırı, ağ temizse öneri bayat bloğu gösterir. `ozet.relay` yalnızca canlı relay için.
- `tests/NetDiagTests.cs`: `IsRelayListening` ve bayat blok özeti/Render testleri. README: Tanı ve
  Roblox erişimi bölümlerine birer not.
- Beklenenden sapma: madde `RecoverIfBroken` çağrılmasını öneriyordu; o yol `roblox_relay=0` için kök
  sertifikayı da kaldırır. Kutu işaretliyken her pencere açılışında kökü silip yeniden kurmamak için
  pencere/tarama/test/Tanı'da yalnızca hosts temizlenir; kök temizliği eskisi gibi Başlat'ta.

**config.ini:** yeni anahtar yok (hata düzeltmesi).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama ve test derlemesi doğrulandı (hata yok).
Testler mono'da: 255 testten 240 geçti, 9 atlandı (WinDivert.dll), 6 başarısız — altısı da
`CertificateRequest` (mono'da `PlatformNotSupportedException`) ve değişiklikten önce de aynı; yeni 2 test geçti.

**Windows'ta test**
1. `test.ps1`: tüm testler geçmeli.
2. `roblox_relay=1` ile arka planda başlatın (`Arka planda çalıştır`), Görev Yöneticisi'nden süreci
   kapatın. `C:\Windows\System32\drivers\etc\hosts`'ta `# NewWRLDPI-Roblox basla` bloğu kalmış olmalı.
3. Pencereyi açın: günlükte "Önceki çalışmadan kalan Roblox hosts yönlendirmesi temizlendi" yazmalı,
   blok hosts'tan silinmiş olmalı; `www.roblox.com` tarayıcıda (Başlat'sız) eski davranışına dönmeli.
4. Bloğu elle geri koyun (2. adımı tekrarlayın, pencere açıkken): "Otomatik bul" artık her adayda
   `roblox:BAGLANAMADI` vermemeli; "Bağlantıyı test et" ve Tanı da başlamadan aynı satırı yazmalı.
5. Servis `roblox_relay=1` ile kuruluyken pencereyi açın / Tanı çalıştırın: hosts bloğu **silinmemeli**,
   Tanı `hosts → yerel relay (engel değil)` demeli. "Bayat hosts bloğu" satırı ancak temizlik
   yapılamadığında (kilit dolu ama relay ölü, ya da hosts yazılamadı) görünür.

**Riskler / kalan iş:** Windows DNS istemcisi hosts değişikliğini kendisi okur; tarayıcının kendi DNS
önbelleği birkaç saniye eski 127.0.0.1'i tutabilir. Arka plan sürecinin düzgün kapatılması (U3/D5)
ayrı madde. Sıradaki: **M6** (port 80'de yalnızca istek paketlerini böl).

## 2026-12-25 — M15: bölmede FIN/PSH yalnızca son parçada (günlük ajan)

**Madde:** M15 (Önerilen sıra 1: U13 ✓, D14 ✓, M15). Önceki CI (`f52fe04`, D14) **başarılı**;
HAFTALIK-ANALIZ'de `gelistirme` için bekleyen başka düzeltme yok.

**Ne değişti** (`src/PacketUtils.cs`)
- `Split`: TCP bayrakları artık her parçaya olduğu gibi kopyalanmıyor. Yeni saf
  `SegmentFlags(flags, isLast)`: son parça (en yüksek sıra numaralı, yükün sonunu taşıyan)
  orijinal bayrakları aynen taşır; önceki parçalarda **FIN (0x01)** ve **PSH (0x08)** temizlenir.
  Bayrak, sağlama toplamı hesaplanmadan önce yazılır. `ReverseFrag` (ters sıralı gönderim)
  yalnızca listeyi ters çevirdiği için bayrak doğru parçada kalır; `DpiEngine`'e dokunulmadı.
- Yeni saf `CanSplitFlags(flags)`: **SYN** (veri taşıyan TFO) ya da **RST** bayraklı paket
  bölünmez, `Split` `null` döner → çağıran paketi değiştirmeden gönderir (mevcut geçirme davranışı).
- `tests/PacketUtilsTests.cs`: `CheckSegments` artık bayrakları ayrı denetliyor (son parça orijinal,
  öncekiler `& ~0x09`; eski testlerdeki PSH+ACK paketleri bununla doğrulanıyor). Yeni testler:
  FIN+PSH+ACK'lı HTTP paketi 3 parçaya bölünür, ilk ikisi yalnızca ACK, sonuncusu 0x19 (WinDivert.dll
  gerekir; Windows CI'da koşar); SYN/SYN+ACK/RST/RST+ACK bölünmez; `SegmentFlags` ve `CanSplitFlags`
  saf testleri.

**config.ini:** yeni anahtar yok (hata düzeltmesi; normal ClientHello'da FIN olmadığından
yalnızca PSH'nin ilk parçalardan kalkması fark eder — işletim sistemlerinin TSO'da yaptığıyla aynı).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi, hata yok.
Mono'da 253 testten 238 geçti, 9 atlandı (WinDivert.dll), 6 başarısız (öncekiyle aynı, yalnızca
mono'da desteklenmeyen `CertAuthority` API'si).

**Windows'ta test**
1. `test.ps1`: tüm testler geçmeli, özellikle "Split: FIN ve PSH yalnizca son parcada (M15)".
2. `only_handshake=0` ile Başlat; birkaç HTTP (port 80) sitesi ve normal HTTPS siteleri açın,
   indirme/sayfa sonu kesilmemeli. İsterseniz Wireshark'ta `tcp.flags.fin==1 && tcp.len>0`
   ile bölünmüş paketlerde FIN'in yalnızca son parçada olduğunu görün.
3. Varsayılan ayarlarla Discord/hedef siteler eskisi gibi açılmalı (davranış değişmemeli).

**Bilinen riskler:** İlk parçalardan PSH'nin kalkması bazı DPI'ların davranışını teorik olarak
değiştirebilir (pratikte beklenmez). SYN/RST'li paketler artık bölünmüyor; bunlar zaten nadir.

**Kalan iş / sıradaki:** **U14** (bayat Roblox hosts bloğunu açılışta / taramadan önce temizle),
ardından **M6**.

---

## 2026-12-24 — D14: süreçler arası DNS kilidi açık ACL ile (günlük ajan)

**Madde:** D14 (Önerilen sıra 1: U13 ✓, D14, M15). Önceki CI (`40b808d`, U13) **başarılı**;
HAFTALIK-ANALIZ'de `gelistirme` için bekleyen başka düzeltme yok (D9 takibi 2026-12-22'de yapıldı).

**Ne değişti** (`src/DnsHelper.cs`)
- Yeni `BuildCrossProcessSecurity()`: Administrators (S-1-5-32-544) ve SYSTEM (S-1-5-18) için
  tam denetim `MutexSecurity`.
- Yeni `OpenOrCreateCrossProcess(name)`: `Global\NewWRLDPI.Dns` mutex'ini
  `Mutex(bool, string, out bool, MutexSecurity)` ile oluşturur. Nesne eski sürümün servisi
  tarafından varsayılan DACL ile oluşturulmuşsa (`UnauthorizedAccessException`) yalnızca
  `Synchronize | Modify`, o da olmazsa `Synchronize` hakkıyla açar (bekleme/bırakma için yeterli).
- `AcquireCrossProcess(Action<string> log)`: kilit açılamazsa ya da 20 sn'de alınamazsa artık
  sessiz kalmıyor, günlüğe "Uyarı: süreçler arası DNS kilidi …" yazıyor. Davranış eskisi gibi
  (yalnızca süreç içi kilitle devam; DNS işlemi engellenmez). `Apply`, `Teardown`,
  `RecoverIfBroken` kendi `log`'unu geçiriyor; `SetDns` ve `ResetDns` uyarıyı dönüş metnine
  ekliyor (`WithLockWarning`; GUI günlüğü / komut satırı çıktısı).
- `tests/DnsLockTests.cs` (yeni, `TestRunner`'a kayıtlı): ACL'de iki tam denetim kuralı;
  aynı adla ikinci açışın dolu kilidi bekleyip alamadığı. İkisi de yalnızca Windows'ta koşar
  (Linux/mono'da erken döner).

**config.ini:** yeni anahtar yok (hata düzeltmesi).

**Derleme:** yerelde mono `mcs -langversion:5` ile hem uygulama (winexe) hem test çalıştırıcı
derlendi, hata yok. Mono'da 249 testten 235 geçti, 8 atlandı, 6 başarısız (hepsi daha önce de
mono'da `PlatformNotSupportedException` veren `CertAuthority` testleri; Windows CI'da koşar).

**Windows'ta test**
1. `test.ps1`: tüm testler geçmeli (iki yeni `DnsHelper.*CrossProcess*` testi dahil).
2. "Servis olarak kur" ile servisi kurun (servis mutex'i SYSTEM olarak oluşturur). Servis
   çalışırken pencereden "DNS'i geri al"a basın: günlükte "süreçler arası DNS kilidi açılamadı"
   uyarısı **çıkmamalı**.
3. İsteğe bağlı: Sysinternals `handle -a NewWRLDPI.Dns` ya da Process Explorer ile mutex'in
   güvenlik sekmesinde Administrators ve SYSTEM tam denetim görünmeli.

**Bilinen riskler / kalan iş**
- Eski sürümün servisi hâlâ çalışıyorsa nesne onun varsayılan DACL'iyle durur; yeni GUI onu
  `Synchronize` hakkıyla açmayı dener. Bu da reddedilirse yalnızca uyarı yazılır (eski davranış).
  Servis yeni sürüme güncellenince düzelir.
- `InstanceLock` (motor kilidi) bilinçli olarak değiştirilmedi: orada erişim reddi "kilit dolu"
  anlamına geliyor ve doğru çalışıyor.
- Sıradaki: **M15** (bölmede FIN/PSH yalnızca son parçada), ardından **U14**.

---

## 2026-12-23 — U13: tarama sürerken Tanı ve "DNS'i geri al" kilitli (günlük ajan)

**Madde:** U13 (Önerilen sıra 1: U13, D14, M15). Önceki CI (`d9888f0`, D9 takibi) **başarılı**;
HAFTALIK-ANALIZ'de D9 dışında `gelistirme` için açık düzeltme yok (D9 dün yapıldı).

**Ne değişti** (`src/MainForm.cs`)
- `SetScanUi`: `_btnDiag` ve `_btnDnsReset` tarama boyunca kapalı; tarama bitince açılır.
- `RunDiag`: tarama sürerken günlüğe yazıp çıkar. Yeni `_diagRunning` alanı (yalnızca arayüz iş
  parçacığında): Tanı sürerken "Otomatik bul" da kapalı, `RunScan` ikinci kontrol olarak reddeder.
  Bitişte üç düğme yeniden açılır.
- "DNS'i geri al" tıklaması: tarama sürerken günlüğe yazıp çıkar (düğme kilidine ek kontrol).
- `RunConnTest` bitişi: test sırasında tarama/Tanı başladıysa "Bağlantıyı test et"i yeniden açmaz
  (eskiden tarama ortasında açılabiliyordu).
- `README.md`: "Otomatik bul" maddesine kilit notu.

**config.ini:** yeni anahtar yok (hata düzeltmesi).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe, WinForms/ServiceProcess
referanslarıyla) derlendi, hata yok. `MainForm` test çalıştırıcısında olmadığı için test eklenmedi
(arayüz kodu; saf mantık yok).

**Windows'ta test**
1. "Otomatik bul"a basın: "Tanı (rapor)" ve "DNS'i geri al" gri olmalı. Tarama bitince (ya da
   "Taramayı durdur" sonrası) yeniden etkin olmalı.
2. "Tanı (rapor)"a basın: Tanı sürerken "Otomatik bul" ve "Bağlantıyı test et" gri olmalı; Tanı
   bitince açılmalı.
3. "Bağlantıyı test et"e basıp hemen "Otomatik bul"a basın: test bittiğinde "Bağlantıyı test et"
   tarama sürerken gri kalmalı.

**Riskler:** düşük; yalnızca düğme durumları. Pencere Tanı sırasında kapanırsa `_diagRunning` sıfırlanmaz
(pencere zaten gitmiştir). Bağlantı testi sürerken tarama başlatmak hâlâ mümkün (madde kapsamı dışında;
test trafiği taramanın ilk adayını etkileyebilir).

**Kalan iş / sıradaki:** D14 (servis–GUI arası DNS mutex ACL'i), sonra M15.

---

## 2026-12-22 — D9 takibi: otomatik kurtarma işaretli genel DNS'i geri yazmasın (günlük ajan)

**Madde:** D9, HAFTALIK-ANALIZ 2026-12-21'deki "Düzeltme gerekli" hükmü. Kural gereği yeni maddeden
önce bu yapıldı. Önceki CI (`e95ea60`, D11) **başarılı**.

**Sorun:** v1.2 öncesinden kalan statik 1.1.1.1 ilk yedekte `v4_user=1` ile "kullanıcının" sayılıyor.
Dış DNS'i kesen ağda `RecoverIfBroken` aynı 1.1.1.1'i geri yazıp yedeği siliyordu. Böylece D7 kısmen geri
geliyordu.

**Ne değişti**
- `src/DnsBackup.cs`: `RestorePlan(backup, upIfaces, bool honorUserOurs)` aşırı yüklemesi eklendi.
  `false` iken bizim sunuculara benzeyen liste, `v4_user`/`v6_user` işaretli olsa da DHCP'ye döner.
  Eski iki parametreli imza `true` ile çağırır, yani davranış aynı kalır. Bizim sunuculara
  benzemeyen statik DNS (ör. 192.168.1.1) her iki yolda da geri yazılır.
- `src/DnsHelper.cs`: `ResetDnsLocked(bool honorUserOurs)` oldu.
  - `true` verenler: `ResetDns` ("DNS'i geri al", `--reset-dns`, `dns-doh.ps1 -Reset`) ve `Teardown`.
  - `false` verenler: `RecoverIfBroken` (iki dal) ve `Apply` içindeki `ShouldRevertToBackup` dalı.
- `tests/DnsBackupTests.cs`: yeni test "otomatik kurtarmada işaretli 1.1.1.1 -> DHCP". `false` → DHCP;
  `true` ve varsayılan → statik; bizim olmayan statik korunur.
- `README.md`: DNS yedeği paragrafına otomatik kurtarmanın işaretli listeyi yazmadığı eklendi.

**config.ini:** yeni anahtar yok.

**Derleme:** Yerelde mono `mcs -langversion:5` ile hem uygulama (`src/*.cs`, WinForms/ServiceProcess
referanslarıyla) hem test çalıştırıcı derlendi. Testler: 248 test, 234 geçti, 8 atlandı.
6 başarısızlık yalnızca mono'da desteklenmeyen `CertAuthority` sertifika API'si
(`PlatformNotSupportedException`); önceden de böyleydi ve Windows/CI'da geçer.

**Windows'ta test**
1. `test.ps1`: tümü geçmeli.
2. Yönetici PowerShell'de Wi-Fi DNS'ini elle `1.1.1.1` yapın:
   `netsh interface ip set dns name="Wi-Fi" static 1.1.1.1`. `%ProgramData%\NewWRLDPI\dns-yedek.ini`
   yoksa programı DNS `Otomatik` ile Başlat'ın. Yedekte `v4_user=1` görünmeli.
3. Elle geri alma: "DNS'i geri al" → `netsh interface ip show dns` statik 1.1.1.1 göstermeli
   (D9 davranışı korunuyor).
4. Otomatik kurtarma (dış DNS'i kesen ağ benzetimi): 2. adımı tekrarlayın. Güvenlik duvarında giden
   UDP/TCP 53 ve 443'ü 1.1.1.1/1.0.0.1 için engelleyin, programı kapatıp açın. Günlükte "Önceki
   çalıştırmadan kalan bozuk DNS ayarı geri alındı" yazmalı. `netsh interface ip show dns` **DHCP**
   göstermeli, ad çözümü çalışmalı. Sonra kuralı kaldırın.

**Riskler:** Otomatik kurtarma, kullanıcının bilerek elle yazdığı 1.1.1.1'i (o ağda çalışmıyorken) DHCP'ye
çevirir. Bilinçli bir tercih: bu sunucular o anda çözmüyor, ağda başka DNS de yok.
`Teardown` `true` kullanıyor (analizdeki öneri). DoH sondası düşüp geri alınınca işaretli 1.1.1.1 düz
DNS olarak yazılır. Bu da D9 öncesi kullanıcının ayarıdır.

**Kalan iş / sıradaki:** EKSIKLER "Önerilen sıra"daki bir sonraki açık madde (U14 / U13 / M15 gibi küçük
işler; analiz büyük D1+D8 işinin şimdilik eklenmemesini öneriyor).

---

## 2026-12-21 — D11: geri alma Windows'un DoH kayıtlarını silmesin (günlük ajan)

**Madde:** D11 (Önerilen sıra 6, D9'un eşi). Önceki CI (`f7910e5`, D9) **başarılı**;
HAFTALIK-ANALIZ'de `gelistirme` için açık takip notu yok.

**Ne değişti**
- `src/DnsBackup.cs`
  - Yeni `DohRegBackup` (sunucu, kayıtlı mı, şablon, otomatik yükseltme, UDP geri düşme) ve
    `DohRestoreStep`; `DnsBackupFile.DohRegs` listesi. Yedekte başlık bölümünde
    `doh=<ip>|-` ya da `doh=<ip>|<şablon>|yes/no|yes/no` satırları (eski sürümler yok sayar).
  - Yeni saf `DohServers`, `IsDohServer`, `IsSafeDohTemplate` (https://, boşluk/tırnak/`|`/denetim
    karakteri yok, ≤256), `ParseDohLine`, `FindDoh`, `DohRestorePlan`.
  - `Merge`: DoH bilgisi eski yedek varsa ondan (D11 öncesi bilgisiz yedek dahil), yoksa yeni
    görüntüden alınır — programın kendi kaydı hiçbir zaman "orijinal" sayılmaz.
- `src/DnsHelper.cs`
  - `NetshDoh.ParseRegistration` (saf): `netsh dns show encryption` çıktısından ilk `https://`
    şablonunu, otomatik yükseltme ve UDP geri düşme değerini okur (önce etiket, yoksa şablondan
    sonraki 1./2. satır; okunamazsa `no`). Şablon yoksa "kayıt yok"; güvensiz şablon → `null`.
  - `CaptureDohRegs`: yalnızca Windows 11'de ve yalnızca ilk yedekte (`BackupIfNeeded`,
    `existing == null`) dört sunucunun kaydını okur. netsh zaman aşımı/hata → o sunucu için bilgi
    yok.
  - `RestoreDohRegs`: plana göre önceden kayıtlı olanı `dns set encryption` (olmazsa `add`) ile eski
    şablon/ayarlarla geri yazar, diğerlerini eskisi gibi `dns delete encryption` ile siler.
  - `ResetDnsLocked` ve `SetLocalStubDns` artık koşulsuz silmek yerine `RestoreDohRegs` kullanıyor;
    geri alma mesajı korunan kayıt sayısını söylüyor.
- `tests/NetshDohTests.cs` (+4), `tests/DnsBackupTests.cs` (+4): ayrıştırma, gidiş-dönüş, bozuk
  satır reddi, plan ve birleştirme.
- `README.md`: DNS bölümüne "Windows DoH kayıtları" maddesi.

**Yeni ayar:** yok (hata düzeltmesi).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi. 246 test:
232 geçti, 8 atlandı (WinDivert.dll yok), 6 başarısız — öncekiyle aynı (`CertificateRequest` mono'da
yok). Yeni 8 test geçti.

**Windows'ta test (Windows 11, yönetici)**
1. `test.ps1` → tüm testler geçmeli.
2. Önce "DNS'i geri al" (yedek kalmasın). `netsh dns show encryption` çıktısını kaydedin
   (1.1.1.1 / 8.8.8.8 / 9.9.9.9 `Auto-upgrade: no` ile görünmeli).
3. Programda DNS'i `Windows DoH` ile uygulayın. `%ProgramData%\NewWRLDPI\dns-yedek.ini` içinde dört
   `doh=` satırı olmalı (ör. `doh=1.1.1.1|https://cloudflare-dns.com/dns-query|no|no`).
   `netsh dns show encryption server=1.1.1.1` şimdi `Auto-upgrade: yes` göstermeli.
4. "DNS'i geri al": günlükte `DoH kayıtları önceki hâline döndürüldü (n önceden var olan kayıt
   korundu)` yazmalı. `netsh dns show encryption` 2. adımdaki çıktıyla aynı olmalı (kayıtlar silinmemiş,
   `Auto-upgrade: no`'ya dönmüş).
5. Ayarlar → Ağ → DNS sunucusu ataması → 1.1.1.1 + "Şifreli (yalnızca HTTPS)" seçilebilmeli ve şablon
   otomatik dolmalı.
6. Türkçe Windows'ta 3. adımdaki `doh=` satırlarında şablonun ve `no/no`'nun doğru okunduğunu
   kontrol edin (etiketler Türkçeyse konumla okunur).

**Bilinen riskler / kalan iş**
- D11 öncesi bir yedek varken (v1.4.x'ten yükseltme, DNS uygulanmış durumda) geri alma eskisi gibi
  kayıtları siler; bir sonraki uygulamada bilgi toplanır.
- Yedek kaybolursa (elle silme / U9'un güvenilmeyen dosyayı silmesi) ve programın kaydı duruyorsa,
  sonraki ilk yedek programın `autoupgrade=yes` kaydını orijinal sanar ve geri yazar (silinmez).
  Zararı küçük: arayüz DNS'i zaten geri alınır.
- Kullanıcı Ayarlar'dan farklı bir şablon seçtiyse tam olarak o şablon geri yazılır; netsh `set`
  başarısızsa `add` denenir, ikisi de olmazsa o kayıt eksik kalır (günlükte sayı düşer).
- Sıradaki: Önerilen sıra 7 — **U13**, **D14**, **M15**.

---

## 2026-12-20 — D9: elle yazılan genel DNS geri alınabilsin (günlük ajan)

**Madde:** D9 (Önerilen sıra 6; D11 ayrı gün). Önceki CI (`f794996`, U10) **başarılı**;
HAFTALIK-ANALIZ'de `gelistirme` için açık takip notu yok.

**Ne değişti**
- `src/DnsBackup.cs`
  - `DnsIfaceBackup`: yeni `V4User` / `V6User` alanları; yedekte yalnızca işaretliyse
    `v4_user=1` / `v6_user=1` satırı yazılır (eski yedeklerin biçimi aynı, eski sürüm bu satırları
    yok sayar).
  - Yeni saf `HasLoopback(servers)` ve `FromFirstSnapshot(f)`: yedekte karşılığı olmayan arayüzün
    anlık görüntüsünde statik liste "bizim" kümeye (1.1.1.1, 8.8.8.8, 9.9.9.9 …) benziyorsa artık
    DHCP'ye çevrilmez, olduğu gibi saklanıp kullanıcının diye işaretlenir. Yalnızca 127.x / ::1
    (yerel stub kalıntısı) DHCP olur.
  - `Merge`: arayüz şu an bizim sunucularımızdaysa ve eski yedekte varsa eski girdi (işaretiyle)
    korunur — "program değiştirdi" bilgisi budur; diğer her durumda `FromFirstSnapshot`.
    `NormalizeOurs` artık `Merge`'de kullanılmıyor (testler için duruyor).
  - `RestorePlan`: bizim kümeye benzeyen liste yalnızca işaretliyse ve loopback içermiyorsa
    statik geri yazılır (`RestorableOurs`); işaretsiz (D9 öncesi) yedekler eskisi gibi DHCP.
- `src/DnsHelper.cs`: yalnızca `BackupIfNeeded` / `ResetDnsLocked` yorumları.
- `tests/DnsBackupTests.cs`: 4 yeni test (yedeksiz ilk görüntüde elle 8.8.8.8 korunur; iki
  çalıştırma boyunca 9.9.9.9 korunup geri yazılır; işaret gidiş-dönüş + eski biçim; işaretli
  127.0.0.1 asla geri yazılmaz). Eski "yedeksiz 1.1.1.1 → dhcp" beklentisi 127.0.0.1 / ::1 ile
  değiştirildi.
- `README.md`: DNS "Yedek" maddesi.

**Yeni ayar:** yok (hata düzeltmesi).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi. 238 test:
224 geçti, 8 atlandı (WinDivert.dll yok), 6 başarısız — öncekiyle aynı (`CertificateRequest` mono'da
yok). Yeni 4 test geçti.

**Windows'ta test (yönetici)**
1. `test.ps1` → tüm testler geçmeli.
2. `%ProgramData%\NewWRLDPI\dns-yedek.ini` yokken (gerekirse önce "DNS'i geri al") Wi-Fi/Ethernet
   IPv4 DNS'ini elle `8.8.8.8` / `8.8.4.4` yapın.
3. Programda DNS'i `Windows DoH` ile uygulayın. `dns-yedek.ini` içinde ilgili arayüzde
   `v4=8.8.8.8,8.8.4.4` ve `v4_user=1` görünmeli.
4. Programı kapatıp açın (yedek birleştirmesi tekrar çalışır); dosya aynı kalmalı.
5. "DNS'i geri al": günlükte "… 1 statik …" yazmalı; `ipconfig /all` arayüzde yeniden
   8.8.8.8 / 8.8.4.4 göstermeli (DHCP değil).
6. DHCP'li arayüzde aynı akış: geri almadan sonra DHCP kalmalı (değişmemeli).

**Bilinen riskler / kalan iş**
- Program 1.1.1.1 yazmışken yedek kaybolursa (elle silinme ya da U9'un güvenilmeyen dosyayı
  silmesi) sonraki ilk yedek o 1.1.1.1'i "kullanıcının" sanar; geri alma 1.1.1.1'i statik
  bırakır. Ağ 1.1.1.1'i engelliyorsa açılıştaki `RecoverIfBroken` bunu yine düzeltemez (yedekte
  "kullanıcının" yazdığı için aynı ayarı geri yazar). Madde metni bu durumu kabul ediyor; gerekirse
  ileride işaretli ama çözümlemeyen ayarda DHCP'ye düşen bir istisna eklenebilir.
- Kullanıcının 127.0.0.1'de kendi DNS proxy'si (dnscrypt vb.) varsa geri alma yine DHCP yapar
  (bilinçli: kalıntı loopback interneti keser).
- D11 (Windows DoH kayıtlarının silinmesi) açık; sıradaki madde.

---

## 2026-12-19 — U10: Tanı relay'i sinkhole sanmasın (günlük ajan)

**Madde:** U10 (Önerilen sıra 5). Önceki CI (`777de9e`, U12) **başarılı**; HAFTALIK-ANALIZ'de
`gelistirme` için açık takip notu yok.

**Ne değişti**
- `src/SinkholeDetector.cs`: `Sinkhole` sayımına sona `HostsRelay` eklendi (eski değerlerin sayısı
  değişmedi); `Label` → "→ hosts → yerel relay (NewWRLDPI, engel değil)".
- `src/NetDiag.cs`
  - Yeni saf `IsRelayRedirect(host, sysIps, hostsApplied, relayHosts)`: hosts bloğumuz uygulanmış,
    ad `HostsFile.DefaultHosts` içinde (harf / sondaki nokta farkı yok sayılır) ve sistemin verdiği
    **tüm** adresler loopback ise `true`. 10.x gibi özel IP'ler sinkhole hükmünü korur.
  - Yeni saf `PickTcpIp(doh, sys, relay)`: eski seçim mantığı aynen; relay hedefinde sistem adresine
    (127.0.0.1 = relay'in kendisi) hiç düşmez, DoH adresi yoksa `null` döner.
  - `TargetSection`: `HostsFile.IsAppliedDefault()` bir kez okunur; relay hedefi `HostsRelay` olarak
    işaretlenir, TCP 443 DoH adresiyle sınanır; DoH adresi yoksa sınanmaz ("ölçülmedi: …").
  - `Summarize`: `HostsRelay` sinkhole sayılmaz; `ozet.roblox.dns: hosts → yerel relay (…)` ve
    yeni `ozet.relay:` satırı; DNS önerisi verilmez.
- `tests/NetDiagTests.cs`: 3 yeni test (`IsRelayRedirect`, `PickTcpIp`, `Summarize/Render`).
- `README.md`: Tanı bölümüne relay notu.

**Yeni ayar:** yok (hata düzeltmesi).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi. 234 test:
220 geçti, 8 atlandı (WinDivert.dll yok), 6 başarısız — öncekiyle aynı (`CertificateRequest` mono'da
yok). Yeni 3 test geçti.

**Windows'ta test (yönetici)**
1. `test.ps1` → tümü geçmeli (234).
2. `roblox_relay=1` ile Başlat ("Roblox erişimi açık" görünmeli), sonra **Tanı (rapor)**.
   `tani-raporu.txt` içinde: `hedef[www.roblox.com].ip_sistem: 127.0.0.1 → hosts → yerel relay`,
   `tcp443[<gerçek Roblox IP'si> SNI=www.roblox.com]` (127.0.0.1 **değil**), `ÖZET`'te
   `ozet.roblox.dns: hosts → yerel relay`, `ozet.relay: www.roblox.com …` ve `ozet.engel_turu`
   içinde "DNS sinkhole" **olmamalı**.
3. Servis modunda (servis kurulu, relay açık) GUI'den Tanı → aynı sonuç.
4. `roblox_relay=0` ile Durdur (hosts bloğu kalkar) → Tanı'da `www.roblox.com` satırı eskisi gibi
   gerçek IP'yi göstermeli, `ozet.relay` satırı olmamalı.

**Bilinen riskler / kalan iş**
- Relay açıkken DoH hiç çalışmıyorsa Roblox'un TCP 443'ü ölçülmez; raporda satır
  `tcp443[127.0.0.1 …]: ZAMAN AŞIMI  ölçülmedi: …` biçiminde görünür (özette doğru: "ölçülemedi").
- Kullanıcı hosts'a kendi elle 127.0.0.1 Roblox satırı yazmışsa ve bizim blok da varsa, o da relay
  sayılır (ikisi de aynı yere gidiyor; pratikte fark yok).
- Sıradaki: Önerilen sıra 6 — **D9** / **D11** (DNS geri almanın kullanıcı ayarını ve Windows DoH
  kayıtlarını koruması).

---

## 2026-12-18 — U12: kök kurulamazsa hosts yazma (günlük ajan)

**Madde:** U12 (Önerilen sıra 4). Önceki CI (`2a8ecbf`, M13) **başarılı**; HAFTALIK-ANALIZ'de
`gelistirme` için açık takip notu yok.

**Ne değişti**
- `src/CertAuthority.cs`
  - `EnsureRoot`: `InstallRoot` hatası artık yutulmuyor; kurulumdan sonra
    `IsRootInstalled(_root.Thumbprint)` ile kök depoda parmak iziyle aranıyor. Yoksa `_root` sıfırlanır
    (sonraki Başlat yeniden dener; `root.pfx` diskte kalır) ve `InvalidOperationException`
    ("kök sertifika Windows güvenilen kök deposuna kurulamadı (…); yönetici hakkı gerekir, antivirüs
    ya da grup ilkesi depoyu kilitliyor olabilir") atılır.
  - Yeni saf `ContainsThumbprint(thumbprints, thumbprint)` (harf/boşluk farkı yok sayılır) ve
    `IsRootInstalled(string thumbprint)` (depo okunamazsa `false`). Eski ada göre `IsRootInstalled()`
    değişmedi (`RecoverIfBroken` kullanıyor).
- `src/RobloxRelayHost.cs` `Start`: kök hazırlanamazsa relay başlatılmaz, **hosts yazılmaz**, günlüğe
  "… Roblox yönlendirmesi uygulanmadı (Roblox erişimi kapalı)." yazılır.
- `tests/CertAuthorityTests.cs`: `ContainsThumbprint` testi (sertifika üretmez, mono'da da koşar).
- `README.md`: "Roblox erişimi" bölümüne doğrulama ve başarısızlık iletisi.

**Yeni ayar:** yok (hata düzeltmesi).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi. 231 test:
217 geçti, 8 atlandı (WinDivert.dll yok), 6 başarısız — öncekiyle aynı (`CertificateRequest` mono'da
yok). Yeni test geçti.

**Windows'ta test (yönetici)**
1. `test.ps1` → tümü geçmeli (231).
2. Normal yol: `roblox_relay=1` ile Başlat → "Roblox erişimi açık" görünmeli, `certlm.msc` → Güvenilen
   Kök'te "NewWRLDPI Local Root" olmalı (davranış değişmemeli).
3. Başarısızlık benzetimi: Durdur, `certlm.msc`'de kökü silin. Yönetici PowerShell:
   `$p='HKLM:\SOFTWARE\Microsoft\SystemCertificates\ROOT\Certificates'; $a=Get-Acl $p;`
   `$a.AddAccessRule((New-Object Security.AccessControl.RegistryAccessRule('Administrators','CreateSubKey','Deny'))); Set-Acl $p $a`
   ile kök deposuna yazmayı engelleyin (ya da ilkeyle "kullanıcı kökleri" kapatılmış bir makinede
   deneyin). Başlat → günlükte "kök sertifika Windows güvenilen kök deposuna kurulamadı" ve
   "Roblox yönlendirmesi uygulanmadı" görünmeli; `hosts` dosyasında `NewWRLDPI-Roblox` bloğu
   **olmamalı**; diğer siteler çalışmalı. Sonra Deny kuralını `Set-Acl` ile geri kaldırın.
4. Servis modu: aynı durumda Olay Görüntüleyicisi → Uygulama → NewWRLDPI aynı iletiyi göstermeli.

**Bilinen riskler**
- Arka plan modunda (`--background`) günlük yok (`new RobloxRelayHost(null)`); hosts artık yazılmadığı
  için zarar yok ama kullanıcı nedenini göremez.
- Depo okunamıyor ama kök aslında kuruluysa (beklenmez; LocalMachine Root yöneticiye okunur) Roblox
  erişimi açılmaz — güvenli taraf.

**Kalan iş:** sıradaki madde U10 (Tanı relay'i sinkhole sanmasın), ardından D9/D11.

---

## 2026-12-17 — M13: `ipv6=1` + `roblox_relay=1` filtresi (günlük ajan)

**Madde:** M13 (Önerilen sıra 3). Önceki CI (`092a8c4`, D13) **başarılı**; HAFTALIK-ANALIZ'de
`gelistirme` için açık takip notu yok.

**Ne değişti**
- `src/EngineOptions.cs` `BuildFilter`: relay dışlaması (`ip.DstAddr` karşılaştırmaları) artık yalnızca
  IPv4 dalına uygulanıyor. `ipv6=1` iken eklenen kısım:
  `and ((ipv6 and ipv6.DstAddr != ::1) or (ip and <eski IPv4 dışlaması>))`.
  `ipv6=0` iken filtre metni bayt bayt eskisiyle aynı (mevcut davranış değişmedi).
- `tests/EngineOptionsTests.cs`:
  - `Filter_IPv6Relay`: relay açıkken `ipv6=0` ve `ipv6=1` için beklenen tam filtre metni.
  - `Filter_CompilesWithWinDivert`: `BuildFilter`/`BuildAutoTtlFilter` (4 bileşim) ve `BuildQuicFilter`
    metnini gerçek `WinDivertHelperCompileFilter` ile derler (P/Invoke yalnızca testte; sürücü
    yüklenmez). Windows CI `--no-skip` ile çalıştığı için `::1` sözdizimi orada doğrulanır.
- `README.md`: `ipv6` satırına relay ile birlikte çalıştığı notu.

**Yeni ayar:** yok (hata düzeltmesi; yalnızca iki deneysel bayrak birlikte açıkken etkili).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi. 230 test:
216 geçti, 8 atlandı (WinDivert.dll yok; yeni derleme testi dahil), 6 başarısız — öncekiyle aynı
(`CertificateRequest` mono'da yok). Filtre sözdiziminin WinDivert'çe kabulü yerelde **doğrulanamadı**;
Windows CI'daki yeni test bunu sınar.

**Windows'ta test (yönetici)**
1. `test.ps1` → tümü geçmeli (230). Özellikle "tum bayrak bilesimleri WinDivert ile derlenir".
2. `config.ini`: `ipv6=1`, `roblox_relay=1`. Başlat → günlükteki `Filtre:` satırı
   `((ipv6 and ipv6.DstAddr != ::1) or (ip and …))` içermeli ve motor hata 87 vermeden açılmalı.
3. IPv6'lı hatta `https://ipv6.google.com` / engelli bir sitenin IPv6 adresi açılmalı; Roblox
   (relay) eskisi gibi çalışmalı.
4. `ipv6=0` ile `Filtre:` satırı önceki sürümle aynı olmalı.

**Bilinen riskler**
- WinDivert `::1` değerini reddederse yalnızca `ipv6=1 + roblox_relay=1` bileşiminde motor açılmaz
  (ikisi de varsayılan kapalı); CI testi bunu yakalamalı.
- Roblox'un IPv6 aralığı dışlanmıyor: relay yalnızca IPv4 ile çıktığından gerekmiyor; Roblox
  istemcisi IPv6 ile doğrudan bağlanırsa o trafik (relay'siz) motorca bölünür — `ipv6=0` ile aynı.

**Kalan iş:** sıradaki madde U12 (kök kurulamazsa hosts yazma), ardından U10.

## 2026-12-16 — D13: açılışta ağ yokken DoH'u geri alma (günlük ajan)

**Madde:** D13 (Önerilen sıra 2). Önceki CI (`1e79a50`, D12) **başarılı**; HAFTALIK-ANALIZ'de
(2026-12-14) `gelistirme` için tek takip notu (`GetLeaf` anahtarı) dün giderilmişti.

**Ne değişti**
- `src/DnsHelper.cs`
  - `DnsPolicy` (saf): `ShouldRevertToBackup(…, networkWorks)` (yeni 5. parametre),
    `ShouldRecoverWithBackup(loopbackWithoutListener, networkWorks)`,
    `ShouldRetryApply(requested, win11, windowsDohOk, networkWorks)`,
    `EvidenceServers(backup, max)` (yedekteki statik IPv4 + DHCP sunucuları; 1.1.1.1 vb. ve 127.x hariç).
  - `NetworkWorks(backup)`: DHCP'nin verdiği DNS ya da yedekteki eski sunuculardan biri düz sorguya
    yanıt veriyorsa "ağ çalışıyor".
  - `RecoverIfBroken`: yedekli geri alma artık yalnızca 127.x'te dinleyen yoksa ya da ağ kanıtı
    varsa; yoksa `… ağın çalıştığı doğrulanamadı (ağ henüz hazır olmayabilir). Dokunulmadı.`
  - `Apply`: DNS değiştirilmeyecekse (`decided == System`) ağ kanıtı aranır; kanıt yoksa önceki DoH
    geri alınmaz ve `DnsApplyResult.RetrySuggested` doldurulur. Yeni aşırı yükleme
    `Apply(cfg, log, gen)` + `DnsHelper.Generation` (Teardown kuşağı; eski imza aynı davranır).
- `src/DnsRetry.cs` (yeni): `DnsApplyRetry` — servis modunda `RetrySuggested` ise kararı 60 sn'de
  bir ve `NetworkChange.NetworkAddressChanged` sonrası 5 sn gecikmeyle yeniden verir, en çok 30 kez.
  `Dispose` zamanlayıcıyı/olayı bırakır; gecikmiş deneme Teardown kuşağı yüzünden uygulanmaz.
- `src/ServiceMode.cs`: `OnStart` ilk DNS kararını `DnsApplyRetry.Run` ile verir; `OnStop`
  Teardown'dan önce yeniden deneyiciyi kapatır. GUI / arka plan modu değişmedi (yalnızca kanıt kuralı).
- `tests/DnsPolicyTests.cs`: 3 yeni test + `ShouldRevertToBackup` için "ağ kanıtı yok" durumu.
- `README.md`: "Kurtarma" maddesine kanıt kuralı, yeni "Servis ve geç gelen ağ" maddesi.

**Yeni ayar:** yok (hata düzeltmesi).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi. 228 test:
215 geçti, 7 atlandı (WinDivert.dll yok), 6 başarısız — öncekiyle aynı (`CertificateRequest` mono'da
yok). Yeni 3 test geçti.

**Windows'ta test (yönetici, Windows 11, servis kurulu, `dns_mode=auto`)**
1. `test.ps1` → tümü geçmeli (228).
2. Önyükleme benzetimi: servis çalışırken DoH uygulanmış olsun. Wi-Fi'ı kapatın / kabloyu çekin,
   `Restart-Service NewWRLDPI`. Olay Görüntüleyicisi → Uygulama → kaynak NewWRLDPI:
   `… ağın çalıştığı doğrulanamadı … Dokunulmadı.` ve `DNS: ağ henüz hazır değil gibi …` görünmeli;
   `netsh interface ip show dns` hâlâ 1.1.1.1 göstermeli (eskiden DHCP'ye dönüyordu).
3. Ağı geri bağlayın: ~5–60 sn içinde `DNS … ve kayıt doğrulandı` olayı gelmeli.
4. Yurt ağı (DoH kesik, DHCP DNS çalışıyor): davranış eskisi gibi — DoH geri alınmalı, yeniden
   deneme iletisi **çıkmamalı**.
5. Ağ kapalıyken servisi durdurun: bekleyen deneme sonradan DNS'e dokunmamalı.

**Bilinen riskler**
- Kullanıcı kendi elle 1.1.1.1 yazmışsa ve arayüz DHCP DNS'i yoksa (D9 durumu) kanıt bulunamaz;
  böyle bir ağda bozuk DoH artık kendiliğinden geri alınmaz ("DNS'i geri al" düğmesi çalışır).
- Kanıt sondası ağ yokken DHCP/yedek sunucu başına en çok ~1,5 sn ekler (açılış biraz uzayabilir).
- Yeniden deneme yalnızca servis modunda; GUI ve `--background` ilk kararla kalır.

**Kalan iş:** sıradaki madde M13 (ipv6 + relay filtresi), ardından U12.

---

## 2026-12-15 — D12: Windows DoH kaydını doğrula + M14 takibi (günlük ajan)

**Madde:** Önerilen sıra 0 (HAFTALIK-ANALIZ 2026-12-14, `gelistirme` takip düzeltmesi) ve 1 (D12).
Önceki CI (`5bfe62f`, M14) **başarılı**.

**Ne değişti**
- `src/CertAuthority.cs` (M14 takibi): saf `LeafKey(host)` — boşluk ve sondaki nokta(lar) atılır,
  küçük harfe çevrilir; `GetLeaf` önbelleği ve yaprak sertifika adı bu anahtarı kullanır. Not:
  sözlük zaten `OrdinalIgnoreCase` idi (büyük/küçük harf varyantları zaten tek girdiydi); asıl açık
  `www.roblox.com.` (sondaki nokta, izin listesinden geçiyor) varyantıydı: 35 ad × 2 = 70 > 64.
- `src/DnsHelper.cs` (D12):
  - Yeni saf sınıf `NetshDoh` + `DohRegState` (Verified / AutoUpgradeOff / NotRegistered / Unknown):
    `ParseShowEncryption(output, template)` önce etikete (`Auto-upgrade`, `Otomatik yükseltme`),
    bulamazsa şablon satırından sonraki ilk `etiket : değer` satırına (netsh sırası) bakar;
    `ParseYesNo` (yes/no/evet/hayır…), `Usable`.
  - `RunNetsh(args, out exitCode)` aşırı yüklemesi (eski imza korunuyor).
  - `RegisterDoh(ip, tpl, out detail)`: `add` → başarısızsa `set` → `show` ile doğrula → hâlâ
    kullanılamazsa bir kez `set` + `show`. `RegisterDohV6` kaldırıldı (aynı fonksiyon).
  - `SetDohWindows(primary, secondary, out applied)`: birincil kayıt doğrulanmazsa **arayüzlere
    dokunmadan** `DNS değiştirilmedi: Windows DoH kaydı yapılamadı (…)` döner. İkincil/IPv6 kaydı
    doğrulanmazsa yalnızca o sunucu yazılmaz (uyarı). `interface ip set dns` çıkış kodu
    denetlenir; hiçbir arayüz değişmezse `applied=false`. Başarı iletisi artık
    `… ve kayıt doğrulandı: 1.1.1.1, 8.8.8.8 (n/m arayüz).` (+ varsa `Uyarı: …`).
  - `Apply`: `ModeApplied` yalnızca `applied` ise `DohWindows` (değilse Teardown geri alma denemez);
    `SetDns(…, out changed)`: `changed = applied` (`--set-dns` / `dns-doh.ps1` çıkış kodu doğru).
- `tests/NetshDohTests.cs` (+7), `tests/CertAuthorityTests.cs` (+1 `LeafKey`), `tests/TestRunner.cs`.
- `README.md`: "Kayıt doğrulaması" maddesi ve sorun giderme satırı.

**Yeni ayar:** yok (hata düzeltmesi; kayıt başarılıysa davranış aynı).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi. 225 test:
212 geçti, 7 atlandı (WinDivert.dll yok), 6 başarısız — öncekiyle aynı (`CertificateRequest` mono'da
yok). Yeni 8 test geçti.

**Windows'ta test (yönetici komut istemi, Windows 11)**
1. `test.ps1` → tümü geçmeli (225).
2. Önce `netsh dns show encryption server=1.1.1.1` çıktısını not edin (Türkçe Windows'ta etiketler
   ne yazıyor? Bu, ayrıştırıcının etiket/konum yolunu doğrular).
3. `NewWRLDPI.exe --set-dns 1.1.1.1` → `… ve kayıt doğrulandı: 1.1.1.1, 8.8.8.8 (n/m arayüz).`
   ve çıkış kodu 0; ardından `netsh dns show encryption server=1.1.1.1` → otomatik yükseltme
   **evet/yes** olmalı. `Uyarı: … otomatik yükseltme netsh çıktısından okunamadı` görünürse 2.
   adımdaki çıktıyı bildirin (Unknown yolu; DNS yine uygulanır).
4. Yeniden kayıt yolu: `netsh dns set encryption server=1.1.1.1 dohtemplate=https://cloudflare-dns.com/dns-query autoupgrade=no udpfallback=no`
   ile otomatik yükseltmeyi kapatın, sonra `--set-dns 1.1.1.1` → yine "kayıt doğrulandı" demeli ve
   `show encryption` otomatik yükseltmeyi **açık** göstermeli (`add` başarısız → `set`).
5. `--reset-dns` → DNS yedekten geri gelmeli.

**Bilinen riskler**
- Türkçe Windows'ta `show encryption` etiketleri/değerleri tahmin edilemeyen bir dildeyse sonuç
  `Unknown` olur ve DNS yine uygulanır (uyarıyla). Bilinçli: yanlış "doğrulanamadı" yüzünden tüm
  Türkçe Windows'larda DoH'un kapanmasından daha az zararlı. Değer açıkça "hayır/no" ise uygulanmaz.
- `interface ip set dns` sıfır olmayan kodla dönüp yine de ayarı yazdıysa `applied=false` olur;
  DNS "bizim" ve yedek var, bu yüzden açılış kurtarması/"DNS'i geri al" yine çalışır.
- HAFTALIK-ANALIZ'in U11 notu (Firefox'a elle aktarılan `.crt`) için README'de Firefox bölümü yok;
  eklenmedi (uydurma talimat yazmamak için). Proje sahibi isterse ayrı madde olmalı.

**Kalan iş:** sıradaki madde D13 (açılışta ağ yokken DoH'u geri alma), ardından M13.

---

## 2026-12-14 — M14: relay kaynak sınırları (günlük ajan)

**Madde:** M14 (Önerilen sıra 7). Önceki CI (`c66e33a`, U5) **başarılı**; HAFTALIK-ANALIZ'de
(son rapor 2026-12-07) `gelistirme` için açık hata yok.

**Ne değişti**
- `src/TlsRelay.cs`
  - `RelayPolicy.IsAllowedSni(IList<string>, string)` (saf) + `IsAllowedSni(string)` →
    `HostsFile.DefaultHosts`. `Handle`, SNI listede değilse yaprak sertifika üretmeden bağlantıyı
    kapatır, günlüğe "<ad> Roblox listesinde değil" yazar. Takma ad kaynağı
    (`clientsettingscdn.roblox.com`) zaten listede.
  - `Handle`: `client.ReceiveTimeout = HandshakeTimeoutMs` (10 sn) ClientHello okuma + yerel TLS el
    sıkışması boyunca; el sıkışmadan sonra `0`'a döner (aktarımda önceki davranış: zaman aşımı yok).
  - `AcceptLoop`: `ThreadPool.QueueUserWorkItem` yerine bağlantı başına kendi arka plan iş parçacığı;
    aynı anda en fazla `MaxConnections` (256) bağlantı (`Interlocked` sayaç), fazlası hemen kapatılır.
  - Aktarım: sunucu→istemci yönü ayrı iş parçacığında, istemci→sunucu yönü bağlantının kendi iş
    parçacığında (`Pump` doğrudan), sonra `t2.Join()`. Bağlantı başına 3 yerine 2 iş parçacığı,
    ThreadPool hiç bloke edilmez.
- `src/CertAuthority.cs`: `MaxLeaves = 64`, saf `CanAddLeaf(count)`; `GetLeaf` sınır doluysa ve ad
  önbellekte yoksa `null` döndürür (relay bağlantıyı kapatır, günlüğe "sertifika üretilemedi (sınır)").
  İzin listesi 35 ad olduğu için normalde hiç dolmaz.
- `tests/TlsRelayTests.cs` (+3): izin listesi (tüm `DefaultHosts`, harf/nokta, alt alan, ön ek
  benzerliği, boş/null), `CanAddLeaf` sınırı ve listenin sınıra sığması.
- `README.md` "Roblox erişimi": izin listesi, 10 sn el sıkışma ve 256 bağlantı sınırı.

**Yeni ayar:** yok (sağlamlık düzeltmesi; listedeki adlar için davranış değişmez).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi. 217 test:
204 geçti, 7 atlandı (WinDivert.dll yok), 6 başarısız — öncekiyle aynı, `CertificateRequest` mono'da
desteklenmiyor. Yeni 3 test geçti.

**Windows'ta test**
1. `test.ps1` → tümü geçmeli (217).
2. `roblox_relay=1` ile Başlat; tarayıcıda `www.roblox.com` açılıp giriş yapılabilmeli, Roblox Player
   açılmalı (v1.4.3 ile fark olmamalı).
3. İzin listesi: PowerShell'de
   `curl.exe -v --resolve example.com:443:127.0.0.1 https://example.com` → bağlantı kapanmalı,
   günlükte "relay: example.com Roblox listesinde değil" görünmeli.
4. Zaman aşımı: `$c = New-Object Net.Sockets.TcpClient('127.0.0.1',443)` açıp hiçbir şey
   göndermeyin; ~10 sn sonra `$c.GetStream().Read((New-Object byte[] 1),0,1)` → `0` (sunucu kapattı).
5. Uzun açık bağlantılarla (Roblox oyunu + birkaç sekme) aynı anda Bağlantı testi / DNS uygulama
   gecikmesiz çalışmalı.

**Bilinen riskler**
- Roblox yeni bir ad kullanırsa (listede yoksa) relay artık o adı kapatır; önceden de hosts'ta
  olmayan ad relay'e zaten gelmezdi, yani pratikte yalnızca elle hosts düzenleyenleri etkiler.
- İstemci 10 sn'de el sıkışmayı bitiremezse (çok yavaş makine) bağlantı kesilir; tarayıcı yeniden dener.
- 256 bağlantı sınırı aşılırsa yeni bağlantılar sessizce kapatılır (günlüğe yazılmaz; taşmada
  günlüğü doldurmamak için bilinçli).

**Kalan iş:** sıradaki madde M13 (ipv6 + relay filtresi), ardından U10.

---

## 2026-12-13 — U5: servis kurulumu `sc` sonucunu denetliyor (günlük ajan)

**Madde:** U5 (Önerilen sıra 6). Önceki CI (`e6c42de`, D10) **başarılı**; HAFTALIK-ANALIZ'de
(son rapor 2026-12-07) `gelistirme` için açık hata yok.

**Ne değişti**
- Yeni `src/ScPolicy.cs` (saf): `sc.exe` çıkış kodlarının (Win32 hata kodu) yorumu —
  `CreateOk` (0), `StartOk` (0, 1056 zaten çalışıyor), `DeleteOk` (0, 1060 yok, 1072 silinecek),
  `FailureArgs`, Türkçe `Hint` (5 yetki, 1053, 1058, 1060, 1072 services.msc açık, 1073) ve `Describe`.
- `src/ServiceMode.cs` `ServiceControl`:
  - `RunSc(args, out code)`: çıkış kodunu döndürür; süreç başlamaz ya da 15 sn'de bitmezse `-1`
    (önceki imza kaldı, kodu yok sayar). `Process.Start` istisnası artık yakalanıp iletiye çevriliyor.
  - `Install(out bool ok)`: `sc create` başarısızsa "Servis kurulamadı" + kod/ipucu/sc çıktısı
    (önce yine "kuruldu ve başlatıldı" diyordu). Ardından **`sc failure NewWRLDPI reset= 86400
    actions= restart/5000/restart/10000/restart/60000`** (çökme sonrası yeniden başlatma; ayarlanamazsa
    yalnızca uyarı). `sc start` başarısızsa ya da servis 20 sn içinde `Running` olmazsa (OnStart hatası:
    WinDivert, "motor zaten çalışıyor" …) "kuruldu ama başlatılamadı / çalışmıyor" + Olay Görüntüleyicisi
    ipucu, `ok=false`. `failureflag` bilinçli olarak ayarlanmadı: OnStart hatası çökme sayılmaz, servis
    döngüde yeniden başlatılmaz.
  - `Uninstall(out bool ok)`: `sc delete` sonucu denetlenir (1060 "zaten kurulu değil", 1072 "Windows
    silecek"). Silinemezse (servis hâlâ kayıtlı/çalışıyor olabilir) hosts, kök CA ve kurulum klasörüne
    **dokunulmaz**.
- `src/Program.cs`: `--install-service` artık servis kurulup çalışmıyorsa **çıkış kodu 1**;
  `--uninstall-service` silinemezse 1 (önce hep 0) ve istisnaları yakalar. İleti `WriteCliLine` (UTF-8).
- `src/MainForm.cs` `ServiceAction`: başarısızlıkta mesaj kutusu "Servis hatası" başlığı ve hata simgesiyle.
- `guncelle.ps1`: exe çıktısını geçici dosyaya yönlendirip gösterir; çıkış kodu 0 değilse kırmızı ileti
  ve `exit 1` (önce hata yazıp yine yeşil "TAMAM" diyordu).
- `README.md`: servis maddesi (denetim + otomatik yeniden başlatma), komut satırı tablosuna çıkış kodları,
  `guncelle.ps1` açıklaması.
- `tests/ScPolicyTests.cs` (+6), `test.ps1` `$underTest` listesine `ScPolicy.cs`.

**Yeni ayar:** yok (`sc failure` her kurulumda doğrudan uygulanır; hata düzeltmesi niteliğinde).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi. 214 test:
201 geçti, 7 atlandı (WinDivert.dll yok), 6 başarısız — öncekiyle aynı, `CertificateRequest` mono'da
desteklenmiyor. Yeni 6 test geçti. `guncelle.ps1` sözdizimi yerelde denetlenemedi (pwsh yok); satır satır
okundu, `dns-doh.ps1`'deki çalışan yönlendirme deseni kopyalandı.

**Windows'ta test**
1. `test.ps1` → tümü geçmeli (214).
2. Yönetici PowerShell: `guncelle.ps1` → servis iletisi girintili görünmeli, sonunda yeşil "TAMAM".
   `sc qfailure NewWRLDPI` → `RESTART -- Delay = 5000/10000/60000 ms`, `RESET_PERIOD 86400`.
3. Çökme: Görev Yöneticisi > Ayrıntılar'dan servis sürecini (`NewWRLDPI.exe`, SYSTEM) sonlandırın →
   ~5 sn sonra `Get-Service NewWRLDPI` yine `Running`.
4. Hata yolu: arayüzde **Başlat** ile motoru çalışır bırakın; ayrı bir yönetici PowerShell'de
   `.\build\NewWRLDPI.exe --install-service > s.txt; $LASTEXITCODE` → servis kilide takılır,
   `s.txt` "kuruldu ama çalışmıyor (durum: Stopped)" demeli, çıkış kodu **1**. Sonra arayüzde Durdur,
   `Start-Service NewWRLDPI`.
5. `services.msc` açıkken "Servisi kaldır" ve hemen "Servis olarak kur": 1072 durumunda ipucu
   ("services.msc … pencerelerini kapatıp") görünmeli.
6. `--uninstall-service` iki kez: ikincisi "Servis zaten kurulu değil", çıkış kodu 0.

**Bilinen riskler**
- Arayüzden kurulumda `WaitRunning` en fazla 20 sn pencereyi bekletir (önceden de `StopAndDelete` 15 sn
  bekletebiliyordu). OnStart normalde ~1 sn'de biter.
- `sc.exe`'nin hata kodunu çıkış kodu olarak döndürdüğüne güveniliyor (belgelenmiş davranış); farklı
  çıkarsa yalnızca ileti yanlış "başarısız" der, servis kurulumu yine yapılmış olur.
- Kaldırma başarısızsa hosts/kök CA artık temizlenmiyor (önce koşulsuz deneniyordu); bu durumda servis
  hâlâ çalışıyor olabileceği için bilinçli.

**Kalan iş:** sıradaki madde M14 (Önerilen sıra 7: relay istemci zaman aşımı, ThreadPool, SNI izin listesi,
yaprak sertifika sınırı), ardından M13, U10.

---

## 2026-12-12 — D10: `dns-doh.ps1` güvenlik kapısını atlamıyor (günlük ajan)

**Madde:** D10 (Önerilen sıra 5). Önceki CI (`4c99b05`, U11 test düzeltmesi) **başarılı**;
HAFTALIK-ANALIZ'de `gelistirme` için açık hata yok.

**Ne değişti**
- `dns-doh.ps1`: artık DNS'e kendisi dokunmayan ince bir sarmalayıcı. `NewWRLDPI.exe`'yi betikle aynı
  klasörde (dağıtım) ya da `build\` altında (depo) arar; bulamazsa çıkış 2. Gerekirse kendini yönetici
  olarak yeniden başlatır. `NewWRLDPI.exe --set-dns <Server>` (varsayılan `1.1.1.1`; `-Server` yalnızca
  `1.1.1.1` / `8.8.8.8` / `9.9.9.9`) ya da `-Reset` → `--reset-dns` çalıştırır; exe penceresiz olduğu
  için standart çıkışı geçici dosyaya yönlendirip iletiyi gösterir, exe'nin çıkış kodunu döndürür.
  Böylece DoH sondası, yedek (`dns-yedek.ini`), Windows 10 kontrolü ve süreçler arası kilit aynen
  geçerli; eski doğrudan `netsh` / 1.1.1.1+8.8.8.8 sabitleme ve "tüm arayüzleri DHCP'ye çevir" yolu kalktı.
- `src/DnsHelper.cs`: yeni `SetDns(primary, secondary, out bool changed)`; eski iki parametreli
  `SetDns` buna yönlenir. Şablonu olmayan sunucu (ör. yazım hatası) artık hiçbir sistem çağrısından
  önce net iletiyle reddedilir.
- `src/Program.cs`: `--set-dns` DNS değiştirilmediyse **çıkış kodu 1** döndürür (önce hep 0'dı);
  `--set-dns` / `--reset-dns` istisnaları yakalanıp iletilir (çıkış 1). Yeni `WriteCliLine`: iletiyi
  standart çıkışa UTF-8 yazar (kod sayfasından bağımsız; sarmalayıcı UTF-8 okur). Yardım metni güncellendi.
- `README.md` "⚠️ Önce DNS": önerilen yol arayüzdeki `DNS: Otomatik`; betik "yönetici gerekir" ve
  "exe'yi çağırır, aynı sınama/yedek" diye anlatılıyor; komut satırı tablosuna çıkış kodu notu.
- `paketle.ps1` OKU.txt: DNS betiği bölümü aynı şekilde (yalnızca Windows 11, sınama, yedek).
- `tests/DnsPolicyTests.cs` (+1): şablonsuz / null sunucuda `changed=false` ve "değiştirilmedi" iletisi.

**Yeni ayar:** yok. `release.yml` (yasak dosya) `dns-doh.ps1`'i paket içeriğinde anmaya devam ediyor;
dosya pakette kaldığı için bu doğru.

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (winexe) ve testler derlendi. 208 test:
195 geçti, 7 atlandı (WinDivert.dll yok), 6 başarısız — öncekiyle aynı, `CertificateRequest` mono'da
desteklenmiyor. Yeni test geçti. PowerShell betiğinin sözdizimi yerelde denetlenemedi (pwsh yok);
satır satır okundu.

**Windows'ta test**
1. `test.ps1` → tümü geçmeli (208).
2. `build.ps1` sonra yönetici olmayan PowerShell'de `powershell -ExecutionPolicy Bypass -File dns-doh.ps1`
   → UAC istenir; yeni pencerede "DoH sınanıyor…" ve exe iletisi ("DNS şifreli (Windows DoH) olarak
   ayarlandı: 1.1.1.1, 8.8.8.8.") + "TAMAM". `%ProgramData%\NewWRLDPI\dns-yedek.ini` oluşmalı.
3. `dns-doh.ps1 -Reset` → "DNS yedekten geri yüklendi …" + "Geri alındı"; önceki DNS ayarınız dönmeli.
4. DoH'un geçmediği durumu taklit: Windows Güvenlik Duvarı'nda 1.1.1.1:443 giden bağlantıyı engelleyen
   geçici kural ekleyip betiği çalıştırın → "DNS DEĞİŞTİRİLMEDİ (kod 1)", DNS ayarı değişmemiş olmalı
   (`Get-DnsClientServerAddress`). Kuralı silin.
5. Türkçe karakterler (ş, ğ, ı) iletide düzgün görünmeli.
6. `dns-doh.ps1 -Server 4.4.4.4` → PowerShell parametre doğrulama hatası (ValidateSet).

**Riskler:** `Start-Process -RedirectStandardOutput` ile penceresiz exe'nin çıktısı Windows'ta
doğrulanmadı; çıktı gelmese bile çıkış kodu ve özet satırı doğru kalır. Exe `requireAdministrator`
olduğundan betik yönetici değilken doğrudan çalıştırılmaz, önce kendini yükseltir.

**Kalan iş:** sıradaki madde U5 (Önerilen sıra 6: `sc` çıkışı, `--install-service` çıkış kodu,
`sc failure`).

---

## 2026-12-11 — U11 CI düzeltmesi: ad kısıtlaması testi (günlük ajan)

**Neden yeni madde yok:** `gelistirme`'deki son derleme (`4c60ea3`, U11) Windows CI'da **başarısız**:
207 testten 1'i — `CertAuthority: kisitlamali kök roblox disi yapragi dogrulamaz` ("roblox disi ad
reddedilir"). Kural gereği bugün önce derleme düzeltildi; sıradaki madde (D10) yarına kaldı.

**Neden:** test reddi `X509Chain.Build()`'in dönüşünden okuyordu; kök testte güvenilen depoda değil
(`ExtraStore` + `AllowUnknownCertificateAuthority`). Bugün iki ara deneme CI'da tanıyı verdi:
`357b4d7` (durum bayraklarına bakmak) → `build=True, UntrustedRoot`; `fd30ff6` (kısıtlamayı ara CA'ya
taşımak) → yine `build=True, eleman=3, UntrustedRoot`. Yani CryptoAPI ad kısıtlamasını **yalnızca
güvenilen köke dayanan zincirde** değerlendiriyor. Kökü makinenin deposuna eklemek testte kabul
edilemez (makineyi değiştirir).

**Ne değişti (son hâl)**
- `tests/CertAuthorityTests.cs`:
  - Yeni iç sınıf `ExclusiveChain` (crypt32 P/Invoke): bellek içi bir depoya yalnızca üretim kökünü
    koyar, `CertCreateCertificateChainEngine` ile `hExclusiveRoot` = bu depo olan geçici bir zincir
    motoru açar (Windows 7+; ağ erişimi kapalı: `CERT_CHAIN_CACHE_ONLY_URL_RETRIEVAL`), zinciri
    `CertGetCertificateChain` ile kurar, `new X509Chain(ctx)` ile durumları okur, her şeyi `finally`
    içinde serbest bırakır. Makine/kullanıcı sertifika depoları değişmez.
  - `HasNameConstraintError(leaf, root, out status)`: `HasNotPermitted/HasExcluded/HasNotDefined/
    HasNotSupportedNameConstraint`, `InvalidNameConstraints` bayraklarını arar; ileti tüm bayrakları yazar.
  - `ChainRejectsForeignName`: `games.roblox.com` ad hatası vermez ve kök bu motorda güvenilirdir
    (`UntrustedRoot` yok); `www.example.com` ve `evilroblox.com` ad kısıtlaması hatası **verir**.
- Uygulama kodu (`src/`) değişmedi.

**Önemli:** Bu sürüm de CI'da başarısız olursa ve iletide `UntrustedRoot` yoksa ama ad bayrağı da
yoksa, Windows **kökteki** ad kısıtlamasını uygulamıyor demektir: U11'in "anahtar sızsa bile yalnızca
roblox.com" koruması Windows'ta geçersiz olur (kökü kapatınca kaldırma kısmı yine geçerli).

**Derleme:** mono `mcs -langversion:5` ile uygulama ve testler derlendi; mono'da 194 geçti, 7 atlandı,
6 başarısız (hepsi önceki gibi `CertificateRequest` → `PlatformNotSupportedException`). Asıl doğrulama
Windows CI'dadır.

**Proje sahibi için:** `test.ps1` → tümü geçmeli (207). Test başarısız olursa iletideki "durum: …"
bayrakları nedeni gösterir.

**Kalan iş:** D10 (Önerilen sıra 5).

---

## 2026-12-10 — U11: kök CA relay kapalıyken kaldırılır + ad kısıtlaması (günlük ajan)

**Madde:** U11 (Önerilen sıra 4). Önceki CI (`eaf83b5`, U9) başarılı; HAFTALIK-ANALIZ'de `gelistirme`
için açık hata yok (v1.4.3 `HostRewriter` takip düzeltmesi M12 commit'inde yapılmıştı).
**K7 atlandı:** düzeltilecek tek yer `.github/workflows/release.yml` içindeki release notu; günlük
ajanın bu dosyaya dokunması yasak. Proje sahibi elle düzeltmeli. Beklenen sıra: kutuyu işaretle →
(isteğe bağlı Başlat ile dene, Durdur) → "Servis olarak kur". README'deki Roblox bölümü zaten bu
sırayı bozmuyor.

**Ne değişti**
- `src/CertAuthority.cs`:
  - `MakeRoot` köke **kritik** Name Constraints uzantısı (OID 2.5.29.30) ekler: izinli `dNSName`
    `roblox.com` (kendisi + tüm alt adları; `HostsFile.DefaultHosts`'un hepsi bunun altında), dışlanan
    `iPAddress` `0.0.0.0/0` ve `::/0`.
  - Yeni saf `BuildNameConstraints(string[])` (DER kodlayıcı; boş/ASCII dışı/boşluklu adı reddeder),
    `DerTlv` (kısa ve 1–2 baytlık uzun uzunluk biçimi), `HasExpectedNameConstraints` (uzantı var,
    kritik ve baytları bu sürümünkiyle aynı mı), sabitler `NameConstraintsOid`, `PermittedDnsNames`.
  - `EnsureRoot`: diskteki `root.pfx` kısıtlamasızsa (U11 öncesi kök) uyarı yazılır, anahtar kabı ve
    dosya silinir, yeni kök üretilir; mevcut `InstallRoot` eski aynı adlı kökü güvenilen köklerden
    kaldırır → kurulu kök **bir kez** yenilenir.
- `src/RobloxRelayHost.cs` `RecoverIfBroken` (`roblox_relay=0` ile GUI Başlat, arka plan ve servis
  girişinde zaten çağrılıyordu): güvenilen köklerde NewWRLDPI kökü varsa ya da `root.pfx` diskte
  duruyorsa `CertAuthority.UninstallRoot()` çağrılır, sonucu günlüğe yazılır
  ("Roblox erişimi kapalı: Yerel kök sertifika kaldırıldı (N kayıt).").
- Testler (`tests/CertAuthorityTests.cs`, +5): beklenen DER baytları, geçersiz ad, DER uzun uzunluk,
  kökte kritik kısıtlama, kısıtlamalı kökün `www.example.com` / `evilroblox.com` yaprağını
  zincirlememesi (`games.roblox.com` zincirlenir).
- README: Roblox bölümü ve `roblox_relay` satırı (ad kısıtlaması, kapalıyken kaldırma).

**Yeni ayar:** yok (güvenlik düzeltmesi, doğrudan etkin).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama ve testler derlendi. 207 test: 194 geçti,
7 atlandı (WinDivert.dll yok), 6 başarısız — hepsi `CertificateRequest` kullanan CertAuthority
testleri, mono'da `PlatformNotSupportedException` (önceden de 4'ü aynı nedenle başarısızdı; 2'si yeni).
Saf DER testleri geçti. Ayrıca aynı kısıtlama `openssl req -addext nameConstraints=...` ile üretildi:
bizim baytlarımız openssl'inkiyle **birebir aynı**; `openssl verify` `games.roblox.com`'u kabul,
`www.example.com` ve `evilroblox.com`'u ret etti. Windows CryptoAPI'nin kökteki kısıtlamayı
uygulaması CI'daki (`test.ps1`) "roblox disi yapragi dogrulamaz" testiyle doğrulanacak.

**Windows'ta test**
1. `powershell -ExecutionPolicy Bypass -File test.ps1` → tümü geçmeli (özellikle 9 CertAuthority testi).
2. Eski kök varken (v1.4.3 ile `roblox_relay=1` çalıştırılmış makine) kutuyu işaretleyip Başlat:
   günlükte "eski kök sertifika ad kısıtlamasız; … yeni kök üretiliyor" görünmeli. `certlm.msc` →
   Güvenilen Kök → "NewWRLDPI Local Root" **tek** kayıt; Ayrıntılar → "Ad Kısıtlamaları"
   (Name Constraints) alanında `İzin verilen: DNS Adı=roblox.com`, `Dışlanan: IP Adresi=0.0.0.0…`.
3. Tarayıcıda `https://www.roblox.com` açılmalı (yaprak kısıtlamayı geçer). Roblox Player denenmeli.
4. Durdur → kutunun işaretini kaldır → Başlat: günlükte "Roblox erişimi kapalı: Yerel kök sertifika
   kaldırıldı (1 kayıt)." görünmeli; `certlm.msc`'de kök, `%ProgramData%\NewWRLDPI\ca` klasörü ve
   `NewWRLDPI-root.crt` kalmamalı. Aynı Başlat ikinci kez yapılınca satır bir daha çıkmamalı.

**Bilinen riskler**
- Bir istemci kökteki ad kısıtlamasını desteklemiyorsa (çok eski yazılım) kök yine de çalışır,
  yalnızca kısıtlama koruması o istemcide olmaz. Kritik uzantıyı hiç tanımayan bir istemci kökü
  reddeder; bu durumda yalnızca Roblox açılmaz (güvenli taraf). Windows/Chrome/Edge/Firefox destekler.
- Servis `roblox_relay=1` ile kuruluyken, servis durdurulmuş hâlde GUI kutu işaretsiz başlatılırsa kök
  kaldırılır; servis sonraki başlayışında yeni kök üretip kurar (tarayıcı/Firefox'a elle aktarılmış
  `.crt` varsa yeniden aktarılmalı).

**Kalan iş:** yok. Sıradaki madde: D10 (`dns-doh.ps1` sarmalayıcı + README "Önce DNS").

---

## 2026-12-09 — U9: korumalı %ProgramData%\NewWRLDPI (günlük ajan)

**Madde:** U9 (Önerilen sıra 2). Önceki CI (`7a5f802`) başarılı; HAFTALIK-ANALIZ'de `gelistirme` için açık hata yok.

**Ne değişti**
- Yeni `src/ProtectedStore.cs`: saf `CheckAcl(ownerSid, aces)` (sahip Administrators/SYSTEM/TrustedInstaller
  olmalı; bu üçü dışında herhangi bir SID'e yazma hakkı veren Allow kuralı — WriteData, AppendData,
  DeleteChild, WRITE_DAC, WRITE_OWNER, GENERIC_WRITE/ALL — varsa güvenilmez; Deny ve InheritOnly kurallar
  sayılmaz). `Inspect` (gerçek ACL'i okur), `Harden` (sahip = Administrators, devralma kapalı,
  Admins+SYSTEM tam, isteğe bağlı Users okuma; sahip atanamazsa yalnızca DACL), `PrepareDir`
  (oluştur + koru + denetle), `DiscardIfUntrusted` (güvenilmeyen dosyayı sil + günlüğe yaz), `DataDir`.
- `src/CertAuthority.cs` `EnsureRoot`: önce `%ProgramData%\NewWRLDPI` (Users okur) ve `ca\` (yalnızca
  yönetici) korunur; korunamazsa `IOException` (kök yüklenmez/kurulmaz, relay başlamaz). `root.pfx`
  güvenilmezse silinir ve **hiç yüklenmez** (silinemese bile), yeni kök üretilir. Yazılan pfx/crt
  `Harden` edilir; önceden bırakılmış `.crt` üzerine yazılmadan önce silinir. `InstallRoot` artık aynı
  adlı ama farklı parmak izli kökleri güvenilen köklerden kaldırır (döndürdüğü sayı günlüğe yazılır).
  `RestrictToAdmins` kaldırıldı (yerini `ProtectedStore.Harden` aldı). Yeni `Log` alanı;
  `RobloxRelayHost.Start` bağlar.
- `src/DnsHelper.cs`: `BackupPath` = `ProtectedStore.DataDir`. `LoadBackup(Action<string> log)`:
  klasör korunamazsa yedek okunmaz; güvenilmeyen `dns-yedek.ini` (ve eski konumdaki yedek) yok sayılıp
  silinir. `SaveBackup`: klasör korunamazsa ya da güvenilmeyen eski dosya silinemezse hata → DNS
  değiştirilmez (mevcut yol). `RecoverIfBroken` her girişte `LoadBackup(log)` çağırıp uyarıyı günlüğe yazar.
- `src/DnsBackup.cs`: `IsValidServer` (yalnızca IP karakterleri, doğru aile, IPv4 tam 4 parça),
  `IsSafeIfaceName` (`"`/denetim karakteri yok, ≤256), `AllValidServers`. `RestorePlan`: güvensiz adlı
  arayüz atlanır; geçersiz girdisi olan aile DHCP'ye döner → `netsh` argümanına yalnızca IP girer.
- Testler: `tests/ProtectedStoreTests.cs` (7), `tests/DnsBackupTests.cs` +4; `test.ps1` listesine `ProtectedStore.cs`.
- README: DNS yedeği ve Roblox kök sertifika paragraflarına koruma notu.

**Yeni ayar:** yok (güvenlik düzeltmesi, doğrudan etkin).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (`src/*.cs`, WinForms/Drawing/ServiceProcess/Core)
ve testler derlendi. 202 test: 191 geçti, 7 atlandı (WinDivert.dll yok), 4 başarısız (CertAuthority,
mono'da `PlatformNotSupportedException`; önceden de aynı). Yeni 11 testin tümü geçti. ACL kodu
(`Inspect`/`Harden`) Linux'ta çalıştırılamadı; yalnızca derlendi.

**Windows'ta test**
1. `powershell -ExecutionPolicy Bypass -File test.ps1` → tümü geçmeli.
2. Programı yönetici olarak açın; `icacls "%ProgramData%\NewWRLDPI"` → sahibi/izinler: yalnızca
   `BUILTIN\Administrators` ve `NT AUTHORITY\SYSTEM` (F), `BUILTIN\Users` (RX); `(I)` devralma yok.
   `icacls "%ProgramData%\NewWRLDPI\ca"` → yalnızca Administrators + SYSTEM.
3. Engelli bir siteyle DNS değiştirin (Otomatik/Windows DoH) ve "DNS'i geri al" deyin → önceki ayar geri gelmeli.
4. Olumsuz test (DNS): yönetici olmayan bir hesapla (ya da `icacls dns-yedek.ini /grant Users:M`
   ile izin verip) `dns-yedek.ini` oluşturun/değiştirin; programı açınca günlükte
   `Güvenlik: DNS yedeği (…) yok sayıldı: yönetici olmayan hesaba yazma izni var` görünmeli, dosya silinmeli.
5. Olumsuz test (CA): `roblox_relay=1` ile bir kez çalıştırın, durdurun; `icacls "%ProgramData%\NewWRLDPI\ca\root.pfx" /grant Users:M`
   verin, tekrar başlatın → günlükte `Güvenlik: önceden bırakılmış kök sertifika anahtarı … yok sayıldı` ve
   `… eski/yabancı NewWRLDPI kökü vardı; kaldırıldı` görünmeli; `certlm.msc` → Güvenilen Kök'te tek bir
   "NewWRLDPI Local Root" kalmalı; `https://www.roblox.com` açılmalı.
6. Servis modunda (`--install`) aynı akış: EventLog'da hata olmamalı, Roblox açılmalı.

**Riskler / kalan iş:** Var olan kurulumlarda klasör ilk açılışta yeniden izinlendirilir (devralınan
Users-oluşturma hakkı kalkar). Sahip `Administrators` yapılamazsa (ör. önceden yabancı bir hesabın
oluşturduğu ve yöneticiye izin vermeyen klasör) DNS değiştirilmez ve Roblox erişimi başlamaz — günlükte
neden yazılır; elle `takeown /f "%ProgramData%\NewWRLDPI" /a /r` gerekir. Kök yeniden üretildiyse Firefox/Zen'e
elle aktarılmış eski `.crt` yeniden aktarılmalı. IPv6 yedeğinde `%kapsam` içeren adresler artık geçersiz
sayılır (o arayüzün IPv6 DNS'i DHCP'ye döner). U11 (kapatınca kökü kaldırma, Name Constraints) ayrı madde.

---

## 2026-12-08 — M12: relay sunucu sertifikası ad denetimi (günlük ajan)

**Madde:** M12 (Önerilen sıra 1). Ayrıca HAFTALIK-ANALIZ 2026-12-07'nin `6d3e6ba` (v1.4.3) için
istediği takip düzeltmesi: `HostRewriter` artık yalnızca istek başlığındaki `Host:` satırını değiştirir.

**Ne değişti**
- `src/TlsRelay.cs` `RelayPolicy`: saf `CertCoversHost(IList<string> sanDnsNames, string host)`
  (tam ad ya da tek etiketli joker; `*.roblox.com` → `www.roblox.com` evet, `roblox.com` /
  `a.b.roblox.com` / `*.com` / `w*.roblox.com` hayır; harf ve sondaki nokta normalize),
  `ParseSanDnsNames(byte[] der)` (SAN uzantısının DER değerinden `[2]` dNSName girdileri, her
  uzunluk/sınır denetimli; yerelleştirilmiş `Format()` kullanılmaz), `SanDnsNamesOf(X509Certificate2)`
  (OID 2.5.29.17).
- `TlsRelay.Handle` doğrulama geri çağrısı: zincir + verici politikası geçse bile SAN gerçek hedefi
  kapsamıyorsa reddedilir. Hedef `outHost`'tur (takma ad varsa `clientsettings.roblox.com`, yoksa SNI).
  SAN uzantısı yoksa reddedilir. Günlük: `relay: <sni> için sunucu TLS başarısız (sertifika adı uyuşmuyor: <SAN listesi>)`.
- `src/HostRewriter.cs` yeniden yazıldı: akışı HTTP/1.x istek başlığı / gövde olarak izler. Yalnızca
  başlık bloğundaki `Host:` değeri (büyük/küçük harf duyarsız, isteğe bağlı `:port`) değiştirilir;
  gövde `Content-Length` kadar dokunmadan geçer (Content-Length bozulmaz, gövde sonunda bayt
  bekletilmez → askıda kalma yok); keep-alive sonraki istekler de yeniden yazılır. `Transfer-Encoding`,
  çözülemeyen `Content-Length` ya da 64 KB'ı aşan başlık görülürse bağlantının geri kalanı aynen aktarılır.
- Testler: `tests/TlsRelayTests.cs` +6 (tam ad, joker, apex/çok seviye/aşırı geniş joker, alakasız
  alan/son ek hilesi/boş liste, DER ayrıştırma kısa+uzun biçim, bozuk veri). `tests/HostRewriterTests.cs`
  yeni anlama göre baştan yazıldı (11 test; genel bayt değiştirme testleri kaldırıldı).
- README "Roblox erişimi": sertifika adı denetimi bir cümleyle anlatıldı.

**Yeni ayar:** yok (güvenlik düzeltmesi, doğrudan etkin; yalnızca `roblox_relay=1` yolunu etkiler).

**Derleme:** yerelde mono `mcs -langversion:5` ile uygulama (`src/*.cs`) ve testler derlendi.
191 test: 180 geçti, 7 atlandı (WinDivert.dll yok), 4 başarısız (CertAuthority, mono'da
`PlatformNotSupportedException`; önceden de aynı). Yeni/yeniden yazılan 17 testin tümü geçti.

**Windows'ta test**
1. `powershell -ExecutionPolicy Bypass -File test.ps1` → tümü geçmeli.
2. `roblox_relay=1` ile başlatın; tarayıcıda `https://www.roblox.com` açılmalı. Günlükte
   "sertifika adı uyuşmuyor" satırı OLMAMALI.
3. Roblox Player'ı açın (clientsettingscdn takma adı): "Critical Error" çıkmamalı; günlükte
   `clientsettingscdn … -> clientsettings` satırı görünmeli, ad uyuşmazlığı olmamalı.
4. (İsteğe bağlı, olumsuz test) `hosts`'a geçici olarak `127.0.0.1 example.com` ekleyip relay'e
   `https://example.com` ile bağlanmak sertifika kökü sebebiyle zaten başarısız olur; asıl olumsuz
   durum (yoldaki saldırganın başka ad için geçerli sertifikası) sahada üretilemez, birim testlerle sınanır.

**Riskler / kalan iş:** Roblox bir edge'de SAN'ı hedef adı kapsamayan bir sertifika sunuyorsa o ad
artık reddedilir (önceden geçerdi) — günlükteki SAN listesine bakılarak görülür. Chunked istek gövdesinden
sonra aynı bağlantıdaki istekler yeniden yazılmaz (Roblox clientsettings GET kullandığı için beklenmiyor).

---

## 2026-12-07 — M3: otomatik TTL (günlük ajan)

**Madde:** M3 (sabit TTL, oto-TTL yok). Önerilen sırada M1, M2'den sonraki madde. Not: yurttaki proxy tipi
FortiGate'te (M10) TTL yöntemi zaten işe yaramıyor; bu iş ev/ISS hatları içindir.

**Ne değişti**
- Yeni `src/AutoTtl.cs`: saf `AutoTtl.EstimateHops` (başlangıç TTL 64/128/255 varsayımı) ve
  `AutoTtl.ComputeFakeTtl` (`atlama − 2`, en fazla 10; sonuç 2'den küçükse 0 = TTL'li sahte paket
  gönderme). `AutoTtlTable`: uzak adres → SYN-ACK TTL'i; kilitli (iki iş parçacığı), en çok 4096
  kayıt (dolunca temizlenir), 10 dk geçerlilik, `TickCount` taşmasına dayanıklı; SYN-ACK bayrakları,
  IP sürümü, protokol ve her dizi erişimi sınır denetimli.
- `src/EngineOptions.cs`: `AutoTtl` alanı (varsayılan `false`), `BuildAutoTtlFilter()`
  (`inbound and ip and tcp and tcp.Syn and tcp.Ack and (tcp.SrcPort == 80 or tcp.SrcPort == 443)`,
  `ipv6=1` ise `(ip or ipv6)`), `Describe` → `(TTL=oto, yedek 5)`.
- `src/DpiEngine.cs`: `auto_ttl` açıksa `Start` üçüncü bir **SNIFF** tutamacı açar (paket bekletilmez,
  yeniden gönderilmez; açılamazsa uyarı + sabit TTL). `AutoTtlLoop` tabloyu doldurur.
  `ResolveFakeTtl` hem `SendFake` hem `SendContinuation` (M2) için `ttl` yönteminin TTL'ini seçer;
  SYN-ACK görülmemişse `fake_ttl`. Diğer sahte yöntemler etkilenmez. `Stop` sayaçları günlüğe yazar.
- `src/AppConfig.cs`: `auto_ttl` anahtarı (okuma/yazma/motora geçirme). README ayar tablosu.
- Testler: `tests/AutoTtlTests.cs` (8 test), `test.ps1` listesine `AutoTtl.cs`.

**Yeni ayar:** `auto_ttl=0|1`, varsayılan `0` (kapalı). Kapalıyken davranış birebir eskisi gibi.

**Derleme:** yerelde mono `mcs -langversion:5` ile hem uygulama (`src/*.cs`, WinForms/ServiceProcess
referanslarıyla) hem testler derlendi; 181 testten 170 geçti, 7 atlandı (WinDivert.dll yok), 4 başarısız
(CertAuthority, mono'da `PlatformNotSupportedException`; değişiklikten önce de aynı). Yeni 8 test geçti.

**Windows'ta test**
1. `powershell -ExecutionPolicy Bypass -File test.ps1` → tümü geçmeli.
2. `build\config.ini`'ye `auto_ttl=1` ekleyin (ve `fake_method` içinde `ttl` olsun, örn. Genel profil).
3. Programı yönetici olarak başlatın; günlükte "Otomatik TTL aktif" ve stratejide `(TTL=oto, yedek 5)` görünmeli.
4. Engelli bir siteyi açın; motoru durdurunca "Otomatik TTL: kullanılan N, … atlanan M" satırında N > 0 olmalı.
5. `auto_ttl=0` ile önceki davranışa dönüldüğünü doğrulayın.

**Riskler / kalan iş:** Yol asimetrikse atlama tahmini yanılabilir (`− 2` payı bunun için). DPI sunucuya
2 atlamadan daha yakınsa artık hiç TTL'li sahte paket gitmez — bu durumda `seq`/`chksum` gibi TTL'siz
yöntemler gerekir. Otomatik tarama (StrategyScan) `auto_ttl`'yi henüz aday olarak denemiyor; arayüzde
onay kutusu yok (yalnızca `config.ini`). Pay (`Delta`) ve üst sınır ayarlanabilir değil (sabitler `AutoTtl` içinde).

---

## 2026-12-07 — Roblox yerel TLS relay (Aşama 2, M11) — v1.4.0

Saha raporu Aşama 1'den sonra: yurttaki engel **proxy tipi FortiGate**; yalnızca ClientHello'daki
SNI'ye bakıp tanınan adlara RST atıyor (paket düzeyi yöntemler 20/20 başarısız). Sahada doğrulandı:
Roblox IP'lerine (`128.116.0.0/16`) **sahte SNI** ile bağlanınca FortiGate geçiriyor, sunucu geçerli
public (Sectigo) sertifika veriyor ve içeriği **Host başlığına** göre sunuyor → `https://www.roblox.com`
200 OK geldi. Buna dayanarak yerel bir TLS relay kuruldu:

1. **SniTools** — sahte SNI üretimi (aynı uzunluk), Roblox IP aralığı, ClientHello SNI ayrıştırma (9 test).
2. **CertAuthority** — yerel kök CA + yaprak sertifika (`CertificateRequest`/`CreateSelfSigned`, kutu içi
   `csc`); kök yalnızca bu makinede, `%ProgramData%\NewWRLDPI\ca`; LocalMachine güvenilen köke kurulur;
   SslStream için yaprak kalıcı anahtar kabına PFX ile alınır (4 test).
3. **TlsRelay** — istemci TLS'ini yerelde karşılar (SNI'ye göre yaprak), sahte SNI ile Roblox'a çıkar,
   sunucunun **gerçek** sertifikasını doğrular (ad uyuşmazlığı hariç; FortiGate/kendi kök reddedilir),
   baytları aktarır. Gerçek IP'yi hosts'u **atlayarak** çözer (DoH, olmazsa 1.1.1.1 düz UDP) (4 test).
4. **HostsFile** — Roblox adlarını `127.0.0.1`'e eşler; `BuildBlock`/`StripBlock`/`Merge` saf ve
   idempotent; Apply/Remove (7 test). *WinDivert yerine hosts seçildi (güvenlik; bkz. tasarım dokümanı).*
5. **Bağlama** — `roblox_relay=0|1` ayarı (varsayılan kapalı), GUI onay kutusu, servis/arka plan
   başlat-durdur, `RobloxRelayHost` fail-safe sıra (hosts yazılamazsa relay durur, hosts'a dokunulmaz;
   yönetici olmadan doğrulandı), `Servisi kaldır` kök CA + hosts'u temizler.

Kök CA kurulumu ve oyun istemcisinin (Roblox Player) sertifika sabitleyip sabitlemediği **kullanıcı
tarafından onaylandı** (web sitesi büyük olasılıkla açılır; oyun istemcisi belirsiz, sahada test edilecek).
162/162 test. `gelistirme` dalına itildi → CI artifact kullanıcı testi için.

---

## 2026-12-06 — Yurt ağı: DNS güvenlik kapısı (A), Tanı modu (B); yerel DNS (C) ertelendi

Proje sahibiyle etkileşimli oturum. Sebep: üniversite yurdunda VPN ve dış DNS engelli; Windows
DNS'i 1.1.1.1 yapılınca ya da program başlayınca **internet tamamen kesiliyor**, Discord/Roblox
açılmıyor. Tasarım notu: `docs/superpowers/specs/2026-12-06-yurt-agi-dns-design.md`.

**Ne değişti**
- **A — DNS güvenlik kapısı** (`src/DnsHelper.cs` yeniden yazıldı): `DnsMode`
  (`System`/`DohWindows`/`LocalStub`/`Auto`), saf `DnsPolicy.Decide` (Win11 + DoH sondası
  sonucuna göre karar; hiçbir yol doğrulanmazsa **DNS'e dokunulmaz**). `Apply` değiştirmeden
  önce çözümleyiciye Windows'un kullanacağı SNI ile gerçek DoH sorgusu atar
  (`ProbeWindowsStyleDoh`); `Teardown` yalnızca stub modunda geri alır (`852da41` davranışı
  korunur); `RecoverIfBroken` her giriş noktasında (arayüz ctor, `--background`, servis
  `OnStart`) bozuk kalan DNS'i yedekten geri alır. `netsh set dns ... validate=no`.
  Yeni `src/DnsBackup.cs`: arayüz başına kayıt defterinden (`Tcpip`/`Tcpip6` `NameServer`,
  `DhcpNameServer`) `dns-yedek.ini`; `IsOurs` listesi; `ResetDns` yedekten geri yükler.
  Yeni `src/DohClient.cs`: elle HTTP/1.1 POST `application/dns-message` üzerinden
  `SslStream` (TLS 1.2, sertifika doğrulaması **gevşetilmez**, yalnızca tanı için kaydedilir;
  Content-Length ve chunked gövde). `src/DnsMessage.cs`: RFC 1035 sorgu/yanıt, sınır denetimli
  ad açma, `Truncate`/TC, EDNS boyutu.
- `src/AppConfig.cs`: saf `FromLines`/`ToLines`; `dns_mode`, `doh_endpoints`, `stub_fallback`,
  `stub_local_to_upstream`, `stub_cache_max`; eski `set_dns=0/1` → `system`/`auto`.
- Giriş noktaları: `MainForm` DNS onay kutusu → "DNS:" açılır listesi; motor **önce** başlar,
  DNS sonra `ThreadPool`'da uygulanır; `StopEngine`/kapanış → `Teardown`. `ServiceMode.OnStart`
  kurtarma + motor + `RequestAdditionalTime(20000)` ile arka planda `Apply`; `OnStop` →
  `Teardown`. `Program.RunBackground` aynı sıra. `guncelle.ps1` artık `set_dns=1` yerine
  `dns_mode=auto` yazar (açık `doh_windows`/`local_stub` korunur).
- **B — Tanı modu** (`src/NetDiag.cs`, `src/DnsProbe.cs`, `src/SinkholeDetector.cs`,
  `src/HttpProbe.cs`, `src/DohEndpoint.cs`, `ConnTest.TestIp`): "Tanı (rapor)" düğmesi ve
  `--tani` → `tani-raporu.txt` (exe yanı, olmazsa `%TEMP%`). Bölümler paralel, 30 s küresel
  süre sınırı: sistem DNS (kayıt defteri, Win11 DoH, yedek, 53 dinleyeni), düz UDP 53 (yurt DNS
  + 1.1.1.1/8.8.8.8/9.9.9.9 × 3 ad, sinkhole etiketi), 8 DoH ucu, Discord/Roblox'a gerçek IP ile
  TCP 443 (SNI, sertifika) + HTTP 80 (engel sayfası imzası: FortiGate/Sophos/Palo Alto/Check
  Point/Umbrella/TİB), STUN/UDP çıkışı, 6 atlama TTL izi, WinDivert durumu + çakışan araçlar.
  `Summarize` engel türünü (DNS / SNI / IP / yok) ve öneriyi yazar; güvenlik duvarını, HTTP
  sayfası yoksa SSL denetimi sertifikasının vereninden (`fortinet`, `sophos`, `palo alto`) tanır.
- `src/AppVersion.cs` (`1.3.0`), `app.manifest` 1.3.0.0; `DpiEngine.DriverDiagnostics` internal.
- Testler (`test.ps1` → **137/137**, inceleme düzeltmeleriyle): `DnsMessageTests`, `DnsBackupTests`, `DnsProbeTests`
  (STUN), `DnsPolicyTests`, `AppConfigTests`, `DohHttpTests`, `SinkholeDetectorTests`,
  `HttpProbeTests`, `NetDiagTests`. `$underTest` listesi genişletildi.
- Dokümanlar: README "Yurt / kurum ağları" bölümü, CLI/ayar/sorun giderme tabloları;
  `paketle.ps1` OKU.txt; `release.yml` gövdesi; EKSIKLER D7/D8/U8/M10.

**Yeni ayar:** `config.ini` → `dns_mode=auto` (varsayılan). `system` = dokunma;
`doh_windows` = Win11 DoH (sınamalı); `local_stub` = bu sürümde henüz yok, "değiştirilmedi" der.

**Saha ölçümü (2026-12-06, yurt ağı, geçici konsol harness'ı ile `NetDiag.Run`):** yurt DNS'i ve
1.1.1.1/8.8.8.8 UDP 53 hepsi gerçek IP veriyor (DNS engeli **yok**); STUN açık (UDP çıkışı var);
`discord.com`, `gateway.discord.gg`, `www.roblox.com` gerçek IP'lerine TLS el sıkışması **RST**;
`example.com` ve `cloudflare-dns.com@104.16.248.249` TLS **OK**; `dns.mullvad.net` DoH ucunda
`E=support@fortinet.com` imzalı sahte sertifika (FortiGate SSL denetimi). Sonuç: engel türü
**SNI (TLS RST)**; bu, motorun bölme/sahte paket yöntemlerinin hedefi. Kullanıcının bildirdiği
"DNS değişince internet kesildi" belirtisi bu ölçümde yeniden üretilemedi; A yine de bunu
önler. **C (yerel DNS) bu yüzden ertelendi** (EKSIKLER D8).

**Derleme:** Windows'ta `build.ps1` → TAMAM, `test.ps1` → 137/137.

**Windows'ta / yurtta test**
1. `build.ps1`; arayüzü yönetici olarak açın. Motor kapalıyken **Tanı (rapor)** → ~30 s →
   `tani-raporu.txt`; `ÖZET` bölümünde `ozet.engel_turu` bakın.
2. DNS listesi `Otomatik` → **Başlat**. Günlükte ya `DoH doğrulandı (…)` ya da
   `DNS değiştirilmedi: …` olmalı; **her iki durumda** nötr bir site açılmalı.
3. **Bağlantıyı test et** → RST ise **Otomatik bul** (1-3 dk) → `tarama-sonucu.txt`.
   Bulunursa Discord'u tepsiden tamamen kapatıp açın; Roblox'u deneyin.
4. **Durdur** / pencereyi kapat → internet açık kalmalı. `--reset-dns` → `dns-yedek.ini`'deki
   eski ayar dönmeli (statik DNS'li makinede denetleyin).
5. Arıza tatbikatı: Windows DoH uygulanmış haldeyken (`ipconfig /all` 1.1.1.1) DNS'i elle bozup
   programı açın → `Önceki çalıştırmadan kalan bozuk DNS ayarı geri alındı`.
6. Gönderilecekler: `tani-raporu.txt`, `tarama-sonucu.txt`, günlük metni.

**İnceleme sonrası düzeltmeler (aynı gün, tam dal incelemesi):**
- Windows DoH motor açıkken sınanıp motor kapanınca yerinde kalıyordu (parçalama DoH'un kendi
  TLS'ini geçiriyorsa pencere kapanınca DNS ölür): `Teardown` artık motor kapalıyken yeniden
  sınar; geçmiyorsa yedekten geri alır (`DnsPolicy.OnTeardown`). Sonda sürerken Durdur
  gelirse eski `Apply` uygulamaz (nesil sayacı).
- Yedek, programın kendi yazdığı 1.1.1.1'i "orijinal" kaydedebiliyordu (arayüzden sonra servis
  kurulumu: servis klasöründe yedek yok → yeni anlık görüntü). Yedek artık makine çapında tek
  dosya (`%ProgramData%\NewWRLDPI\dns-yedek.ini`), arayüz başına eski yedekle birleştirilir
  (`DnsBackup.Merge`), bizim statik liste asla geri yazılmaz (`RestorePlan`), yedek yazılamazsa
  DNS değiştirilmez. Geri alma yedekteki her arayüzü (kapalı olsa da) kapsar, yedekte olmayana
  dokunmaz.
- `AppConfig` yeniden yazılırken `ipv6` / `multi_segment` (M1/M2) düşmüştü; geri geldi, gidiş-dönüş
  testi eklendi.
- Tüm DNS değişiklikleri tek sırada: süreç içi kilit + `Global\NewWRLDPI.Dns` mutex (arayüz,
  servis, arka plan). Sonda düştüğünde mevcut DNS bizimse ve yedek varsa eski ayara dönülür;
  yedek yoksa (v1.2) DHCP DNS'i yanıt veriyorsa DHCP'ye dönülür.
- Tanı: zaman aşımında rapor kopyadan üretilir (geç yazan bölümler "Collection was modified"
  vermez); ölçülmemiş tcp443 "SNI engeli" sayılmaz (`ölçülemedi`); dış UDP 53 ölçülmediyse
  `ölçülemedi`; hedef adları paralel çözülür; iş parçacığı gövdeleri `Guarded` (beklenmeyen hata
  süreci düşürmez); `ThreadPool.SetMinThreads(32)`.
- Öneri metinleri var olmayan `local_stub` modunu önermiyor; `Otomatik bul` DNS kararı UI yerine
  tarama iş parçacığında; açılış kurtarması `Shown` sonrasında.
- Testler: 120 → 137.

**Bilinen riskler / kalan iş**
- "Otomatik bul"un FortiGate SNI RST'sine karşı çalışan bir yöntem bulup bulamayacağı
  bilinmiyor (M10); bulamazsa Aşama 2 (ör. SNI'siz/ECH, ya da farklı yaklaşım) gerekir.
- `local_stub` seçeneği arayüzde görünür ama bu sürümde iş yapmaz (açıkça loglanır).
- Ertelenen küçük bulgular: netsh çıktısı `ReadToEnd` sonrası `WaitForExit` (takılırsa zaman
  aşımı işlemez); IPv6 DoH çözümleyicisi ve ikincil çözümleyici sınanmadan uygulanır; DoH HTTP
  ayrıştırmasında bozuk `Content-Length` kenar durumları; `guncelle.ps1` `dns_mode=system`'i
  `auto` yapar; `doh_endpoints` okunur ama kullanılmaz; `--set-dns/--reset-dns` winexe'de
  çıktı göstermez; `ApplyDnsAsync` paylaşılan `_cfg`'yi kullanır.
- Tanı raporu LAN/yurt/genel IP içerir; kullanıcı paylaşmadan önce bilgilendirildi (README).
- `DohEndpoint.Default` önyükleme IP'leri zamanla değişebilir; rapor hangilerinin çalıştığını
  gösterir, `doh_endpoints` ile değiştirilebilir.

**Saha sonucu (2026-12-07, kullanıcı, yurt, test derlemesi dcecc97):** Tanı 1 s'de bitti; DNS temiz, 12 DoH ucunun 9'u çalışıyor (mullvad FortiGate CA ile MITM, quad9 HTTP 505), UDP açık, üç hedefte SNI RST, imza FortiGate. "Otomatik bul" 20/20 KALDI: bölme ve geçersiz sahte → RST, geçerli sahte (MD5, TTL 2–10) → TLS-HATA → proxy tipi denetim (M10 güncellendi). Motor açıkken DoH sondası başarısız (sahte paket proxy'ye gerçek veri gibi gitti) → `DNS değiştirilmedi` (internet kesilmedi); motor kapalıyken (tarama öncesi) DoH doğrulandı ve uygulandı. DNS güvenlik kapısı sahada beklendiği gibi çalıştı (D7).

**Sıradaki madde:** M10 Aşama 2 tasarımı (TLS kayıt düzeyinde ClientHello bölme; sonda için motorun atlayacağı port aralığı); ardından M3.

---

## 2026-12-06 — M2: Çok segmentli ClientHello (varsayılan kapalı)

Önceki derleme (`9ffd57c`, GitHub Actions `build`) başarılıydı; `HAFTALIK-ANALIZ.md` henüz yok.
`origin/main` zaten birleşikti.

**Ne değişti**
- Yeni `src/HelloTracker.cs`: SNI'si ilk segmentte bulunamayan ve TLS kaydı segmentten uzun
  olan ClientHello'nun yükünü akış anahtarıyla (kaynak/hedef adres + port) saklar
  (`Remember`). Aynı akışın beklenen sıra numaralı devam segmenti gelince yükleri birleştirip
  SNI'nin **bu segmentteki** konumunu ve ad uzunluğunu verir (`TryContinue`). SNI üçüncü
  segmentteyse birikeni saklamaya devam eder. Sınırlar: en fazla 128 akış (dolunca tablo
  boşalır), 3 sn ömür, en fazla 16 KB + 5 bayt. Yeniden gönderilen / sıra dışı segmentlere
  dokunmaz. Yalnızca motor iş parçacığından kullanılır.
- `src/PacketUtils.cs`: `FindSni` gövdesi tampon tabanlı `FindSniIn(buf, off, len, out nameLen)`
  olarak ayrıldı (davranış aynı; ek olarak `end` dizi boyuna kırpılıyor). Yeni
  `TlsRecordLength`. `BuildFakeClientHello` çekirdeği `BuildFakeSegment(..., sniRel, nameLen)`
  olarak ayrıldı; devam segmentinde ad segment başında (konum 0) olabilir. Eski imzalar korundu.
- `src/DpiEngine.cs` `TrySplitAndSend`: ayar açıksa port 443'te ClientHello'nun ilk segmenti
  `Remember`'a verilir (ilk segment eskisi gibi işlenir); ClientHello olmayan 443 segmenti
  `TryContinue` ile eşleşirse yeni `SendContinuation` çalışır: seçili sahte yöntem(ler)le sahte
  devam segmenti(leri), ardından SNI'de (`sni`, `sni+3`; `snimid`'de adın ortası) bölünmüş gerçek
  segment (ters sıra ayarına uyar). Hiçbir şey uygulanamazsa paket değişmeden gider; gönderim
  hatasında orijinal yeniden yollanır (mevcut davranış). Ayar kapalıyken tablo boşaltılır ve
  eski yola dokunulmaz. "Motor durdu" satırına `coklu segment` sayacı eklendi.
- `src/EngineOptions.cs`: `MultiSegment` (varsayılan `false`), `Describe()` açıkken `coklu-segment`.
- `src/AppConfig.cs`: `multi_segment` anahtarı okunur/yazılır, motora aktarılır.
- Otomatik tarama (`StrategyScan`) kendi seçeneklerini kurduğu için etkilenmez.
- Testler: yeni `tests/HelloTrackerTests.cs` (16 test: iki/üç segment, IPv6, ad segment başında,
  uzantı başlığı bölünmüş, yanlış sıra no / başka akış, süre dolması, akış sınırı, SNI'siz uzun
  ClientHello, `FindSniIn`, `TlsRecordLength`, `BuildFakeSegment`). `tests/TestPackets.cs`'e
  SNI'den önce ~1,2 KB key_share ekleyen `ClientHello(..., padBeforeSni)` aşırı yüklemesi;
  `test.ps1` `$underTest` listesine `HelloTracker.cs` eklendi.
- `README.md`: ayar tablosuna `multi_segment`.

**Yeni ayar:** `config.ini` → `multi_segment=0` (varsayılan kapalı; `1` = açık). Arayüzde onay
kutusu yok; arayüz kaydederken değeri korur.

**Derleme:** Yerelde mono `mcs -langversion:5 -warn:2` ile tüm `src/*.cs` (WinForms/ServiceProcess
referanslarıyla) ve test projesi hatasız, uyarısız derlendi. Testler: 51 testten 44'ü geçti,
0 başarısız, `WinDivert.dll` gerektiren 7 test Linux'ta atlandı (CI'da Windows'ta çalışır).

**Windows'ta test**
1. `powershell -ExecutionPolicy Bypass -File test.ps1` → 51/51 geçmeli.
2. `build.ps1`, arayüzü açıp bir kez **Başlat/Durdur** (`config.ini`'ye `multi_segment=0` yazılır).
3. `build\config.ini` içinde `multi_segment=1` yapın, **Başlat** → günlükte `Strateji: ... coklu-segment`.
4. Chrome/Edge'de (ML-KEM varsayılan açık; `chrome://flags` → *TLS 1.3 post-quantum* = Enabled)
   engelli siteleri ve Discord web'i açın. **Durdur** → "Motor durdu ... coklu segment: N" satırında
   N > 0 olmalı (0 ise tarayıcı ClientHello'yu tek pakette yolluyor ya da SNI ilk segmentte).
5. Aynı siteleri `multi_segment=0` ile karşılaştırın; açıkken bağlantı sorunu (yavaş açılma,
   `ERR_CONNECTION_RESET`) artarsa ayarı kapatın. İsteğe bağlı: Wireshark'ta
   `tls.handshake.type == 1` ile ClientHello'nun iki segmente yayıldığını ve ikinci segmentin
   SNI'de bölündüğünü görebilirsiniz.
6. Servis için ayarı değiştirdikten sonra **Servis olarak kur**'a yeniden basın.

**Bilinen riskler / kalan iş**
- Sahte devam segmenti, DPI'ın ilk segmenti gerçek, ikinciyi sahte görmesine dayanır; TTL
  yönteminde M3'teki mesafe sorunu aynen geçerli.
- Ağ kartının LSO/TSO özelliği açıksa WinDivert ClientHello'yu tek büyük paket olarak görebilir;
  bu durumda zaten eski yol (tek pakette SNI) çalışır ve sayaç artmaz.
- Varsayılanı açmak proje sahibinin denemesinden sonra ayrı bir karar (`EngineOptions.MultiSegment`).
- Gerçek tarayıcıdan alınmış ClientHello örneği testlere eklenmedi (yalnızca yapay örnek).

**Sıradaki madde:** M3 (otomatik TTL), ardından D1.

---

## 2026-12-05 — M1: IPv6 TCP işleme (varsayılan kapalı)

**Önce: birleştirme sonrası test düzeltmesi.** `origin/main` (v1.1.0–v1.2.1) `gelistirme`'ye
çakışmasız birleşti, ancak K1 testlerinden biri yerelde başarısız oldu (Vodafone sabit bölmesi
`1,3` bekleniyordu, yeni değer `2`); sahte SNI'nin `a` ile dolduğunu varsayan `BuildFake`
testleri de Windows CI'da düşecekti. İkisi bu commit'te yeni davranışa göre güncellendi:
- `tests/EngineOptionsTests.cs` `Profile_Known`: Vodafone `2`, ayrıca `seq,chksum` ve ters
  sıralı bölme denetleniyor.
- `tests/PacketUtilsTests.cs` `CheckFake`: sahte ad aynı uzunlukta, yalnızca harf/nokta,
  orijinalden farklı, `www.` ile başlıyor ve `.com` ile bitiyor (`discord.com` → `www.nma.com`).

**Ne değişti (M1)**
- `src/EngineOptions.cs`: yeni `HandleIPv6` alanı (varsayılan `false`). `BuildFilter` açıkken
  `outbound and (ip or ipv6) and tcp ...`, kapalıyken eskisi gibi `outbound and ip and tcp ...`
  üretir. `Describe()` açıkken sona `ipv6` ekler (günlükteki "Strateji:" satırında görünür).
- `src/AppConfig.cs`: `ipv6` anahtarı okunur/yazılır, `ToEngineOptions` motora aktarır.
- Motor tarafında kod değişikliği gerekmedi: `DpiEngine.TrySplitAndSend` adresteki IPv6
  bayrağını zaten okuyor; `PacketUtils.Parse` / `Split` / `BuildFakeClientHello` IPv6
  (payload length, hop limit) dallarını zaten içeriyor ve K1 testleriyle kapsanıyor. Uzantı
  başlığı (Next Header ≠ 6) olan veya kesik IPv6 paketleri `Parse`'ta geçersiz sayılır ve
  değiştirilmeden gönderilir.
- Otomatik tarama (`StrategyScan`) ve bağlantı testi (`ConnTest`) yalnızca IPv4 kullandığı için
  bu ayardan etkilenmez.
- Yeni testler: `BuildFilter: ipv6 acikken IPv4 + IPv6`, `Parse: IPv6 uzanti basligi / kisa paket gecersiz`.
- `README.md`: "Nasıl çalışır?" filtre metni koddakiyle eşitlendi (K4'ün bir parçası), `ipv6`
  anahtarı ayar tablosuna eklendi.

**Yeni ayar:** `config.ini` → `ipv6=0` (varsayılan kapalı; `1` = IPv6 TCP de işlenir).
Arayüzde onay kutusu yok; dosyadan açılır. Arayüz ayarları kaydederken değeri korur.

**Derleme:** Yerelde mono `mcs -langversion:5 -warn:2` ile tüm `src/*.cs` ve test projesi
hatasız derlendi. Testler: 35 testten 29'u geçti, 0 başarısız, `WinDivert.dll` gerektiren 6 test
Linux'ta atlandı (sahte ad üretimi ayrıca yansıma ile denendi: `www.nma.com`).

**Windows'ta test**
1. `powershell -ExecutionPolicy Bypass -File test.ps1` → 35/35 geçmeli.
2. `build.ps1`, sonra arayüzü açıp bir kez **Başlat/Durdur** (config.ini'ye `ipv6=0` yazılır).
3. IPv6'nın hatta olup olmadığına bakın: `Test-NetConnection -ComputerName discord.com -Port 443`
   ve `curl.exe -6 -sI https://discord.com` (yanıt geliyorsa hat IPv6'lı).
4. `build\config.ini` içinde `ipv6=1` yapın, arayüzde **Başlat** → günlükte
   `Filtre: outbound and (ip or ipv6) and tcp ...` ve `Strateji: ... ipv6` görünmeli.
5. `curl.exe -6 -sI https://discord.com` ve tarayıcıda engelli bir site deneyin; motor durunca
   "bolunen" / "sahte" sayaçları IPv6 bağlantılarla da artmalı.
6. Sorun olursa `ipv6=0` yapıp yeniden başlatın (eski davranış). Servis için ayarı değiştirdikten
   sonra **Servis olarak kur**'a yeniden basın.

**Bilinen riskler / kalan iş**
- Varsayılan kapalı olduğu için IPv6'lı hatlarda sorun sürüyor; proje sahibi denedikten sonra
  varsayılanı açmak ayrı bir karar (tek satır: `EngineOptions.HandleIPv6`).
- IPv6'da sabit TTL (hop limit) yöntemi IPv4'teki gibi mesafeye duyarlı (M3).
- QUIC engeli zaten IPv4+IPv6 idi; değişmedi.
- D6 (IPv6 DNS hep Cloudflare) ayrı madde.

**Sıradaki madde:** M2 (çok segmentli ClientHello), ardından M3.

---

## 2026-12-04 — K1: Test altyapısı

**Ne değişti**
- Yeni `tests/` klasörü (build.ps1 yalnızca `src/*.cs` derlediği için uygulamaya girmez):
  - `tests/TestRunner.cs`: harici çerçevesiz çalıştırıcı (`TestRunner.Add`, `Main`) ve
    `Assert` yardımcıları. Çıkış kodu 0/1. `WinDivert.dll` yüklenemezse
    (`DllNotFoundException` / `EntryPointNotFoundException`) ilgili test "ATLANDI" sayılır;
    `--no-skip` ile başarısız sayılır.
  - `tests/TestPackets.cs`: alanları bilinen örnek TLS ClientHello (SNI, session id, GREASE
    seçenekli) ve IPv4/IPv6 + TCP paket üreticileri; testte bağımsız IPv4 başlık ve TCP
    (sahte başlıklı) sağlama toplamı doğrulayıcıları.
  - `tests/PacketUtilsTests.cs` (27 test): `Parse` (IPv4/IPv6, IP/TCP seçenekleri, kısa,
    UDP, yüksüz, bozuk veri ofseti, yanlış sürüm, uzunluk kırpma), `LooksLikeClientHello`,
    `FindSniPosition` (temel, session id + GREASE, IPv6, SNI yok, kesik paketler, 500 rastgele
    yükte çökmeme), `Split` (segment sayısı/uzunluk/sıra no — 2^32 sarması dahil — yük
    birleşimi, değişmeyen başlık alanları, sağlama toplamları, pozisyon süzme/sıralama, IPv6
    payload length, orijinalin değişmemesi), `BuildFakeClientHello` (SNI→'a', TTL/hop limit,
    1..64 kırpma, sağlama toplamları, SNI yoksa null).
  - `tests/EngineOptionsTests.cs` (6 test): `BuildFilter`, `BuildQuicFilter`, `ForProfile`
    profilleri ve varsayılanları, `KnownProfiles` tutarlılığı. Not: filtre testi mevcut
    `outbound and ip and tcp ...` metnini sabitler; M1 (IPv6) çözülürken güncellenmeli.
- Yeni `test.ps1`: `PacketUtils.cs`, `EngineOptions.cs`, `NativeMethods.cs` + `tests/*.cs`
  dosyalarını csc.exe ile `build\tests\NewWRLDPI.Tests.exe` (x64 konsol) olarak derler,
  `native\x64\WinDivert.dll` kopyalar, `--no-skip` ile çalıştırır; hata varsa 1 ile çıkar.
  Yeni bir `src/` dosyası test edilecekse betikteki `$underTest` listesine eklenmeli.
- `.github/workflows/build.yml`: derlemeden sonra "Testler" adımı (`test.ps1`).
- `README.md`: "Testler" bölümü.
- `src/` altında hiçbir dosya değişmedi.

**Yeni ayar:** yok.

**Derleme:** Yerelde mono `mcs -langversion:5 -warn:2` ile test projesi hatasız derlendi ve
çalıştı: 33 testten 27'si geçti, `WinDivert.dll` gerektiren 6 test (Split/BuildFake sağlama
toplamlı yollar) Linux'ta atlandı. Bu 6 test Windows'ta (CI dahil) ilk kez çalışacak;
`test.ps1` yerelde çalıştırılamadı.

**Windows'ta test**
1. PowerShell'de (yönetici gerekmez) `powershell -ExecutionPolicy Bypass -File test.ps1`.
2. Beklenen: 33 satır `GECTI`, son satır `Toplam: 33  gecti: 33  basarisiz: 0  atlandi: 0`
   ve yeşil "Tüm testler geçti.". Çıkış kodu `$LASTEXITCODE` = 0.
3. GitHub Actions'ta `gelistirme` dalının `build` işinde "Testler" adımı yeşil olmalı.
4. İsteğe bağlı: `src/PacketUtils.cs` içinde `FindSniPosition`'da `namePos = extBody + 5`
   satırını `+ 4` yapıp `test.ps1` → SNI testleri başarısız olmalı (sonra geri alın).

**Bilinen riskler / kalan iş**
- Kaynak dosyalar BOM'suz UTF-8; `ForProfile` testindeki "Türk Telekom" / "türknet" dizeleri
  `src/EngineOptions.cs` ile aynı biçimde okunduğu için kodlamadan bağımsız eşleşir.
- CI'daki "Testler" adımı ilk kez çalışacak; Windows'a özgü bir sorun çıkarsa (örn. DLL
  yükleme) ertesi gün önce bu düzeltilecek.
- Gerçek tarayıcıdan alınmış (ML-KEM'li, çok segmentli) ClientHello örnekleri M2 ile eklenmeli.

**Sıradaki madde:** M1 (IPv6 TCP işlenmiyor), ardından M2, M3.

---

## 2026-12-03 — U2: Servis Program Files'tan çalışıyor

**Ne değişti**
- `src/ServiceMode.cs` `ServiceControl`:
  - Yeni `InstallDir` (`%ProgramFiles%\NewWRLDPI`). `Install()` önce var olan servisi
    durdurup siler (`StopAndDelete`: `ServiceController` ile en fazla 15 sn bekler, sonra
    `sc delete`), ardından `NewWRLDPI.exe` (çalışan exe, yeniden adlandırılmış olsa da),
    `WinDivert.dll`, `WinDivert64.sys` ve varsa `config.ini` dosyalarını bu klasöre kopyalar
    ve servisi oradan kaydeder. Gerekli dosya yoksa ya da kopyalama başarısızsa servis
    **kurulmaz** (güvensiz klasöre geri düşülmez). Exe zaten Program Files'tan çalışıyorsa
    kopyalama atlanır.
  - `CopyWithRetry`: kilitli dosya için 10 × 500 ms dener; hedef aynı içerikteyse
    (örn. sürücü yüklüyken kilitli `WinDivert64.sys`) kopyalamayı başarılı sayar.
  - `Uninstall()`: servisi durdurup siler, ardından kurulum klasörünü siler (bu exe oradan
    çalışmıyorsa; silinemezse mesajda yolu verir).
  - Kurulum mesajına konum ve `sc create` çıktısı eklendi.
- `src/Program.cs`: `--install-service` hata durumunda çökmek yerine mesaj yazıp 1 koduyla çıkar;
  yardım metni güncellendi.
- `guncelle.ps1`: servisi artık `build\` klasöründen `sc create` ile değil,
  `build\NewWRLDPI.exe --install-service` ile (Program Files'a kopyalayarak) kurar; çıkış
  kodunu denetler.
- `README.md`: servis konumu, servisin hangi `config.ini`'yi okuduğu, `guncelle.ps1` açıklaması.

**Yeni ayar:** yok (güvenlik düzeltmesi, doğrudan etkin).

**Davranış değişikliği:** Servis artık `build\config.ini` değil
`C:\Program Files\NewWRLDPI\config.ini` dosyasını okur. Arayüzde ayar değiştirince
"Servis olarak kur"a yeniden basmak ayarları kopyalayıp servisi yeniden başlatır.

**Derleme:** Yerelde mono `mcs -langversion:5` ile tüm `src/*.cs` hatasız derlendi.
Dosya kopyalama/servis davranışı Windows'a özgü; yerelde çalıştırılamadı.

**Windows'ta test**
1. `build.ps1` ile derleyin. Exe'yi kullanıcı klasörüne (örn. İndirilenler) kopyalayıp
   yönetici olarak açın.
2. **Servis olarak kur** → mesajda `Konum: C:\Program Files\NewWRLDPI` görünmeli.
   `sc qc NewWRLDPI` → `BINARY_PATH_NAME` = `"C:\Program Files\NewWRLDPI\NewWRLDPI.exe" --service`.
   `sc query NewWRLDPI` → RUNNING. Klasörde exe, dll, sys, config.ini olmalı.
3. `icacls "C:\Program Files\NewWRLDPI"` → `BUILTIN\Users` yalnızca `(RX)` olmalı.
4. Servis çalışırken arayüzde bir ayar değiştirip yeniden **Servis olarak kur** → hata olmadan
   yeniden kurulmalı; Program Files'taki `config.ini` yeni değeri içermeli.
5. **Servisi kaldır** → servis silinmeli, `C:\Program Files\NewWRLDPI` silinmeli (sürücü hâlâ
   yüklüyse "silinemedi" mesajı gelebilir; birkaç saniye sonra elle silinebilir).
6. Yönetici PowerShell'de `guncelle.ps1` → "Servis konumu: C:\Program Files\NewWRLDPI",
   durum Running.
7. Eski kurulumdan geçiş: eski sürümle `build\` klasöründen kurulmuş servis varken yeni exe ile
   **Servis olarak kur** → eski kayıt silinip Program Files'tan yeniden kurulmalı.

**Bilinen riskler / kalan iş**
- Program Files altında, yönetici olmayan birinin önceden oluşturduğu zayıf izinli bir
  `NewWRLDPI` klasörü normalde olamaz (Users oraya klasör açamaz); ACL ayrıca sıfırlanmıyor.
- `services.msc` açıkken `sc delete` servisi "silinmek üzere işaretli" bırakabilir ve
  `sc create` 1072 hatası verir; çıktı artık mesajda görünür (U5 kapsamında ele alınabilir).
- `sc` çıktısının başarı denetimi ve çökme sonrası yeniden başlatma hâlâ yok (U5).
- `--install-service` penceresiz exe olduğu için komut satırında çıktı görünmez (önceden de böyleydi).

**Sıradaki madde:** K1 (test altyapısı), ardından M1–M3.

---

## 2026-12-02 — U1: Tek örnek kilidi

**Ne değişti**
- Yeni `src/InstanceLock.cs`: oturumlar arası adlı mutex `Global\NewWRLDPI-Motor`.
  `TryAcquire()` nesneyi ilk oluşturan için kilit döndürür, aksi halde `null`.
  Mutex sahipliği iş parçacığına bağlı olduğundan (servis `OnStart`/`OnStop` farklı
  iş parçacıklarında çağrılabilir) sahiplik değil nesnenin varlığı kilit olarak
  kullanılır; tanıtıcı kapanınca (Dispose, süreç sonlanması, çökme) kilit kalkar.
  SYSTEM servisinin oluşturduğu nesneye erişim reddedilirse (`UnauthorizedAccessException`)
  bu da "dolu" sayılır.
- `src/MainForm.cs` `StartEngine`: DNS ayarlanmadan ve motor açılmadan önce kilit alınır;
  alınamazsa uyarı + günlük satırı, hiçbir şey başlatılmaz. `StopEngine` ve hata yolu
  kilidi bırakır. `RunInBackground` ve `ServiceAction(install)` penceredeki motor
  çalışıyorsa önce onu durdurur (yoksa devralan süreç kilidi alamazdı).
- `src/Program.cs` `RunBackground`: kilit alınamazsa uyarı kutusu gösterip 2 koduyla çıkar;
  kilit süreç boyunca statik alanda tutulur.
- `src/ServiceMode.cs` `DpiService.OnStart`: kilit alınamazsa olay günlüğüne hata yazıp
  istisna fırlatır (servis "başlatılamadı" olur); `OnStop` ve hata yolu kilidi bırakır.
- `README.md`: özellik listesine ve sorun giderme tablosuna not.

**Yeni ayar:** yok (hata düzeltmesi, doğrudan etkin).

**Derleme:** Yerelde mono `mcs -langversion:5` ile tüm `src/*.cs` hatasız derlendi.
`InstanceLock` için süreç içi küçük bir deneme (al → ikinci alma null → bırak → yeniden al)
mono'da geçti. Windows'ta süreçler arası davranış elle denenmeli.

**Windows'ta test**
1. `build.ps1` ile derleyin. Servis kuruluysa önce `--uninstall-service`.
2. Arayüzü açıp **Başlat** deyin. İkinci bir arayüz açıp **Başlat** deyin →
   "Zaten çalışıyor" uyarısı gelmeli, ikinci pencerenin günlüğünde motor/DNS satırı olmamalı.
3. Birinci pencerede **Durdur** → ikinci pencerede **Başlat** artık çalışmalı.
4. Penceredeki motor çalışırken **Arka planda çalıştır** → pencerede "motor durduruluyor"
   satırı, ardından arka plan süreci çalışmalı (Görev Yöneticisi'nde `NewWRLDPI` görünür).
   Bu sırada pencereden **Başlat** → uyarı gelmeli.
5. Arka plan sürecini Görev Yöneticisi'nden sonlandırın → pencereden **Başlat** çalışmalı
   (kilit süreçle birlikte kalkar).
6. **Servis olarak kur** → servis başlamalı (`sc query NewWRLDPI` = RUNNING). Pencereden
   **Başlat** → uyarı gelmeli. `NewWRLDPI.exe --background` → uyarı kutusu gelip çıkmalı.
7. Servis çalışmıyorken arayüzde **Başlat**, sonra `sc start NewWRLDPI` → servis başlatılamamalı,
   Olay Görüntüleyicisi > Uygulama'da "motoru zaten calisiyor" hatası görünmeli.

**Bilinen riskler / kalan iş**
- `guncelle.ps1` servisi kurmadan önce tüm `NewWRLDPI` süreçlerini zaten sonlandırıyor; etkilenmez.
- Arka plan sürecinin kilidi alamayınca gösterdiği uyarı, onu başlatan arayüzün
  "Arka planda çalışmaya başladı" mesajıyla aynı anda görünebilir (yalnızca motor başka yerde
  çalışıyorsa).
- Mesaj metni ASCII; arayüzde Türkçe karakter olmadan görünür.

**Sıradaki madde:** U2 (servisin kullanıcı tarafından yazılabilir klasörden SYSTEM olarak çalışması).
