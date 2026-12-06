# Yurt ağı desteği — tasarım notu (2026-12-06)

## Niyet
Yurt/kurum ağlarında dış DNS (53 ve bilinen DoH IP'leri) kapalıdır; NewWRLDPI başlarken
sistem DNS'ini 1.1.1.1'e çevirdiği için interneti kendisi keser. Program (1) DNS'i
değiştirmeden önce hedefin erişilebilir olduğunu doğrulasın, (2) yurdun neyi nasıl
engellediğini ölçen bir rapor üretsin, (3) yurdun engelleyemeyeceği bir DNS yolu sunsun.

## Hedefler / hedef olmayanlar
- Hedef: internet asla kesilmez; `tani-raporu.txt`; 127.0.0.1:53 → DoH yerel stub.
- Hedef değil (Aşama 2): UDP/IP engeli aşımı, tünel/VPN, Discord ses/Roblox oyun UDP'si.
- Başarısızlık sayılır: DNS değişikliği sonrası nötr siteler açılmıyorsa.

## Kısıtlar
.NET Framework 4.x kutu içi csc (C# 5), harici bağımlılık yok, testler tests/TestRunner.cs
ile; servis SYSTEM; Türkçe Windows'ta netsh çıktısı ayrıştırılmaz.

## Yaklaşımlar
1. Windows DoH yolunu akıllandır — yurt 1.1.1.1/8.8.8.8'i kesiyorsa işe yaramaz, Win10 yok.
2. **Yerel DNS stub (seçilen)** — 127.0.0.1:53, DoH'u CDN IP'lerine (cloudflare-dns.com@104.16.x
   vb.) sırayla dener; Win10'da da çalışır; sistem DNS'i yalnızca loopback'e işaret eder.
3. WinDivert ile 53'ü yakala — sistem DNS'e dokunmaz ama her modda sürücü ister, karmaşık.

## Kararlar
- Sıra A (kapı+yedek+kurtarma) → B (Tanı) → C (stub); A+B gönderilir, rapor gelir, C tamamlanır.
- `dns_mode=auto|system|doh_windows|local_stub`; `auto` sondaya göre seçer, hiçbiri yoksa dokunmaz.
- Sertifika doğrulaması asla gevşetilmez; yalnızca rapora kaydedilir.
- `stub_fallback=1` varsayılan (NCSI/"internet yok" riskine karşı; sızıntı loglanır).
