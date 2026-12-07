// NewWRLDPI - Otomatik TTL testleri (M3)
using System;

namespace NewWRLDPI.Tests
{
    internal static class AutoTtlTests
    {
        public static void Register()
        {
            TestRunner.Add("AutoTtl.EstimateHops: 64/128/255 baslangic TTL'i", EstimateHops);
            TestRunner.Add("AutoTtl.ComputeFakeTtl: atlama - 2, ust sinir, yakin sunucu 0", ComputeFakeTtl);
            TestRunner.Add("AutoTtlTable: IPv4 SYN-ACK kaydi giden pakette bulunur", Table_IPv4);
            TestRunner.Add("AutoTtlTable: IPv6 SYN-ACK kaydi giden pakette bulunur", Table_IPv6);
            TestRunner.Add("AutoTtlTable: SYN-ACK olmayan / kisa / bozuk paket kaydedilmez", Table_Rejects);
            TestRunner.Add("AutoTtlTable: suresi dolan kayit silinir", Table_Expire);
            TestRunner.Add("EngineOptions: auto_ttl filtresi ve Describe", Options);
            TestRunner.Add("AppConfig: auto_ttl okunur/yazilir/motora gecer, varsayilan kapali", Config);
        }

        // Sunucudan gelen SYN-ACK: test paketinin adresleri yer degistirir.
        private static byte[] SynAckV4(int ttl)
        {
            byte[] p = TestPackets.IPv4Tcp(new byte[0], 443, 1000, 0, 0);
            for (int i = 0; i < 4; i++)
            {
                byte t = p[12 + i]; p[12 + i] = p[16 + i]; p[16 + i] = t;
            }
            p[8] = (byte)ttl;
            p[20 + 13] = 0x12;   // SYN + ACK
            return p;
        }

        private static byte[] SynAckV6(int hopLimit)
        {
            byte[] p = TestPackets.IPv6Tcp(new byte[0], 443, 1000);
            for (int i = 0; i < 16; i++)
            {
                byte t = p[8 + i]; p[8 + i] = p[24 + i]; p[24 + i] = t;
            }
            p[7] = (byte)hopLimit;
            p[40 + 13] = 0x12;
            return p;
        }

        private static void EstimateHops()
        {
            Assert.Equal(10, AutoTtl.EstimateHops(54), "64-54");
            Assert.Equal(0, AutoTtl.EstimateHops(64), "64-64");
            Assert.Equal(13, AutoTtl.EstimateHops(115), "128-115");
            Assert.Equal(15, AutoTtl.EstimateHops(240), "255-240");
            Assert.Equal(-1, AutoTtl.EstimateHops(0), "0 gecersiz");
            Assert.Equal(-1, AutoTtl.EstimateHops(300), "300 gecersiz");
        }

        private static void ComputeFakeTtl()
        {
            Assert.Equal(8, AutoTtl.ComputeFakeTtl(54), "10 atlama -> 8");
            Assert.Equal(AutoTtl.MaxTtl, AutoTtl.ComputeFakeTtl(110), "18 atlama -> ust sinir");
            Assert.Equal(2, AutoTtl.ComputeFakeTtl(60), "4 atlama -> 2");
            Assert.Equal(0, AutoTtl.ComputeFakeTtl(61), "3 atlama -> yakin, gonderme");
            Assert.Equal(0, AutoTtl.ComputeFakeTtl(64), "0 atlama -> gonderme");
            Assert.Equal(0, AutoTtl.ComputeFakeTtl(0), "gecersiz -> gonderme");
        }

        private static void Table_IPv4()
        {
            var t = new AutoTtlTable();
            byte[] sa = SynAckV4(51);
            Assert.True(t.Observe(sa, sa.Length, false, 1000), "SYN-ACK kaydedilmeli");
            byte[] hello = TestPackets.IPv4Tcp(TestPackets.ClientHello("discord.com", 0, false), 443, 1001, 0, 0);
            int ttl;
            Assert.True(t.TryGet(hello, hello.Length, false, 2000, out ttl), "giden pakette bulunmali");
            Assert.Equal(51, ttl, "gozlenen TTL");
            // Baska hedef adres bulunmamali.
            hello[19] ^= 0xFF;
            Assert.False(t.TryGet(hello, hello.Length, false, 2000, out ttl), "farkli adres");
        }

        private static void Table_IPv6()
        {
            var t = new AutoTtlTable();
            byte[] sa = SynAckV6(118);
            Assert.True(t.Observe(sa, sa.Length, true, 5), "IPv6 SYN-ACK kaydedilmeli");
            byte[] hello = TestPackets.IPv6Tcp(TestPackets.ClientHello("discord.com", 0, false), 443, 1001);
            int ttl;
            Assert.True(t.TryGet(hello, hello.Length, true, 6, out ttl), "IPv6 giden pakette bulunmali");
            Assert.Equal(118, ttl, "hop limit");
            Assert.False(t.TryGet(hello, hello.Length, false, 6, out ttl), "IPv4 diye okunmamali");
        }

        private static void Table_Rejects()
        {
            var t = new AutoTtlTable();
            byte[] data = TestPackets.IPv4Tcp(new byte[] { 1, 2, 3 }, 443, 1, 0, 0); // PSH+ACK
            Assert.False(t.Observe(data, data.Length, false, 0), "SYN-ACK degil");
            byte[] sa = SynAckV4(50);
            Assert.False(t.Observe(sa, 25, false, 0), "TCP bayraklari kesik");
            Assert.False(t.Observe(sa, sa.Length + 10, false, 0), "len dizi disinda");
            Assert.False(t.Observe(null, 0, false, 0), "null");
            Assert.False(t.Observe(sa, sa.Length, true, 0), "IPv4 paketi IPv6 diye");
            byte[] udp = SynAckV4(50); udp[9] = 17;
            Assert.False(t.Observe(udp, udp.Length, false, 0), "TCP degil");
            Assert.Equal(0, t.Count, "tablo bos kalmali");
            int ttl;
            Assert.False(t.TryGet(new byte[10], 10, false, 0, out ttl), "kisa giden paket");
        }

        private static void Table_Expire()
        {
            var t = new AutoTtlTable();
            byte[] sa = SynAckV4(50);
            t.Observe(sa, sa.Length, false, 100);
            byte[] hello = TestPackets.IPv4Tcp(TestPackets.ClientHello("a.com", 0, false), 443, 1, 0, 0);
            int ttl;
            Assert.True(t.TryGet(hello, hello.Length, false, 100 + AutoTtlTable.ExpireMs, out ttl), "sinirda gecerli");
            Assert.False(t.TryGet(hello, hello.Length, false, 101 + AutoTtlTable.ExpireMs, out ttl), "suresi dolmus");
            Assert.Equal(0, t.Count, "dolan kayit silinmeli");
            // TickCount tasmasi: int.MaxValue civarinda kaydedilip negatife donunce gecerli kalmali.
            t.Observe(sa, sa.Length, false, int.MaxValue - 10);
            Assert.True(t.TryGet(hello, hello.Length, false, int.MinValue + 10, out ttl), "tasmada gecerli");
        }

        private static void Options()
        {
            var o = new EngineOptions();
            Assert.False(o.AutoTtl, "varsayilan kapali");
            Assert.Equal("inbound and ip and tcp and tcp.Syn and tcp.Ack and (tcp.SrcPort == 80 or tcp.SrcPort == 443)",
                o.BuildAutoTtlFilter(), "IPv4 filtre");
            o.HandleIPv6 = true;
            Assert.True(o.BuildAutoTtlFilter().StartsWith("inbound and (ip or ipv6) and"), "IPv6 filtre");
            o.FakeMethods = FakeMethod.Ttl;
            Assert.True(o.Describe().IndexOf("(TTL=5)") >= 0, "kapaliyken sabit TTL: " + o.Describe());
            o.AutoTtl = true;
            Assert.True(o.Describe().IndexOf("(TTL=oto, yedek 5)") >= 0, "acikken oto: " + o.Describe());
        }

        private static void Config()
        {
            var d = AppConfig.FromLines(new string[0]);
            Assert.False(d.AutoTtl, "varsayilan kapali");
            Assert.False(d.ToEngineOptions().AutoTtl, "motor varsayilan kapali");
            var c = AppConfig.FromLines(new[] { "auto_ttl=1" });
            Assert.True(c.AutoTtl, "auto_ttl=1 okunur");
            Assert.True(c.ToEngineOptions().AutoTtl, "motora gecer");
            string all = string.Join("\n", c.ToLines().ToArray());
            Assert.True(all.IndexOf("auto_ttl=1") >= 0, "yazilir: " + all);
            Assert.True(AppConfig.FromLines(c.ToLines()).AutoTtl, "gidis-donus");
        }
    }
}
