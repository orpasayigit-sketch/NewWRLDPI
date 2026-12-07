// NewWRLDPI - TlsRelay testleri (saf parcalar: on-bellekli akis, sunucu sertifika kabul politikasi)
using System;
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
    }
}
