// NewWRLDPI - Yerel kök sertifika yetkilisi (Roblox relay icin)
//
// Relay, istemciye (tarayici/oyun) Roblox adlari icin sertifika sunar; bunlar yerel
// bir kök CA ile imzalanir. Kök CA yalnizca BU makinede uretilir, ozel anahtari
// %ProgramData%\NewWRLDPI\ca\ altinda (yalnizca yoneticiler yazabilir) saklanir ve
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
                string pd = null;
                try { pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData); } catch { }
                if (string.IsNullOrEmpty(pd)) pd = Environment.GetEnvironmentVariable("ProgramData");
                if (string.IsNullOrEmpty(pd)) pd = AppConfig.AppContextDir();
                return Path.Combine(Path.Combine(pd, "NewWRLDPI"), "ca");
            }
        }

        public static string RootPfxPath { get { return Path.Combine(CaDir, "root.pfx"); } }

        // Kök CA'yi yukle (yoksa uret+kaydet) ve Windows guvenilen kok deposuna kur.
        public X509Certificate2 EnsureRoot()
        {
            lock (_gate)
            {
                if (_root != null) return _root;
                if (File.Exists(RootPfxPath))
                {
                    try { _root = new X509Certificate2(File.ReadAllBytes(RootPfxPath), (string)null, X509KeyStorageFlags.Exportable | X509KeyStorageFlags.MachineKeySet); }
                    catch { _root = null; }
                }
                if (_root == null)
                {
                    _root = MakeRoot();
                    try
                    {
                        if (!Directory.Exists(CaDir)) Directory.CreateDirectory(CaDir);
                        File.WriteAllBytes(RootPfxPath, _root.Export(X509ContentType.Pfx));
                    }
                    catch { }
                }
                // Yonetici degilsek (ya da depo erisilemezse) kurulum basarisiz olabilir;
                // relay yine de calisir (uretimde servis/yonetici kurar).
                try { InstallRoot(_root); } catch { }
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
                _leaves[host] = c;
                return c;
            }
        }

        public static void InstallRoot(X509Certificate2 root)
        {
            var store = new X509Store(StoreName.Root, StoreLocation.LocalMachine);
            try
            {
                store.Open(OpenFlags.ReadWrite);
                bool found = false;
                foreach (var c in store.Certificates)
                    if (c.Thumbprint == root.Thumbprint) found = true;
                if (!found)
                {
                    // Depoya yalnizca ortak anahtar (ozel anahtar dosyada kalir).
                    store.Add(new X509Certificate2(root.Export(X509ContentType.Cert)));
                }
            }
            finally { store.Close(); }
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
            try { if (File.Exists(RootPfxPath)) File.Delete(RootPfxPath); } catch { }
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
