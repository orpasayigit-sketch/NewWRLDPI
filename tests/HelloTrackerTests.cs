// NewWRLDPI - Cok segmentli ClientHello (M2) testleri: HelloTracker,
// PacketUtils.FindSniIn / TlsRecordLength / BuildFakeSegment
using System;
using System.Collections.Generic;

namespace NewWRLDPI.Tests
{
    internal static class HelloTrackerTests
    {
        private const string Sni = "discord.com";
        private const int Pad = 1200;     // SNI'den once ~1,2 KB key_share (ML-KEM benzeri)
        private const uint Seq0 = 0xFFFFFF00; // 2^32 sarmasini da dener

        public static void Register()
        {
            TestRunner.Add("FindSniIn: tek pakette FindSniPosition ile ayni", SniIn_SameAsPacket);
            TestRunner.Add("FindSniIn: gecersiz argumanlarda -1", SniIn_BadArgs);
            TestRunner.Add("TlsRecordLength: tam ve kesik ClientHello", RecordLength);
            TestRunner.Add("HelloTracker: tek segmentlik ClientHello saklanmaz", Tracker_SingleSegment);
            TestRunner.Add("HelloTracker: SNI ilk segmentteyse saklanmaz", Tracker_SniInFirst);
            TestRunner.Add("HelloTracker: SNI ikinci segmentte bulunur (IPv4)", Tracker_TwoSegments);
            TestRunner.Add("HelloTracker: SNI ikinci segmentte bulunur (IPv6)", Tracker_TwoSegmentsIPv6);
            TestRunner.Add("HelloTracker: SNI ucuncu segmentte bulunur", Tracker_ThreeSegments);
            TestRunner.Add("HelloTracker: ad segment basinda (konum 0)", Tracker_NameAtBoundary);
            TestRunner.Add("HelloTracker: SNI uzanti basligi bolunmus", Tracker_ExtHeaderSplit);
            TestRunner.Add("HelloTracker: yanlis sira no / baska akis eslesmez", Tracker_WrongSeqOrFlow);
            TestRunner.Add("HelloTracker: suresi dolan kayit atilir", Tracker_Expire);
            TestRunner.Add("HelloTracker: akis sayisi sinirli", Tracker_MaxFlows);
            TestRunner.Add("HelloTracker: SNI'siz uzun ClientHello kaydi kapanir", Tracker_NoSni);
            TestRunner.Add("BuildFakeSegment: gecersiz konumda null", FakeSeg_BadArgs);
            TestRunner.Add("BuildFakeSegment: devam segmentinde ad degisir", FakeSeg_Continuation);
        }

        // ---------------------------------------------------------------
        // Yardimcilar

        private static byte[] BigHello()
        {
            return TestPackets.ClientHello(Sni, 32, true, Pad);
        }

        // ClientHello'yu verilen yuk-ici kesimlerde TCP segmentlerine ayir.
        private static List<byte[]> Segments(byte[] hello, int[] cuts, bool ipv6, int srcPort)
        {
            var list = new List<byte[]>();
            int start = 0;
            var bounds = new List<int>(cuts);
            bounds.Add(hello.Length);
            foreach (int b in bounds)
            {
                var part = new byte[b - start];
                Array.Copy(hello, start, part, 0, part.Length);
                uint seq = unchecked(Seq0 + (uint)start);
                byte[] pkt = ipv6 ? TestPackets.IPv6Tcp(part, 443, seq) : TestPackets.IPv4Tcp(part, 443, seq, 0, 0);
                int tcpOff = ipv6 ? 40 : 20;
                pkt[tcpOff] = (byte)(srcPort >> 8);
                pkt[tcpOff + 1] = (byte)srcPort;
                list.Add(pkt);
                start = b;
            }
            return list;
        }

        private static ParsedPacket P(byte[] pkt, bool ipv6)
        {
            var p = PacketUtils.Parse(pkt, pkt.Length, ipv6);
            Assert.True(p.IsValid, "ornek segment ayristirilamadi");
            return p;
        }

        private static int NameIndex(byte[] hello)
        {
            int i = TestPackets.IndexOf(hello, TestPackets.Ascii(Sni), 0);
            Assert.True(i > 0, "ornek ClientHello'da ad yok");
            return i;
        }

        // ---------------------------------------------------------------

        private static void SniIn_SameAsPacket()
        {
            byte[] hello = TestPackets.ClientHello(Sni, 32, true);
            byte[] pkt = TestPackets.IPv4Tcp(hello, 443, 1, 0, 0);
            var p = P(pkt, false);
            int nl1, nl2;
            int a = PacketUtils.FindSni(pkt, p, out nl1);
            int b = PacketUtils.FindSniIn(hello, 0, hello.Length, out nl2);
            Assert.Equal(NameIndex(hello), a, "paket ofseti");
            Assert.Equal(a, b, "tampon ofseti");
            Assert.Equal(Sni.Length, nl2, "ad uzunlugu");
        }

        private static void SniIn_BadArgs()
        {
            int nl;
            Assert.Equal(-1, PacketUtils.FindSniIn(null, 0, 10, out nl), "null tampon");
            byte[] hello = BigHello();
            Assert.Equal(-1, PacketUtils.FindSniIn(hello, -1, 10, out nl), "negatif ofset");
            Assert.Equal(-1, PacketUtils.FindSniIn(hello, 0, 0, out nl), "sifir uzunluk");
            // Tampondan uzun uzunluk istisna firlatmamali, ad yine bulunmali.
            Assert.Equal(NameIndex(hello), PacketUtils.FindSniIn(hello, 0, hello.Length + 500, out nl), "uzun uzunluk");
            Assert.Equal(0, nl == Sni.Length ? 0 : 1, "ad uzunlugu");
        }

        private static void RecordLength()
        {
            byte[] hello = BigHello();
            var segs = Segments(hello, new int[] { 1000 }, false, 50000);
            Assert.Equal(hello.Length, PacketUtils.TlsRecordLength(segs[0], P(segs[0], false)), "ilk segment kayit uzunlugu");
            Assert.Equal(0, PacketUtils.TlsRecordLength(segs[1], P(segs[1], false)), "devam segmenti ClientHello degil");
            byte[] whole = TestPackets.IPv4Tcp(hello, 443, 1, 0, 0);
            Assert.Equal(hello.Length, PacketUtils.TlsRecordLength(whole, P(whole, false)), "tam paket");
        }

        private static void Tracker_SingleSegment()
        {
            var t = new HelloTracker();
            byte[] hello = BigHello();
            byte[] pkt = TestPackets.IPv4Tcp(hello, 443, 1, 0, 0);
            Assert.False(t.Remember(pkt, P(pkt, false), 0), "tek segment saklanmamali");
            Assert.Equal(0, t.Count, "tablo bos");
        }

        private static void Tracker_SniInFirst()
        {
            var t = new HelloTracker();
            byte[] hello = TestPackets.ClientHello(Sni, 0, false, 0);
            int cut = NameIndex(hello) + 4;   // ad ilk segmentte basliyor, ortasindan kesik
            var segs = Segments(hello, new int[] { cut }, false, 50000);
            Assert.False(t.Remember(segs[0], P(segs[0], false), 0), "SNI ilk segmentte; saklanmamali");
            Assert.Equal(0, t.Count, "tablo bos");
        }

        private static void TwoSegments(bool ipv6)
        {
            var t = new HelloTracker();
            byte[] hello = BigHello();
            int cut = 1000;
            int name = NameIndex(hello);
            Assert.True(name > cut, "ad ikinci segmentte olmali");
            var segs = Segments(hello, new int[] { cut }, ipv6, 50000);

            Assert.True(t.Remember(segs[0], P(segs[0], ipv6), 100), "ilk segment saklanmali");
            Assert.Equal(1, t.Count, "bir akis");

            int pos, nl;
            Assert.True(t.TryContinue(segs[1], P(segs[1], ipv6), 150, out pos, out nl), "devam segmenti eslesmeli");
            Assert.Equal(name - cut, pos, "ikinci segmentteki ad konumu");
            Assert.Equal(Sni.Length, nl, "ad uzunlugu");
            Assert.Equal(0, t.Count, "kayit kapanmali");

            // Ayni segment tekrar gelirse (yeniden gonderim) dokunulmaz.
            Assert.False(t.TryContinue(segs[1], P(segs[1], ipv6), 160, out pos, out nl), "yeniden gonderim eslesmemeli");
        }

        private static void Tracker_TwoSegments() { TwoSegments(false); }
        private static void Tracker_TwoSegmentsIPv6() { TwoSegments(true); }

        private static void Tracker_ThreeSegments()
        {
            var t = new HelloTracker();
            byte[] hello = BigHello();
            int name = NameIndex(hello);
            var segs = Segments(hello, new int[] { 500, 1000 }, false, 50000);
            int pos, nl;
            Assert.True(t.Remember(segs[0], P(segs[0], false), 0), "ilk segment saklanmali");
            Assert.False(t.TryContinue(segs[1], P(segs[1], false), 10, out pos, out nl), "ikinci segmentte SNI yok");
            Assert.Equal(1, t.Count, "kayit surmeli");
            Assert.True(t.TryContinue(segs[2], P(segs[2], false), 20, out pos, out nl), "ucuncu segment eslesmeli");
            Assert.Equal(name - 1000, pos, "ucuncu segmentteki ad konumu");
            Assert.Equal(Sni.Length, nl, "ad uzunlugu");
        }

        private static void Tracker_NameAtBoundary()
        {
            var t = new HelloTracker();
            byte[] hello = BigHello();
            int name = NameIndex(hello);
            var segs = Segments(hello, new int[] { name }, false, 50000);
            int pos, nl;
            Assert.True(t.Remember(segs[0], P(segs[0], false), 0), "saklanmali");
            Assert.True(t.TryContinue(segs[1], P(segs[1], false), 0, out pos, out nl), "eslesmeli");
            Assert.Equal(0, pos, "ad segment basinda");
            Assert.Equal(Sni.Length, nl, "ad uzunlugu");
        }

        private static void Tracker_ExtHeaderSplit()
        {
            var t = new HelloTracker();
            byte[] hello = BigHello();
            int name = NameIndex(hello);
            int cut = name - 6;   // server_name uzanti basliginin ortasi
            var segs = Segments(hello, new int[] { cut }, false, 50000);
            int pos, nl;
            Assert.True(t.Remember(segs[0], P(segs[0], false), 0), "saklanmali");
            Assert.True(t.TryContinue(segs[1], P(segs[1], false), 0, out pos, out nl), "eslesmeli");
            Assert.Equal(6, pos, "ad konumu");
            Assert.Equal(Sni.Length, nl, "ad uzunlugu");
        }

        private static void Tracker_WrongSeqOrFlow()
        {
            var t = new HelloTracker();
            byte[] hello = BigHello();
            var segs = Segments(hello, new int[] { 1000 }, false, 50000);
            var other = Segments(hello, new int[] { 1000 }, false, 50001);
            int pos, nl;
            Assert.True(t.Remember(segs[0], P(segs[0], false), 0), "saklanmali");
            Assert.False(t.TryContinue(other[1], P(other[1], false), 0, out pos, out nl), "baska akis");
            // Ilk segmentin yeniden gonderimi: sira no beklenen degil.
            Assert.False(t.TryContinue(segs[0], P(segs[0], false), 0, out pos, out nl), "yanlis sira no");
            Assert.Equal(1, t.Count, "kayit surmeli");
            Assert.True(t.TryContinue(segs[1], P(segs[1], false), 0, out pos, out nl), "dogru segment eslesmeli");
        }

        private static void Tracker_Expire()
        {
            var t = new HelloTracker();
            byte[] hello = BigHello();
            var segs = Segments(hello, new int[] { 1000 }, false, 50000);
            int pos, nl;
            Assert.True(t.Remember(segs[0], P(segs[0], false), 0), "saklanmali");
            Assert.False(t.TryContinue(segs[1], P(segs[1], false), HelloTracker.ExpireMs + 500, out pos, out nl), "suresi doldu");
            Assert.Equal(0, t.Count, "kayit atilmali");
        }

        private static void Tracker_MaxFlows()
        {
            var t = new HelloTracker();
            byte[] hello = BigHello();
            for (int i = 0; i < HelloTracker.MaxFlows + 5; i++)
            {
                var segs = Segments(hello, new int[] { 1000 }, false, 40000 + i);
                t.Remember(segs[0], P(segs[0], false), 0);
                Assert.True(t.Count <= HelloTracker.MaxFlows, "sinir asildi");
            }
        }

        private static void Tracker_NoSni()
        {
            var t = new HelloTracker();
            byte[] hello = TestPackets.ClientHello(null, 0, false, Pad);
            var segs = Segments(hello, new int[] { 1000 }, false, 50000);
            int pos, nl;
            Assert.True(t.Remember(segs[0], P(segs[0], false), 0), "saklanmali");
            Assert.False(t.TryContinue(segs[1], P(segs[1], false), 0, out pos, out nl), "SNI yok");
            Assert.Equal(0, t.Count, "kayit kapanmali");
        }

        private static void FakeSeg_BadArgs()
        {
            byte[] hello = BigHello();
            var segs = Segments(hello, new int[] { 1000 }, false, 50000);
            var p = P(segs[1], false);
            var a = TestPackets.Addr(false);
            Assert.Null(PacketUtils.BuildFakeSegment(segs[1], segs[1].Length, a, p, 5, FakeMethod.Ttl, -1, 5), "negatif konum");
            Assert.Null(PacketUtils.BuildFakeSegment(segs[1], segs[1].Length, a, p, 5, FakeMethod.Ttl, 3, 0), "sifir ad");
            Assert.Null(PacketUtils.BuildFakeSegment(segs[1], segs[1].Length, a, p, 5, FakeMethod.Ttl, p.PayloadLength, 5), "yuk disi");
        }

        // WinDivert.dll gerekir (saglama toplami).
        private static void FakeSeg_Continuation()
        {
            var t = new HelloTracker();
            byte[] hello = BigHello();
            var segs = Segments(hello, new int[] { 1000 }, false, 50000);
            int pos, nl;
            Assert.True(t.Remember(segs[0], P(segs[0], false), 0), "saklanmali");
            var p = P(segs[1], false);
            Assert.True(t.TryContinue(segs[1], p, 0, out pos, out nl), "eslesmeli");

            byte[] original = (byte[])segs[1].Clone();
            var fake = PacketUtils.BuildFakeSegment(segs[1], segs[1].Length, TestPackets.Addr(false), p, 4, FakeMethod.Ttl, pos, nl);
            Assert.NotNull(fake, "sahte segment uretilmeli");
            byte[] f = fake.Item1;
            Assert.Equal(segs[1].Length, fake.Item2, "uzunluk ayni");
            Assert.Equal(4, f[8], "TTL");
            int at = p.PayloadOffset + pos;
            string fakeName = System.Text.Encoding.ASCII.GetString(f, at, nl);
            Assert.False(fakeName == Sni, "ad degismeli");
            Assert.True(fakeName.StartsWith("www.") && fakeName.EndsWith(".com"), "gecerli gorunumlu ad: " + fakeName);
            Assert.BytesEqual(segs[1], 0, f, 0, 8, "IP basligi ilk 8 bayt ayni");
            Assert.BytesEqual(segs[1], p.PayloadOffset, f, p.PayloadOffset, pos, "addan onceki yuk ayni");
            Assert.True(TestPackets.IPv4HeaderChecksumOk(f), "IP saglama toplami");
            Assert.True(TestPackets.TcpChecksumOk(f, fake.Item2, false), "TCP saglama toplami");
            Assert.BytesEqual(original, 0, segs[1], 0, original.Length, "orijinal degismemeli");
        }
    }
}
