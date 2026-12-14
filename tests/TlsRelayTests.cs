// NewWRLDPI - TlsRelay testleri (saf parcalar: on-bellekli akis, sunucu sertifika kabul politikasi)
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NewWRLDPI.Tests
{
    internal static class TlsRelayTests
    {
        public static void Register()
        {
            TestRunner.Add("TlsRelay.PrefixStream: on-ek once, sonra ic akis", PrefixOrder);
            TestRunner.Add("TlsRelay.PrefixStream: tek seferde hepsi / fazlasini isteme", PrefixBulk);
            TestRunner.Add("TlsRelay.AcceptsServerCert: gecerli public zincir kabul", AcceptGenuine);
            TestRunner.Add("TlsRelay.AcceptsServerCert: FortiGate / gecersiz / kendi kök reddedilir", AcceptReject);
            TestRunner.Add("RelayPolicy.CertCoversHost: tam ad", CoversExact);
            TestRunner.Add("RelayPolicy.CertCoversHost: joker tek etiket", CoversWildcard);
            TestRunner.Add("RelayPolicy.CertCoversHost: joker apex ve cok seviyeyi kapsamaz", CoversWildcardLimits);
            TestRunner.Add("RelayPolicy.CertCoversHost: alakasiz alan / bos liste reddedilir", CoversUnrelated);
            TestRunner.Add("RelayPolicy.ParseSanDnsNames: DER dNSName girdileri", ParseSan);
            TestRunner.Add("RelayPolicy.ParseSanDnsNames: bozuk / kesik veri cokmez", ParseSanBroken);
            TestRunner.Add("RelayPolicy.IsAllowedSni: hosts listesindeki adlar kabul", AllowedSniListed);
            TestRunner.Add("RelayPolicy.IsAllowedSni: liste disi / bos ad reddedilir", AllowedSniRejected);
            TestRunner.Add("CertAuthority.CanAddLeaf: yaprak onbellek siniri", LeafCap);
        }

        private static void CoversExact()
        {
            var sans = new List<string> { "www.roblox.com", "roblox.com" };
            Assert.True(RelayPolicy.CertCoversHost(sans, "www.roblox.com"), "tam ad");
            Assert.True(RelayPolicy.CertCoversHost(sans, "ROBLOX.com."), "harf + sondaki nokta");
        }

        private static void CoversWildcard()
        {
            var sans = new List<string> { "*.roblox.com" };
            Assert.True(RelayPolicy.CertCoversHost(sans, "www.roblox.com"), "www");
            Assert.True(RelayPolicy.CertCoversHost(sans, "clientsettings.roblox.com"), "clientsettings (takma ad hedefi)");
        }

        private static void CoversWildcardLimits()
        {
            var sans = new List<string> { "*.roblox.com" };
            Assert.False(RelayPolicy.CertCoversHost(sans, "roblox.com"), "apex");
            Assert.False(RelayPolicy.CertCoversHost(sans, "a.b.roblox.com"), "cok seviye");
            Assert.False(RelayPolicy.CertCoversHost(new List<string> { "*.com" }, "roblox.com"), "asiri genis joker");
            Assert.False(RelayPolicy.CertCoversHost(new List<string> { "w*.roblox.com" }, "www.roblox.com"), "kismi joker");
        }

        private static void CoversUnrelated()
        {
            Assert.False(RelayPolicy.CertCoversHost(new List<string> { "evil.example", "*.example" }, "www.roblox.com"), "alakasiz");
            Assert.False(RelayPolicy.CertCoversHost(new List<string> { "*.roblox.com.evil.example" }, "www.roblox.com"), "son ek hilesi");
            Assert.False(RelayPolicy.CertCoversHost(new List<string> { "xroblox.com" }, "roblox.com"), "benzer ad");
            Assert.False(RelayPolicy.CertCoversHost(new List<string>(), "www.roblox.com"), "bos liste");
            Assert.False(RelayPolicy.CertCoversHost(null, "www.roblox.com"), "null liste");
        }

        // SEQUENCE { [2]"a.com", [7] 4 bayt IP, [2]"*.b.org" }
        private static void ParseSan()
        {
            var der = new List<byte> { 0x30, 0 };
            der.Add(0x82); der.Add(5); der.AddRange(Encoding.ASCII.GetBytes("a.com"));
            der.Add(0x87); der.Add(4); der.AddRange(new byte[] { 1, 2, 3, 4 });
            der.Add(0x82); der.Add(7); der.AddRange(Encoding.ASCII.GetBytes("*.b.org"));
            der[1] = (byte)(der.Count - 2);
            List<string> names = RelayPolicy.ParseSanDnsNames(der.ToArray());
            Assert.Equal(2, names.Count, "iki dNSName");
            Assert.Equal("a.com", names[0], "ilk");
            Assert.Equal("*.b.org", names[1], "ikinci");

            // Uzun bicim uzunluk (0x81 0xNN)
            var big = new List<byte> { 0x30, 0x81, 0 };
            string longName = new string('a', 130) + ".com";
            big.Add(0x82); big.Add(0x81); big.Add((byte)longName.Length); big.AddRange(Encoding.ASCII.GetBytes(longName));
            big[2] = (byte)(big.Count - 3);
            List<string> n2 = RelayPolicy.ParseSanDnsNames(big.ToArray());
            Assert.Equal(1, n2.Count, "uzun bicim");
            Assert.Equal(longName, n2[0], "uzun ad");
        }

        private static void ParseSanBroken()
        {
            Assert.Equal(0, RelayPolicy.ParseSanDnsNames(null).Count, "null");
            Assert.Equal(0, RelayPolicy.ParseSanDnsNames(new byte[0]).Count, "bos");
            Assert.Equal(0, RelayPolicy.ParseSanDnsNames(new byte[] { 0x31, 0 }).Count, "SEQUENCE degil");
            // Uzunluk diziden buyuk: kesik girdi okunmaz
            Assert.Equal(0, RelayPolicy.ParseSanDnsNames(new byte[] { 0x30, 7, 0x82, 50, 0x61, 0x62 }).Count, "kesik");
            Assert.Equal(0, RelayPolicy.ParseSanDnsNames(new byte[] { 0x30, 0x85, 1, 1, 1, 1, 1 }).Count, "asiri uzun uzunluk");
        }

        private static void PrefixOrder()
        {
            var inner = new MemoryStream(Encoding.ASCII.GetBytes("DEF"));
            var ps = new PrefixStream(Encoding.ASCII.GetBytes("ABC"), inner);
            var buf = new byte[2];
            int n1 = ps.Read(buf, 0, 2); // AB
            Assert.Equal(2, n1, "ilk 2");
            Assert.Equal("AB", Encoding.ASCII.GetString(buf, 0, 2), "AB");
            int n2 = ps.Read(buf, 0, 2); // C, sonra ic akista D
            Assert.Equal("C", Encoding.ASCII.GetString(buf, 0, n2).Substring(0, 1), "C once");
        }

        private static void PrefixBulk()
        {
            var inner = new MemoryStream(Encoding.ASCII.GetBytes("DEF"));
            var ps = new PrefixStream(Encoding.ASCII.GetBytes("ABC"), inner);
            var buf = new byte[10];
            int total = 0; int n;
            while ((n = ps.Read(buf, total, buf.Length - total)) > 0) total += n;
            Assert.Equal("ABCDEF", Encoding.ASCII.GetString(buf, 0, total), "tum veri sirali");
        }

        private static void AcceptGenuine()
        {
            Assert.True(RelayPolicy.AcceptsServerCert(true, "CN=api.roblox.com, O=Roblox, ... Sectigo"), "gecerli public zincir");
        }

        private static void AcceptReject()
        {
            Assert.False(RelayPolicy.AcceptsServerCert(true, "E=support@fortinet.com, CN=FG4H0FT, O=Fortinet"), "FortiGate reddedilir");
            Assert.False(RelayPolicy.AcceptsServerCert(false, "CN=api.roblox.com Sectigo"), "gecersiz zincir reddedilir");
            Assert.False(RelayPolicy.AcceptsServerCert(true, "CN=NewWRLDPI Local Root, O=NewWRLDPI"), "kendi kökümüz reddedilir");
        }

        private static void AllowedSniListed()
        {
            Assert.True(RelayPolicy.IsAllowedSni("www.roblox.com"), "www.roblox.com");
            Assert.True(RelayPolicy.IsAllowedSni("WWW.Roblox.COM."), "harf + sondaki nokta");
            Assert.True(RelayPolicy.IsAllowedSni("clientsettingscdn.roblox.com"), "takma ad kaynagi listede");
            foreach (string h in HostsFile.DefaultHosts)
                Assert.True(RelayPolicy.IsAllowedSni(h), "hosts adi: " + h);
        }

        private static void AllowedSniRejected()
        {
            Assert.False(RelayPolicy.IsAllowedSni("www.example.com"), "alakasiz alan");
            Assert.False(RelayPolicy.IsAllowedSni("evil.www.roblox.com"), "alt alan listede degil");
            Assert.False(RelayPolicy.IsAllowedSni("roblox.com.evil.net"), "on ek benzerligi");
            Assert.False(RelayPolicy.IsAllowedSni(""), "bos");
            Assert.False(RelayPolicy.IsAllowedSni((string)null), "null");
            Assert.False(RelayPolicy.IsAllowedSni(null, "www.roblox.com"), "liste null");
        }

        private static void LeafCap()
        {
            Assert.True(CertAuthority.CanAddLeaf(0), "bos onbellek");
            Assert.True(CertAuthority.CanAddLeaf(CertAuthority.MaxLeaves - 1), "sinirin bir alti");
            Assert.False(CertAuthority.CanAddLeaf(CertAuthority.MaxLeaves), "sinirda");
            Assert.True(HostsFile.DefaultHosts.Length < CertAuthority.MaxLeaves, "hosts listesi sinira sigar");
        }
    }
}
