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

        private static void Filter_NoPorts()
        {
            var o = new EngineOptions();
            o.Ports = new List<int>();
            Assert.Equal("outbound and ip and tcp and tcp.PayloadLength > 0 and tcp", o.BuildFilter(), "portsuz filtre");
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
            Check("Vodafone", SplitMode.Both, "1,3");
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
