# Roblox yerel TLS relay — tasarım (Aşama 2, M11)

## Amaç ve neden

Kullanıcı üniversite yurdunda; ağ bir FortiGate ile **proxy tipi** denetim yapıyor:
TCP akışını kendisi sonlandırıp ClientHello'daki SNI'ye bakıyor ve engellenen alan adlarına
(`*.roblox.com`, Discord) TLS el sıkışmasında RST atıyor. Aşama 1 (v1.3.0) bunu ölçtü;
"Otomatik bul" 20/20 başarısız oldu — paket düzeyi bölme/sahte paket bu kutuya karşı çalışmıyor
(proxy sahte paketleri de yutuyor). WARP bağlanmıyor (tünel kapalı). Firefox + ECH `discord.com`'u
açıyor (Cloudflare ECH destekliyor) ama Roblox ECH desteklemiyor, bu yüzden tarayıcıda da açılmıyor.

**Hedef:** Roblox'a servis olarak kurulabilen bir programla erişim.

> **Uygulama kararı (2026-12-07, tasarımdan sapma — yönlendirme yöntemi):**
> Yönlendirme için WinDivert yerine **hosts dosyası** kullanıldı (Roblox adları →
> `127.0.0.1`; relay `127.0.0.1:443` dinler). Gerekçe **güvenlik**: WinDivert ile paket
> yeniden yönlendirme yanlış giderse tüm ağ kesilebilir ve relay'in kendi çıkış
> bağlantısıyla döngü oluşur; hosts yöntemi hata durumunda **yalnızca Roblox adlarını**
> etkiler (relay ölü ise `127.0.0.1:443`'te dinleyen olmaz → yalnızca Roblox açılmaz,
> internet değil). Bedeli: joker yok, adlar `HostsFile.DefaultHosts`'ta açıkça listelenir
> (eksik çıkan ad sonradan eklenir). Döngüyü önlemek için `TlsRelay.ResolveClean` gerçek
> IP'yi hosts'u **atlayarak** çözer (DoH `cloudflare-dns.com`, olmazsa `1.1.1.1` düz UDP).
> Aşağıdaki §"Parçalar"da `RobloxRedirect.cs` (WinDivert) yerine `HostsFile.cs` +
> `RobloxRelayHost.cs` geçerlidir. Fail-safe (hosts yazılamazsa relay durur, hosts'a
> dokunulmaz) yönetici olmadan doğrulandı. **Durum: v1.4.0 `gelistirme` dalında, 162/162
> test; saha doğrulaması bekleniyor.**

## Saha kanıtı (2026-12-07, yurt ağından ölçüldü)

- Roblox IP'lerine (`128.116.0.0/16`) **gerçek SNI** ile → FortiGate RST (tüm IP'ler).
- **Sahte SNI** (aynı uzunlukta, engellenmeyen ad) ile → FortiGate **geçiriyor**; sunucu bağlantıyı
  kabul ediyor ve geçerli, herkesçe güvenilen bir Roblox sertifikası veriyor (Sectigo zinciri;
  FortiGate MITM değil, yalnızca SNI'ye göre RST).
- Sahte SNI + `Host: www.roblox.com` + tarayıcı başlıkları → **HTTP 200 OK, text/html**, gerçek
  Roblox çerezleri (`rbx-ip2`, `RBXEventTrackerV2`, `domain=roblox.com`, sunucu `public-gateway`).
  Beş `128.116.x` IP'sinde tutarlı. Yani sunucu içeriği **Host başlığına** göre veriyor; SNI yalnızca
  FortiGate'in engel kararı için önemli.
- Spike (yerel C# relay: TLS sonlandır + sahte SNI ile dışarı + bayt aktar) yurt ağında
  `https://www.roblox.com`'u 200 OK getirdi.
- `.NET Framework 4.8` kutu içi `csc` **CertificateRequest** ve `CreateSelfSigned` destekliyor
  (denendi) → kök CA + yaprak sertifika üretimi harici bağımlılık olmadan yapılabilir.

## Yaklaşım (seçilen) ve alternatifler

**Seçilen: yerel TLS-sonlandıran saydam relay + yerel kök CA.**
- WinDivert (zaten var) `128.116.0.0/16`'ya giden TCP 443'ü yerel relay'e yönlendirir.
- Relay, istemcinin (tarayıcı/oyun) gönderdiği **gerçek SNI**'yi okur; o ad için yerel kökle
  imzalı bir yaprak sertifika sunar (localhost'ta, FortiGate yolda değil → sorun yok).
- Relay gerçek Roblox IP'sine **sahte SNI** ile bağlanır (FortiGate geçer), sunucunun sertifika
  zincirinin herkesçe güvenilen gerçek bir CA'dan geldiğini doğrular (FortiGate/Fortinet değil).
- Çözülen HTTP baytları iki yönde olduğu gibi aktarılır; istemcinin gönderdiği `Host` başlığı
  değişmeden gider → sunucu doğru içeriği verir.

**Neden kök CA gerekli:** Sahte SNI'de sunucu varsayılan sertifikasını (ör. `api.roblox.com`)
döndürür; bu, istemcinin beklediği `www.roblox.com` ile örtüşmez. Saydam bayt yönlendirme bu yüzden
sertifika doğrulamasını kırar. Relay'in istemciye kendi güvenilir sertifikasını sunması gerekir →
makinede yerel kök CA. Kullanıcı 2026-12-07'de bunu açıkça onayladı.

**Elenen alternatifler:**
- Paket düzeyi bölme/sahte paket (Aşama 1 motoru): proxy tipi FortiGate'e karşı 20/20 başarısız.
- ECH: Roblox CDN'i ECH desteklemiyor (Firefox'ta roblox.com açılmadı).
- Tünel/WARP: WARP yurtta bağlanmıyor; ücretli sunucu kullanıcı istemiyor.
- Saydam SNI değiştirme (TLS sonlandırmadan): sertifika istemcide doğrulanamaz.
- DNS ile `127.0.0.1`'e yönlendirme (hosts): joker yok, Roblox'un onlarca alt alanı elle listelenir,
  kırılgan. WinDivert IP aralığı daha sağlam ve motorda zaten var.

## Hedef kapsam (dürüst sınırlar)

- **Roblox web sitesi (tarayıcı):** çalışması bekleniyor (HTTP katmanı kanıtlandı).
- **Roblox Player kurulumu:** `rbxcdn.com` (Akamai) FortiGate'te engelli değil; `setup.roblox.com`
  sahte SNI ile geçiyor → indirme/kurulum çalışmalı.
- **Roblox Player oyun istemcisi (asıl oyun):** BELİRSİZ. Player kendi TLS'ini kurar ve
  sertifika sabitleme (pinning) yapıyorsa yerel kökü reddeder → relay işe yaramaz. Ayrıca oyun
  sunucuları farklı port/protokol kullanabilir. Yalnızca Player kurulduktan sonra sahada test
  edilerek anlaşılır. Site + kurulum ilk teslim; Player oynanışı ardından gelen test.

## Parçalar (her biri derlenir ve test edilir)

Yeni dosyalar (saf olanlar `test.ps1 $underTest` + `TestRunner.Register`):
- `src/CertAuthority.cs` — kök CA üret/yükle (`%ProgramData%\NewWRLDPI\ca\`), LocalMachine Root
  deposuna kur/kaldır, ad başına yaprak sertifika üret + önbelleğe al. `CertificateRequest`.
  Saf olmayan (depo/dosya) kısım ince; ad→yaprak eşleme ve SAN kurulumu test edilebilir.
- `src/SniTools.cs` — saf: `FakeSni(host)` (aynı uzunlukta, ikinci-son etiketi değiştir),
  `ParseClientHelloSni(byte[])` (TLS kaydından SNI uzantısını oku; sınır denetimli, bozuk → null),
  `IsRobloxIp(IPAddress)` (`128.116.0.0/16` ve yapılandırmayla genişletilebilir aralıklar).
- `src/TlsRelay.cs` — `127.0.0.1:<port>` dinler; her bağlantıda: istemci TLS'ini (SNI'ye göre
  yaprak sertifikayla) sonlandır, hedef IP'ye sahte SNI ile bağlan, sunucu zincirini doğrula
  (gerçek public CA; Fortinet ise reddet+logla), iki yönde bayt aktar. Zaman aşımları açık.
  ALPN yoksa http/1.1'e zorla (modern site 1.1'de çalışır).
- `src/RobloxRedirect.cs` — WinDivert filtresi `outbound and tcp and tcp.DstPort==443 and ip.DstAddr
  in 128.116.0.0/16`; bağlantıyı relay'e yönlendir, relay hedef IP'yi öğrensin (orijinal hedefi
  bağlantı eşlemesinde tut). Motorla aynı WinDivert örneğini paylaşmamalı (ayrı öncelik/katman).

Değişen:
- `AppConfig`: `roblox_relay=0|1` (varsayılan 0; kullanıcı açar), `roblox_ranges=128.116.0.0/16`.
- `MainForm`: "Roblox erişimi (deneysel)" onay kutusu + durum; ilk açılışta kök CA uyarısı.
- `ServiceMode` / `Program --background`: relay'i motorla birlikte başlat/durdur; `OnStop`/cleanup'ta
  kök CA deposunda KALIR (kaldırma yalnızca "Servisi kaldır" / `--uninstall-service`).
- `ServiceControl.Uninstall`: kök CA'yı depodan sil, `ca\` klasörünü temizle.
- `NetDiag`: rapora `roblox.relay` durumu ve kök CA kurulu mu satırı.

## Güvenlik / dikkat

- **Yerel kök CA MITM'dir.** Özel anahtar yalnızca bu makinede, `%ProgramData%\NewWRLDPI\ca\`
  (yalnızca yöneticiler yazabilir) altında; dışarı asla gönderilmez. "Servisi kaldır" kökü depodan
  siler. README'de açıkça anlatılacak.
- Relay yalnızca `roblox_ranges` IP'lerine giden trafiği sonlandırır; başka hiçbir siteye
  dokunmaz (banka, e-posta vb. relay'den geçmez).
- Sunucu sertifikası doğrulaması ASLA gevşetilmez: zincir geçerli ve veren Fortinet/özel değilse
  kabul; aksi halde bağlantı reddedilir ve loglanır (kök CA'mız yalnızca İSTEMCİ tarafına sunulur,
  sunucu tarafını doğrularız).
- Port 443 yerel çakışması: relay 127.0.0.1'de rastgele yüksek portta dinler; WinDivert yönlendirir,
  kullanıcı makinesinde 443 bind edilmez.
- Oyun istemcisi pinning yaparsa relay sessizce kırılabilir; log + README notu.

## Test / doğrulama

- Saf birim testleri: `SniTools` (FakeSni uzunluk korunur; ClientHello SNI ayrıştırma vektörleri;
  IsRobloxIp sınırlar), `CertAuthority` ad→yaprak/SAN.
- Canlı (yurt, geliştirici): relay üzerinden `https://www.roblox.com` 200 OK (spike kanıtladı);
  tam yapıda tarayıcıdan site + Player indirme.
- Kullanıcı (yurt, CI artifact): site açılıyor mu, Player kuruluyor/çalışıyor mu; `tani-raporu.txt`.

## Sürüm / dal

`gelistirme` dalı, EKSIKLER'e **M11** (Roblox relay). Sürüm `1.4.0`. Önce v1.3.0 DNS/Tanı işi
`main`'e + `v1.3.0` etiketi (sahada doğrulandı: DNS kapısı çalıştı), sonra M11 ayrı geliştirilir.
