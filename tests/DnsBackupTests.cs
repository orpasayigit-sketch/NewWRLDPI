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
            TestRunner.Add("DnsBackup.Merge (D9): yedeksiz ilk anlik goruntude elle 8.8.8.8 korunur", MergeKeepsUserPublicDns);
            TestRunner.Add("DnsBackup.Merge (D9): program degistirdiyse eski kullanici girdisi korunur", MergeKeepsUserAcrossRuns);
            TestRunner.Add("DnsBackup (D9): kullanici isareti gidis-donus, eski bicim isaretsiz", UserFlagRoundTrip);
            TestRunner.Add("DnsBackup.RestorePlan (D9): kullanicinin genel DNS'i geri yazilir, 127.x asla", RestorePlanUserDns);
            TestRunner.Add("DnsBackup.RestorePlan (D9): otomatik kurtarmada isaretli 1.1.1.1 -> DHCP", RestorePlanNoHonor);
            TestRunner.Add("DnsBackup (D11): DoH kayit satirlari gidis-donus", DohRoundTrip);
            TestRunner.Add("DnsBackup.ParseDohLine (D11): bilinmeyen sunucu / bozuk satir reddedilir", DohLineInvalid);
            TestRunner.Add("DnsBackup.DohRestorePlan (D11): onceden kayitli geri yazilir, digerleri silinir", DohPlan);
            TestRunner.Add("DnsBackup.Merge (D11): DoH bilgisi ilk yedekten korunur", DohMerge);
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
            // Yeni anlik goruntude yerel stub kalintisi varsa ve eski yedek yoksa: dhcp.
            var fresh2 = new DnsBackupFile();
            fresh2.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "127.0.0.1", V6 = "::1" });
            var m2 = DnsBackup.Merge(null, fresh2).Interfaces[0];
            Assert.Equal("dhcp", m2.V4, "127.0.0.1 -> dhcp");
            Assert.Equal("dhcp", m2.V6, "::1 -> dhcp");
            Assert.False(m2.V4User, "kalinti kullanicinin sayilmaz");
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

        private static void MergeKeepsUserPublicDns()
        {
            var fresh = new DnsBackupFile { AppliedMode = "doh_windows" };
            fresh.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "8.8.8.8,8.8.4.4", V6 = "2606:4700:4700::1111" });
            fresh.Interfaces.Add(new DnsIfaceBackup { Name = "Ethernet", Guid = "{B}", V4 = "10.0.0.2", V6 = "dhcp" });
            var m = DnsBackup.Merge(null, fresh);
            Assert.Equal(2, m.Interfaces.Count, "iki arayuz");
            var wifi = m.Interfaces[0];
            Assert.Equal("8.8.8.8,8.8.4.4", wifi.V4, "elle 8.8.8.8 korunur");
            Assert.True(wifi.V4User, "v4 kullanicinin");
            Assert.Equal("2606:4700:4700::1111", wifi.V6, "elle v6 korunur");
            Assert.True(wifi.V6User, "v6 kullanicinin");
            Assert.False(m.Interfaces[1].V4User, "bizim olmayan liste isaretlenmez");
            Assert.Equal("10.0.0.2", m.Interfaces[1].V4, "ozel DNS ayni");
            // Eski yedek var ama bu arayuz onda yok (program ona dokunmadi): yine kullanicinin.
            var existing = new DnsBackupFile();
            existing.Interfaces.Add(new DnsIfaceBackup { Name = "Ethernet", Guid = "{B}", V4 = "10.0.0.2", V6 = "dhcp" });
            var m2 = DnsBackup.Merge(existing, fresh);
            DnsIfaceBackup w2 = null;
            foreach (var i in m2.Interfaces) if (i.Guid == "{A}") w2 = i;
            Assert.NotNull(w2, "wifi var");
            Assert.Equal("8.8.8.8,8.8.4.4", w2.V4, "yedekte olmayan arayuzde de korunur");
            Assert.True(w2.V4User, "isaretli");
        }

        private static void MergeKeepsUserAcrossRuns()
        {
            // 1. calistirma: kullanicinin 9.9.9.9'u yedeklenir; program 1.1.1.1 yazar.
            var first = new DnsBackupFile();
            first.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "9.9.9.9", V6 = "dhcp" });
            var backup = DnsBackupFile.Parse(DnsBackup.Merge(null, first).Serialize());
            // 2. calistirma: arayuz su an bizim 1.1.1.1'de -> eski (kullanici) girdisi korunur.
            var now = new DnsBackupFile();
            now.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "1.1.1.1", V6 = "dhcp" });
            var m = DnsBackup.Merge(backup, now);
            Assert.Equal(1, m.Interfaces.Count, "bir arayuz");
            Assert.Equal("9.9.9.9", m.Interfaces[0].V4, "kullanicinin 9.9.9.9'u kalir");
            Assert.True(m.Interfaces[0].V4User, "isaret tasinir");
            var plan = DnsBackup.RestorePlan(m, Up("Wi-Fi", "{A}"));
            Assert.NotNull(plan[0].V4, "statik geri yazilir");
            Assert.Equal("9.9.9.9", plan[0].V4[0], "9.9.9.9");
            Assert.Null(plan[0].V6, "v6 dhcp");
        }

        private static void UserFlagRoundTrip()
        {
            var f = new DnsBackupFile();
            f.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "1.1.1.1", V6 = "dhcp", V4User = true });
            f.Interfaces.Add(new DnsIfaceBackup { Name = "Eth", Guid = "{B}", V4 = "dhcp", V6 = "dhcp" });
            string text = f.Serialize();
            Assert.True(text.Contains("v4_user=1"), "isaret yazilir");
            Assert.False(text.Contains("v6_user"), "isaretsiz alan yazilmaz");
            var g = DnsBackupFile.Parse(text);
            Assert.True(g.Interfaces[0].V4User, "v4 isareti okunur");
            Assert.False(g.Interfaces[0].V6User, "v6 isaretsiz");
            Assert.False(g.Interfaces[1].V4User, "ikinci arayuz isaretsiz");
            // D9 oncesi yedek (isaret alani yok): bizim sunucular eskisi gibi DHCP'ye doner.
            var old = DnsBackupFile.Parse("# NewWRLDPI DNS yedegi\n[iface]\nname=Wi-Fi\nguid={A}\nv4=1.1.1.1\nv6=dhcp\n");
            Assert.NotNull(old, "eski bicim okunur");
            Assert.False(old.Interfaces[0].V4User, "eski bicim isaretsiz");
            Assert.Null(DnsBackup.RestorePlan(old, Up("Wi-Fi", "{A}"))[0].V4, "eski bicim: bizim -> dhcp");
        }

        private static void RestorePlanUserDns()
        {
            var b = new DnsBackupFile();
            b.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "8.8.8.8,1.1.1.1", V6 = "2606:4700:4700::1111", V4User = true, V6User = true });
            // Isaret elle eklenmis olsa bile yerel stub adresi geri yazilmaz.
            b.Interfaces.Add(new DnsIfaceBackup { Name = "Eth", Guid = "{B}", V4 = "127.0.0.1", V6 = "::1", V4User = true, V6User = true });
            var plan = DnsBackup.RestorePlan(b, Up("Wi-Fi", "{A}", "Eth", "{B}"));
            Assert.Equal(2, plan.Count, "iki adim");
            Assert.NotNull(plan[0].V4, "kullanicinin v4'u statik");
            Assert.Equal(2, plan[0].V4.Length, "iki sunucu");
            Assert.Equal("8.8.8.8", plan[0].V4[0], "sira korunur");
            Assert.NotNull(plan[0].V6, "kullanicinin v6'si statik");
            Assert.Null(plan[1].V4, "127.0.0.1 asla");
            Assert.Null(plan[1].V6, "::1 asla");
        }

        private static void RestorePlanNoHonor()
        {
            var b = new DnsBackupFile();
            b.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}", V4 = "1.1.1.1,1.0.0.1", V6 = "2606:4700:4700::1111", V4User = true, V6User = true });
            // Bizim sunuculara benzemeyen kullanici DNS'i otomatik yolda da korunur.
            b.Interfaces.Add(new DnsIfaceBackup { Name = "Eth", Guid = "{B}", V4 = "192.168.1.1", V6 = "dhcp" });
            var auto = DnsBackup.RestorePlan(b, Up("Wi-Fi", "{A}", "Eth", "{B}"), false);
            Assert.Equal(2, auto.Count, "iki adim");
            Assert.Null(auto[0].V4, "honorUserOurs=false: isaretli 1.1.1.1 -> dhcp");
            Assert.Null(auto[0].V6, "honorUserOurs=false: isaretli v6 -> dhcp");
            Assert.NotNull(auto[1].V4, "bizim olmayan statik korunur");
            Assert.Equal("192.168.1.1", auto[1].V4[0], "yerel DNS");
            var manual = DnsBackup.RestorePlan(b, Up("Wi-Fi", "{A}", "Eth", "{B}"), true);
            Assert.NotNull(manual[0].V4, "elle geri alma: isaretli liste yazilir");
            Assert.Equal("1.1.1.1", manual[0].V4[0], "sira korunur");
            var def = DnsBackup.RestorePlan(b, Up("Wi-Fi", "{A}", "Eth", "{B}"));
            Assert.NotNull(def[0].V4, "varsayilan asiri yukleme elle geri alma gibi");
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

        private const string CfTpl = "https://cloudflare-dns.com/dns-query";

        private static void DohRoundTrip()
        {
            var f = new DnsBackupFile { AppliedMode = "doh_windows" };
            f.DohRegs.Add(new DohRegBackup { Server = "1.1.1.1", Registered = true, Template = CfTpl, AutoUpgrade = false, UdpFallback = true });
            f.DohRegs.Add(new DohRegBackup { Server = "9.9.9.9", Registered = false });
            f.Interfaces.Add(new DnsIfaceBackup { Name = "Wi-Fi", Guid = "{A}" });
            string text = f.Serialize();
            Assert.True(text.Contains("doh=1.1.1.1|" + CfTpl + "|no|yes"), "satir yazilmali: " + text);
            Assert.True(text.Contains("doh=9.9.9.9|-"), "kayitsiz satir");
            var g = DnsBackupFile.Parse(text);
            Assert.NotNull(g, "ayristirilmali");
            Assert.Equal(2, g.DohRegs.Count, "iki kayit");
            DohRegBackup a = DnsBackup.FindDoh(g, "1.1.1.1");
            Assert.NotNull(a, "1.1.1.1");
            Assert.True(a.Registered && !a.AutoUpgrade && a.UdpFallback, "bayraklar korunur");
            Assert.Equal(CfTpl, a.Template, "sablon");
            Assert.False(DnsBackup.FindDoh(g, "9.9.9.9").Registered, "9.9.9.9 kayitsiz");
            Assert.Null(DnsBackup.FindDoh(g, "8.8.8.8"), "bilgi yok");
            Assert.Equal(1, g.Interfaces.Count, "arayuz bozulmaz");
            // D11 oncesi yedek: doh satiri yok.
            var old = DnsBackupFile.Parse("# NewWRLDPI DNS yedegi\napplied_mode=doh_windows\n[iface]\nname=Wi-Fi\nguid={A}\nv4=dhcp\n");
            Assert.NotNull(old, "eski bicim");
            Assert.Equal(0, old.DohRegs.Count, "eski bicimde DoH bilgisi yok");
        }

        private static void DohLineInvalid()
        {
            Assert.Null(DnsBackup.ParseDohLine("10.0.0.1|-"), "bilinmeyen sunucu");
            Assert.Null(DnsBackup.ParseDohLine("1.1.1.1|http://x/dns-query|no|no"), "https degil");
            Assert.Null(DnsBackup.ParseDohLine("1.1.1.1|" + CfTpl + "|belki|no"), "bayrak gecersiz");
            Assert.Null(DnsBackup.ParseDohLine("1.1.1.1|" + CfTpl), "eksik alan");
            Assert.Null(DnsBackup.ParseDohLine("1.1.1.1|https://a b/|no|no"), "bosluklu sablon");
            Assert.Null(DnsBackup.ParseDohLine(""), "bos");
            Assert.NotNull(DnsBackup.ParseDohLine("2606:4700:4700::1111|" + CfTpl + "|yes|no"), "IPv6 kabul");
        }

        private static void DohPlan()
        {
            var none = DnsBackup.DohRestorePlan(null);
            Assert.Equal(DnsBackup.DohServers.Length, none.Count, "her sunucu icin bir adim");
            foreach (var st in none) Assert.Null(st.Restore, "yedek yoksa hepsi silinir: " + st.Server);

            var f = new DnsBackupFile();
            f.DohRegs.Add(new DohRegBackup { Server = "1.1.1.1", Registered = true, Template = CfTpl });
            f.DohRegs.Add(new DohRegBackup { Server = "8.8.8.8", Registered = false });
            f.DohRegs.Add(new DohRegBackup { Server = "9.9.9.9", Registered = true, Template = "https://a\"b" });
            var plan = DnsBackup.DohRestorePlan(f);
            foreach (var st in plan)
            {
                if (st.Server == "1.1.1.1") { Assert.NotNull(st.Restore, "1.1.1.1 geri yazilir"); Assert.Equal(CfTpl, st.Restore.Template, "sablon"); }
                else Assert.Null(st.Restore, st.Server + " silinir");
            }
        }

        private static void DohMerge()
        {
            var fresh = new DnsBackupFile();
            fresh.DohRegs.Add(new DohRegBackup { Server = "1.1.1.1", Registered = true, Template = CfTpl });
            var m = DnsBackup.Merge(null, fresh);
            Assert.Equal(1, m.DohRegs.Count, "ilk yedek yeni goruntunun bilgisini alir");

            var existing = new DnsBackupFile();
            existing.DohRegs.Add(new DohRegBackup { Server = "1.1.1.1", Registered = false });
            var fresh2 = new DnsBackupFile();
            fresh2.DohRegs.Add(new DohRegBackup { Server = "1.1.1.1", Registered = true, Template = CfTpl, AutoUpgrade = true });
            m = DnsBackup.Merge(existing, fresh2);
            Assert.Equal(1, m.DohRegs.Count, "tek kayit");
            Assert.False(m.DohRegs[0].Registered, "eski yedekteki orijinal korunur (programin kaydi orijinal sayilmaz)");

            var legacy = new DnsBackupFile();   // D11 oncesi: bilgi yok
            m = DnsBackup.Merge(legacy, fresh2);
            Assert.Equal(0, m.DohRegs.Count, "D11 oncesi yedekte sonradan bilgi eklenmez");
        }
    }
}
