// NewWRLDPI - Yerel kök sertifika yetkilisi (Roblox relay icin)
//
// Relay, istemciye (tarayici/oyun) Roblox adlari icin sertifika sunar; bunlar yerel
// bir kök CA ile imzalanir. Kök CA yalnizca BU makinede uretilir, ozel anahtari
// %ProgramData%\NewWRLDPI\ca\ altinda (yalnizca yoneticiler; bkz. ProtectedStore) saklanir ve
// Windows LocalMachine "Guvenilen Kok" deposuna kurulur. "Servisi kaldir" ve relay kapali
// baslatma (RobloxRelayHost.RecoverIfBroken) kaldirir. Kök ad kisitlamalidir (yalnizca roblox.com).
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
            // U11: ad kisitlamasi (kritik). Anahtar sizsa bile kök yalnizca *.roblox.com icin
            // gecerli sertifika imzalayabilir; IP adresli sertifikalar tamamen dislanir.
            req.CertificateExtensions.Add(new X509Extension(new Oid(NameConstraintsOid), BuildNameConstraints(PermittedDnsNames), true));
            return req.CreateSelfSigned(DateTimeOffset.Now.AddDays(-1), DateTimeOffset.Now.AddYears(5));
        }

        // ---- U11: X.509 Name Constraints (RFC 5280 4.2.1.10) ----

        public const string NameConstraintsOid = "2.5.29.30";

        // Relay'in yaprak urettigi tum adlar (HostsFile.DefaultHosts) bu alt agacin altinda.
        // "roblox.com" kisitlamasi roblox.com'un kendisini ve tum alt adlarini kapsar.
        public static readonly string[] PermittedDnsNames = new string[] { "roblox.com" };

        // NameConstraints ::= SEQUENCE {
        //   permittedSubtrees [0] SEQUENCE OF GeneralSubtree   -- her ad icin dNSName [2]
        //   excludedSubtrees  [1] SEQUENCE OF GeneralSubtree } -- iPAddress [7] 0.0.0.0/0 ve ::/0
        // GeneralSubtree ::= SEQUENCE { base GeneralName }  (minimum varsayilan 0, maximum yok)
        // Saf DER kodlayici (.NET Framework'te hazir bir kurucu yok).
        public static byte[] BuildNameConstraints(string[] dnsNames)
        {
            if (dnsNames == null || dnsNames.Length == 0)
                throw new ArgumentException("en az bir DNS adi gerekli");
            var permitted = new List<byte>();
            foreach (string n in dnsNames)
            {
                if (string.IsNullOrEmpty(n)) throw new ArgumentException("bos DNS adi");
                foreach (char ch in n)
                    if (ch < 0x21 || ch > 0x7E) throw new ArgumentException("DNS adi ASCII olmali: " + n);
                byte[] ascii = System.Text.Encoding.ASCII.GetBytes(n.ToLowerInvariant());
                permitted.AddRange(DerTlv(0x30, DerTlv(0x82, ascii)));
            }
            var excluded = new List<byte>();
            excluded.AddRange(DerTlv(0x30, DerTlv(0x87, new byte[8])));   // 0.0.0.0 / 0.0.0.0
            excluded.AddRange(DerTlv(0x30, DerTlv(0x87, new byte[32])));  // :: / ::
            var body = new List<byte>();
            body.AddRange(DerTlv(0xA0, permitted.ToArray()));
            body.AddRange(DerTlv(0xA1, excluded.ToArray()));
            return DerTlv(0x30, body.ToArray());
        }

        // Tek DER oge: etiket + uzunluk (kisa ya da 1-2 baytlik uzun bicim) + icerik.
        internal static byte[] DerTlv(byte tag, byte[] content)
        {
            int len = content == null ? 0 : content.Length;
            if (len > 0xFFFF) throw new ArgumentException("DER icerigi cok uzun");
            int hdr = len < 0x80 ? 2 : (len <= 0xFF ? 3 : 4);
            byte[] r = new byte[hdr + len];
            r[0] = tag;
            if (len < 0x80) r[1] = (byte)len;
            else if (len <= 0xFF) { r[1] = 0x81; r[2] = (byte)len; }
            else { r[1] = 0x82; r[2] = (byte)(len >> 8); r[3] = (byte)(len & 0xFF); }
            if (len > 0) Buffer.BlockCopy(content, 0, r, hdr, len);
            return r;
        }

        // Kök beklenen (bu surumun urettigi) ad kisitlamasini tasiyor mu? Tasimiyorsa
        // (U11 oncesi uretilmis kisitlamasiz kök) EnsureRoot onu atip yenisini uretir.
        public static bool HasExpectedNameConstraints(X509Certificate2 c)
        {
            if (c == null) return false;
            byte[] want = BuildNameConstraints(PermittedDnsNames);
            foreach (X509Extension ext in c.Extensions)
            {
                if (ext.Oid == null || ext.Oid.Value != NameConstraintsOid) continue;
                if (!ext.Critical) return false;
                byte[] raw = ext.RawData;
                if (raw == null || raw.Length != want.Length) return false;
                for (int i = 0; i < raw.Length; i++)
                    if (raw[i] != want[i]) return false;
                return true;
            }
            return false;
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
                    // U11: ad kisitlamasiz eski kök bir kez yenilenir (anahtari ve dosyasi silinir;
                    // asagidaki InstallRoot ayni adli eski kökü guvenilen koklerden kaldirir).
                    if (_root != null && !HasExpectedNameConstraints(_root))
                    {
                        Warn("Güvenlik: eski kök sertifika ad kısıtlamasız; yalnızca roblox.com için geçerli yeni kök üretiliyor.");
                        DeleteKey(_root);
                        _root = null;
                        try { File.Delete(RootPfxPath); } catch { }
                    }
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
                // U12: kurulum basarisiz olabilir (yonetici degil, antivirus/grup ilkesi kok
                // deposunu kilitliyor). Kurulumdan sonra kök parmak iziyle depoda aranir; yoksa
                // istisna atilir ki RobloxRelayHost hosts'u yazmasin (aksi halde tarayici ve Roblox
                // guvenilmeyen yaprak sertifika gorur, Roblox ozellik acilmadan oncekinden kotu olur).
                string installError = null;
                try
                {
                    int stale = InstallRoot(_root);
                    if (stale > 0)
                        Warn("Güvenlik: güvenilen köklerde aynı adlı başka " + stale + " eski/yabancı NewWRLDPI kökü vardı; kaldırıldı.");
                }
                catch (Exception ex) { installError = ex.Message; }
                if (!IsRootInstalled(_root.Thumbprint))
                {
                    // Bir sonraki cagri (ör. yeniden Baslat) kurulumu yeniden denesin; pfx diskte kalir.
                    _root = null;
                    throw new InvalidOperationException("kök sertifika Windows güvenilen kök deposuna kurulamadı" +
                        (installError != null ? " (" + installError + ")" : "") +
                        "; yönetici hakkı gerekir, antivirüs ya da grup ilkesi depoyu kilitliyor olabilir");
                }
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

        // M14: onbellekteki yaprak sertifika ust siniri (her biri diske yazilan bir anahtar).
        // Relay yalnizca HostsFile.DefaultHosts adlarina hizmet ettigi icin normalde asilmaz.
        public const int MaxLeaves = 64;

        public static bool CanAddLeaf(int cachedCount)
        {
            return cachedCount < MaxLeaves;
        }

        // Onbellek anahtari ve sertifika adi: bosluk ve sondaki nokta atilir, kucuk harfe cevrilir.
        // Boylece "WwW.roblox.com" / "www.roblox.com." gibi varyantlar MaxLeaves sinirini
        // dolduramaz (HAFTALIK-ANALIZ 2026-12-14, M14 takibi).
        public static string LeafKey(string host)
        {
            if (host == null) return "unknown.invalid";
            string h = host.Trim();
            while (h.EndsWith(".", StringComparison.Ordinal)) h = h.Substring(0, h.Length - 1);
            h = h.ToLowerInvariant();
            return h.Length == 0 ? "unknown.invalid" : h;
        }

        // Sinir dolmussa ve ad onbellekte yoksa null dondurur (cagiran baglantiyi kapatir).
        public X509Certificate2 GetLeaf(string host)
        {
            host = LeafKey(host);
            lock (_gate)
            {
                X509Certificate2 c;
                if (_leaves.TryGetValue(host, out c)) return c;
                if (!CanAddLeaf(_leaves.Count)) return null;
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

        // U12: parmak izi listede var mi (saf; buyuk/kucuk harf ve bosluk farki yok sayilir).
        public static bool ContainsThumbprint(IEnumerable<string> thumbprints, string thumbprint)
        {
            string want = NormalizeThumbprint(thumbprint);
            if (want.Length == 0 || thumbprints == null) return false;
            foreach (var t in thumbprints)
                if (string.Equals(NormalizeThumbprint(t), want, StringComparison.Ordinal)) return true;
            return false;
        }

        private static string NormalizeThumbprint(string t)
        {
            if (t == null) return "";
            var sb = new System.Text.StringBuilder(t.Length);
            foreach (char ch in t)
                if (!char.IsWhiteSpace(ch)) sb.Append(char.ToUpperInvariant(ch));
            return sb.ToString();
        }

        // U12: bu parmak izli kök LocalMachine guvenilen koklerde mi? Depo okunamazsa false.
        public static bool IsRootInstalled(string thumbprint)
        {
            var thumbs = new List<string>();
            try
            {
                var store = new X509Store(StoreName.Root, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadOnly);
                try
                {
                    foreach (var c in store.Certificates) thumbs.Add(c.Thumbprint);
                }
                finally { store.Close(); }
            }
            catch { return false; }
            return ContainsThumbprint(thumbs, thumbprint);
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
