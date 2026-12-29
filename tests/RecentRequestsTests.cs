// NewWRLDPI - Son istek tablosu testleri (M7 takibi)
using System;

namespace NewWRLDPI.Tests
{
    internal static class RecentRequestsTests
    {
        public static void Register()
        {
            TestRunner.Add("RecentRequests: istekten sonra ayni akisa gelen RST taninir (M7)", SameFlow);
            TestRunner.Add("RecentRequests: baska port / adres / istek yok -> taninmaz", OtherFlow);
            TestRunner.Add("RecentRequests: pencere dolunca ve TickCount tasmasinda dogru", Window);
            TestRunner.Add("RecentRequests: kapasite sinirli, IPv6 / bozuk pakette cokmez", Bounds);
        }

        // Giden paketin yanitini uretir: adresler ve portlar yer degistirir, RST+ACK, kimlik 0.
        private static byte[] Reply(byte[] outbound)
        {
            var p = new byte[40];
            p[0] = 0x45;
            p[3] = 40;
            p[8] = 60;
            p[9] = 6;
            int ipHdr = (outbound[0] & 0x0F) * 4;
            Array.Copy(outbound, 16, p, 12, 4);
            Array.Copy(outbound, 12, p, 16, 4);
            p[20] = outbound[ipHdr + 2]; p[21] = outbound[ipHdr + 3];
            p[22] = outbound[ipHdr]; p[23] = outbound[ipHdr + 1];
            p[32] = 0x50;
            p[33] = 0x14;
            return p;
        }

        private static byte[] Hello(int dstPort)
        {
            return TestPackets.IPv4Tcp(TestPackets.ClientHello("discord.com", 32, false), dstPort, 1000, 0, 0);
        }

        private static void SameFlow()
        {
            var t = new RecentRequestTable();
            var o = Hello(443);
            Assert.True(t.Remember(o, o.Length, 1000), "kayit");
            var r = Reply(o);
            Assert.True(t.IsRecent(r, r.Length, 1500), "ayni akis 0,5 sn sonra");
            Assert.True(t.IsRecent(r, r.Length, 1000 + RecentRequestTable.WindowMs), "pencere siniri dahil");
            // IP secenekli giden paket de ayni anahtari uretir.
            var t2 = new RecentRequestTable();
            var oo = TestPackets.IPv4Tcp(TestPackets.Ascii("GET / HTTP/1.1\r\n"), 80, 1, 2, 4);
            t2.Remember(oo, oo.Length, 5);
            var rr = Reply(oo);
            Assert.True(t2.IsRecent(rr, rr.Length, 6), "IP/TCP secenekli giden paket");
        }

        private static void OtherFlow()
        {
            var t = new RecentRequestTable();
            var o = Hello(443);
            var r = Reply(o);
            Assert.False(t.IsRecent(r, r.Length, 1000), "istek yokken");
            t.Remember(o, o.Length, 1000);

            var otherPort = (byte[])r.Clone();
            otherPort[23] ^= 1;                       // yerel port farkli
            Assert.False(t.IsRecent(otherPort, otherPort.Length, 1001), "farkli yerel port");
            var otherRemotePort = (byte[])r.Clone();
            otherRemotePort[21] = 80;                 // uzak port 80
            Assert.False(t.IsRecent(otherRemotePort, otherRemotePort.Length, 1001), "farkli uzak port");
            var otherAddr = (byte[])r.Clone();
            otherAddr[15] ^= 1;                       // uzak adres farkli
            Assert.False(t.IsRecent(otherAddr, otherAddr.Length, 1001), "farkli uzak adres");
            // Giden paketi gelen gibi sormak eslesmemeli (yon karismaz).
            Assert.False(t.IsRecent(o, o.Length, 1001), "giden paket yon olarak gelen degil");
        }

        private static void Window()
        {
            var t = new RecentRequestTable();
            var o = Hello(443);
            var r = Reply(o);
            t.Remember(o, o.Length, 1000);
            Assert.False(t.IsRecent(r, r.Length, 1001 + RecentRequestTable.WindowMs), "pencere disi");
            Assert.Equal(0, t.Count, "suresi dolan kayit silinir");
            Assert.False(t.IsRecent(r, r.Length, 1500), "silindikten sonra yine taninmaz");

            // TickCount int.MaxValue -> int.MinValue tasmasi.
            t.Remember(o, o.Length, int.MaxValue - 100);
            Assert.True(t.IsRecent(r, r.Length, unchecked(int.MaxValue + 500)), "tasma sonrasi 0,6 sn");
            // Saat geri gitmis gibi (negatif yas): taninmaz.
            t.Remember(o, o.Length, 5000);
            Assert.False(t.IsRecent(r, r.Length, 4000), "negatif yas");
        }

        private static void Bounds()
        {
            var t = new RecentRequestTable();
            var o = Hello(443);
            for (int i = 0; i < RecentRequestTable.Capacity + 10; i++)
            {
                o[20] = (byte)(i >> 8); o[21] = (byte)i;  // yerel port
                o[16] = (byte)(i >> 16);
                t.Remember(o, o.Length, 1);
            }
            Assert.True(t.Count <= RecentRequestTable.Capacity, "kapasite asilmaz");

            var v6 = TestPackets.IPv6Tcp(TestPackets.Ascii("GET / HTTP/1.1\r\n"), 80, 1);
            Assert.False(t.Remember(v6, v6.Length, 1), "IPv6 kaydedilmez");
            Assert.False(t.IsRecent(v6, v6.Length, 1), "IPv6 sorgusu false");
            Assert.False(t.Remember(null, 0, 1), "null");
            Assert.False(t.Remember(new byte[39], 39, 1), "kisa");
            var udp = Hello(443); udp[9] = 17;
            Assert.False(t.Remember(udp, udp.Length, 1), "TCP disi");
            var badIhl = Hello(443); badIhl[0] = 0x4F;    // 60 baytlik IP basligi, port alani sinira yakin
            ulong k;
            RecentRequestTable.FlowKey(badIhl, 40, true, out k);   // cokmemeli
            Assert.False(RecentRequestTable.FlowKey(badIhl, 40, true, out k), "IHL sinir disi");
            Assert.False(t.IsRecent(Hello(443), 1000, 1), "len > dizi");

            var rnd = new Random(7);
            for (int i = 0; i < 2000; i++)
            {
                var b = new byte[rnd.Next(0, 80)];
                rnd.NextBytes(b);
                if (b.Length > 0) b[0] = (byte)(0x40 | (b[0] & 0x0F));
                t.Remember(b, b.Length, i);
                t.IsRecent(b, b.Length + rnd.Next(0, 3), i);
            }
        }
    }
}
