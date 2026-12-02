# NewWRLDPI — Geliştirme Günlüğü

Günlük ajanın `gelistirme` dalında [EKSIKLER.md](EKSIKLER.md) maddeleri için yaptığı işler.
En yeni kayıt en üsttedir.

| Madde | Durum | Tarih | Commit |
|---|---|---|---|
| U1 | Çözüldü | 2026-12-02 | U1: tek ornek kilidi ekle |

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
