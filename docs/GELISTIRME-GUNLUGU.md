# NewWRLDPI — Geliştirme Günlüğü

Günlük ajanın `gelistirme` dalında [EKSIKLER.md](EKSIKLER.md) maddeleri için yaptığı işler.
En yeni kayıt en üsttedir.

| Madde | Durum | Tarih | Commit |
|---|---|---|---|
| M2 | Çözüldü (varsayılan kapalı, `multi_segment=1`) | 2026-12-06 | M2: cok segmentli ClientHello takibi |
| M1 | Çözüldü (varsayılan kapalı, `ipv6=1`) | 2026-12-05 | M1: IPv6 TCP islemeyi ayarla ac |
| K1 | Çözüldü | 2026-12-04 | K1: test altyapisi ve PacketUtils testleri |
| U2 | Çözüldü | 2026-12-03 | U2: servisi Program Files'tan calistir |
| U1 | Çözüldü | 2026-12-02 | U1: tek ornek kilidi ekle |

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
