// NewWRLDPI - Yerel kök sertifika yetkilisi (Roblox relay icin)
//
// Relay, istemciye (tarayici/oyun) Roblox adlari icin sertifika sunar; bunlar yerel
// bir kök CA ile imzalanir. Kök CA yalnizca BU makinede uretilir, ozel anahtari
// %ProgramData%\NewWRLDPI\ca\ altinda (yalnizca yoneticiler; bkz. ProtectedStore) saklanir ve
// Windows LocalMachine "Guvenilen Kok" deposuna kurulur. "Servisi kaldir" kaldirir.
//
// MakeRoot/MakeLeaf saftir (test edilir); depolama/depo islemleri incedir.
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace NewWRLDPI
{
    internal sealed class CertAuthority
    {
        public const string RootSubject = "CN=NewWRLDPI Local Root, O=NewWRLDPI";
        private static readonly Random Rng = new Random();

        private X509Certificate2 _root;
        private readonly Dictionary<string, X509Certificate2> _leaves =
            new Dictionary<string, X509Certificate2>(StringComparer.OrdinalIgnoreCase);
        private readonly object _gate = new object();

        // ---- saf uretim (test edilir) ----

        public static X509Certificate2 MakeRoot()
        {
            var key = RSA.Create(2048);
            var req = new CertificateRequest(RootSubject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            req.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
            req.CertificateExtensions.Add(new X509KeyUsageExtension(
                X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign | X509KeyUsageFlags.DigitalSignature, true));
            req.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(req.PublicKey, false));
            return req.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddYears(5));
        }

        public static X509Certificate2 MakeLeaf(X509Certificate2 root, string host)
        {
            var key = RSA.Create(2048);
            var req = new CertificateRequest("CN=" + host, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
            req.CertificateExtensions.Add(new X509KeyUsageExtension(
                X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, false));
            req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
                new OidCollection { new Oid("1.3.6.1.5.5.7.3.1") }, false)); // serverAuth
            var san = new SubjectAlternativeNameBuilder();
            san.AddDnsName(host);
            req.CertificateExtensions.Add(san.Build());
            byte[] serial = new byte[8];
            lock (Rng) Rng.NextBytes(serial);
            serial[0] &= 0x7F;
            var notBefore = DateTimeOffset.Now.AddDays(-1);
            var notAfter = DateTimeOffset.Now.AddYears(1);
            if (notAfter > root.NotAfter) notAfter = new DateTimeOffset(root.NotAfter).AddDays(-1);
            using (var signed = req.Create(root, notBefore, notAfter, serial))
                return signed.CopyWithPrivateKey(key);
        }

        // ---- depolama + Windows deposu (ince; canli test) ----

        public static string CaDir
        {
            get
            {
                return Path.Combine(ProtectedStore.DataDir, "ca");
            }
        }

        public static string RootPfxPath { get { return Path.Combine(CaDir, "root.pfx"); } }

        // Genel (public) kök sertifika, okunabilir bir yere: Firefox/Zen Windows deposunu
        // kullanmaz; kullanici bu .crt'yi tarayicisina elle aktarabilsin (ozel anahtar DEGIL).
        public static string RootCerPath
        {
            get
            {
                string parent = Path.GetDirectoryName(CaDir); // %ProgramData%\NewWRLDPI
                return Path.Combine(parent, "NewWRLDPI-root.crt");
            }
        }

        // Uyari satirlari (guvenilmeyen dosya, eski kök kaldirildi); RobloxRelayHost baglar.
        public Action<string> Log;

        private void Warn(string msg)
        {
            var l = Log;
            if (l != null) { try { l(msg); } catch { } }
        }

        // Kök CA'yi yukle (yoksa uret+kaydet) ve Windows guvenilen kok deposuna kur.
        // U9: %ProgramData%\NewWRLDPI korumali DACL ile hazirlanir; root.pfx yalnizca sahibi
        // Administrators/SYSTEM ise ve yonetici olmayan hesaba yazma izni yoksa okunur. Aksi
        // halde (yonetici olmayan biri onceden kendi CA'sini birakmis olabilir) silinir ve yeni
        // kök uretilir. Klasor korunamazsa kök hic yuklenmez/kurulmaz (IOException).
        public X509Certificate2 EnsureRoot()
        {
            lock (_gate)
            {
                if (_root != null) return _root;
                string reason;
                if (!ProtectedStore.PrepareDir(ProtectedStore.DataDir, true, out reason))
                    throw new IOException("korumalı veri klasörü hazırlanamadı (" + ProtectedStore.DataDir + "): " + reason);
                // ca\ yalnizca Yoneticiler + SYSTEM (Users okuyamaz): ozel anahtar burada.
                if (!ProtectedStore.PrepareDir(CaDir, false, out reason))
                    throw new IOException("kök sertifika klasörü korunamadı (" + CaDir + "): " + reason);

                // Guvenilmeyen dosya silinemese bile ASLA yuklenmez.
                bool untrusted = ProtectedStore.DiscardIfUntrusted(RootPfxPath, "önceden bırakılmış kök sertifika anahtarı", Warn);
                if (!untrusted && File.Exists(RootPfxPath))
                {
                    try { _root = new X509Certificate2(File.ReadAllBytes(RootPfxPath), (string)null, X509KeyStorageFlags.Exportable | X509KeyStorageFlags.MachineKeySet); }
                    catch { _root = null; }
                }
                if (_root == null)
                {
                    _root = MakeRoot();
                    try
                    {
                        // Özel anahtar dosyasi yalnizca Yoneticiler + SYSTEM okuyabilsin: kök
                        // LocalMachine güvenilen köke kurulduğu icin, pfx herkesce okunabilir
                        // kalirsa yetkisiz bir yerel kullanici anahtari alip tüm HTTPS'i MITM edebilir.
                        File.WriteAllBytes(RootPfxPath, _root.Export(X509ContentType.Pfx));
                        ProtectedStore.Harden(RootPfxPath, false, false);
                    }
                    catch { }
                }
                // Yonetici degilsek (ya da depo erisilemezse) kurulum basarisiz olabilir;
                // relay yine de calisir (uretimde servis/yonetici kurar).
                try
                {
                    int stale = InstallRoot(_root);
                    if (stale > 0)
                        Warn("Güvenlik: güvenilen köklerde aynı adlı başka " + stale + " eski/yabancı NewWRLDPI kökü vardı; kaldırıldı.");
                }
                catch { }
                // Genel sertifikayi okunabilir .crt olarak yaz (Firefox/Zen elle aktarim).
                // Onceden birakilmis (yazilabilir) bir dosyanin uzerine yazmak izinlerini korur;
                // kullanici sonradan degistirilmis bir .crt'yi tarayicisina aktarmasin diye once silinir.
                try
                {
                    ProtectedStore.DiscardIfUntrusted(RootCerPath, "kök sertifika (.crt) dosyası", Warn);
                    File.WriteAllBytes(RootCerPath, _root.Export(X509ContentType.Cert));
                    ProtectedStore.Harden(RootCerPath, false, true);
                }
                catch { }
                return _root;
            }
        }

        public X509Certificate2 GetLeaf(string host)
        {
            if (string.IsNullOrEmpty(host)) host = "unknown.invalid";
            lock (_gate)
            {
                X509Certificate2 c;
                if (_leaves.TryGetValue(host, out c)) return c;
                var root = EnsureRoot();
                var ephemeral = MakeLeaf(root, host);
                // SslStream (sunucu) ozel anahtara SChannel uzerinden erisir; gecici bellek
                // (CNG ephemeral) anahtari kabul edilmez ("kimlik belgesi yok"). PFX'e aktarip
                // kalici anahtar kabina geri alinca kullanilabilir olur.
                c = new X509Certificate2(ephemeral.Export(X509ContentType.Pfx), (string)null,
                    X509KeyStorageFlags.Exportable | X509KeyStorageFlags.PersistKeySet);
                try { ephemeral.Reset(); } catch { }  // gecici anahtari serbest birak
                _leaves[host] = c;
                return c;
            }
        }

        // Relay durunca cagrilir: her yaprak sertifikanin diske yazilmis (PersistKeySet)
        // ozel anahtar kabini sil ki profilde birikmesinler.
        public void ClearLeaves()
        {
            lock (_gate)
            {
                foreach (var kv in _leaves) DeleteKey(kv.Value);
                _leaves.Clear();
            }
        }

        // Sertifikanin CSP (CAPI) ozel anahtar kabini kalicilik dışı yapip siler.
        // PFX ice aktarimi .NET Framework'te varsayilan CAPI anahtari uretir (RSACryptoServiceProvider);
        // CNG anahtari icin PrivateKey getter'i firlatir -> try/catch ile yutulur.
        private static void DeleteKey(X509Certificate2 c)
        {
            if (c == null) return;
            try
            {
                if (c.HasPrivateKey)
                {
                    var rsa = c.PrivateKey as RSACryptoServiceProvider;
                    if (rsa != null) { rsa.PersistKeyInCsp = false; rsa.Clear(); }
                }
            }
            catch { }
            try { c.Reset(); } catch { }
        }

        // Kökü LocalMachine guvenilen köke kurar. Ayni ada sahip ama farkli parmak izli
        // kökler (eski uretim ya da onceden birakilmis yabanci pfx'ten kurulmus) kaldirilir;
        // kaldirilan sayisi doner.
        public static int InstallRoot(X509Certificate2 root)
        {
            int removed = 0;
            var store = new X509Store(StoreName.Root, StoreLocation.LocalMachine);
            try
            {
                store.Open(OpenFlags.ReadWrite);
                bool found = false;
                var stale = new List<X509Certificate2>();
                foreach (var c in store.Certificates)
                {
                    if (c.Thumbprint == root.Thumbprint) found = true;
                    else if (c.Subject.IndexOf("NewWRLDPI Local Root", StringComparison.OrdinalIgnoreCase) >= 0) stale.Add(c);
                }
                foreach (var c in stale)
                {
                    try { store.Remove(c); removed++; } catch { }
                }
                if (!found)
                {
                    // Depoya yalnizca ortak anahtar (ozel anahtar dosyada kalir).
                    store.Add(new X509Certificate2(root.Export(X509ContentType.Cert)));
                }
            }
            finally { store.Close(); }
            return removed;
        }

        // "Servisi kaldir" cagirir: kökü depodan sil ve dosyalari temizle.
        public static string UninstallRoot()
        {
            int removed = 0;
            try
            {
                var store = new X509Store(StoreName.Root, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadWrite);
                try
                {
                    var toRemove = new List<X509Certificate2>();
                    foreach (var c in store.Certificates)
                        if (c.Subject.IndexOf("NewWRLDPI Local Root", StringComparison.OrdinalIgnoreCase) >= 0) toRemove.Add(c);
                    foreach (var c in toRemove) { store.Remove(c); removed++; }
                }
                finally { store.Close(); }
            }
            catch { }
            // Kökün diskteki (MachineKeySet) ozel anahtar kabini de sil: dosya silinince
            // kalan anahtar kabi artik güvenilmez (store'da kök yok) ama temizlemek dogrusu.
            try
            {
                if (File.Exists(RootPfxPath))
                {
                    var r = new X509Certificate2(File.ReadAllBytes(RootPfxPath), (string)null,
                        X509KeyStorageFlags.Exportable | X509KeyStorageFlags.MachineKeySet);
                    DeleteKey(r);
                }
            }
            catch { }
            try { if (File.Exists(RootPfxPath)) File.Delete(RootPfxPath); } catch { }
            try { if (File.Exists(RootCerPath)) File.Delete(RootCerPath); } catch { }
            try { if (Directory.Exists(CaDir)) Directory.Delete(CaDir, true); } catch { }
            return "Yerel kök sertifika kaldırıldı (" + removed + " kayıt).";
        }

        public static bool IsRootInstalled()
        {
            try
            {
                var store = new X509Store(StoreName.Root, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadOnly);
                try
                {
                    foreach (var c in store.Certificates)
                        if (c.Subject.IndexOf("NewWRLDPI Local Root", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                }
                finally { store.Close(); }
            }
            catch { }
            return false;
        }
    }
}
