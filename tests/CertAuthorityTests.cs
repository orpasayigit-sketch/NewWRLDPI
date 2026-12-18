// NewWRLDPI - CertAuthority testleri (kök CA + yaprak sertifika uretimi; saf, depo/dosya yok)
using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;

namespace NewWRLDPI.Tests
{
    internal static class CertAuthorityTests
    {
        public static void Register()
        {
            TestRunner.Add("CertAuthority.MakeRoot: CA sertifikasi, ozel anahtar, NewWRLDPI adi", MakeRoot);
            TestRunner.Add("CertAuthority.MakeLeaf: ad=CN, kokten imzali, ozel anahtar, zincir dogrular", MakeLeaf);
            TestRunner.Add("CertAuthority.MakeLeaf: SAN hedef adi icerir", LeafSan);
            TestRunner.Add("CertAuthority.MakeLeaf: farkli adlar/seri", LeafDistinct);
            TestRunner.Add("CertAuthority.BuildNameConstraints: roblox.com icin beklenen DER", NameConstraintsDer);
            TestRunner.Add("CertAuthority.BuildNameConstraints: gecersiz ad reddedilir", NameConstraintsInvalid);
            TestRunner.Add("CertAuthority.DerTlv: uzun bicim uzunluk", DerLongLength);
            TestRunner.Add("CertAuthority.MakeRoot: kritik ad kisitlamasi tasir", RootHasNameConstraints);
            TestRunner.Add("CertAuthority: kisitlamali kök roblox disi yapragi dogrulamaz", ChainRejectsForeignName);
            TestRunner.Add("CertAuthority.LeafKey: harf/nokta/bosluk varyantlari ayni anahtar", LeafKeyNormalizes);
            TestRunner.Add("CertAuthority.ContainsThumbprint: kok parmak iziyle bulunur (U12)", ContainsThumbprint);
        }

        private static void MakeRoot()
        {
            var root = CertAuthority.MakeRoot();
            Assert.NotNull(root, "root uretildi");
            Assert.True(root.HasPrivateKey, "ozel anahtar var");
            Assert.True(root.Subject.IndexOf("NewWRLDPI", StringComparison.OrdinalIgnoreCase) >= 0, "ad: " + root.Subject);
            bool ca = false;
            foreach (var ext in root.Extensions)
            {
                var bc = ext as X509BasicConstraintsExtension;
                if (bc != null && bc.CertificateAuthority) ca = true;
            }
            Assert.True(ca, "temel kisitlar CA=true");
        }

        private static bool ChainsTo(X509Certificate2 leaf, X509Certificate2 root)
        {
            var chain = new X509Chain();
            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            chain.ChainPolicy.ExtraStore.Add(root);
            chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
            bool ok = chain.Build(leaf);
            bool rootSeen = false;
            foreach (var el in chain.ChainElements)
                if (el.Certificate.Thumbprint == root.Thumbprint) rootSeen = true;
            return ok && rootSeen;
        }

        private static void MakeLeaf()
        {
            var root = CertAuthority.MakeRoot();
            var leaf = CertAuthority.MakeLeaf(root, "www.roblox.com");
            Assert.NotNull(leaf, "yaprak uretildi");
            Assert.True(leaf.Subject.IndexOf("www.roblox.com", StringComparison.OrdinalIgnoreCase) >= 0, "CN: " + leaf.Subject);
            Assert.Equal(root.Subject, leaf.Issuer, "veren = kok");
            Assert.True(leaf.HasPrivateKey, "yaprakta ozel anahtar");
            Assert.True(ChainsTo(leaf, root), "zincir koke dogrular");
        }

        private static void LeafSan()
        {
            var root = CertAuthority.MakeRoot();
            var leaf = CertAuthority.MakeLeaf(root, "gamejoin.roblox.com");
            string san = "";
            foreach (var ext in leaf.Extensions)
                if (ext.Oid != null && ext.Oid.Value == "2.5.29.17") san = ext.Format(false);
            Assert.True(san.IndexOf("gamejoin.roblox.com", StringComparison.OrdinalIgnoreCase) >= 0, "SAN: " + san);
        }

        private static void LeafDistinct()
        {
            var root = CertAuthority.MakeRoot();
            var a = CertAuthority.MakeLeaf(root, "a.roblox.com");
            var b = CertAuthority.MakeLeaf(root, "b.roblox.com");
            Assert.True(a.Subject != b.Subject, "farkli CN");
            Assert.True(a.SerialNumber != b.SerialNumber, "farkli seri");
        }

        private static void NameConstraintsDer()
        {
            byte[] got = CertAuthority.BuildNameConstraints(new string[] { "Roblox.com" });
            var exp = new System.Collections.Generic.List<byte>();
            exp.AddRange(new byte[] { 0x30, 0x42, 0xA0, 0x0E, 0x30, 0x0C, 0x82, 0x0A });
            exp.AddRange(System.Text.Encoding.ASCII.GetBytes("roblox.com"));
            exp.AddRange(new byte[] { 0xA1, 0x30, 0x30, 0x0A, 0x87, 0x08 });
            exp.AddRange(new byte[8]);
            exp.AddRange(new byte[] { 0x30, 0x22, 0x87, 0x20 });
            exp.AddRange(new byte[32]);
            Assert.Equal(exp.Count, got.Length, "uzunluk");
            for (int i = 0; i < got.Length; i++)
                Assert.Equal((int)exp[i], (int)got[i], "bayt " + i);
        }

        private static void NameConstraintsInvalid()
        {
            bool threw = false;
            try { CertAuthority.BuildNameConstraints(new string[0]); } catch (ArgumentException) { threw = true; }
            Assert.True(threw, "bos liste");
            threw = false;
            try { CertAuthority.BuildNameConstraints(new string[] { "rob lox.com" }); } catch (ArgumentException) { threw = true; }
            Assert.True(threw, "bosluklu ad");
            threw = false;
            try { CertAuthority.BuildNameConstraints(new string[] { "r\u00f6blox.com" }); } catch (ArgumentException) { threw = true; }
            Assert.True(threw, "ASCII disi ad");
        }

        private static void DerLongLength()
        {
            byte[] a = CertAuthority.DerTlv(0x04, new byte[200]);
            Assert.Equal(203, a.Length, "1 baytlik uzun bicim");
            Assert.Equal(0x81, (int)a[1], "0x81");
            Assert.Equal(200, (int)a[2], "uzunluk 200");
            byte[] b = CertAuthority.DerTlv(0x04, new byte[300]);
            Assert.Equal(304, b.Length, "2 baytlik uzun bicim");
            Assert.Equal(0x82, (int)b[1], "0x82");
            Assert.Equal(300, (b[2] << 8) | b[3], "uzunluk 300");
            byte[] c = CertAuthority.DerTlv(0x04, new byte[0]);
            Assert.Equal(2, c.Length, "bos icerik");
        }

        private static void RootHasNameConstraints()
        {
            var root = CertAuthority.MakeRoot();
            Assert.True(CertAuthority.HasExpectedNameConstraints(root), "kök beklenen ad kisitlamasini tasir");
            var leaf = CertAuthority.MakeLeaf(root, "www.roblox.com");
            Assert.False(CertAuthority.HasExpectedNameConstraints(leaf), "yaprakta kisitlama yok");
            Assert.False(CertAuthority.HasExpectedNameConstraints(null), "null");
        }

        // U11 ad kisitlamasinin Windows'ta uygulandigini dogrular.
        //
        // Not (2026-12-11, CI duzeltmesi): CryptoAPI ad kisitlamasini YALNIZCA guvenilen koke
        // dayanan zincirde degerlendiriyor. ExtraStore + AllowUnknownCertificateAuthority ile (kök
        // ya da ara CA'da olsun) Windows CI sonucu hep "build=True, UntrustedRoot" oldu. Kökü
        // makinenin guvenilen deposuna eklemek yerine, kökü yalnizca bu teste ait bir zincir
        // motorunda (CertCreateCertificateChainEngine, hExclusiveRoot) guvenilir yapiyoruz; makine
        // ve kullanici depolari degismez. Red, zincir durumundaki ad kisitlamasi bayraklarindan okunur.
        private static void ChainRejectsForeignName()
        {
            var root = CertAuthority.MakeRoot();
            string st;
            Assert.False(ExclusiveChain.HasNameConstraintError(CertAuthority.MakeLeaf(root, "games.roblox.com"), root, out st),
                "roblox.com alt adi gecer (durum: " + st + ")");
            Assert.True(st.IndexOf("UntrustedRoot", StringComparison.Ordinal) < 0,
                "kök test motorunda guvenilir olmali (durum: " + st + ")");
            Assert.True(ExclusiveChain.HasNameConstraintError(CertAuthority.MakeLeaf(root, "www.example.com"), root, out st),
                "roblox disi ad reddedilir (durum: " + st + ")");
            Assert.True(ExclusiveChain.HasNameConstraintError(CertAuthority.MakeLeaf(root, "evilroblox.com"), root, out st),
                "benzer ad reddedilir (durum: " + st + ")");
        }

        // Yalnizca verilen koke guvenen gecici CryptoAPI zincir motoru (test icin; depo degistirmez).
        private static class ExclusiveChain
        {
            [StructLayout(LayoutKind.Sequential)]
            private struct CERT_CHAIN_ENGINE_CONFIG
            {
                public uint cbSize;
                public IntPtr hRestrictedRoot;
                public IntPtr hRestrictedTrust;
                public IntPtr hRestrictedOther;
                public uint cAdditionalStore;
                public IntPtr rghAdditionalStore;
                public uint dwFlags;
                public uint dwUrlRetrievalTimeout;
                public uint MaximumCachedCertificates;
                public uint CycleDetectionModulus;
                public IntPtr hExclusiveRoot;            // Windows 7+
                public IntPtr hExclusiveTrustedPeople;
                public uint dwExclusiveFlags;
            }

            [StructLayout(LayoutKind.Sequential)]
            private struct CERT_CHAIN_PARA
            {
                public uint cbSize;
                public uint dwType;          // CERT_USAGE_MATCH.dwType
                public uint cUsageIdentifier;
                public IntPtr rgpszUsageIdentifier;
            }

            private const uint CERT_STORE_PROV_MEMORY = 2;
            private const uint CERT_STORE_ADD_ALWAYS = 4;
            private const uint CERT_CHAIN_CACHE_ONLY_URL_RETRIEVAL = 0x4;

            [DllImport("crypt32.dll", SetLastError = true)]
            private static extern IntPtr CertOpenStore(IntPtr lpszStoreProvider, uint dwEncodingType,
                IntPtr hCryptProv, uint dwFlags, IntPtr pvPara);

            [DllImport("crypt32.dll", SetLastError = true)]
            private static extern bool CertAddCertificateContextToStore(IntPtr hCertStore, IntPtr pCertContext,
                uint dwAddDisposition, IntPtr ppStoreContext);

            [DllImport("crypt32.dll")]
            private static extern bool CertCloseStore(IntPtr hCertStore, uint dwFlags);

            [DllImport("crypt32.dll", SetLastError = true)]
            private static extern bool CertCreateCertificateChainEngine(ref CERT_CHAIN_ENGINE_CONFIG pConfig,
                out IntPtr phChainEngine);

            [DllImport("crypt32.dll")]
            private static extern void CertFreeCertificateChainEngine(IntPtr hChainEngine);

            [DllImport("crypt32.dll", SetLastError = true)]
            private static extern bool CertGetCertificateChain(IntPtr hChainEngine, IntPtr pCertContext,
                IntPtr pTime, IntPtr hAdditionalStore, ref CERT_CHAIN_PARA pChainPara, uint dwFlags,
                IntPtr pvReserved, out IntPtr ppChainContext);

            [DllImport("crypt32.dll")]
            private static extern void CertFreeCertificateChain(IntPtr pChainContext);

            // Zincirde (ya da bir elemaninda) ad kisitlamasi hatasi varsa true. status: tum bayraklar.
            public static bool HasNameConstraintError(X509Certificate2 leaf, X509Certificate2 root, out string status)
            {
                const X509ChainStatusFlags nameFlags =
                    X509ChainStatusFlags.HasNotPermittedNameConstraint |
                    X509ChainStatusFlags.HasExcludedNameConstraint |
                    X509ChainStatusFlags.HasNotDefinedNameConstraint |
                    X509ChainStatusFlags.HasNotSupportedNameConstraint |
                    X509ChainStatusFlags.InvalidNameConstraints;

                IntPtr store = IntPtr.Zero, engine = IntPtr.Zero, ctx = IntPtr.Zero;
                try
                {
                    store = CertOpenStore(new IntPtr(CERT_STORE_PROV_MEMORY), 0, IntPtr.Zero, 0, IntPtr.Zero);
                    if (store == IntPtr.Zero)
                        throw new TestFailure("CertOpenStore hata " + Marshal.GetLastWin32Error());
                    if (!CertAddCertificateContextToStore(store, root.Handle, CERT_STORE_ADD_ALWAYS, IntPtr.Zero))
                        throw new TestFailure("CertAddCertificateContextToStore hata " + Marshal.GetLastWin32Error());

                    var cfg = new CERT_CHAIN_ENGINE_CONFIG();
                    cfg.cbSize = (uint)Marshal.SizeOf(typeof(CERT_CHAIN_ENGINE_CONFIG));
                    cfg.dwFlags = CERT_CHAIN_CACHE_ONLY_URL_RETRIEVAL; // ag erisimi yok
                    cfg.hExclusiveRoot = store;
                    if (!CertCreateCertificateChainEngine(ref cfg, out engine))
                        throw new TestFailure("CertCreateCertificateChainEngine hata " + Marshal.GetLastWin32Error());

                    var para = new CERT_CHAIN_PARA();
                    para.cbSize = (uint)Marshal.SizeOf(typeof(CERT_CHAIN_PARA));
                    if (!CertGetCertificateChain(engine, leaf.Handle, IntPtr.Zero, store, ref para, 0, IntPtr.Zero, out ctx))
                        throw new TestFailure("CertGetCertificateChain hata " + Marshal.GetLastWin32Error());

                    X509ChainStatusFlags all = X509ChainStatusFlags.NoError;
                    int count;
                    using (var chain = new X509Chain(ctx)) // baglami kopyalar
                    {
                        foreach (var s in chain.ChainStatus) all |= s.Status;
                        foreach (var el in chain.ChainElements)
                            foreach (var s in el.ChainElementStatus) all |= s.Status;
                        count = chain.ChainElements.Count;
                    }
                    status = "eleman=" + count + ", " + all;
                    return (all & nameFlags) != 0;
                }
                finally
                {
                    if (ctx != IntPtr.Zero) CertFreeCertificateChain(ctx);
                    if (engine != IntPtr.Zero) CertFreeCertificateChainEngine(engine);
                    if (store != IntPtr.Zero) CertCloseStore(store, 0);
                }
            }
        }

        private static void LeafKeyNormalizes()
        {
            Assert.Equal("www.roblox.com", CertAuthority.LeafKey("www.roblox.com"), "duz");
            Assert.Equal("www.roblox.com", CertAuthority.LeafKey("WwW.RoBlox.COM"), "buyuk harf");
            Assert.Equal("www.roblox.com", CertAuthority.LeafKey("www.roblox.com."), "sondaki nokta");
            Assert.Equal("www.roblox.com", CertAuthority.LeafKey(" wWw.roblox.com. "), "bosluk + nokta");
            Assert.Equal("unknown.invalid", CertAuthority.LeafKey(null), "null");
            Assert.Equal("unknown.invalid", CertAuthority.LeafKey(""), "bos");
            Assert.Equal("unknown.invalid", CertAuthority.LeafKey(" . "), "yalniz nokta");
        }

        private static void ContainsThumbprint()
        {
            // Saf: depo yok, sertifika uretimi yok (CertificateRequest gerektirmez).
            const string tp = "0A1B2C3D4E5F60718293A4B5C6D7E8F901234567";
            const string other = "FFEEDDCCBBAA99887766554433221100FFEEDDCC";
            var list = new System.Collections.Generic.List<string>();
            list.Add(other);
            Assert.False(CertAuthority.ContainsThumbprint(list, tp), "yalnizca ayni adli baska kök: kurulu sayilmaz");
            list.Add(tp);
            Assert.True(CertAuthority.ContainsThumbprint(list, tp), "kendi kökü listede");
            var lower = new System.Collections.Generic.List<string>();
            lower.Add(null);
            lower.Add(" 0a 1b2c3d4e5f60718293a4b5c6d7e8f901234567 ");
            Assert.True(CertAuthority.ContainsThumbprint(lower, tp), "harf/bosluk farki yok sayilir");
            Assert.False(CertAuthority.ContainsThumbprint(list, tp.Substring(0, 39)), "on ek eslesmez");
            Assert.False(CertAuthority.ContainsThumbprint(list, null), "null parmak izi");
            Assert.False(CertAuthority.ContainsThumbprint(list, "  "), "bos parmak izi");
            Assert.False(CertAuthority.ContainsThumbprint(null, tp), "liste yok");
            Assert.False(CertAuthority.ContainsThumbprint(new string[0], tp), "bos depo");
        }
    }
}
