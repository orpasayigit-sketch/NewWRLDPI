# NewWRLDPI — Eksiklik Şeması

> **Son güncelleme:** 2026-12-07 · **İncelenen commit:** `852da41` (main) · `gelistirme` dalı notları 2026-12-07 (M11 Roblox relay, v1.4.0)
> Bu dosya haftalık analiz görevi tarafından güncellenir; günlük ajan buradaki eksikleri `gelistirme` dalında giderir (bkz. en alttaki "Güncelleme kuralları").
> Elle düzenleme yapacaksanız madde kimliklerini (M1, D2 …) değiştirmeyin.

## Özet

| Öncelik | Açık | Kapanan |
|---|---|---|
| 🔴 Yüksek | 10 | 0 |
| 🟠 Orta | 12 | 2 |
| ⚪ Düşük | 9 | 0 |
| **Toplam** | **31** | **2** |

"Açık" sayısı, çözümü `gelistirme` dalında bekleyen maddeleri de içerir (D1 kısmen, D2, D3, D7, U8, M11).

## Şema

```mermaid
flowchart LR
    ROOT(["NewWRLDPI<br/>31 açık eksik"])

    ROOT --> MOTOR
    ROOT --> DNS
    ROOT --> UYG
    ROOT --> KALITE

    subgraph MOTOR["Motor / DPI tekniği"]
        M1["M1 IPv6 TCP işlenmiyor"]:::yuksek
        M2["M2 Çok segmentli ClientHello"]:::yuksek
        M3["M3 Sabit TTL, oto-TTL yok"]:::yuksek
        M4["M4 Tek desync yöntemi"]:::kapandi
        M5["M5 Alan adı listesi yok"]:::orta
        M6["M6 HTTP: her paket bölünüyor"]:::orta
        M7["M7 Gelen RST/302 süzülmüyor"]:::orta
        M8["M8 QUIC: tüm UDP 443 düşüyor"]:::dusuk
        M9["M9 Sayaç / gönderim hata yolu"]:::dusuk
        M10["M10 Kurum ağı: SSL denetimi / UDP-IP engeli"]:::yuksek
        M11["M11 Roblox yerel TLS relay (sahte SNI + Host)"]:::yuksek
    end

    subgraph DNS["DNS / DoH"]
        D1["D1 Windows 10'da DoH yok"]:::yuksek
        D2["D2 Eski DNS yedeklenmiyor"]:::orta
        D3["D3 DoH doğrulaması yok"]:::orta
        D4["D4 Yeni ağ arayüzü kapsanmıyor"]:::orta
        D5["D5 Arka plan DNS temizliği"]:::dusuk
        D6["D6 IPv6 DNS hep Cloudflare"]:::dusuk
        D7["D7 Yurt ağı: DNS değişince internet kesiliyor"]:::yuksek
        D8["D8 Yerel DNS yok / süreç ölürse DNS kalır"]:::orta
    end

    subgraph UYG["Uygulama / servis"]
        U1["U1 Tek örnek kilidi yok"]:::yuksek
        U2["U2 Servis yazılabilir klasörde"]:::yuksek
        U3["U3 Tepsi simgesi yok"]:::orta
        U4["U4 Otomatik strateji testi yok"]:::kapandi
        U5["U5 Servis kurulumu doğrulanmıyor"]:::orta
        U6["U6 Log dosyası / sürüm yok"]:::dusuk
        U7["U7 DPI farkındalığı, arayüz"]:::dusuk
        U8["U8 Tanı modu / rapor"]:::orta
    end

    subgraph KALITE["Kalite / dağıtım"]
        K1["K1 Hiç test yok"]:::yuksek
        K2["K2 İmzasız exe, SHA256 yok"]:::orta
        K3["K3 CI yalnızca derliyor"]:::orta
        K4["K4 README çelişkileri"]:::dusuk
        K5["K5 x86 atıl, ARM64 yok"]:::dusuk
        K6["K6 CHANGELOG / SECURITY yok"]:::dusuk
    end

    M1 -.-> D6
    M2 -.-> M3
    D7 -.-> D8
    D8 -.-> D1
    U8 -.-> M10
    M10 -.-> M11
    U1 -.-> U3
    K1 -.-> M2

    classDef yuksek fill:#c0392b,stroke:#7b241c,color:#ffffff
    classDef orta fill:#e67e22,stroke:#935116,color:#ffffff
    classDef dusuk fill:#7f8c8d,stroke:#4d5656,color:#ffffff
    classDef kapandi fill:#27ae60,stroke:#1e8449,color:#ffffff
```

Renkler: kırmızı = yüksek, turuncu = orta, gri = düşük, yeşil = kapandı.
Kesikli oklar birbirine bağlı maddeleri gösterir.

## Maddeler

### Motor / DPI tekniği

| ID | Öncelik | Durum | Eksik | Kanıt |
|---|---|---|---|---|
| M1 | 🔴 Yüksek | Açık | IPv6 TCP hiç işlenmiyor. Filtre `outbound and ip and tcp …` ve WinDivert'te `ip` yalnızca IPv4 demek. Kodda IPv6 dalları var ama hiç çalışmıyor; üstelik DoH ile AAAA kayıtları çözüldüğü için IPv6 bağlantılar korumasız gidiyor. | [src/EngineOptions.cs](../src/EngineOptions.cs) `BuildFilter` |
| M2 | 🔴 Yüksek | Açık | ClientHello tek pakete sığmadığında (Chrome'un ML-KEM anahtar paylaşımı ~1,7 KB) SNI ikinci segmentte kalabiliyor. Akış durumu tutulmadığı için SNI bulunamıyor, sahte paket üretilmiyor, yalnızca sabit pozisyona düşülüyor. | [src/PacketUtils.cs](../src/PacketUtils.cs) `FindSniPosition`, `BuildFakeClientHello` |
| M3 | 🔴 Yüksek | Açık | Sahte paketin TTL'i sabit (varsayılan 5). Sunucu 5 atlamadan yakınsa sahte ClientHello sunucuya ulaşır ve bağlantıyı bozar; uzaksa DPI'a ulaşmayabilir. Otomatik TTL ölçümü yok. *Kısmen hafifledi (2026-12-04, `2cbfedc`): TTL'siz yöntemler eklendi (bkz. M4) ve Vodafone profili bunları kullanıyor; diğer profiller hâlâ sabit TTL'li, oto-TTL hâlâ yok.* | [src/EngineOptions.cs](../src/EngineOptions.cs) `FakeTtl` |
| M4 | 🟠 Orta | Kapandı (2026-12-04, `2cbfedc`) | Tek desync yöntemi var (düşük TTL). Bozuk sağlama toplamı, yanlış sıra numarası, ters sıralı gönderim gibi alternatifler yok; TTL işe yaramayan hatlarda seçenek kalmıyor. *Çözüm: `FakeMethod` (düşük TTL / hatalı SEQ / hatalı sağlama, her biri ayrı sahte paket), `ReverseFrag`, `config.ini` `fake_method` + `reverse_frag`, arayüzde yöntem listesi.* | [src/DpiEngine.cs](../src/DpiEngine.cs) `TrySplitAndSend` |
| M5 | 🟠 Orta | Açık | Alan adı listesi (yalnızca şu sitelere uygula / şunları hariç tut) yok. Teknik tüm 443 trafiğine uygulanıyor; sahte paket sorunsuz siteleri de bozabilir. | [src/DpiEngine.cs](../src/DpiEngine.cs) `TrySplitAndSend` |
| M6 | 🟠 Orta | Açık | Port 80'de yük taşıyan her paket "istek" sayılıp bölünüyor (`isHttp80 = DstPort == 80`). "Yalnızca istek paketleri" seçeneği HTTP'de etkisiz; büyük yüklemelerde gereksiz yük. Host başlığına göre bölme yok. | [src/DpiEngine.cs](../src/DpiEngine.cs) `TrySplitAndSend` |
| M7 | 🟠 Orta | Açık | Yalnızca giden paketler yakalanıyor. DPI'ın enjekte ettiği sahte RST ve HTTP 302 yönlendirmeleri süzülmüyor. | [src/EngineOptions.cs](../src/EngineOptions.cs) `BuildFilter` |
| M8 | ⚪ Düşük | Açık | QUIC engeli UDP 443'ün tamamını düşürüyor; QUIC Initial ayrımı yapılmıyor. QUIC olmayan UDP 443 trafiği (bazı VPN'ler) de kesilir. | [src/DpiEngine.cs](../src/DpiEngine.cs) `QuicLoop` |
| M9 | ⚪ Düşük | Açık | Segmentlerin bir kısmı gönderildikten sonra hata olursa orijinal paket de yeniden gönderiliyor. Sayaçlar iki iş parçacığından kilitsiz okunuyor; her pakette yeni tampon ayrılıyor. | [src/DpiEngine.cs](../src/DpiEngine.cs) `Loop`, `TrySplitAndSend` |
| M10 | 🔴 Yüksek | Açık | Kurum/yurt ağı (FortiGate vb.) için doğrulanmış yöntem yok. 2026-12-06'da bir yurt ağında ölçüldü: DNS temiz, UDP çıkışı açık, ancak `discord.com` / `gateway.discord.gg` / `www.roblox.com` TLS el sıkışması SNI'ye göre RST ediliyor; güvenlik duvarı bazı DoH uçlarına kendi sertifikasıyla araya giriyor (SSL denetimi). **Saha sonucu 2026-12-07 (kullanıcı, yurt):** "Otomatik bul" 20 yöntemin hiçbirini geçiremedi. Bölme ve sahte SEQ/sağlama/ACK'siz → RST; sahte MD5 ve sahte TTL (2–10) → TLS-HATA (sahte veri gerçek veri gibi tüketildi, TTL=2'de bile). Bu, güvenlik duvarının TCP akışını kendisi sonlandıran **proxy tipi** denetim yaptığını gösterir: paket düzeyi hiçbir hile işe yaramaz. Motor açıkken programın kendi DoH sondası da bozuldu (sahte paketler proxy'ye gerçek veri gibi gitti). Aday yollar: TLS kayıt (record) düzeyinde ClientHello bölme (seq ofseti takibi gerekir), ECH, tünel. UDP/IP engeli çıkan ağlar için (tünel vb.) hiç teknik yok — Aşama 2. **Roblox için çözüm M11'de (yerel TLS relay, `gelistirme`).** | [src/StrategyScan.cs](../src/StrategyScan.cs), [src/NetDiag.cs](../src/NetDiag.cs) `Summarize` |
| M11 | 🔴 Yüksek | Açık (çözüm gelistirme dalında, saha testi bekliyor) | Proxy tipi FortiGate'i SNI düzeyinde aşmak için yerel TLS relay. 2026-12-07'de sahada kanıtlandı: Roblox IP'lerine **sahte SNI** ile bağlanınca güvenlik duvarı geçiriyor, sunucu içeriği **Host başlığına** göre veriyor (`www.roblox.com` → 200 OK). *Çözüm (2026-12-07, `gelistirme`, v1.4.0): `roblox_relay=1` ile yerel kök CA (`CertAuthority`) + TLS relay 127.0.0.1:443 (`TlsRelay`: istemci TLS'ini karşıla, sahte SNI ile çık, gerçek sertifikayı doğrula) + hosts yönlendirme (`HostsFile`; WinDivert değil — güvenlik) + bağlama (`RobloxRelayHost` fail-safe). Web sitesi muhtemelen açılır; oyun istemcisinin (Roblox Player) sertifika sabitlemesi belirsiz, sahada test edilecek (kullanıcı onayladı). Discord ECH gerektirir, kapsamda değil (kullanıcı "olmasa da olur" dedi).* | [src/TlsRelay.cs](../src/TlsRelay.cs), [src/CertAuthority.cs](../src/CertAuthority.cs), [src/HostsFile.cs](../src/HostsFile.cs), [src/RobloxRelayHost.cs](../src/RobloxRelayHost.cs) |

### DNS / DoH

| ID | Öncelik | Durum | Eksik | Kanıt |
|---|---|---|---|---|
| D1 | 🔴 Yüksek | Açık (kısmen gelistirme dalında) | DoH, Windows 11'in `netsh dns add encryption` komutuna dayanıyor. Windows 10'da bu komut yok: DNS düz 1.1.1.1'e sabitleniyor ve kaçırılmaya devam ediyor, kullanıcıya uyarı da verilmiyor. Paket notu ise "Windows 10/11" diyor. *Kısmen (2026-12-06, `gelistirme`): `DnsPolicy.Decide` Windows 10'da `doh_windows`/`auto` için DNS'e dokunmuyor ve günlüğe sebebini yazıyor; düz 1.1.1.1 artık sabitlenmiyor. Gerçek çözüm (`local_stub`, Windows 10'da da DoH) D8 ile birlikte.* | [src/DnsHelper.cs](../src/DnsHelper.cs) `DnsPolicy.Decide`, [paketle.ps1](../paketle.ps1) |
| D2 | 🟠 Orta | Açık (çözüm gelistirme dalında) | "DNS'i geri al" önceki ayarı yedeklemeden her arayüzü DHCP'ye çeviriyor. Elle statik DNS kullanan kişinin ayarı kayboluyor. *Çözüm (2026-12-06, `gelistirme`): `src/DnsBackup.cs` değişiklikten önce arayüz başına kayıt defterinden (`Tcpip`/`Tcpip6` `NameServer`) `dns-yedek.ini` yazar; `ResetDns` yedekten geri yükler (statik → `validate=no` ile statik, boş → DHCP); yedek arayüz başına eski yedekle birleştirilir (`Merge`), bizim sunucular asla "orijinal" kaydedilmez, yedek `%ProgramData%\NewWRLDPI\dns-yedek.ini` (arayüz/servis/CLI ortak), geri alma yedekteki her arayüzü kapsar (`RestorePlan`).* | [src/DnsBackup.cs](../src/DnsBackup.cs), [src/DnsHelper.cs](../src/DnsHelper.cs) `ResetDns` |
| D3 | 🟠 Orta | Açık (çözüm gelistirme dalında) | Uygulama DoH'un gerçekten çalıştığını doğrulamıyor; netsh çıktısına bakmadan "ayarlandı" yazıyor. Doğrulama yalnızca `dns-doh.ps1` içinde var. *Çözüm (2026-12-06, `gelistirme`): `DnsHelper.ProbeWindowsStyleDoh` değişiklikten önce çözümleyici IP'sine Windows'un kullanacağı SNI ile gerçek bir DoH sorgusu gönderir (`src/DohClient.cs`); başarısızsa DNS değiştirilmez.* | [src/DnsHelper.cs](../src/DnsHelper.cs) `Apply`, [src/DohClient.cs](../src/DohClient.cs) |
| D4 | 🟠 Orta | Açık | DNS yalnızca başlangıç anında bağlı arayüzlere uygulanıyor. Sonradan bağlanılan Wi-Fi/ethernet servis yeniden başlayana kadar kapsam dışı. | [src/ServiceMode.cs](../src/ServiceMode.cs) `OnStart` |
| D5 | ⚪ Düşük | Açık | Arka plan modunda DNS temizliği `ProcessExit` olayına bağlı; önerilen kapatma yolu olan Görev Yöneticisi'nde bu olay tetiklenmiyor, DoH kalıyor. `CancelKeyPress` penceresiz exe'de hiç çalışmaz. *Hafifledi (2026-12-06, `gelistirme`): her giriş noktasında `RecoverIfBroken` bozuk kalan DNS'i yedekten geri alıyor; Windows DoH ayarı yalnızca motor kapalıyken de erişilebiliyorsa kalıyor (`852da41` + `DnsPolicy.OnTeardown`); yedek yoksa DHCP DNS'i yanıt veriyorsa DHCP'ye dönülür.* | [src/Program.cs](../src/Program.cs) `RunBackground` |
| D6 | ⚪ Düşük | Açık | IPv6 DNS, seçilen çözümleyiciden bağımsız olarak hep Cloudflare. Quad9 ya da Google seçen kullanıcı için tutarsız. | [src/DnsHelper.cs](../src/DnsHelper.cs) `SetDohWindows` |
| D7 | 🔴 Yüksek | Açık (çözüm gelistirme dalında) | Yurt/kurum ağında (dış DNS engelli) program başlarken DNS'i 1.1.1.1'e çevirdiği için **internet tamamen kesiliyor**; kullanıcı bunu 2026-12-06'da bildirdi. *Çözüm (2026-12-06, `gelistirme`): DNS güvenlik kapısı — `dns_mode` (`auto`/`system`/`doh_windows`/`local_stub`), değişiklikten önce DoH sondası, yedek, açılışta kurtarma, motor-önce sıralama; arayüzde "DNS:" listesi. Yurt ağında henüz sahada doğrulanmadı.* | [src/DnsHelper.cs](../src/DnsHelper.cs) `Apply`/`RecoverIfBroken`, [src/AppConfig.cs](../src/AppConfig.cs) |
| D8 | 🟠 Orta | Açık | Yerel DNS (`local_stub`: 127.0.0.1:53 → DoH, engellenmesi zor CDN IP'leri) henüz yok; `dns_mode=local_stub` seçilse de `Decide` "DoH ucu yok" diye `system`'e düşüyor. Eklenince ayrıca: süreç Görev Yöneticisi'nden öldürülürse DNS 127.0.0.1'de kalır (açılış kurtarması var, ama program açılmadan internet yok). Tasarım: [docs/superpowers/specs/2026-12-06-yurt-agi-dns-design.md](superpowers/specs/2026-12-06-yurt-agi-dns-design.md) Bölüm C. 2026-12-06 yurt ölçümünde DNS engeli görülmediği için ertelendi. | [src/DnsHelper.cs](../src/DnsHelper.cs) `Apply` (`stubDohOk = false`), [src/DohEndpoint.cs](../src/DohEndpoint.cs) |

### Uygulama / servis

| ID | Öncelik | Durum | Eksik | Kanıt |
|---|---|---|---|---|
| U1 | 🔴 Yüksek | Açık | Tek örnek kilidi yok. Servis çalışırken arayüzden "Başlat"a basılabiliyor; iki motor aynı paketleri işleyip çift bölme ve çift sahte paket üretiyor. | [src/Program.cs](../src/Program.cs) `Main`, [src/MainForm.cs](../src/MainForm.cs) `StartEngine` |
| U2 | 🔴 Yüksek | Açık | Servis, exe o an nerede duruyorsa (örn. İndirilenler) oradan SYSTEM yetkisiyle çalışıyor. Klasör kullanıcı tarafından yazılabilir olduğu için yerel yetki yükseltmeye açık; klasör taşınınca servis de bozuluyor. Program Files'a kurulum adımı yok. | [src/ServiceMode.cs](../src/ServiceMode.cs) `ServiceControl.Install` |
| U3 | 🟠 Orta | Açık | Tepsi simgesi yok. Arka plan modu yalnızca Görev Yöneticisi'nden durdurulabiliyor, çalışıp çalışmadığı görülemiyor. | [src/Program.cs](../src/Program.cs) `RunBackground` |
| U4 | 🟠 Orta | Kapandı (2026-12-04, v1.2.0) | Hangi ayarın işe yaradığını bulan otomatik test yok. ISP profilleri neredeyse aynı (yalnızca sabit pozisyon farkı); kullanıcı deneme-yanılma yapıyor. *Kısmen (2026-12-04, `2cbfedc`): elle "Bağlantıyı test et" düğmesi eklendi (`src/ConnTest.cs`) ve Vodafone profili artık farklı; yöntemleri kendiliğinden sırayla deneyen tarama hâlâ yok.* *Çözüm (v1.2.0): "Otomatik bul" — `src/StrategyScan.cs` 20 adayı sırayla dener, ilk geçeni ayarlara uygular, `tarama-sonucu.txt` yazar.* | [src/EngineOptions.cs](../src/EngineOptions.cs) `ForProfile` |
| U5 | 🟠 Orta | Açık | Servis kurulumu `sc` çıktısını kontrol etmeden "kuruldu ve başlatıldı" diyor. Çökme sonrası yeniden başlatma (failure) ayarı yok. | [src/ServiceMode.cs](../src/ServiceMode.cs) `ServiceControl.Install` |
| U6 | ⚪ Düşük | Açık | Log dosyası yok (arka plan modunda hiçbir kayıt kalmıyor), exe'de sürüm bilgisi yok, güncelleme denetimi yok. Ayar okuma/yazma hataları sessizce yutuluyor. *Kısmen (2026-12-06, `gelistirme`): `src/AppVersion.cs` (`1.3.0`) ve `app.manifest` sürümü; Tanı raporu başlığında sürüm.* | [src/AppConfig.cs](../src/AppConfig.cs), [build.ps1](../build.ps1) |
| U7 | ⚪ Düşük | Açık | Manifestte yüksek DPI yorumu var ama `dpiAware` öğesi yok; yerleşim sabit piksel. Motor çalışırken değiştirilen onay kutuları etkisiz ama etkin görünüyor. | [src/app.manifest](../src/app.manifest), [src/MainForm.cs](../src/MainForm.cs) |
| U8 | 🟠 Orta | Açık (çözüm gelistirme dalında) | Ağın neyi nasıl engellediğini (DNS sinkhole mu, SNI RST mi, IP mi, UDP mi) ölçen bir araç yok; kullanıcı "açılmıyor" diyor, geliştirici tahmin ediyor. *Çözüm (2026-12-06, `gelistirme`): "Tanı (rapor)" düğmesi ve `--tani` → `tani-raporu.txt` (`src/NetDiag.cs`: sistem DNS, düz DNS + sinkhole, 8 DoH ucu, hedeflere TCP 443/HTTP 80 + engel sayfası ve SSL denetimi sertifikasından güvenlik duvarı imzası, STUN/UDP, TTL izi, motor; ÖZET + öneri). Rapor LAN/genel IP içerir.* | [src/NetDiag.cs](../src/NetDiag.cs), [src/MainForm.cs](../src/MainForm.cs) `RunDiag` |

### Kalite / dağıtım

| ID | Öncelik | Durum | Eksik | Kanıt |
|---|---|---|---|---|
| K1 | 🔴 Yüksek | Açık | Hiç otomatik test yok. Paket ayrıştırma, SNI bulma ve bölme saf fonksiyonlar; hazır ClientHello örnekleriyle kolayca test edilebilir. | [src/PacketUtils.cs](../src/PacketUtils.cs) |
| K2 | 🟠 Orta | Açık | Exe imzasız ve Release'e SHA256 eklenmiyor. Yönetici hakkı isteyen, sürücü yükleyen bir araç için SmartScreen/antivirüs uyarısı ve doğrulama eksikliği. | [.github/workflows/release.yml](../.github/workflows/release.yml) |
| K3 | 🟠 Orta | Açık | CI yalnızca derliyor (`/warn:2`). Depodaki WinDivert ikililerinin resmi 2.2.2 sürümüyle aynı olduğu doğrulanmıyor. | [.github/workflows/build.yml](../.github/workflows/build.yml), [build.ps1](../build.ps1) |
| K4 | ⚪ Düşük | Açık | README çelişkileri: "Hiçbir içerik sahtelenmez" (sahte paket varsayılan açık), filtre metni koddan farklı, arka plan modunun DNS davranışı anlatılmıyor. *Kısmen (2026-12-04, `2cbfedc`): "sahtelenmez" cümlesi düzeltildi; diğer ikisi duruyor.* | [README.md](../README.md) |
| K5 | ⚪ Düşük | Açık | `native/x86` depoda duruyor ama derleme yalnızca x64. ARM64 Windows desteği yok. | [build.ps1](../build.ps1), [native/](../native/) |
| K6 | ⚪ Düşük | Açık | CHANGELOG, SECURITY.md ve issue şablonu yok. | depo kökü |

## Önerilen sıra

1. **U1, U2** — küçük işler, doğrudan hataya ve güvenlik riskine yol açıyorlar.
2. **K1** — M1–M3 değişikliklerinden önce test altyapısı.
3. **M1, M2, M3** — aracın asıl işini yapamadığı durumlar.
4. **D1** — Windows 10 kullanıcıları için ya gerçek çözüm ya da açık uyarı.
5. Orta öncelikliler, ardından düşükler.

## Değişiklik günlüğü

| Tarih | Değişiklik |
|---|---|
| 2026-12-02 | İlk sürüm: 28 madde (7 yüksek, 12 orta, 9 düşük). |
| 2026-12-04 | Proje sahibiyle etkileşimli oturumda, doğrudan `main`'e (`2cbfedc`, sürüm v1.1.0): **M4 kapandı**; M3, U4, K4 kısmen (satırlardaki notlar). Sebep: Vodafone'da Discord uygulamasının açılmaması. Vodafone hattında henüz doğrulanmadı. `gelistirme` dalı için not: K1 testlerinde `tests/EngineOptionsTests.cs` Vodafone sabit bölmesini `1,3` bekliyor, yeni varsayılan `2`; `BuildFakeClientHello`'nun eski 5 parametreli imzası korundu. U1/U2 `main`'e birleşti ama burada hâlâ Açık görünüyor; haftalık analiz kapatacak. |
| 2026-12-04 | Aynı oturum, `main`, sürüm v1.2.0: v1.1.0'daki Vodafone varsayımı sahada tutmadı (Vodafone hattında servis çalışırken 5 adresin 5'i RST). **U4 kapandı** (otomatik strateji taraması). M4'e ek yöntemler: `md5`, `noack` sahte paketleri, `snimid` bölme, `split_mode` ayarı; sahte SNI artık `aaaa…` yerine geçerli görünümlü bir ad (`www.….com`). `gelistirme` dalı için not: K1 testleri sahte SNI'nin `a` ile dolduğunu varsayıyorsa güncellenmeli. Vodafone'da çalışan yöntem hâlâ bilinmiyor; tarama sonucu bekleniyor. |
| 2026-12-06 | Proje sahibiyle etkileşimli oturum, `gelistirme` dalı (sürüm 1.3.0, henüz `main`'e birleşmedi): yurt ağında programın interneti kesmesi üzerine **D7, D8, U8, M10 eklendi**; D2, D3, D7, U8 "çözüm gelistirme dalında", D1/D5/U6 kısmen. Yurt ağında canlı ölçüm (Tanı): DNS temiz, UDP açık, Discord/Roblox TLS SNI'ye göre RST, FortiGate SSL denetimi imzası → engel türü SNI; yerel DNS (C) bu yüzden ertelendi. Yeni testler: 120 toplam (`test.ps1`); tam dal incelemesi sonrası düzeltmelerle 137. |
| 2026-12-07 | Proje sahibiyle etkileşimli oturum, `gelistirme` dalı (sürüm 1.4.0, henüz `main`'e birleşmedi): saha raporu engelin **proxy tipi FortiGate** (SNI RST) olduğunu gösterdi; paket yöntemleri 20/20 başarısız. **M11 eklendi** — Roblox yerel TLS relay (sahte SNI + Host başlığı; sahada `www.roblox.com` 200 OK). Beş modül (SniTools, CertAuthority, TlsRelay, HostsFile, bağlama) TDD ile; yönlendirme için WinDivert yerine hosts (güvenlik kararı, bkz. tasarım dokümanı); `roblox_relay=1`, varsayılan kapalı; `Servisi kaldır` kök CA + hosts'u temizler. 162/162 test. Web sitesi muhtemelen açılır; oyun istemcisi sertifika sabitlemesi sahada test edilecek (kullanıcı onayladı). |
| 2026-12-04 | Aynı oturum, `main`, sürüm v1.2.1: Vodafone makinesinde tarama ilk motor açılışında `WinDivertOpen` = `0x8032000A` (FWP_E_IN_USE) ile durdu; motor kapalıyken iki adres de RST (SNI engeli kesin). Kök neden bulunamadı (WinDivert kaynağında bu kodu açılış yolunda döndüren yer yok). Sağlamlaştırma: tarama artık WinDivert'i bir kez açıp stratejiyi canlı değiştiriyor (`DpiEngine.SetOptions`); açılışta geçici hatalarda yeniden deneme + `sc stop WinDivert` ile sıfırlama (`OpenWithRecovery`); hata mesajına sürücü durumu ekleniyor; çalışan GoodbyeDPI/zapret için uyarı. |

## Güncelleme kuralları

İki otomatik görev bu dosyayla çalışır:

- **Günlük ajan (her gün 09:00):** Bu listeden her gün bir açık maddeyi seçer ve çözümünü `gelistirme` dalına kod olarak yazar. `main` dalına ve bu dosyaya dokunmaz; ne yaptığını `gelistirme` dalındaki [GELISTIRME-GUNLUGU.md](GELISTIRME-GUNLUGU.md) dosyasına kaydeder. Kod, proje sahibi Windows'ta deneyip `gelistirme` dalını `main`'e birleştirince yürürlüğe girer.
- **Haftalık analiz (pazartesi 10:00):** `main`'deki kodu derinlemesine inceler, eksikleri bu dosyaya bildirir, `main`'e birleşmiş çözümleri **Kapandı** yapar, `gelistirme` dalındaki kodu gözden geçirir ve raporu [HAFTALIK-ANALIZ.md](HAFTALIK-ANALIZ.md) dosyasına yazar.

Bu dosya için kurallar:

- Giderilen madde silinmez; durumu **Kapandı (tarih, commit)** yapılır ve şemadaki düğümü `:::kapandi` sınıfına alınır. Çözümü `gelistirme` dalında bekleyen madde **Açık (çözüm gelistirme dalında)** olarak işaretlenir.
- Yeni eksik ilgili gruba sıradaki kimlikle eklenir (M10, D7 …). Kimlikler asla yeniden kullanılmaz.
- Özet tablosu, şemadaki kök düğüm sayısı, "Son güncelleme" satırı ve değişiklik günlüğü birbiriyle tutarlı tutulur.
