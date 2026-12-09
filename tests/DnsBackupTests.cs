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
            TestRunner.Add("DnsBackup.NormalizeOurs: statik liste tamamen bizimse dhcp yazilir", NormalizeOurs);
            TestRunner.Add("DnsBackup.Merge: bizim sunucularimizi tasiyan arayuz icin eski yedek korunur", MergeKeepsExisting);
            TestRunner.Add("DnsBackup.Merge: yeni anlik goruntude olmayan (kapali) arayuz yedekte kalir", MergeKeepsDown);
            TestRunner.Add("DnsBackup.RestorePlan: kapali arayuz de geri yuklenir", RestorePlanDown);
            TestRunner.Add("DnsBackup.RestorePlan: bizim sunucularimiz asla statik geri yuklenmez", RestorePlanOurs);
            TestRunner.Add("DnsBackup.RestorePlan: yedek yoksa acik arayuzler dhcp", RestorePlanNoBackup);
            TestRunner.Add("DnsBackup.RestorePlan: yedekte olmayan acik arayuze dokunulmaz", RestorePlanUntouched);
            TestRunner.Add("DnsBackup.IsValidServer: yalnizca dogru aileden tam IP", ValidServer);
            TestRunner.Add("DnsBackup.IsSafeIfaceName: tirnak / denetim karakteri reddedilir", SafeIfaceName);
            TestRunner.Add("DnsBackup.RestorePlan: gecersiz sunucu girdisi -> o aile DHCP", RestorePlanInvalidServer);
            TestRunner.Add("DnsBackup.RestorePlan: tirnakli arayuz adi atlanir", RestorePlanUnsafeName);
        }

        private static void NormalizeOurs()
        {
            var b = new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "1.1.1.1,8.8.8.8", V6 = "2606:4700:4700::1111" };
            DnsBackup.NormalizeOurs(b);
            Assert.Equal("dhcp", b.V4, "v4 bizim -> dhcp");
            Assert.Equal("dhcp", b.V6, "v6 bizim -> dhcp");
            var c = new DnsIfaceBackup { Name = "Eth", Guid = "{B}", V4 = "10.0.0.2,1.1.1.1", V6 = "dhcp" };
            DnsBackup.NormalizeOurs(c);
            Assert.Equal("10.0.0.2,1.1.1.1", c.V4, "karisik liste dokunulmaz");
            Assert.Equal("dhcp", c.V6, "dhcp kalir");
        }

        private static void MergeKeepsExisting()
        {
            var existing = new DnsBackupFile { AppliedMode = "doh_windows" };
            existing.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "10.0.0.2", V6 = "dhcp" });
            var fresh = new DnsBackupFile { AppliedMode = "doh_windows" };
            fresh.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "1.1.1.1,8.8.8.8", V6 = "2606:4700:4700::1111" });
            fresh.Interfaces.Add(new DnsIfaceBackup { Name = "Ethernet", Guid = "{B}", V4 = "dhcp", V6 = "dhcp" });
            var m = DnsBackup.Merge(existing, fresh);
            Assert.Equal(2, m.Interfaces.Count, "iki arayuz");
            DnsIfaceBackup wifi = null, eth = null;
            foreach (var i in m.Interfaces) { if (i.Guid == "{A}") wifi = i; if (i.Guid == "{B}") eth = i; }
            Assert.NotNull(wifi, "wifi var"); Assert.NotNull(eth, "eth var");
            Assert.Equal("10.0.0.2", wifi.V4, "eski yedek korunur (1.1.1.1 'orijinal' yazilmaz)");
            Assert.Equal("dhcp", eth.V4, "yeni arayuz eklenir");
        }

        private static void MergeKeepsDown()
        {
            var existing = new DnsBackupFile();
            existing.Interfaces.Add(new DnsIfaceBackup { Name = "Ethernet", Guid = "{B}", V4 = "10.0.0.9", V6 = "dhcp" });
            var fresh = new DnsBackupFile();
            fresh.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "dhcp", V6 = "dhcp" });
            var m = DnsBackup.Merge(existing, fresh);
            Assert.Equal(2, m.Interfaces.Count, "kapali arayuz kaybolmaz");
            var mNull = DnsBackup.Merge(null, fresh);
            Assert.Equal(1, mNull.Interfaces.Count, "eski yedek yoksa yeni kullanilir");
            // Yeni anlik goruntude bizim sunucular varsa ve eski yedek yoksa: dhcp.
            var fresh2 = new DnsBackupFile();
            fresh2.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "1.1.1.1", V6 = "dhcp" });
            Assert.Equal("dhcp", DnsBackup.Merge(null, fresh2).Interfaces[0].V4, "bizim -> dhcp");
        }

        private static List<KeyValuePair<string, string>> Up(params string[] nameGuid)
        {
            var l = new List<KeyValuePair<string, string>>();
            for (int i = 0; i + 1 < nameGuid.Length; i += 2) l.Add(new KeyValuePair<string, string>(nameGuid[i], nameGuid[i + 1]));
            return l;
        }

        private static void RestorePlanDown()
        {
            var b = new DnsBackupFile();
            b.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "dhcp", V6 = "dhcp" });
            b.Interfaces.Add(new DnsIfaceBackup { Name = "Ethernet", Guid = "{B}", V4 = "10.0.0.2,10.0.0.3", V6 = "fd00::1" });
            var plan = DnsBackup.RestorePlan(b, Up("Wi-Fi", "{A}"));   // Ethernet kapali
            Assert.Equal(2, plan.Count, "kapali Ethernet de planda");
            RestoreStep eth = null;
            foreach (var s in plan) if (s.Guid == "{B}") eth = s;
            Assert.NotNull(eth, "eth adimi");
            Assert.Equal("Ethernet", eth.Name, "ad");
            Assert.NotNull(eth.V4, "statik v4");
            Assert.Equal(2, eth.V4.Length, "iki v4 sunucu");
            Assert.Equal("fd00::1", eth.V6[0], "v6 statik");
        }

        private static void RestorePlanOurs()
        {
            var b = new DnsBackupFile();
            b.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "1.1.1.1,8.8.8.8", V6 = "2606:4700:4700::1111" });
            var plan = DnsBackup.RestorePlan(b, Up("Wi-Fi", "{A}"));
            Assert.Equal(1, plan.Count, "bir adim");
            Assert.Null(plan[0].V4, "bizim v4 -> dhcp");
            Assert.Null(plan[0].V6, "bizim v6 -> dhcp");
        }

        private static void RestorePlanNoBackup()
        {
            var plan = DnsBackup.RestorePlan(null, Up("Wi-Fi", "{A}", "Ethernet", "{B}"));
            Assert.Equal(2, plan.Count, "acik arayuzler");
            foreach (var s in plan) { Assert.Null(s.V4, "dhcp v4"); Assert.Null(s.V6, "dhcp v6"); }
        }

        private static void RestorePlanUntouched()
        {
            var b = new DnsBackupFile();
            b.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "dhcp", V6 = "dhcp" });
            var plan = DnsBackup.RestorePlan(b, Up("Wi-Fi", "{A}", "vEthernet", "{C}"));
            Assert.Equal(1, plan.Count, "yedekte olmayan vEthernet'e dokunulmaz");
            // Yedekteki ad eskiyse (kullanici arayuzu yeniden adlandirdi) guid ile eslesen guncel ad kullanilir.
            var b2 = new DnsBackupFile();
            b2.Interfaces.Add(new DnsIfaceBackup { Name = "Eski Ad", Guid = "{A}", V4 = "dhcp", V6 = "dhcp" });
            Assert.Equal("Wi-Fi", DnsBackup.RestorePlan(b2, Up("Wi-Fi", "{A}"))[0].Name, "guncel ad");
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

        private static void ValidServer()
        {
            Assert.True(DnsBackup.IsValidServer("10.0.0.2", false), "v4");
            Assert.True(DnsBackup.IsValidServer("fd00::1", true), "v6");
            Assert.True(DnsBackup.IsValidServer("2606:4700:4700::1111", true), "v6 uzun");
            Assert.False(DnsBackup.IsValidServer("fd00::1", false), "v6 adres v4 listesinde");
            Assert.False(DnsBackup.IsValidServer("10.0.0.2", true), "v4 adres v6 listesinde");
            Assert.False(DnsBackup.IsValidServer("1", false), "kisaltilmis v4");
            Assert.False(DnsBackup.IsValidServer("1.2.3", false), "uc parcali v4");
            Assert.False(DnsBackup.IsValidServer("1.2.3.4 & calc", false), "komut eki");
            Assert.False(DnsBackup.IsValidServer("1.2.3.4\"", false), "tirnak");
            Assert.False(DnsBackup.IsValidServer("evil.com", false), "alan adi");
            Assert.False(DnsBackup.IsValidServer("fe80::1%12", true), "kapsam kimligi");
            Assert.False(DnsBackup.IsValidServer("", false), "bos");
            Assert.False(DnsBackup.IsValidServer(null, false), "null");
        }

        private static void SafeIfaceName()
        {
            Assert.True(DnsBackup.IsSafeIfaceName("Wi-Fi"), "basit");
            Assert.True(DnsBackup.IsSafeIfaceName("Yerel Ağ Bağlantısı 2"), "bosluk + Turkce");
            Assert.False(DnsBackup.IsSafeIfaceName("Wi-Fi\" static 6.6.6.6 primary"), "tirnak");
            Assert.False(DnsBackup.IsSafeIfaceName("a\nb"), "satir sonu");
            Assert.False(DnsBackup.IsSafeIfaceName(""), "bos");
            Assert.False(DnsBackup.IsSafeIfaceName(null), "null");
            Assert.False(DnsBackup.IsSafeIfaceName(new string('a', 300)), "cok uzun");
        }

        private static void RestorePlanInvalidServer()
        {
            var b = new DnsBackupFile();
            b.Interfaces.Add(new DnsIfaceBackup { Name = "Ethernet", Guid = "{B}", V4 = "10.0.0.2,evil", V6 = "fd00::1" });
            var plan = DnsBackup.RestorePlan(b, Up("Ethernet", "{B}"));
            Assert.Equal(1, plan.Count, "bir adim");
            Assert.Null(plan[0].V4, "gecersiz girdili v4 -> DHCP");
            Assert.NotNull(plan[0].V6, "gecerli v6 korunur");
            Assert.Equal("fd00::1", plan[0].V6[0], "v6 statik");
        }

        private static void RestorePlanUnsafeName()
        {
            var b = new DnsBackupFile();
            b.Interfaces.Add(new DnsIfaceBackup { Name = "x\" static 6.6.6.6 \"", Guid = "", V4 = "10.0.0.2", V6 = "dhcp" });
            b.Interfaces.Add(new DnsIfaceBackup { Name = "Ethernet", Guid = "", V4 = "10.0.0.3", V6 = "dhcp" });
            var plan = DnsBackup.RestorePlan(b, Up("Ethernet", "{B}"));
            Assert.Equal(1, plan.Count, "tirnakli ad atlanir");
            Assert.Equal("Ethernet", plan[0].Name, "gecerli ad kalir");
        }
    }
}
