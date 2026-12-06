// NewWRLDPI - DnsBackup testleri (dns-yedek.ini serilestirme, bizim sunucu tespiti)
using System;
using System.Collections.Generic;

namespace NewWRLDPI.Tests
{
    internal static class DnsBackupTests
    {
        public static void Register()
        {
            TestRunner.Add("DnsBackup: dhcp + statik arayuz gidis-donus", RoundTrip);
            TestRunner.Add("DnsBackup.Parse: bos / bozuk metin -> null", ParseGarbage);
            TestRunner.Add("DnsBackup.IsOurs: hepsi bizimse true", IsOurs_All);
            TestRunner.Add("DnsBackup.IsOurs: karisik / bos -> false", IsOurs_Mixed);
            TestRunner.Add("DnsBackup: arayuz adinda bosluk ve Turkce karakter", UnicodeName);
        }

        private static void RoundTrip()
        {
            var f = new DnsBackupFile();
            f.Created = new DateTime(2026, 12, 6, 21, 5, 0);
            f.AppliedMode = "local_stub";
            f.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{AAAA-1}", V4 = "dhcp", V6 = "dhcp" });
            f.Interfaces.Add(new DnsIfaceBackup { Name = "Ethernet", Guid = "{BBBB-2}", V4 = "10.0.0.2,10.0.0.3", V6 = "fe80::1" });
            string text = f.Serialize();
            var g = DnsBackupFile.Parse(text);
            Assert.NotNull(g, "parse");
            Assert.Equal("local_stub", g.AppliedMode, "mod");
            Assert.Equal(f.Created.Ticks, g.Created.Ticks, "tarih");
            Assert.Equal(2, g.Interfaces.Count, "arayuz sayisi");
            Assert.Equal("Wi-Fi", g.Interfaces[0].Name, "ad 1");
            Assert.Equal("{AAAA-1}", g.Interfaces[0].Guid, "guid 1");
            Assert.Equal("dhcp", g.Interfaces[0].V4, "v4 dhcp");
            Assert.Equal("10.0.0.2,10.0.0.3", g.Interfaces[1].V4, "v4 statik");
            Assert.Equal("fe80::1", g.Interfaces[1].V6, "v6 statik");
            Assert.True(g.Interfaces[0].V4IsDhcp, "V4IsDhcp");
            Assert.False(g.Interfaces[1].V4IsDhcp, "V4IsDhcp statik");
            Assert.Equal(2, g.Interfaces[1].V4Servers().Length, "V4Servers ayrilir");
        }

        private static void ParseGarbage()
        {
            Assert.Null(DnsBackupFile.Parse(null), "null");
            Assert.Null(DnsBackupFile.Parse(""), "bos");
            Assert.Null(DnsBackupFile.Parse("merhaba\ndunya"), "ilgisiz metin");
        }

        private static void IsOurs_All()
        {
            Assert.True(DnsBackup.IsOurs(new[] { "1.1.1.1", "8.8.8.8" }), "DoH ciftimiz");
            Assert.True(DnsBackup.IsOurs(new[] { "127.0.0.1" }), "yerel stub");
            Assert.True(DnsBackup.IsOurs(new[] { "::1" }), "yerel stub v6");
            Assert.True(DnsBackup.IsOurs(new[] { "2606:4700:4700::1111" }), "Cloudflare v6");
        }

        private static void IsOurs_Mixed()
        {
            Assert.False(DnsBackup.IsOurs(new string[0]), "bos liste");
            Assert.False(DnsBackup.IsOurs(null), "null");
            Assert.False(DnsBackup.IsOurs(new[] { "10.20.0.2" }), "yurt DNS'i");
            Assert.False(DnsBackup.IsOurs(new[] { "1.1.1.1", "10.20.0.2" }), "karisik");
        }

        private static void UnicodeName()
        {
            var f = new DnsBackupFile();
            f.Interfaces.Add(new DnsIfaceBackup { Name = "Kablosuz Ağ Bağlantısı 2", Guid = "{C}", V4 = "dhcp", V6 = "dhcp" });
            var g = DnsBackupFile.Parse(f.Serialize());
            Assert.Equal("Kablosuz Ağ Bağlantısı 2", g.Interfaces[0].Name, "ad korunur");
        }
    }
}
