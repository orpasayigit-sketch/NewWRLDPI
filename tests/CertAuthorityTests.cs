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
    }
}
