// NewWRLDPI - CertAuthority testleri (kök CA + yaprak sertifika uretimi; saf, depo/dosya yok)
using System;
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

        // Windows CryptoAPI kökteki ad kisitlamasini uygular: roblox.com yapragi zincirlenir,
        // baska ad icin uretilen yaprak zincirlenmez (anahtar sizsa bile kullanilamaz).
        //
        // Not (2026-12-11, CI duzeltmesi): kök burada guvenilen deposunda degil (ExtraStore +
        // AllowUnknownCertificateAuthority). .NET Framework'te chain.Build() bu durumda ad kisitlamasi
        // ihlalinde de true donebiliyor (Windows CI'da oyle oldu). Gercek kullanimda kök guvenilen
        // depodadir; asil olcut CryptoAPI'nin zincir durumuna ad kisitlamasi hatasi yazmasidir.
        // Bu yuzden red, Build()'in donusu yerine ChainStatus bayraklarindan okunur.
        private static void ChainRejectsForeignName()
        {
            var root = CertAuthority.MakeRoot();
            string st;
            Assert.True(ChainsTo(CertAuthority.MakeLeaf(root, "games.roblox.com"), root), "roblox.com alt adi gecer");
            Assert.False(HasNameConstraintError(CertAuthority.MakeLeaf(root, "games.roblox.com"), root, out st),
                "roblox.com alt adinda ad kisitlamasi hatasi olmamali (durum: " + st + ")");
            Assert.True(HasNameConstraintError(CertAuthority.MakeLeaf(root, "www.example.com"), root, out st),
                "roblox disi ad reddedilir (durum: " + st + ")");
            Assert.True(HasNameConstraintError(CertAuthority.MakeLeaf(root, "evilroblox.com"), root, out st),
                "benzer ad reddedilir (durum: " + st + ")");
        }

        // Zinciri kurar; zincirde (ya da herhangi bir elemaninda) ad kisitlamasi hatasi varsa true.
        // status: tani icin tum durum bayraklarinin listesi.
        private static bool HasNameConstraintError(X509Certificate2 leaf, X509Certificate2 root, out string status)
        {
            const X509ChainStatusFlags nameFlags =
                X509ChainStatusFlags.HasNotPermittedNameConstraint |
                X509ChainStatusFlags.HasExcludedNameConstraint |
                X509ChainStatusFlags.HasNotDefinedNameConstraint |
                X509ChainStatusFlags.HasNotSupportedNameConstraint |
                X509ChainStatusFlags.InvalidNameConstraints;

            var chain = new X509Chain();
            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            chain.ChainPolicy.ExtraStore.Add(root);
            chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
            bool built = chain.Build(leaf);

            X509ChainStatusFlags all = X509ChainStatusFlags.NoError;
            foreach (var s in chain.ChainStatus) all |= s.Status;
            foreach (var el in chain.ChainElements)
                foreach (var s in el.ChainElementStatus) all |= s.Status;

            status = "build=" + built + ", " + all;
            return (all & nameFlags) != 0;
        }
    }
}
