// NewWRLDPI - EngineOptions testleri (filtre metni ve ISP profilleri)
using System;
using System.Collections.Generic;

namespace NewWRLDPI.Tests
{
    internal static class EngineOptionsTests
    {
        public static void Register()
        {
            TestRunner.Add("BuildFilter: varsayilan portlar", Filter_Default);
            TestRunner.Add("BuildFilter: bos port listesi tum TCP", Filter_NoPorts);
            TestRunner.Add("BuildFilter: ipv6 acikken IPv4 + IPv6", Filter_IPv6);
            TestRunner.Add("BuildFilter: relay acikken loopback + Roblox araligi haric", Filter_RelayExclude);
            TestRunner.Add("BuildQuicFilter: giden UDP 443", Filter_Quic);
            TestRunner.Add("ForProfile: bilinen profiller", Profile_Known);
            TestRunner.Add("ForProfile: bilinmeyen / null profil Genel ayarlari", Profile_Unknown);
            TestRunner.Add("ForProfile: KnownProfiles listesindeki her ad taninir", Profile_ListConsistent);
        }

        private static string Join(List<int> l)
        {
            var parts = new List<string>();
            foreach (int i in l) parts.Add(i.ToString());
            return string.Join(",", parts);
        }

        private static void Filter_Default()
        {
            var o = new EngineOptions();
            Assert.Equal("outbound and ip and tcp and tcp.PayloadLength > 0 and (tcp.DstPort == 80 or tcp.DstPort == 443)",
                o.BuildFilter(), "varsayilan filtre");
        }

        private static void Filter_RelayExclude()
        {
            var o = new EngineOptions();
            string def = o.BuildFilter();
            Assert.True(def.IndexOf("128.116") < 0, "varsayilan: haric tutma yok");
            o.ExcludeRelayTraffic = true;
            string f = o.BuildFilter();
            // Relay'in kendi trafigi motorca bolunmesin: loopback (127/8) + Roblox araligi (128.116/16) + DoH ucu.
            Assert.True(f.IndexOf("127.0.0.0") >= 0 && f.IndexOf("127.255.255.255") >= 0, "loopback haric: " + f);
            Assert.True(f.IndexOf("128.116.0.0") >= 0 && f.IndexOf("128.116.255.255") >= 0, "Roblox araligi haric: " + f);
            Assert.True(f.IndexOf("104.16.248.249") >= 0, "DoH ucu haric: " + f);
            Assert.True(f.IndexOf("(tcp.DstPort == 80 or tcp.DstPort == 443)") >= 0, "port kismi korunur");
            // WinDivert 2.x filtre dili "not (...)", ">=/<=" ve CIDR bicimlerini REDDEDER (gercek DLL ile
            // WinDivertHelperCompileFilter uzerinden dogrulandi: hata 87). Yalnizca
            // "(ip.DstAddr < X or ip.DstAddr > Y)" (De Morgan) ve "!=" derlenir.
            Assert.True(f.IndexOf("not (") < 0, "gecersiz 'not (...)' bicimi kullanilmamali: " + f);
            Assert.True(f.IndexOf(">=") < 0 && f.IndexOf("<=") < 0, "gecersiz >=/<= kullanilmamali: " + f);
            Assert.True(f.IndexOf("/8") < 0 && f.IndexOf("/16") < 0, "CIDR kullanilmamali: " + f);
            Assert.True(f.IndexOf("ip.DstAddr < 127.0.0.0 or ip.DstAddr > 127.255.255.255") >= 0, "loopback De Morgan bicimi: " + f);
            Assert.True(f.IndexOf("ip.DstAddr < 128.116.0.0 or ip.DstAddr > 128.116.255.255") >= 0, "Roblox De Morgan bicimi: " + f);
        }

        private static void Filter_NoPorts()
        {
            var o = new EngineOptions();
            o.Ports = new List<int>();
            Assert.Equal("outbound and ip and tcp and tcp.PayloadLength > 0 and tcp", o.BuildFilter(), "portsuz filtre");
        }

        private static void Filter_IPv6()
        {
            var o = new EngineOptions();
            Assert.True(!o.HandleIPv6, "IPv6 isleme varsayilan kapali");
            o.HandleIPv6 = true;
            Assert.Equal("outbound and (ip or ipv6) and tcp and tcp.PayloadLength > 0 and (tcp.DstPort == 80 or tcp.DstPort == 443)",
                o.BuildFilter(), "ipv6 filtresi");
            Assert.True(o.Describe().EndsWith("  ipv6"), "Describe ipv6 notu");
        }

        private static void Filter_Quic()
        {
            Assert.Equal("outbound and udp and udp.DstPort == 443", new EngineOptions().BuildQuicFilter(), "QUIC filtresi");
        }

        private static void Check(string name, SplitMode mode, string positions)
        {
            var o = EngineOptions.ForProfile(name);
            Assert.Equal(name, o.ProfileName, name + ": profil adi");
            Assert.Equal((int)mode, (int)o.Mode, name + ": mod");
            Assert.Equal(positions, Join(o.FixedSplitPositions), name + ": sabit pozisyonlar");
        }

        private static void Profile_Known()
        {
            Check("Turkcell", SplitMode.Both, "1,2");
            Check("superonline", SplitMode.Both, "1,2");
            Check("Türk Telekom", SplitMode.Both, "1");
            Check("TTNET", SplitMode.Both, "1");
            Check("Vodafone", SplitMode.Both, "2");
            var v = EngineOptions.ForProfile("Vodafone");
            Assert.Equal((int)(FakeMethod.BadSeq | FakeMethod.BadChecksum), (int)v.FakeMethods, "Vodafone: sahte yontemler");
            Assert.True(v.ReverseFrag, "Vodafone: ters sirali bolme");
            Check("Turknet", SplitMode.SniBased, "1");
            Check("  türknet ", SplitMode.SniBased, "1");
        }

        private static void Profile_Unknown()
        {
            Check("Genel", SplitMode.Both, "1");
            Check("bilinmeyen-isp", SplitMode.Both, "1");
            var o = EngineOptions.ForProfile(null);
            Assert.Equal((int)SplitMode.Both, (int)o.Mode, "null: mod");
            Assert.Equal("1", Join(o.FixedSplitPositions), "null: sabit pozisyonlar");
            // Diger varsayilanlar
            Assert.True(o.FakeDesync, "sahte paket varsayilan acik");
            Assert.Equal(5, o.FakeTtl, "varsayilan TTL");
            Assert.True(o.BlockQuic, "QUIC engeli varsayilan acik");
            Assert.True(o.OnlyHandshake, "yalnizca el sikisma varsayilan acik");
        }

        private static void Profile_ListConsistent()
        {
            foreach (string name in EngineOptions.KnownProfiles)
            {
                var o = EngineOptions.ForProfile(name);
                Assert.Equal(name, o.ProfileName, "profil adi korunmali");
                Assert.True(o.FixedSplitPositions.Count > 0, name + ": en az bir sabit pozisyon");
            }
        }
    }
}
