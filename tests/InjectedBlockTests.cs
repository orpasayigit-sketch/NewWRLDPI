// NewWRLDPI - Gelen sahte RST / HTTP 30x sezgisi testleri (M7)
using System;

namespace NewWRLDPI.Tests
{
    internal static class InjectedBlockTests
    {
        public static void Register()
        {
            TestRunner.Add("LooksLikeInjectedBlock: kucuk IP kimlikli RST dusurulur (M7)", Rst_LowId);
            TestRunner.Add("LooksLikeInjectedBlock: buyuk IP kimlikli RST gecer", Rst_HighId);
            TestRunner.Add("LooksLikeInjectedBlock: yerel / ozel kaynaktan RST gecer", Rst_LocalSource);
            TestRunner.Add("LooksLikeInjectedBlock: 80/443 disi kaynak port gecer", Rst_OtherPort);
            TestRunner.Add("LooksLikeInjectedBlock: port 80 HTTP 302 dusurulur, 200 gecer", Http_Redirect);
            TestRunner.Add("LooksLikeInjectedBlock: port 443'te HTTP metni sayilmaz", Http_On443);
            TestRunner.Add("LooksLikeInjectedBlock: RST'siz bos ACK / kesik yuk gecer", Plain_Ack);
            TestRunner.Add("LooksLikeInjectedBlock: IPv6, TCP disi, kisa ve bozuk paket gecer", Malformed);
            TestRunner.Add("LooksLikeInjectedBlock: rastgele baytlarda cokmez", Fuzz);
            TestRunner.Add("BuildInjectedFilter: ayni kosullar, >=/<= ve CIDR yok", Filter_Text);
        }

        // Gelen IPv4 + TCP paketi: kaynak a.b.c.d:srcPort -> 192.168.1.10:50000.
        private static byte[] Inbound(byte a, byte b, int srcPort, int ipId, byte tcpFlags, byte[] payload)
        {
            if (payload == null) payload = new byte[0];
            int total = 40 + payload.Length;
            var p = new byte[total];
            p[0] = 0x45;
            p[2] = (byte)(total >> 8); p[3] = (byte)total;
            p[4] = (byte)(ipId >> 8); p[5] = (byte)ipId;
            p[6] = 0x40;
            p[8] = 60;
            p[9] = 6;
            p[12] = a; p[13] = b; p[14] = 10; p[15] = 20;
            p[16] = 192; p[17] = 168; p[18] = 1; p[19] = 10;
            p[20] = (byte)(srcPort >> 8); p[21] = (byte)srcPort;
            p[22] = 0xC3; p[23] = 0x50;          // 50000
            p[32] = 0x50;                        // veri ofseti 5 sozcuk
            p[33] = tcpFlags;
            p[34] = 0xFF; p[35] = 0xFF;
            Array.Copy(payload, 0, p, 40, payload.Length);
            return p;
        }

        private const byte Ack = 0x10;
        private const byte RstAck = 0x14;
        private const byte PshAck = 0x18;

        private static bool Check(byte[] p)
        {
            return PacketUtils.LooksLikeInjectedBlock(p, p.Length);
        }

        private static void Rst_LowId()
        {
            Assert.True(Check(Inbound(162, 159, 443, 0, RstAck, null)), "443 RST, kimlik 0");
            Assert.True(Check(Inbound(162, 159, 443, 1, 0x04, null)), "443 yalin RST, kimlik 1");
            Assert.True(Check(Inbound(162, 159, 80, 15, RstAck, null)), "80 RST, kimlik 15");
        }

        private static void Rst_HighId()
        {
            Assert.False(Check(Inbound(162, 159, 443, 16, RstAck, null)), "kimlik 16");
            Assert.False(Check(Inbound(162, 159, 443, 0x1234, RstAck, null)), "kimlik 0x1234");
            Assert.False(Check(Inbound(162, 159, 443, 0x0100, RstAck, null)), "kimlik 0x0100 (yuksek bayt)");
        }

        private static void Rst_LocalSource()
        {
            Assert.False(Check(Inbound(127, 0, 443, 0, RstAck, null)), "127/8 (yerel relay)");
            Assert.False(Check(Inbound(10, 1, 80, 0, RstAck, null)), "10/8");
            Assert.False(Check(Inbound(192, 168, 80, 0, RstAck, null)), "192.168/16 (modem)");
            Assert.False(Check(Inbound(172, 16, 443, 0, RstAck, null)), "172.16/12 alt sinir");
            Assert.False(Check(Inbound(172, 31, 443, 0, RstAck, null)), "172.16/12 ust sinir");
            Assert.True(Check(Inbound(172, 32, 443, 0, RstAck, null)), "172.32 genel adres");
            Assert.False(Check(Inbound(169, 254, 443, 0, RstAck, null)), "169.254/16");
            Assert.False(Check(Inbound(0, 0, 443, 0, RstAck, null)), "0/8");
        }

        private static void Rst_OtherPort()
        {
            Assert.False(Check(Inbound(162, 159, 8443, 0, RstAck, null)), "8443");
            Assert.False(Check(Inbound(162, 159, 53, 0, RstAck, null)), "53");
        }

        private static void Http_Redirect()
        {
            byte[] r302 = TestPackets.Ascii("HTTP/1.1 302 Found\r\nLocation: http://uyari.example/\r\n\r\n");
            byte[] r301 = TestPackets.Ascii("HTTP/1.0 301 Moved\r\n\r\n");
            byte[] r200 = TestPackets.Ascii("HTTP/1.1 200 OK\r\n\r\n");
            byte[] r404 = TestPackets.Ascii("HTTP/1.1 404 Not Found\r\n\r\n");
            Assert.True(Check(Inbound(162, 159, 80, 0, PshAck, r302)), "302");
            Assert.True(Check(Inbound(162, 159, 80, 3, PshAck, r301)), "301 (HTTP/1.0)");
            Assert.False(Check(Inbound(162, 159, 80, 0, PshAck, r200)), "200");
            Assert.False(Check(Inbound(162, 159, 80, 0, PshAck, r404)), "404");
            Assert.False(Check(Inbound(162, 159, 80, 0x4000, PshAck, r302)), "302 ama buyuk kimlik");
            Assert.False(Check(Inbound(192, 168, 80, 0, PshAck, r302)), "302 ama modemden");
            Assert.False(Check(Inbound(162, 159, 80, 0, PshAck, TestPackets.Ascii("http/1.1 302 x"))), "kucuk harf");
        }

        private static void Http_On443()
        {
            byte[] r302 = TestPackets.Ascii("HTTP/1.1 302 Found\r\n\r\n");
            Assert.False(Check(Inbound(162, 159, 443, 0, PshAck, r302)), "443'te yuk denetlenmez");
        }

        private static void Plain_Ack()
        {
            Assert.False(Check(Inbound(162, 159, 443, 0, Ack, null)), "bos ACK");
            Assert.False(Check(Inbound(162, 159, 80, 0, PshAck, TestPackets.Ascii("HTTP/1.1 3"))), "kesik durum kodu");
        }

        private static void Malformed()
        {
            Assert.False(PacketUtils.LooksLikeInjectedBlock(null, 40), "null");
            var p = Inbound(162, 159, 443, 0, RstAck, null);
            Assert.False(PacketUtils.LooksLikeInjectedBlock(p, 39), "39 bayt");
            Assert.True(PacketUtils.LooksLikeInjectedBlock(p, 1000), "len paketten buyukse kirpilir");

            var v6 = (byte[])p.Clone(); v6[0] = 0x60;
            Assert.False(Check(v6), "IPv6 surumu");
            var udp = (byte[])p.Clone(); udp[9] = 17;
            Assert.False(Check(udp), "UDP");
            var badIhl = (byte[])p.Clone(); badIhl[0] = 0x44;
            Assert.False(Check(badIhl), "IHL < 5");
            var bigIhl = (byte[])p.Clone(); bigIhl[0] = 0x4F;
            Assert.False(Check(bigIhl), "IHL 60 bayt, paket 40");
            var shortTotal = (byte[])p.Clone(); shortTotal[2] = 0; shortTotal[3] = 30;
            Assert.False(Check(shortTotal), "IP toplam uzunlugu TCP basligini kapsamiyor");

            byte[] r302 = TestPackets.Ascii("HTTP/1.1 302 Found\r\n\r\n");
            var badOff = Inbound(162, 159, 80, 0, PshAck, r302); badOff[32] = 0x40;
            Assert.False(Check(badOff), "TCP veri ofseti < 20");
            var hugeOff = Inbound(162, 159, 80, 0, PshAck, r302); hugeOff[32] = 0xF0;
            Assert.False(Check(hugeOff), "TCP veri ofseti yukun otesinde");
        }

        private static void Fuzz()
        {
            var rnd = new Random(7);
            for (int i = 0; i < 3000; i++)
            {
                var b = new byte[rnd.Next(0, 120)];
                rnd.NextBytes(b);
                if (b.Length > 0 && (i & 1) == 0) b[0] = 0x45;
                if (b.Length > 9 && (i & 2) == 0) b[9] = 6;
                PacketUtils.LooksLikeInjectedBlock(b, rnd.Next(0, 200));
            }
            Assert.True(true, "cokme yok");
        }

        private static void Filter_Text()
        {
            string f = new EngineOptions().BuildInjectedFilter();
            Assert.True(f.StartsWith("inbound and ip and tcp and ip.Id < 16 "), "yon, IPv4 ve kimlik: " + f);
            Assert.True(f.IndexOf("(tcp.SrcPort == 443 or tcp.SrcPort == 80)") >= 0, "kaynak portlar: " + f);
            Assert.True(f.IndexOf("tcp.Rst") >= 0, "RST: " + f);
            Assert.True(f.IndexOf("ip.SrcAddr < 127.0.0.0 or ip.SrcAddr > 127.255.255.255") >= 0, "loopback haric: " + f);
            Assert.True(f.IndexOf("ip.SrcAddr < 172.16.0.0 or ip.SrcAddr > 172.31.255.255") >= 0, "172.16/12 haric: " + f);
            Assert.True(f.IndexOf("ip.SrcAddr < 192.168.0.0 or ip.SrcAddr > 192.168.255.255") >= 0, "192.168/16 haric: " + f);
            Assert.True(f.IndexOf(">=") < 0 && f.IndexOf("<=") < 0, ">=/<= yok: " + f);
            Assert.True(f.IndexOf("not (") < 0 && f.IndexOf("/8") < 0, "not/CIDR yok: " + f);
            Assert.True(f.IndexOf("ipv6") < 0, "yalnizca IPv4: " + f);
            // Varsayilan motorda kapali; Describe yalnizca aciksa not duser.
            var o = new EngineOptions();
            Assert.False(o.DropInjected, "varsayilan kapali");
            Assert.True(o.Describe().IndexOf("rst-suz") < 0, "kapaliyken Describe notu yok");
            o.DropInjected = true;
            Assert.True(o.Describe().EndsWith("  rst-suz"), "Describe notu");
        }
    }
}
