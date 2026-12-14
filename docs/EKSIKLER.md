# NewWRLDPI — Eksiklik Şeması

> **Son güncelleme:** 2026-12-14 (haftalık analiz) · **İncelenen commit:** `8c8f230` (main) · `gelistirme` dalı `5bfe62f` (M3, M11 v1.4.3, M12, U9, U11, D10, U5, M14; henüz `main`'de değil)
> Bu dosya haftalık analiz görevi tarafından güncellenir; günlük ajan buradaki eksikleri `gelistirme` dalında giderir (bkz. en alttaki "Güncelleme kuralları").
> Elle düzenleme yapacaksanız madde kimliklerini (M1, D2 …) değiştirmeyin.

## Özet

| Öncelik | Açık | Kapanan |
|---|---|---|
| 🔴 Yüksek | 6 | 4 |
| 🟠 Orta | 17 | 5 |
| ⚪ Düşük | 17 | 1 |
| **Toplam** | **40** | **10** |

"Açık" sayısı, çözümü `gelistirme` dalında bekleyen maddeleri (M3, M12, M14, U5, U9, U11, D10) ve `main`'de kısmen çözülmüş maddeleri (M1, M2, M11, D1, K3) de içerir. "Kapanan" sütunu maddenin kapandığı andaki önceliğine göre sayılır.

## Şema

```mermaid
flowchart LR
    ROOT(["NewWRLDPI<br/>40 açık eksik"])

    ROOT --> MOTOR
    ROOT --> DNS
    ROOT --> UYG
    ROOT --> KALITE

    subgraph MOTOR["Motor / DPI tekniği"]
        M1["M1 IPv6 TCP varsayılan kapalı"]:::orta
        M2["M2 Çok segmentli ClientHello varsayılan kapalı"]:::orta
        M3["M3 Sabit TTL, oto-TTL yok"]:::yuksek
        M4["M4 Tek desync yöntemi"]:::kapandi
        M5["M5 Alan adı listesi yok"]:::orta
        M6["M6 HTTP: her paket bölünüyor"]:::orta
        M7["M7 Gelen RST/302 süzülmüyor"]:::orta
        M8["M8 QUIC: tüm UDP 443 düşüyor"]:::dusuk
        M9["M9 Sayaç / gönderim hata yolu"]:::dusuk
        M10["M10 Kurum ağı: SSL denetimi / UDP-IP engeli"]:::yuksek
        M11["M11 Roblox yerel TLS relay"]:::yuksek
        M12["M12 Relay sunucu sertifikasını adla eşleştirmiyor"]:::yuksek
        M13["M13 ipv6 + relay filtresi IPv6'yı dışlıyor"]:::dusuk
        M14["M14 Relay: zaman aşımı / SNI sınırı yok"]:::dusuk
        M15["M15 Bölmede FIN her parçaya kopyalanıyor"]:::dusuk
    end

    subgraph DNS["DNS / DoH"]
        D1["D1 Windows 10'da DoH yok"]:::yuksek
        D2["D2 Eski DNS yedeklenmiyor"]:::kapandi
        D3["D3 DoH doğrulaması yok"]:::kapandi
        D4["D4 Yeni ağ arayüzü kapsanmıyor"]:::orta
        D5["D5 Arka plan DNS temizliği"]:::dusuk
        D6["D6 IPv6 DNS hep Cloudflare"]:::dusuk
        D7["D7 Yurt ağı: DNS değişince internet kesiliyor"]:::kapandi
        D8["D8 Yerel DNS yok"]:::orta
        D9["D9 Elle yazılan genel DNS geri alınamıyor"]:::orta
        D10["D10 dns-doh.ps1 güvenlik kapısını atlıyor"]:::orta
        D11["D11 Geri alma Windows'un DoH kayıtlarını siliyor"]:::dusuk
        D12["D12 netsh sonucu denetlenmiyor, hep şifreli deniyor"]:::orta
        D13["D13 Açılışta ağ yokken DoH geri alınıyor"]:::orta
        D14["D14 Süreçler arası DNS kilidi servis-GUI arasında açılamıyor"]:::dusuk
    end

    subgraph UYG["Uygulama / servis"]
        U1["U1 Tek örnek kilidi yok"]:::kapandi
        U2["U2 Servis yazılabilir klasörde"]:::kapandi
        U3["U3 Tepsi simgesi yok"]:::orta
        U4["U4 Otomatik strateji testi yok"]:::kapandi
        U5["U5 Servis kurulumu doğrulanmıyor"]:::orta
        U6["U6 Log dosyası / sürüm yok"]:::dusuk
        U7["U7 DPI farkındalığı, arayüz"]:::dusuk
        U8["U8 Tanı modu / rapor"]:::kapandi
        U9["U9 ProgramData klasörü korumasız: kök CA / DNS yedeği"]:::yuksek
        U10["U10 Tanı relay'i sinkhole sanıyor"]:::dusuk
        U11["U11 Relay kapatılınca kök CA kalıyor"]:::orta
        U12["U12 Kök kurulamazsa hosts yine yazılıyor"]:::dusuk
        U13["U13 Tarama sırasında Tanı / DNS geri al açık"]:::dusuk
    end

    subgraph KALITE["Kalite / dağıtım"]
        K1["K1 Hiç test yok"]:::kapandi
        K2["K2 İmzasız exe, SHA256 yok"]:::orta
        K3["K3 CI WinDivert ikililerini doğrulamıyor"]:::orta
        K4["K4 README çelişkileri"]:::kapandi
        K5["K5 x86 atıl, ARM64 yok"]:::dusuk
        K6["K6 CHANGELOG / SECURITY yok"]:::dusuk
        K7["K7 Release notu Roblox adımları yanlış"]:::orta
        K8["K8 Elle release, dal adında etiket açıyor"]:::dusuk
    end

    M1 -.-> D6
    M1 -.-> M13
    M2 -.-> M3
    D7 -.-> D8
    D8 -.-> D1
    D10 -.-> D7
    U8 -.-> M10
    U8 -.-> U10
    M10 -.-> M11
    M11 -.-> M12
    M11 -.-> M14
    M11 -.-> U9
    M11 -.-> U11
    M11 -.-> K7
    M11 -.-> U12
    D3 -.-> D12
    D7 -.-> D13
    D11 -.-> D12
    K7 -.-> K8
    U4 -.-> U13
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
| M1 | 🟠 Orta (🔴'dan düştü, 2026-12-07) | Açık (kısmen `main`'de, `9ffd57c`) | IPv6 TCP hiç işlenmiyor. Filtre `outbound and ip and tcp …` ve WinDivert'te `ip` yalnızca IPv4 demek; DoH ile AAAA kayıtları çözüldüğü için IPv6 bağlantılar korumasız gidiyor. *Kısmen (2026-12-05, `9ffd57c`, `main`'de): `config.ini` `ipv6=1` ile filtre `(ip or ipv6)` olur. Varsayılan hâlâ KAPALI, arayüzde seçenek yok; kalan iş: sahada doğrulayıp varsayılanı açmak ya da arayüze eklemek. `roblox_relay=1` ile birlikteyken çalışmıyor (bkz. M13).* | [src/EngineOptions.cs](../src/EngineOptions.cs) `BuildFilter`, `HandleIPv6` |
| M2 | 🟠 Orta (🔴'dan düştü, 2026-12-07) | Açık (kısmen `main`'de, `131fcdd`) | ClientHello tek pakete sığmadığında (Chrome'un ML-KEM anahtar paylaşımı ~1,7 KB) SNI ikinci segmentte kalabiliyor; SNI bulunamıyor, sahte paket üretilmiyor, yalnızca sabit pozisyona düşülüyor. *Kısmen (2026-12-06, `131fcdd`, `main`'de): `HelloTracker` + `DpiEngine.SendContinuation`, `multi_segment=1` ile açılır. Varsayılan KAPALI ve "Otomatik bul" bu ayarı denemiyor; kalan iş: saha doğrulaması + varsayılanı açmak.* | [src/HelloTracker.cs](../src/HelloTracker.cs), [src/DpiEngine.cs](../src/DpiEngine.cs) `SendContinuation` |
| M3 | 🔴 Yüksek | Açık (çözüm gelistirme dalında) | Sahte paketin TTL'i sabit (varsayılan 5). Sunucu 5 atlamadan yakınsa sahte ClientHello sunucuya ulaşır ve bağlantıyı bozar; uzaksa DPI'a ulaşmayabilir. Otomatik TTL ölçümü yok. Genel/Turkcell/Türk Telekom profilleri varsayılan olarak `ttl` yöntemini kullanıyor. *Kısmen hafifledi (2026-12-04, `2cbfedc`): TTL'siz yöntemler (bkz. M4). Çözüm (2026-12-07, `gelistirme` `fe18179`): `src/AutoTtl.cs` SYN-ACK TTL'inden atlama tahmini, SNIFF tutamacı, `auto_ttl=1` (varsayılan kapalı). İnceleme: birleştirilebilir (bkz. HAFTALIK-ANALIZ).* | [src/EngineOptions.cs](../src/EngineOptions.cs) `FakeTtl` |
| M4 | 🟠 Orta | Kapandı (2026-12-04, `2cbfedc`) | Tek desync yöntemi var (düşük TTL). Bozuk sağlama toplamı, yanlış sıra numarası, ters sıralı gönderim gibi alternatifler yok; TTL işe yaramayan hatlarda seçenek kalmıyor. *Çözüm: `FakeMethod` (düşük TTL / hatalı SEQ / hatalı sağlama, her biri ayrı sahte paket), `ReverseFrag`, `config.ini` `fake_method` + `reverse_frag`, arayüzde yöntem listesi.* | [src/DpiEngine.cs](../src/DpiEngine.cs) `TrySplitAndSend` |
| M5 | 🟠 Orta | Açık | Alan adı listesi (yalnızca şu sitelere uygula / şunları hariç tut) yok. Teknik tüm 443 trafiğine uygulanıyor; sahte paket sorunsuz siteleri de bozabilir. | [src/DpiEngine.cs](../src/DpiEngine.cs) `TrySplitAndSend` |
| M6 | 🟠 Orta | Açık | Port 80'de yük taşıyan her paket "istek" sayılıp bölünüyor (`isHttp80 = DstPort == 80`). "Yalnızca istek paketleri" seçeneği HTTP'de etkisiz; büyük yüklemelerde gereksiz yük. Host başlığına göre bölme yok. | [src/DpiEngine.cs](../src/DpiEngine.cs) `TrySplitAndSend` |
| M7 | 🟠 Orta | Açık | Yalnızca giden paketler yakalanıyor. DPI'ın enjekte ettiği sahte RST ve HTTP 302 yönlendirmeleri süzülmüyor. | [src/EngineOptions.cs](../src/EngineOptions.cs) `BuildFilter` |
| M8 | ⚪ Düşük | Açık | QUIC engeli UDP 443'ün tamamını düşürüyor; QUIC Initial ayrımı yapılmıyor. QUIC olmayan UDP 443 trafiği (bazı VPN'ler) de kesilir. | [src/DpiEngine.cs](../src/DpiEngine.cs) `QuicLoop` |
| M9 | ⚪ Düşük | Açık | Segmentlerin bir kısmı gönderildikten sonra hata olursa orijinal paket de yeniden gönderiliyor (`TrySplitAndSend` ve `SendContinuation` `false` döner, `Loop` orijinali yollar). Sayaçlar iki iş parçacığından kilitsiz okunuyor; her pakette yeni tampon ayrılıyor. | [src/DpiEngine.cs](../src/DpiEngine.cs) `Loop`, `TrySplitAndSend` |
| M10 | 🔴 Yüksek | Açık | Kurum/yurt ağı (FortiGate vb.) için doğrulanmış yöntem yok. 2026-12-06'da bir yurt ağında ölçüldü: DNS temiz, UDP çıkışı açık, ancak `discord.com` / `gateway.discord.gg` / `www.roblox.com` TLS el sıkışması SNI'ye göre RST ediliyor; güvenlik duvarı bazı DoH uçlarına kendi sertifikasıyla araya giriyor (SSL denetimi). **Saha sonucu 2026-12-07 (kullanıcı, yurt):** "Otomatik bul" 20 yöntemin hiçbirini geçiremedi. Bölme ve sahte SEQ/sağlama/ACK'siz → RST; sahte MD5 ve sahte TTL (2–10) → TLS-HATA (sahte veri gerçek veri gibi tüketildi, TTL=2'de bile). Bu, güvenlik duvarının TCP akışını kendisi sonlandıran **proxy tipi** denetim yaptığını gösterir: paket düzeyi hiçbir hile işe yaramaz. Motor açıkken programın kendi DoH sondası da bozuldu (sahte paketler proxy'ye gerçek veri gibi gitti). Aday yollar: TLS kayıt (record) düzeyinde ClientHello bölme (seq ofseti takibi gerekir), ECH, tünel. UDP/IP engeli çıkan ağlar için (tünel vb.) hiç teknik yok — Aşama 2. **Roblox için M11 (`main`'de); Discord için hâlâ yol yok.** | [src/StrategyScan.cs](../src/StrategyScan.cs), [src/NetDiag.cs](../src/NetDiag.cs) `Summarize` |
| M11 | 🔴 Yüksek | Açık (temel çözüm `main`'de, `e7efe3d`…`a13f77e`; v1.4.3 düzeltmesi gelistirme dalında; saha testi bekliyor) | Proxy tipi FortiGate'i SNI düzeyinde aşmak için yerel TLS relay. 2026-12-07'de sahada kanıtlandı: Roblox IP'lerine **sahte SNI** ile bağlanınca güvenlik duvarı geçiriyor, sunucu içeriği **Host başlığına** göre veriyor (`www.roblox.com` → 200 OK). *Çözüm (v1.4.0–1.4.2, `main`): `roblox_relay=1` ile yerel kök CA (`CertAuthority`) + TLS relay 127.0.0.1:443 (`TlsRelay`) + hosts yönlendirme (`HostsFile`) + bağlama (`RobloxRelayHost`). v1.4.3 (`gelistirme` `6d3e6ba`): CDN önündeki `clientsettingscdn.roblox.com` için takma ad + Host yeniden yazma (Roblox Player kurulumu "Critical Error" veriyordu). Oyun istemcisinin sahada çalıştığı henüz doğrulanmadı. Kapanmadan önce M12 (güvenlik) giderilmeli. Discord ECH gerektirir, kapsamda değil.* | [src/TlsRelay.cs](../src/TlsRelay.cs), [src/CertAuthority.cs](../src/CertAuthority.cs), [src/HostsFile.cs](../src/HostsFile.cs), [src/RobloxRelayHost.cs](../src/RobloxRelayHost.cs) |
| M12 | 🔴 Yüksek | Açık (çözüm gelistirme dalında, `7a5f802`) | **Güvenlik:** Relay, gerçek Roblox sunucusunun sertifikasını alan adıyla eşleştirmiyor. `TlsRelay.Handle` içindeki `RemoteCertificateValidationCallback`, sahte SNI yüzünden `RemoteCertificateNameMismatch` hatasını tamamen yok sayıyor (`chainTrusted = (errors & ~NameMismatch) == None`); `RelayPolicy.AcceptsServerCert` yalnızca Fortinet/NewWRLDPI verenlerini reddediyor. Sonuç: güvenilen herhangi bir kökten **herhangi bir alan adı** için alınmış geçerli bir sertifika (ör. saldırganın kendi alanı için ücretsiz Let's Encrypt) kabul edilir. Yoldaki biri (yurt ağı yöneticisi, aynı Wi-Fi'de ARP ile araya giren) relay'in çıkış bağlantısını açıp Roblox şifresini ve `.ROBLOSECURITY` oturum çerezini okuyabilir. **Beklenen:** yalnızca ad uyuşmazlığı hatası varsa, sunucu sertifikasının SAN (2.5.29.17) DNS adlarından biri gerçek hedef adı (`sni`, v1.4.3'te takma ad varsa `outHost`) kapsamalı; joker yalnızca tek etiketi kapsar (`*.roblox.com` → `www.roblox.com` evet, `roblox.com` ve `a.b.roblox.com` hayır). Saf bir `RelayPolicy.CertCoversHost(IList<string> sanDnsNames, string host)` + SAN'ı `X509Extension.RawData`'dan DER olarak ayrıştıran yardımcı (yerelleştirilmiş `Format()` metnine güvenmeyin; Türkçe Windows'ta etiket farklı) ve testler (tam ad, joker, apex, çok seviyeli, alakasız alan) eklenmeli; eşleşmezse bağlantı reddedilip günlüğe "sertifika adı uyuşmuyor: <SAN listesi>" yazılmalı. *Çözüm (`gelistirme` `7a5f802`): `RelayPolicy.CertCoversHost` + `ParseSanDnsNames`, `outHost`'a göre doğrulama; `HostRewriter` yalnızca başlık bloğu. İnceleme 2026-12-14: birleştirilebilir. **Not:** yayımlanmış v1.4.3 (`6d3e6ba`, `main`'de olmayan bir commit'ten) bu açığı taşıyor; düzeltme ancak bir sonraki sürümle kullanıcıya ulaşır.* | [src/TlsRelay.cs](../src/TlsRelay.cs) `Handle`, `RelayPolicy.AcceptsServerCert` |
| M13 | ⚪ Düşük | Açık (yeni, 2026-12-07) | `ipv6=1` ile `roblox_relay=1` birlikte açıkken IPv6 işlenmiyor. `EngineOptions.BuildFilter`, `ExcludeRelayTraffic` için filtreye koşulsuz `and (ip.DstAddr < 127.0.0.0 or …) and … and ip.DstAddr != 104.16.248.249` ekliyor; WinDivert filtre dilinde paketin taşımadığı katmanın alanı (IPv6 pakette `ip.DstAddr`) üzerindeki karşılaştırma yanlış döner, böylece tüm IPv6 paketleri filtreden düşer ve `ipv6=1` sessizce etkisiz kalır. **Beklenen:** dışlama yalnızca IPv4'e uygulanmalı: `… and (ipv6 or ((ip.DstAddr < 127.0.0.0 or ip.DstAddr > 127.255.255.255) and (…) and ip.DstAddr != 104.16.248.249))`; IPv6 loopback için `ipv6.DstAddr != ::1` eklenmeli. `tests/EngineOptionsTests.cs`'e iki bayrak birlikteyken beklenen filtre metni için test. | [src/EngineOptions.cs](../src/EngineOptions.cs) `BuildFilter` |
| M14 | ⚪ Düşük | Açık (çözüm gelistirme dalında, `5bfe62f`) | Relay'de kaynak sınırı yok. (1) `TlsRelay.ReadClientHello` istemci akışında zaman aşımı olmadan okur (`client.ReceiveTimeout` ayarlanmıyor): veri göndermeyen yerel bağlantı bir ThreadPool iş parçacığını süresiz tutar. (2) `Handle` her bağlantı için ThreadPool iş parçacığını bağlantı ömrü boyunca `t1.Join(); t2.Join();` ile bloke eder (+2 ayrı iş parçacığı); tarayıcının açık tuttuğu çok sayıda bağlantı ThreadPool'u tüketip aynı süreçteki `DnsHelper.Apply` / Bağlantı testi işlerini geciktirir. (3) İstemcinin gönderdiği **her** SNI kabul edilir (yalnızca `HostsFile.DefaultHosts` değil); her yeni ad için güvenilen köke bağlı yaprak sertifika üretilir ve `CertAuthority._leaves` sınırsız büyür (her biri diske yazılan `PersistKeySet` anahtarı). **Beklenen:** el sıkışma bitene kadar `client.ReceiveTimeout = 10000`; `Handle` ThreadPool yerine kendi arka plan iş parçacığında ya da Join'siz çalışsın; SNI `HostsFile.DefaultHosts` (+ takma adlar) dışındaysa bağlantı kapatılsın; `_leaves` üst sınırı (ör. 64). *Çözüm (`gelistirme` `5bfe62f`): 10 sn el sıkışma zaman aşımı, bağlantı başına kendi iş parçacığı (en fazla 256), `RelayPolicy.IsAllowedSni`, `MaxLeaves=64`. İnceleme 2026-12-14: birleştirilebilir; küçük takip: `GetLeaf` önbellek anahtarı küçük harfe çevrilmeli (bkz. HAFTALIK-ANALIZ).* | [src/TlsRelay.cs](../src/TlsRelay.cs) `ReadClientHello`, `Handle`; [src/CertAuthority.cs](../src/CertAuthority.cs) `GetLeaf` |
| M15 | ⚪ Düşük | Açık (yeni, 2026-12-14) | `PacketUtils.Split` başlığı (`Array.Copy(packet, 0, seg, 0, headerLen)`) her parçaya olduğu gibi kopyalar; TCP bayrakları (`IpHeaderLen+13`) değişmez. Veri + FIN taşıyan bir segment bölünürse (port 80'de her veri paketi bölünüyor, bkz. M6; `only_handshake=0` iken 443 de) **her** parça FIN taşır: alıcı FIN'i ilk parçanın sonunda görür, sonraki baytlar FIN'in ötesinde kalır ve bağlantı RST/veri kaybıyla biter. PSH de her parçaya kopyalanır. **Beklenen:** `Split` (ve `TrySplitAndSend`'deki ters sıralı gönderim) FIN (0x01) ve PSH (0x08) bayraklarını yalnızca en yüksek sıra numaralı parçada bıraksın, diğerlerinde temizlesin (sağlama toplamı zaten yeniden hesaplanıyor); ya da FIN/RST bayraklı paket hiç bölünmesin. `tests/PacketUtilsTests.cs`'e FIN'li paket bölme testi. | [src/PacketUtils.cs](../src/PacketUtils.cs) `Split`, [src/DpiEngine.cs](../src/DpiEngine.cs) `TrySplitAndSend` |

### DNS / DoH

| ID | Öncelik | Durum | Eksik | Kanıt |
|---|---|---|---|---|
| D1 | 🔴 Yüksek | Açık (kısmen `main`'de) | DoH, Windows 11'in `netsh dns add encryption` komutuna dayanıyor. Windows 10'da bu komut yok; Windows 10 kullanıcısı DNS kaçırmasına karşı korumasız. *Kısmen (`f991011`, `main`'de): `DnsPolicy.Decide` Windows 10'da DNS'e dokunmuyor ve sebebini günlüğe yazıyor; düz 1.1.1.1 artık sabitlenmiyor. Gerçek çözüm (`local_stub`, Windows 10'da da DoH) D8 ile birlikte. `paketle.ps1` OKU.txt hâlâ "Windows 10/11" diyor.* | [src/DnsHelper.cs](../src/DnsHelper.cs) `DnsPolicy.Decide`, [paketle.ps1](../paketle.ps1) |
| D2 | 🟠 Orta | Kapandı (2026-12-07, `f991011` + `93c6788`) | "DNS'i geri al" önceki ayarı yedeklemeden her arayüzü DHCP'ye çeviriyor. *Çözüm: `src/DnsBackup.cs` arayüz başına yedek (`%ProgramData%\NewWRLDPI\dns-yedek.ini`), `ResetDns` yedekten geri yükler, `Merge`/`RestorePlan`. Kalan kenar durumu D9'da, yedek dosyasının korunması U9'da.* | [src/DnsBackup.cs](../src/DnsBackup.cs), [src/DnsHelper.cs](../src/DnsHelper.cs) `ResetDns` |
| D3 | 🟠 Orta | Kapandı (2026-12-07, `f991011`) | Uygulama DoH'un gerçekten çalıştığını doğrulamıyor. *Çözüm: `DnsHelper.ProbeWindowsStyleDoh` değişiklikten önce gerçek DoH sorgusu gönderir (`src/DohClient.cs`); başarısızsa DNS değiştirilmez; durdururken korumasız yeniden sınanır.* | [src/DnsHelper.cs](../src/DnsHelper.cs) `Apply`, [src/DohClient.cs](../src/DohClient.cs) |
| D4 | 🟠 Orta | Açık | DNS yalnızca başlangıç anında bağlı arayüzlere uygulanıyor (`DnsHelper.SetDohWindows` → `GetConnectedInterfaces`). Sonradan bağlanılan Wi-Fi/ethernet servis yeniden başlayana kadar kapsam dışı. | [src/ServiceMode.cs](../src/ServiceMode.cs) `OnStart`, [src/DnsHelper.cs](../src/DnsHelper.cs) `SetDohWindows` |
| D5 | ⚪ Düşük | Açık | Arka plan modunda DNS temizliği `ProcessExit` olayına bağlı; önerilen kapatma yolu olan Görev Yöneticisi'nde bu olay tetiklenmiyor. `CancelKeyPress` penceresiz exe'de hiç çalışmaz. *Hafifledi (`main`): her giriş noktasında `RecoverIfBroken` bozuk kalan DNS'i yedekten geri alıyor; Windows DoH ayarı yalnızca motor kapalıyken de erişilebiliyorsa kalıyor.* | [src/Program.cs](../src/Program.cs) `RunBackground` |
| D6 | ⚪ Düşük | Açık | IPv6 DNS, seçilen çözümleyiciden bağımsız olarak hep Cloudflare. Quad9 ya da Google seçen kullanıcı için tutarsız. | [src/DnsHelper.cs](../src/DnsHelper.cs) `SetDohWindows` |
| D7 | 🔴 Yüksek | Kapandı (2026-12-07, `f991011` + `93c6788`) | Yurt/kurum ağında program başlarken DNS'i 1.1.1.1'e çevirdiği için internet tamamen kesiliyordu (2026-12-06 kullanıcı bildirimi). *Çözüm: DNS güvenlik kapısı (`dns_mode`, DoH sondası, yedek, açılışta kurtarma, motor-önce sıralama). 2026-12-07 yurt saha raporunda DoH sondası geçmediği için DNS'e dokunulmadı (internet kesilmedi). Aynı riski taşıyan betik yolu D10'da.* | [src/DnsHelper.cs](../src/DnsHelper.cs) `Apply`/`RecoverIfBroken`, [src/AppConfig.cs](../src/AppConfig.cs) |
| D8 | 🟠 Orta | Açık | Yerel DNS (`local_stub`: 127.0.0.1:53 → DoH, engellenmesi zor CDN IP'leri) henüz yok; `dns_mode=local_stub` seçilse de `Decide` "henüz yok" diye `system`'e düşüyor (arayüzde "Yerel DNS (DoH)" seçeneği yine de listede). Eklenince ayrıca: süreç Görev Yöneticisi'nden öldürülürse DNS 127.0.0.1'de kalır. Tasarım: [docs/superpowers/specs/2026-12-06-yurt-agi-dns-design.md](superpowers/specs/2026-12-06-yurt-agi-dns-design.md) Bölüm C. Yurt ölçümünde DNS engeli görülmediği için ertelendi. | [src/DnsHelper.cs](../src/DnsHelper.cs) `Apply` (`stubDohOk = false`), [src/DohEndpoint.cs](../src/DohEndpoint.cs) |
| D9 | 🟠 Orta | Açık (yeni, 2026-12-07) | Kullanıcının **elle** yazdığı genel DNS (1.1.1.1, 8.8.8.8, 9.9.9.9 vb. — Türkiye'de yaygın) "bizim" sayılıp yedeğe `dhcp` olarak yazılıyor: `DnsBackup.Merge` → `NormalizeOurs` listesi `Ours` kümesindeyse statik ayarı atar. "DNS'i geri al" sonrası kullanıcı ISS'nin (kaçırma yapan) DNS'ine düşer, kendi ayarı kaybolur. **Beklenen:** yedek dosyası yokken alınan ilk anlık görüntüde arayüzün statik listesi olduğu gibi saklanmalı; `NormalizeOurs` yalnızca mevcut yedekte o arayüz daha önce program tarafından değiştirilmiş diye işaretliyse uygulanmalı (ör. yedeğe arayüz başına `changed_by_us=1` alanı; `Merge` bunu taşır). Eski sürümden kalma bozuk 1.1.1.1 durumu zaten `RecoverIfBroken` (çözümleme testi) ile ayrı ele alınıyor. `tests/DnsBackupTests.cs`'e "yedeksiz ilk anlık görüntüde elle 8.8.8.8 korunur" testi. | [src/DnsBackup.cs](../src/DnsBackup.cs) `Merge`, `NormalizeOurs` |
| D10 | 🟠 Orta | Açık (çözüm gelistirme dalında, `e6c42de`) | Pakete giren `dns-doh.ps1`, C# tarafının güvenlik kapısını ve yedeğini atlıyor: DNS'i **sınamadan** 1.1.1.1/8.8.8.8'e sabitliyor (yurt ağında interneti keser — D7'nin aynısı), `dns-yedek.ini` yazmıyor; `-Reset` yedeği yok sayıp tüm arayüzleri DHCP'ye çeviriyor. README'nin "⚠️ Önce DNS" bölümü bu betiği ilk adım olarak öneriyor ("yönetici gerekmez" de yanlış: betik yönetici ister), `paketle.ps1` OKU.txt de "opsiyonel" diye anıyor. **Beklenen:** betik yalnızca `NewWRLDPI.exe --set-dns 1.1.1.1` / `--reset-dns` çağıran ince bir sarmalayıcıya dönüşsün (exe yanında aranır) ya da paketten ve README'den çıkarılsın; README "Önce DNS" bölümü arayüzdeki `DNS: Otomatik` seçeneğini önersin. *Çözüm (`gelistirme` `e6c42de`): betik `--set-dns`/`--reset-dns` sarmalayıcısı, exe çıkış kodu 0/1, README güncel. İnceleme 2026-12-14: birleştirilebilir.* | [dns-doh.ps1](../dns-doh.ps1), [README.md](../README.md) "Önce DNS", [paketle.ps1](../paketle.ps1) |
| D11 | ⚪ Düşük | Açık (yeni, 2026-12-07) | DNS geri alınırken Windows 11'in kendi DoH kayıtları siliniyor: `DnsHelper.ResetDnsLocked` (ve `SetLocalStubDns`) her seferinde `netsh dns delete encryption server=` 1.1.1.1, 8.8.8.8, 9.9.9.9, 2606:4700:4700::1111 çalıştırıyor. Bu kayıtlar Windows 11'de varsayılan olarak bulunur; silinince kullanıcının Ayarlar'dan seçtiği "Şifreli DNS (HTTPS)" bu sunucular için çalışmaz. **Beklenen:** `BackupIfNeeded` sırasında `netsh dns show encryption` ile hangi sunucuların zaten kayıtlı olduğu yedeğe yazılsın (ör. `doh_preexisting=1.1.1.1,…`); geri almada yalnızca programın eklediği kayıtlar silinsin. | [src/DnsHelper.cs](../src/DnsHelper.cs) `ResetDnsLocked`, `SetLocalStubDns` |
| D12 | 🟠 Orta | Açık (yeni, 2026-12-14) | Windows DoH kurulumu `netsh` sonucunu hiç denetlemiyor ama her zaman "DNS şifreli (Windows DoH) olarak ayarlandı" diyor. `DnsHelper.RegisterDoh`/`RegisterDohV6` `netsh dns add encryption … autoupgrade=yes udpfallback=no` çıktısını atar; `SetDohWindows` arayüzlere `interface ip set dns … static 1.1.1.1` uygular ve koşulsuz başarı döner. Windows 11'de 1.1.1.1/8.8.8.8/9.9.9.9 zaten kayıtlı geldiği için (bkz. D11) `add` başarısız olursa `autoupgrade` varsayılan (kapalı) kalır: arayüz **düz UDP 53** ile 1.1.1.1'e gider; Türkiye'de bu kaçırılır ya da engellenir, kullanıcı ise "şifreli" görür. `ProbeWindowsStyleDoh` yalnızca kendi DoH isteğini sınadığı için bunu yakalamaz. (Windows'ta `add`'in hata verdiği doğrulanmalı; çıktının yok sayılması kesin.) **Beklenen:** `RunNetsh` çıkış kodunu da döndürsün; `add encryption` başarısızsa `netsh dns set encryption server=<ip> dohtemplate=<tpl> autoupgrade=yes udpfallback=no` denensin; arayüze dokunmadan önce `netsh dns show encryption server=<ip>` çıktısında şablonun ve otomatik yükseltmenin açık olduğu doğrulansın (çıktı dile bağlı olabilir: `autoupgrade`/şablon URL'sini arayın); doğrulanamazsa DNS değiştirilmesin ve "DNS değiştirilmedi: Windows DoH kaydı yapılamadı" dönsün. `interface ip set dns` hatası da başarısızlık sayılsın. | [src/DnsHelper.cs](../src/DnsHelper.cs) `SetDohWindows`, `RegisterDoh`, `RegisterDohV6`, `RunNetsh` |
| D13 | 🟠 Orta | Açık (yeni, 2026-12-14) | Açılış kurtarması "ağ henüz yok" durumunu "bizim DNS bozuk" sanıp çalışan DoH'u geri alıyor. `DnsHelper.RecoverIfBroken` `SystemResolves("example.com", 1500)` başarısızsa ve yedek varsa doğrudan `ResetDnsLocked()` çağırır; ağın çalıştığına dair kanıt istemez (yedeksiz yolda `DhcpServerResolves()` isteniyor, yedekli yolda istenmiyor). Otomatik başlayan servis (`DpiService.OnStart`) önyüklemede, DHCP/yönlendirme hazır olmadan bu denetimi yapar → DoH kaldırılır; birkaç saniye sonra `Apply`'ın sondası da ağ yokken geçemezse DoH yeniden uygulanmaz ve kullanıcı oturum boyunca ISS'nin kaçırılan DNS'inde kalır. `Apply` içindeki `ShouldRevertToBackup` dalı da aynı kanıtsız geri almayı yapar. **Beklenen:** yedekli geri alma da yalnızca ağın çalıştığı ama bizim çözümleyicinin çalışmadığı kanıtlanınca yapılsın (`DhcpServerResolves()` ya da yedekteki statik sunucu yanıt veriyor); kanıt yoksa günlüğe "ağ yok olabilir, dokunulmadı" yazılsın. Servis modunda ağ yokken `Apply` `NetworkChange.NetworkAddressChanged` ile ya da ~60 sn aralıkla yeniden denensin. `DnsPolicy`'ye saf bir karar fonksiyonu + test. | [src/DnsHelper.cs](../src/DnsHelper.cs) `RecoverIfBroken`, `Apply`; [src/ServiceMode.cs](../src/ServiceMode.cs) `OnStart` |
| D14 | ⚪ Düşük | Açık (yeni, 2026-12-14) | Süreçler arası DNS kilidi servis ile yönetici GUI arasında sessizce devre dışı kalıyor. `DnsHelper.AcquireCrossProcess` `new Mutex(false, @"Global\NewWRLDPI.Dns")` ile açar; SYSTEM servisinin oluşturduğu adlı nesnenin varsayılan DACL'i Administrators'a tam erişim vermez, GUI/`--reset-dns` açarken istisna alır ve `catch` "yalnızca süreç içi kilitle devam" eder. Böylece servisin `Apply`/`Teardown`'ı ile GUI'nin "DNS'i geri al"ı aynı anda `netsh` çalıştırıp `dns-yedek.ini`'yi yazabilir (kilidin önlemek için var olduğu yarış). **Beklenen:** mutex `Mutex(bool, string, out bool, MutexSecurity)` ile Administrators + SYSTEM tam denetim ACL'iyle oluşturulsun; kilit alınamazsa sessizce devam etmek yerine günlüğe yazılsın. | [src/DnsHelper.cs](../src/DnsHelper.cs) `AcquireCrossProcess` |

### Uygulama / servis

| ID | Öncelik | Durum | Eksik | Kanıt |
|---|---|---|---|---|
| U1 | 🔴 Yüksek | Kapandı (2026-12-03, `0af495e`) | Tek örnek kilidi yok; servis çalışırken arayüzden "Başlat"a basılabiliyordu. *Çözüm: `src/InstanceLock.cs` (`Global\NewWRLDPI-Motor`); GUI, arka plan, servis ve tarama kilidi alıyor.* | [src/InstanceLock.cs](../src/InstanceLock.cs), [src/MainForm.cs](../src/MainForm.cs) `StartEngine` |
| U2 | 🔴 Yüksek | Kapandı (2026-12-03, `1a44653`) | Servis, exe nerede duruyorsa oradan SYSTEM yetkisiyle çalışıyordu. *Çözüm: `ServiceControl.Install` dosyaları `%ProgramFiles%\NewWRLDPI`'ye kopyalayıp servisi oradan kurar. Benzer sorun `%ProgramData%\NewWRLDPI` için U9'da.* | [src/ServiceMode.cs](../src/ServiceMode.cs) `ServiceControl.Install` |
| U3 | 🟠 Orta | Açık | Tepsi simgesi yok. Arka plan modu yalnızca Görev Yöneticisi'nden durdurulabiliyor, çalışıp çalışmadığı görülemiyor. Görev Yöneticisi ile öldürülünce temizlik de çalışmıyor: `roblox_relay=1` ise hosts bloğu kalır ve Roblox adları ölü 127.0.0.1'e gider (bir sonraki açılışa kadar Roblox açılmaz). | [src/Program.cs](../src/Program.cs) `RunBackground` |
| U4 | 🟠 Orta | Kapandı (2026-12-04, v1.2.0) | Hangi ayarın işe yaradığını bulan otomatik test yok. *Çözüm (v1.2.0): "Otomatik bul" — `src/StrategyScan.cs` 20 adayı sırayla dener, ilk geçeni ayarlara uygular, `tarama-sonucu.txt` yazar.* | [src/EngineOptions.cs](../src/EngineOptions.cs) `ForProfile` |
| U5 | 🟠 Orta | Açık (çözüm gelistirme dalında, `c66e33a`) | Servis kurulumu `sc` çıktısını kontrol etmeden "kuruldu ve başlatıldı" diyor (`ServiceControl.Install`). `--install-service` `sc create` başarısız olsa da çıkış kodu 0 döndürüyor (`Program.Main`), bu yüzden `guncelle.ps1`'in çıkış kodu denetimi hatayı hiç görmüyor. Çökme sonrası yeniden başlatma (`sc failure`) ayarı yok. *Çözüm (`gelistirme` `c66e33a`): `src/ScPolicy.cs`, `Install/Uninstall(out bool ok)`, servis 20 sn içinde Running mi denetimi, `sc failure`, çıkış kodu 1, `guncelle.ps1` denetimi. İnceleme 2026-12-14: birleştirilebilir.* | [src/ServiceMode.cs](../src/ServiceMode.cs) `ServiceControl.Install`, [src/Program.cs](../src/Program.cs) `Main` |
| U6 | ⚪ Düşük | Açık | Log dosyası yok (arka plan modunda hiçbir kayıt kalmıyor), güncelleme denetimi yok. Ayar okuma/yazma hataları sessizce yutuluyor (`AppConfig.Load`/`Save`). *Kısmen (`main`): `src/AppVersion.cs` ve `app.manifest` sürümü; Tanı raporu başlığında sürüm.* | [src/AppConfig.cs](../src/AppConfig.cs), [build.ps1](../build.ps1) |
| U7 | ⚪ Düşük | Açık | Manifestte yüksek DPI yorumu var ama `dpiAware` öğesi yok; yerleşim sabit piksel. Motor çalışırken "QUIC engelle", "Yalnızca istek paketleri", DNS ve "Roblox erişimi" kutuları etkisiz ama etkin görünüyor (`SetStrategyControls` bunları kilitlemiyor). | [src/app.manifest](../src/app.manifest), [src/MainForm.cs](../src/MainForm.cs) `SetStrategyControls` |
| U8 | 🟠 Orta | Kapandı (2026-12-07, `1466f59` + `4b9394c`) | Ağın neyi nasıl engellediğini ölçen bir araç yok. *Çözüm: "Tanı (rapor)" düğmesi ve `--tani` → `tani-raporu.txt` (`src/NetDiag.cs`). 2026-12-06/07 yurt ölçümlerinde kullanıldı. Relay açıkken yanlış sonuç U10'da.* | [src/NetDiag.cs](../src/NetDiag.cs), [src/MainForm.cs](../src/MainForm.cs) `RunDiag` |
| U9 | 🔴 Yüksek | Açık (çözüm gelistirme dalında, `eaf83b5`) | **Güvenlik:** `%ProgramData%\NewWRLDPI` klasörü korumasız oluşturuluyor ve içindeki dosyalara sahibine bakılmadan güveniliyor. ProgramData'nın varsayılan izinleri standart kullanıcının alt klasör/dosya oluşturmasına izin verir. (1) `CertAuthority.EnsureRoot`, `ca\root.pfx` zaten varsa onu yükleyip `InstallRoot` ile **LocalMachine güvenilen köke** kurar; `RestrictToAdmins` yalnızca yeni kök üretilirken çağrılır. Yönetici olmayan bir kullanıcı/kötü amaçlı yazılım önceden kendi CA'sını `root.pfx` olarak bırakırsa, yönetici Roblox erişimini açtığında o CA makine genelinde güvenilir olur → tüm HTTPS trafiği araya girilebilir. (2) `DnsHelper.BackupPath` (`dns-yedek.ini`) önceden kullanıcı tarafından oluşturulursa `File.WriteAllText` dosyanın sahibini/izinlerini korur; kullanıcı dosyayı sonradan düzenleyip `ResetDnsLocked`'ın (yönetici/SYSTEM) kendi DNS sunucusunu uygulamasını sağlar; `name=` alanı da doğrulanmadan `netsh` argümanına girer. **Beklenen:** klasör ilk kullanımda korumalı DACL ile oluşturulsun (Administrators + SYSTEM tam, Users yalnızca okuma; `NewWRLDPI-root.crt` okunabilir kalmalı); `root.pfx` ve `dns-yedek.ini` okunmadan önce sahibi Administrators/SYSTEM değilse ya da yönetici olmayan bir hesaba yazma izni varsa dosya yok sayılıp silinsin ve günlüğe yazılsın (kök yeniden üretilir, yedek kullanılmaz); yedekteki her `v4`/`v6` girdisi `IPAddress.TryParse` ile doğrulansın, `"` içeren arayüz adı reddedilsin. *Çözüm (`gelistirme` `eaf83b5`): `src/ProtectedStore.cs` (korumalı DACL, sahip/ACL denetimi, güvenilmeyen dosyayı silme), `DnsBackup.IsValidServer`/`IsSafeIfaceName`. İnceleme 2026-12-14: birleştirilebilir.* | [src/CertAuthority.cs](../src/CertAuthority.cs) `EnsureRoot`, [src/DnsHelper.cs](../src/DnsHelper.cs) `BackupPath`/`SaveBackup`/`ResetDnsLocked`, [src/DnsBackup.cs](../src/DnsBackup.cs) `Save` |
| U10 | ⚪ Düşük | Açık (yeni, 2026-12-07) | Roblox relay açıkken (özellikle servis olarak) Tanı yanlış sonuç veriyor: hosts `www.roblox.com`'u 127.0.0.1'e yönlendirdiği için `NetDiag.TargetSection` sistem çözümlemesinde 127.0.0.1 görür, `SinkholeDetector.IsSpecialRange` bunu "SINKHOLE(özel IP)" sayar ve `ozet.engel_turu` "DNS sinkhole" olur; öneri de buna göre yanlış çıkar. **Beklenen:** `HostsFile.IsAppliedDefault()` doğruysa ve hedef `HostsFile.DefaultHosts` içindeyse satıra "hosts → yerel relay" yazılsın, sinkhole hükmü verilmesin ve TCP 443 sınaması DoH adresiyle yapılsın; `Summarize` bunu engel saymasın. | [src/NetDiag.cs](../src/NetDiag.cs) `TargetSection`, [src/SinkholeDetector.cs](../src/SinkholeDetector.cs) `Classify` |
| U11 | 🟠 Orta | Açık (çözüm gelistirme dalında, `4c60ea3`…`4c99b05`) | Roblox erişimi kapatıldıktan sonra kök CA güvenilen köklerde kalıyor. `CertAuthority.UninstallRoot` yalnızca `ServiceControl.Uninstall` ("Servisi kaldır") içinden çağrılıyor; `RobloxRelayHost.Stop` ve `RecoverIfBroken` yalnızca hosts bloğunu siliyor. Kök 5 yıl geçerli, **ad kısıtlaması yok** (her alan adı için sertifika imzalayabilir) ve özel anahtarı diskte (`%ProgramData%\NewWRLDPI\ca\root.pfx`). Servis kurmayan kullanıcı "Servisi kaldır"a basmayı bilmez. **Beklenen:** (1) `roblox_relay=0` ile başlarken (`RobloxRelayHost.RecoverIfBroken` yolu) `CertAuthority.IsRootInstalled()` doğruysa `UninstallRoot` çağrılıp günlüğe yazılsın; (2) `CertAuthority.MakeRoot` kökü X.509 Name Constraints uzantısıyla (OID 2.5.29.30, izinli DNS alt ağacı `roblox.com`) üretsin ki anahtar sızsa bile başka alan adları için kullanılamasın — mevcut kurulu kök bir kez yenilensin. *Çözüm (`gelistirme` `4c60ea3`, test düzeltmeleri `4c99b05`'e kadar): `RecoverIfBroken` kökü kaldırır, `MakeRoot` Name Constraints (`roblox.com`, tüm IP'ler hariç), eski kök bir kez yenilenir. İnceleme 2026-12-14: birleştirilebilir; Firefox'a elle aktarılan kök her kapat/aç sonrası yeniden aktarılmalı (README'de söylenmeli).* | [src/RobloxRelayHost.cs](../src/RobloxRelayHost.cs) `RecoverIfBroken`, [src/CertAuthority.cs](../src/CertAuthority.cs) `MakeRoot`, `UninstallRoot` |
| U12 | ⚪ Düşük | Açık (yeni, 2026-12-14) | Kök sertifika güvenilen köke kurulamazsa hata yutuluyor ve Roblox yine de bozuluyor. `CertAuthority.EnsureRoot` `try { InstallRoot(_root); } catch { }` ile devam eder; `RobloxRelayHost.Start` ardından `HostsFile.ApplyDefault()` ile 35 Roblox adını 127.0.0.1'e yönlendirir ve "Roblox erişimi açık" der. Antivirüs/grup ilkesi kök deposunu kilitliyse tarayıcı ve Roblox Player güvenilmeyen yaprak sertifika görür; Roblox, özellik açılmadan öncekinden daha kötü durumdadır. Arka plan modunda (`Program.RunBackground`: `new RobloxRelayHost(null)`) hiçbir ileti görünmez. **Beklenen:** `EnsureRoot` sonunda `IsRootInstalled()` (parmak izine göre) doğrulasın, kurulamadıysa istisna atsın; `RobloxRelayHost.Start` bu durumda hosts yazmasın ve "kök sertifika kurulamadı" günlüğe yazsın. | [src/CertAuthority.cs](../src/CertAuthority.cs) `EnsureRoot`, [src/RobloxRelayHost.cs](../src/RobloxRelayHost.cs) `Start` |
| U13 | ⚪ Düşük | Açık (yeni, 2026-12-14) | "Otomatik bul" sürerken "Tanı" ve "DNS'i geri al" düğmeleri açık kalıyor. `MainForm.SetScanUi` Başlat/Test/Arka plan/servis düğmelerini kilitler ama `_btnDiag` ve `_btnDnsReset`'i kilitlemez. Tarama sırasında Tanı'ya basılırsa ölçüm tarama motoru açıkken yapılır (Tanı'nın amacı motor kapalı ölçmek), rapor başlığı motoru "servis / arka planda" sanar (`RunDiag` aynı süreçteki tarama kilidini `InstanceLock.TryAcquire` ile ayırt edemez) ve Tanı trafiği tarama sonucunu bozar; bozuk sonuç `config.ini`'ye uygulanır. **Beklenen:** `SetScanUi` içine `_btnDiag.Enabled = !scanning; _btnDnsReset.Enabled = !scanning;`; `RunDiag` ve DNS geri alma tarama sürerken günlüğe yazıp çıksın. | [src/MainForm.cs](../src/MainForm.cs) `SetScanUi`, `RunDiag` |

### Kalite / dağıtım

| ID | Öncelik | Durum | Eksik | Kanıt |
|---|---|---|---|---|
| K1 | 🔴 Yüksek | Kapandı (2026-12-04, `1bbbe28`) | Hiç otomatik test yok. *Çözüm: `tests/` (harici çerçevesiz, `test.ps1`); CI her gönderimde çalıştırıyor. `main`'de ~2.800 satır test, `gelistirme`'de 181 test.* | [tests/](../tests/), [test.ps1](../test.ps1) |
| K2 | 🟠 Orta | Açık | Exe imzasız ve Release'e SHA256 eklenmiyor. Yönetici hakkı isteyen, sürücü yükleyen, kök sertifika kuran bir araç için SmartScreen/antivirüs uyarısı ve doğrulama eksikliği. | [.github/workflows/release.yml](../.github/workflows/release.yml) |
| K3 | 🟠 Orta | Açık (kısmen) | CI derleme uyarılarını `/warn:2` ile kısıtlıyor. Depodaki WinDivert ikililerinin resmi 2.2.2 sürümüyle aynı olduğu doğrulanmıyor (beklenen SHA256'lar betikte yok). *Kısmen: CI artık testleri de çalıştırıyor (`build.yml` "Testler" adımı).* | [.github/workflows/build.yml](../.github/workflows/build.yml), [build.ps1](../build.ps1) |
| K4 | ⚪ Düşük | Kapandı (2026-12-07, `abe1ce9`) | README çelişkileri: "Hiçbir içerik sahtelenmez", filtre metni koddan farklı, arka plan modunun DNS davranışı anlatılmıyor. *Çözüm: "sahtelenmez" düzeltildi (`2cbfedc`); filtre metni ve `ipv6` açıklaması koda uyuyor; DNS kapısı/kurtarma bölümü eklendi. README'de kalan sorun ("Önce DNS" betiği) D10'da.* | [README.md](../README.md) |
| K5 | ⚪ Düşük | Açık | `native/x86` depoda duruyor ama derleme yalnızca x64. ARM64 Windows desteği yok. | [build.ps1](../build.ps1), [native/](../native/) |
| K6 | ⚪ Düşük | Açık | CHANGELOG, SECURITY.md ve issue şablonu yok. Kök sertifika kuran bir araç için güvenlik bildirimi yolu (SECURITY.md) artık daha önemli. | depo kökü |
| K7 | 🟠 Orta | Açık (proje sahibi: `release.yml` günlük ajanın kapsamı dışında) | Release notundaki "Roblox erişimi" adımları uygulanamaz: 1. "Servis olarak kur", 2. "kutuyu işaretleyip **Başlat**". Servis çalışırken Başlat tek örnek kilidine takılır ("Motor zaten çalışıyor"); servis de kurulumda kopyalanan `C:\Program Files\NewWRLDPI\config.ini`'yi okuduğu için kutu kurulumdan sonra işaretlenirse `roblox_relay=0` kalır. Notu izleyen kullanıcı özelliği hiç açamaz. **Beklenen sıra:** kutuyu işaretle → (isteğe bağlı: Başlat ile dene, Durdur) → "Servis olarak kur". | [.github/workflows/release.yml](../.github/workflows/release.yml) "Roblox erişimi" bölümü |
| K8 | ⚪ Düşük | Açık (yeni, 2026-12-14; proje sahibi) | `release.yml` elle çalıştırıldığında (`workflow_dispatch`, `version` girdisi) `tag_name: ${{ github.ref_name }}` dal adını (`main`) etiket olarak oluşturur/günceller: `main` adında hem dal hem etiket olur, sonraki elle çalıştırmalar aynı sürümün üzerine yazar. Ayrıca etiket sürümü ile `AppVersion.Current`/`app.manifest` karşılaştırılmıyor; v1.4.3 yayını da `main`'de olmayan bir commit'ten (`6d3e6ba`) çıktı. **Beklenen:** `tag_name: v${{ steps.ver.outputs.version }}`; sürüm `src/AppVersion.cs` ile uyuşmazsa iş başarısız olsun; yayın yalnızca `main`'deki commit'ten yapılsın (`git merge-base --is-ancestor`). | [.github/workflows/release.yml](../.github/workflows/release.yml) |

## Önerilen sıra

Günlük ajanın iş sırası (etki / emek oranına göre):

0. **`gelistirme` takip düzeltmesi** — `CertAuthority.GetLeaf` önbellek anahtarını küçük harfe çevir (bkz. HAFTALIK-ANALIZ 2026-12-14). Küçük; ayrı madde değil.
1. **D12** — `netsh` sonucunu denetle; doğrulanmadan "şifreli" deme (Windows 11 kullanıcılarının tamamı).
2. **D13** — açılışta ağ yokken DoH'u geri alma; servis modunda yeniden dene.
3. **M13** — ipv6 + relay filtresi (tek satır + test).
4. **U12** — kök kurulamazsa hosts yazma.
5. **U10** — Tanı relay'i sinkhole sanmasın.
6. **D9**, **D11** — DNS geri almanın kullanıcı ayarını ve Windows DoH kayıtlarını koruması (D11, D12 ile aynı kodda; birlikte düşünülmeli).
7. **U13**, **D14**, **M15** — küçük, ayrı ayrı.
8. **M1**, **M2** — saha doğrulaması sonrası varsayılanı açmak (proje sahibinin denemesi gerekir).
9. **D1 + D8** — Windows 10 için yerel DoH (büyük iş).
10. Kalan orta (M5, M6, M7, D4, U3, K2, K3), ardından düşükler.

M3, M12, M14, U5, U9, U11, D10 ve M11 v1.4.3 `gelistirme` dalında; proje sahibinin Windows'ta denemesi ve birleştirmesi bekleniyor. **K7** ve **K8** `release.yml` değişikliği gerektirdiği için proje sahibinin işi (günlük ajan iş akışlarına dokunmuyor). M10 (Discord için yol) araştırma işi; günlük ajanın tek başına bitirebileceği bir madde değil.

## Değişiklik günlüğü

| Tarih | Değişiklik |
|---|---|
| 2026-12-02 | İlk sürüm: 28 madde (7 yüksek, 12 orta, 9 düşük). |
| 2026-12-04 | Proje sahibiyle etkileşimli oturumda, doğrudan `main`'e (`2cbfedc`, sürüm v1.1.0): **M4 kapandı**; M3, U4, K4 kısmen (satırlardaki notlar). Sebep: Vodafone'da Discord uygulamasının açılmaması. Vodafone hattında henüz doğrulanmadı. `gelistirme` dalı için not: K1 testlerinde `tests/EngineOptionsTests.cs` Vodafone sabit bölmesini `1,3` bekliyor, yeni varsayılan `2`; `BuildFakeClientHello`'nun eski 5 parametreli imzası korundu. U1/U2 `main`'e birleşti ama burada hâlâ Açık görünüyor; haftalık analiz kapatacak. |
| 2026-12-04 | Aynı oturum, `main`, sürüm v1.2.0: v1.1.0'daki Vodafone varsayımı sahada tutmadı (Vodafone hattında servis çalışırken 5 adresin 5'i RST). **U4 kapandı** (otomatik strateji taraması). M4'e ek yöntemler: `md5`, `noack` sahte paketleri, `snimid` bölme, `split_mode` ayarı; sahte SNI artık `aaaa…` yerine geçerli görünümlü bir ad (`www.….com`). `gelistirme` dalı için not: K1 testleri sahte SNI'nin `a` ile dolduğunu varsayıyorsa güncellenmeli. Vodafone'da çalışan yöntem hâlâ bilinmiyor; tarama sonucu bekleniyor. |
| 2026-12-06 | Proje sahibiyle etkileşimli oturum, `gelistirme` dalı (sürüm 1.3.0, henüz `main`'e birleşmedi): yurt ağında programın interneti kesmesi üzerine **D7, D8, U8, M10 eklendi**; D2, D3, D7, U8 "çözüm gelistirme dalında", D1/D5/U6 kısmen. Yurt ağında canlı ölçüm (Tanı): DNS temiz, UDP açık, Discord/Roblox TLS SNI'ye göre RST, FortiGate SSL denetimi imzası → engel türü SNI; yerel DNS (C) bu yüzden ertelendi. Yeni testler: 120 toplam (`test.ps1`); tam dal incelemesi sonrası düzeltmelerle 137. |
| 2026-12-07 | Proje sahibiyle etkileşimli oturum, `gelistirme` dalı (sürüm 1.4.0, henüz `main`'e birleşmedi): saha raporu engelin **proxy tipi FortiGate** (SNI RST) olduğunu gösterdi; paket yöntemleri 20/20 başarısız. **M11 eklendi** — Roblox yerel TLS relay (sahte SNI + Host başlığı; sahada `www.roblox.com` 200 OK). Beş modül (SniTools, CertAuthority, TlsRelay, HostsFile, bağlama) TDD ile; yönlendirme için WinDivert yerine hosts (güvenlik kararı, bkz. tasarım dokümanı); `roblox_relay=1`, varsayılan kapalı; `Servisi kaldır` kök CA + hosts'u temizler. 162/162 test. Web sitesi muhtemelen açılır; oyun istemcisi sertifika sabitlemesi sahada test edilecek (kullanıcı onayladı). |
| 2026-12-04 | Aynı oturum, `main`, sürüm v1.2.1: Vodafone makinesinde tarama ilk motor açılışında `WinDivertOpen` = `0x8032000A` (FWP_E_IN_USE) ile durdu; motor kapalıyken iki adres de RST (SNI engeli kesin). Kök neden bulunamadı (WinDivert kaynağında bu kodu açılış yolunda döndüren yer yok). Sağlamlaştırma: tarama artık WinDivert'i bir kez açıp stratejiyi canlı değiştiriyor (`DpiEngine.SetOptions`); açılışta geçici hatalarda yeniden deneme + `sc stop WinDivert` ile sıfırlama (`OpenWithRecovery`); hata mesajına sürücü durumu ekleniyor; çalışan GoodbyeDPI/zapret için uyarı. |
| 2026-12-07 | **Haftalık analiz** (`main` `abe1ce9`, PR #2 ile 1.3.0–1.4.2 birleşmiş): **Kapandı:** U1 (`0af495e`), U2 (`1a44653`), K1 (`1bbbe28`), D2, D3, D7 (`f991011`/`93c6788`), U8 (`1466f59`), K4. **Yeni (10):** M12 🔴 relay sertifika adı doğrulanmıyor, U9 🔴 ProgramData klasörü korumasız (kök CA / DNS yedeği), U11 🟠 kök CA relay kapatılınca kalıyor, D9 🟠 elle yazılan genel DNS kayboluyor, D10 🟠 `dns-doh.ps1` kapıyı atlıyor, K7 🟠 release notu Roblox adımları, M13 ⚪ ipv6+relay filtresi, M14 ⚪ relay kaynak sınırı, D11 ⚪ Windows DoH kayıtları siliniyor, U10 ⚪ Tanı relay'i sinkhole sanıyor. **Öncelik:** M1, M2 🔴→🟠 (çözüm `main`'de ayar arkasında). **Durum:** M3 "çözüm gelistirme dalında" (`fe18179`); M11 temel çözüm `main`'de, v1.4.3 `gelistirme`'de. Açık: 31 → 33. |
| 2026-12-14 | **Haftalık analiz** (`main` `8c8f230`, bu hafta `main`'de kod değişmedi; `gelistirme` `5bfe62f`): **Kapanan yok.** **Durum → çözüm gelistirme dalında:** M12 (`7a5f802`), U9 (`eaf83b5`), U11 (`4c60ea3`…`4c99b05`), D10 (`e6c42de`), U5 (`c66e33a`), M14 (`5bfe62f`); hepsi incelemede birleştirilebilir. K7 proje sahibine devredildi (iş akışı dosyası). **Yeni (7):** D12 🟠 netsh sonucu denetlenmiyor, D13 🟠 açılışta ağ yokken DoH geri alınıyor, D14 ⚪ DNS kilidi servis-GUI arasında açılamıyor, M15 ⚪ bölmede FIN her parçada, U12 ⚪ kök kurulamazsa hosts yine yazılıyor, U13 ⚪ tarama sırasında Tanı açık, K8 ⚪ elle release dal adında etiket. Açık: 33 → 40. |

## Güncelleme kuralları

İki otomatik görev bu dosyayla çalışır:

- **Günlük ajan (her gün 09:00):** Bu listeden her gün bir açık maddeyi seçer ve çözümünü `gelistirme` dalına kod olarak yazar. `main` dalına ve bu dosyaya dokunmaz; ne yaptığını `gelistirme` dalındaki [GELISTIRME-GUNLUGU.md](GELISTIRME-GUNLUGU.md) dosyasına kaydeder. Kod, proje sahibi Windows'ta deneyip `gelistirme` dalını `main`'e birleştirince yürürlüğe girer.
- **Haftalık analiz (pazartesi 10:00):** `main`'deki kodu derinlemesine inceler, eksikleri bu dosyaya bildirir, `main`'e birleşmiş çözümleri **Kapandı** yapar, `gelistirme` dalındaki kodu gözden geçirir ve raporu [HAFTALIK-ANALIZ.md](HAFTALIK-ANALIZ.md) dosyasına yazar.

Bu dosya için kurallar:

- Giderilen madde silinmez; durumu **Kapandı (tarih, commit)** yapılır ve şemadaki düğümü `:::kapandi` sınıfına alınır. Çözümü `gelistirme` dalında bekleyen madde **Açık (çözüm gelistirme dalında)** olarak işaretlenir.
- Yeni eksik ilgili gruba sıradaki kimlikle eklenir (M10, D7 …). Kimlikler asla yeniden kullanılmaz.
- Özet tablosu, şemadaki kök düğüm sayısı, "Son güncelleme" satırı ve değişiklik günlüğü birbiriyle tutarlı tutulur.
