# NewWRLDPI — Haftalık Analiz

Haftalık eksiklik bildirimi görevinin raporu. En yeni hafta en üstte; yalnızca son 8 hafta tutulur.
Madde ayrıntıları için [EKSIKLER.md](EKSIKLER.md).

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
