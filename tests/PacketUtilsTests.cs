// NewWRLDPI - PacketUtils testleri
using System;
using System.Collections.Generic;

namespace NewWRLDPI.Tests
{
    internal static class PacketUtilsTests
    {
        private const string Sni = "discord.com";

        public static void Register()
        {
            // --- Parse ---
            TestRunner.Add("Parse: IPv4 ClientHello alanlari", Parse_IPv4_Fields);
            TestRunner.Add("Parse: IPv4 + TCP secenekleri", Parse_IPv4_WithOptions);
            TestRunner.Add("Parse: IPv6 ClientHello alanlari", Parse_IPv6_Fields);
            TestRunner.Add("Parse: IPv6 uzanti basligi / kisa paket gecersiz", Parse_IPv6_Unsupported);
            TestRunner.Add("Parse: 20 bayttan kisa paket gecersiz", Parse_TooShort);
            TestRunner.Add("Parse: TCP olmayan protokol gecersiz", Parse_NotTcp);
            TestRunner.Add("Parse: yuksuz paket gecersiz", Parse_NoPayload);
            TestRunner.Add("Parse: bozuk TCP veri ofseti gecersiz", Parse_BadDataOffset);
            TestRunner.Add("Parse: yanlis IP surumu gecersiz", Parse_WrongVersion);
            TestRunner.Add("Parse: toplam uzunluk okunan bayta kirpilir", Parse_TotalLenClamped);

            // --- LooksLikeClientHello ---
            TestRunner.Add("LooksLikeClientHello: TLS ClientHello", Looks_ClientHello);
            TestRunner.Add("LooksLikeClientHello: HTTP istegi degil", Looks_Http);
            TestRunner.Add("LooksLikeClientHello: kisa yuk degil", Looks_Short);

            // --- HTTP istegi (M6) ---
            TestRunner.Add("LooksLikeHttpRequest: GET/POST/HEAD istek satiri (M6)", Http_RequestMethods);
            TestRunner.Add("LooksLikeHttpRequest: govde / kucuk harf / TLS / kisa yuk degil (M6)", Http_NotRequest);
            TestRunner.Add("FindHttpHost: Host degerinin ofseti ve uzunlugu (M6)", Http_HostBasic);
            TestRunner.Add("FindHttpHost: buyuk-kucuk harf, sekme, ilk satir disinda (M6)", Http_HostCaseAndTab);
            TestRunner.Add("FindHttpHost: Host yoksa / govdedeyse -1 (M6)", Http_HostMissing);
            TestRunner.Add("FindHttpHost: paket sonunda kesilen deger kirpilir (M6)", Http_HostTruncated);
            TestRunner.Add("FindHttpHost: rastgele yukte cokmez (M6)", Http_HostGarbageNoThrow);

            // --- FindSniPosition ---
            TestRunner.Add("FindSniPosition: alan adinin ilk baytini bulur", Sni_Basic);
            TestRunner.Add("FindSniPosition: session id + GREASE uzantisiyla", Sni_SessionIdAndGrease);
            TestRunner.Add("FindSniPosition: IPv6 paketinde", Sni_IPv6);
            TestRunner.Add("FindSniPosition: SNI uzantisi yoksa -1", Sni_Missing);
            TestRunner.Add("FindSniPosition: uzantilardan once kesilmisse -1", Sni_TruncatedBeforeExtensions);
            TestRunner.Add("FindSniPosition: alan adi baslamadan kesilmisse -1", Sni_TruncatedBeforeName);
            TestRunner.Add("FindSniPosition: rastgele yukte cokmez", Sni_GarbageNoThrow);

            // --- Split (WinDivert.dll gerekir) ---
            TestRunner.Add("Split: gecersiz pozisyonlarda null", Split_NoValidPositions);
            TestRunner.Add("Split: IPv4 SNI uzerinden 3 segment", Split_IPv4_Sni);
            TestRunner.Add("Split: pozisyonlar suzulur ve siralanir", Split_FiltersAndSorts);
            TestRunner.Add("Split: IPv6 segmentleri", Split_IPv6);
            TestRunner.Add("Split: FIN ve PSH yalnizca son parcada (M15)", Split_FinOnlyOnLast);
            TestRunner.Add("Split: SYN/RST bayrakli paket bolunmez (M15)", Split_SynRstNotSplit);
            TestRunner.Add("SegmentFlags: son olmayan parcada FIN/PSH temizlenir (M15)", SegmentFlags_ClearsFinPsh);
            TestRunner.Add("CanSplitFlags: SYN/RST reddedilir (M15)", CanSplitFlags_Basic);

            // --- BuildFakeClientHello (WinDivert.dll gerekir) ---
            TestRunner.Add("BuildFake: SNI gecerli gorunumlu adla degisir, TTL ayarlanir", Fake_IPv4);
            TestRunner.Add("BuildFake: TTL 1..64 araligina sikistirilir", Fake_TtlClamp);
            TestRunner.Add("BuildFake: IPv6 hop limit", Fake_IPv6);
            TestRunner.Add("BuildFake: SNI yoksa null", Fake_NoSni);

            // --- SendUntilFailure (M9) ---
            TestRunner.Add("SendUntilFailure: hepsi gider", SendUntil_All);
            TestRunner.Add("SendUntilFailure: ilk hatada durur", SendUntil_StopsAtFailure);
            TestRunner.Add("SendUntilFailure: ilk parca gidemezse 0", SendUntil_FirstFails);
            TestRunner.Add("SendUntilFailure: null / bos liste 0", SendUntil_NullEmpty);
        }

        // ---------------------------------------------------------------
        // Yardimcilar

        private static byte[] V4Hello(out ParsedPacket p)
        {
            byte[] pkt = TestPackets.IPv4Tcp(TestPackets.ClientHello(Sni, 0, false), 443, 1000, 0, 0);
            p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.True(p.IsValid, "ornek IPv4 paketi ayristirilamadi");
            return pkt;
        }

        // Beklenen SNI ofseti: alan adi baytlarinin yuk icindeki yeri (bagimsiz arama).
        private static int ExpectedSni(byte[] pkt, ParsedPacket p)
        {
            int abs = TestPackets.IndexOf(pkt, TestPackets.Ascii(Sni), p.PayloadOffset);
            Assert.True(abs > 0, "ornek pakette alan adi yok");
            return abs - p.PayloadOffset;
        }

        // ---------------------------------------------------------------
        // Parse

        private static void Parse_IPv4_Fields()
        {
            byte[] hello = TestPackets.ClientHello(Sni, 0, false);
            byte[] pkt = TestPackets.IPv4Tcp(hello, 443, 0xDEADBEEF, 0, 0);
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.True(p.IsValid, "gecerli olmali");
            Assert.False(p.IPv6, "IPv6 olmamali");
            Assert.Equal(20, p.IpHeaderLen, "IP basligi");
            Assert.Equal(20, p.TcpHeaderLen, "TCP basligi");
            Assert.Equal(40, p.PayloadOffset, "yuk ofseti");
            Assert.Equal(hello.Length, p.PayloadLength, "yuk uzunlugu");
            Assert.Equal(0xDEADBEEF, p.Seq, "sira numarasi");
            Assert.Equal(443, p.DstPort, "hedef port");
        }

        private static void Parse_IPv4_WithOptions()
        {
            byte[] hello = TestPackets.ClientHello(Sni, 0, false);
            byte[] pkt = TestPackets.IPv4Tcp(hello, 443, 1, 1, 12);
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.True(p.IsValid, "gecerli olmali");
            Assert.Equal(24, p.IpHeaderLen, "IP basligi");
            Assert.Equal(32, p.TcpHeaderLen, "TCP basligi");
            Assert.Equal(56, p.PayloadOffset, "yuk ofseti");
            Assert.Equal(hello.Length, p.PayloadLength, "yuk uzunlugu");
        }

        // M1: IPv6 isleme acildiginda uzanti basligi tasiyan ya da kesik IPv6
        // paketleri ayristirilmamali (motor bunlari degistirmeden gecirir).
        private static void Parse_IPv6_Unsupported()
        {
            byte[] pkt = TestPackets.IPv6Tcp(TestPackets.ClientHello(Sni, 0, false), 443, 1);
            byte[] ext = (byte[])pkt.Clone();
            ext[6] = 0;   // Next Header = Hop-by-Hop secenekleri
            Assert.False(PacketUtils.Parse(ext, ext.Length, true).IsValid, "uzanti basligi");
            Assert.False(PacketUtils.Parse(pkt, 39, true).IsValid, "40 bayttan kisa");
            Assert.False(PacketUtils.Parse(pkt, 59, true).IsValid, "TCP basligi kesik");
            // Ayni baytlar IPv4 sanilarak ayristirilmamali (surum alani 6).
            Assert.False(PacketUtils.Parse(pkt, pkt.Length, false).IsValid, "IPv4 olarak");
        }

        private static void Parse_IPv6_Fields()
        {
            byte[] hello = TestPackets.ClientHello(Sni, 0, false);
            byte[] pkt = TestPackets.IPv6Tcp(hello, 443, 77);
            var p = PacketUtils.Parse(pkt, pkt.Length, true);
            Assert.True(p.IsValid, "gecerli olmali");
            Assert.True(p.IPv6, "IPv6 olmali");
            Assert.Equal(40, p.IpHeaderLen, "IP basligi");
            Assert.Equal(60, p.PayloadOffset, "yuk ofseti");
            Assert.Equal(hello.Length, p.PayloadLength, "yuk uzunlugu");
            Assert.Equal(77, p.Seq, "sira numarasi");
        }

        private static void Parse_TooShort()
        {
            var p = PacketUtils.Parse(new byte[19], 19, false);
            Assert.False(p.IsValid, "gecersiz olmali");
        }

        private static void Parse_NotTcp()
        {
            byte[] pkt = TestPackets.IPv4Tcp(TestPackets.Ascii("xyz"), 443, 1, 0, 0);
            pkt[9] = 17; // UDP
            Assert.False(PacketUtils.Parse(pkt, pkt.Length, false).IsValid, "UDP gecersiz olmali");
        }

        private static void Parse_NoPayload()
        {
            byte[] pkt = TestPackets.IPv4Tcp(new byte[0], 443, 1, 0, 0);
            Assert.False(PacketUtils.Parse(pkt, pkt.Length, false).IsValid, "yuksuz gecersiz olmali");
        }

        private static void Parse_BadDataOffset()
        {
            byte[] pkt = TestPackets.IPv4Tcp(TestPackets.Ascii("xyz"), 443, 1, 0, 0);
            pkt[20 + 12] = 0x40; // veri ofseti 4 sozcuk = 16 bayt (< 20)
            Assert.False(PacketUtils.Parse(pkt, pkt.Length, false).IsValid, "kucuk ofset gecersiz olmali");
            pkt[20 + 12] = 0xF0; // 60 bayt: paketten uzun
            Assert.False(PacketUtils.Parse(pkt, pkt.Length, false).IsValid, "buyuk ofset gecersiz olmali");
        }

        private static void Parse_WrongVersion()
        {
            byte[] v4 = TestPackets.IPv4Tcp(TestPackets.Ascii("xyz"), 443, 1, 0, 0);
            Assert.False(PacketUtils.Parse(v4, v4.Length, true).IsValid, "IPv4 paketi IPv6 diye ayristirilmamali");
            byte[] v6 = TestPackets.IPv6Tcp(TestPackets.Ascii("xyz"), 443, 1);
            Assert.False(PacketUtils.Parse(v6, v6.Length, false).IsValid, "IPv6 paketi IPv4 diye ayristirilmamali");
        }

        private static void Parse_TotalLenClamped()
        {
            // IP toplam uzunlugu okunan bayttan buyukse yuk, okunan bayta gore hesaplanir.
            byte[] pkt = TestPackets.IPv4Tcp(TestPackets.Ascii("ABCDEFGH"), 443, 1, 0, 0);
            pkt[2] = 0x05; pkt[3] = 0xDC; // 1500
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.True(p.IsValid, "gecerli olmali");
            Assert.Equal(8, p.PayloadLength, "yuk uzunlugu okunan bayta kirpilmali");
        }

        // ---------------------------------------------------------------
        // LooksLikeClientHello

        private static void Looks_ClientHello()
        {
            ParsedPacket p;
            byte[] pkt = V4Hello(out p);
            Assert.True(PacketUtils.LooksLikeClientHello(pkt, p), "ClientHello taninmali");
        }

        private static void Looks_Http()
        {
            byte[] pkt = TestPackets.IPv4Tcp(TestPackets.Ascii("GET / HTTP/1.1\r\nHost: discord.com\r\n\r\n"), 80, 1, 0, 0);
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.False(PacketUtils.LooksLikeClientHello(pkt, p), "HTTP ClientHello sayilmamali");
        }

        private static void Looks_Short()
        {
            byte[] pkt = TestPackets.IPv4Tcp(new byte[] { 0x16, 0x03, 0x01, 0x00, 0x10 }, 443, 1, 0, 0);
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.True(p.IsValid, "gecerli olmali");
            Assert.False(PacketUtils.LooksLikeClientHello(pkt, p), "5 baytlik yuk ClientHello sayilmamali");
        }

        // ---------------------------------------------------------------
        // HTTP istegi (M6)

        private static ParsedPacket Http(string text, out byte[] pkt)
        {
            pkt = TestPackets.IPv4Tcp(TestPackets.Ascii(text), 80, 1, 0, 0);
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.True(p.IsValid, "ornek HTTP paketi ayristirilamadi");
            return p;
        }

        private static void Http_RequestMethods()
        {
            string[] reqs = { "GET / HTTP/1.1\r\n", "POST /x HTTP/1.1\r\n", "HEAD / HTTP/1.0\r\n", "OPTIONS * HTTP/1.1\r\n" };
            foreach (string r in reqs)
            {
                byte[] pkt;
                var p = Http(r, out pkt);
                Assert.True(PacketUtils.LooksLikeHttpRequest(pkt, p), "istek sayilmali: " + r.Trim());
            }
        }

        private static void Http_NotRequest()
        {
            string[] bodies = { "{\"a\":1}", "get / HTTP/1.1\r\n", "GETX / HTTP/1.1", "HTTP/1.1 200 OK\r\n", "GET" };
            foreach (string b in bodies)
            {
                byte[] pkt;
                var p = Http(b, out pkt);
                Assert.False(PacketUtils.LooksLikeHttpRequest(pkt, p), "istek sayilmamali: " + b);
            }
            ParsedPacket h;
            byte[] hello = V4Hello(out h);
            Assert.False(PacketUtils.LooksLikeHttpRequest(hello, h), "ClientHello HTTP istegi degil");
            Assert.False(PacketUtils.LooksLikeHttpRequest(hello, new ParsedPacket()), "gecersiz paket");
        }

        private static void Http_HostBasic()
        {
            byte[] pkt;
            var p = Http("GET / HTTP/1.1\r\nHost: discord.com\r\nAccept: */*\r\n\r\n", out pkt);
            int len;
            int pos = PacketUtils.FindHttpHost(pkt, p, out len);
            int expected = TestPackets.IndexOf(pkt, TestPackets.Ascii("discord.com"), p.PayloadOffset) - p.PayloadOffset;
            Assert.Equal(expected, pos, "Host degeri ofseti");
            Assert.Equal(11, len, "Host degeri uzunlugu");
        }

        private static void Http_HostCaseAndTab()
        {
            byte[] pkt;
            var p = Http("GET / HTTP/1.1\r\nUser-Agent: x\r\nhOsT:\t  roblox.com:80\r\n\r\n", out pkt);
            int len;
            int pos = PacketUtils.FindHttpHost(pkt, p, out len);
            int expected = TestPackets.IndexOf(pkt, TestPackets.Ascii("roblox.com"), p.PayloadOffset) - p.PayloadOffset;
            Assert.Equal(expected, pos, "kucuk/buyuk harf + sekme");
            Assert.Equal(13, len, "port dahil deger");
        }

        private static void Http_HostMissing()
        {
            byte[] pkt;
            int len;
            var p = Http("GET / HTTP/1.1\r\nAccept: */*\r\n\r\n", out pkt);
            Assert.Equal(-1, PacketUtils.FindHttpHost(pkt, p, out len), "Host yok");
            Assert.Equal(0, len, "uzunluk 0");
            p = Http("POST / HTTP/1.1\r\nContent-Length: 20\r\n\r\nHost: discord.com\r\n", out pkt);
            Assert.Equal(-1, PacketUtils.FindHttpHost(pkt, p, out len), "govdedeki Host sayilmaz");
            p = Http("Host: discord.com\r\n", out pkt);
            Assert.Equal(-1, PacketUtils.FindHttpHost(pkt, p, out len), "ilk satir baslik degil");
            p = Http("GET / HTTP/1.1\r\nHost:   \r\n\r\n", out pkt);
            Assert.Equal(-1, PacketUtils.FindHttpHost(pkt, p, out len), "bos deger");
            p = Http("GET / HTTP/1.1\r\nHost", out pkt);
            Assert.Equal(-1, PacketUtils.FindHttpHost(pkt, p, out len), "Host: tamamlanmadan kesik");
        }

        private static void Http_HostTruncated()
        {
            byte[] pkt;
            var p = Http("GET / HTTP/1.1\r\nHost: disc", out pkt);
            int len;
            int pos = PacketUtils.FindHttpHost(pkt, p, out len);
            Assert.Equal(p.PayloadLength - 4, pos, "kesik deger ofseti");
            Assert.Equal(4, len, "kesik deger uzunlugu");
        }

        private static void Http_HostGarbageNoThrow()
        {
            var rnd = new Random(6);
            for (int n = 0; n < 300; n++)
            {
                byte[] payload = new byte[1 + rnd.Next(80)];
                rnd.NextBytes(payload);
                // Ara sira gercek parca serp: "\nHost:" ve satir sonlari.
                if (n % 3 == 0 && payload.Length > 8)
                {
                    int at = rnd.Next(payload.Length - 6);
                    byte[] h = TestPackets.Ascii("\nHost:");
                    Array.Copy(h, 0, payload, at, Math.Min(h.Length, payload.Length - at));
                }
                byte[] pkt = TestPackets.IPv4Tcp(payload, 80, 1, 0, 0);
                var p = PacketUtils.Parse(pkt, pkt.Length, false);
                int len;
                int pos = PacketUtils.FindHttpHost(pkt, p, out len);
                if (pos >= 0)
                    Assert.True(pos + len <= p.PayloadLength && len > 0, "deger yuk icinde kalmali");
                PacketUtils.LooksLikeHttpRequest(pkt, p);
            }
        }

        // ---------------------------------------------------------------
        // FindSniPosition

        private static void Sni_Basic()
        {
            ParsedPacket p;
            byte[] pkt = V4Hello(out p);
            Assert.Equal(ExpectedSni(pkt, p), PacketUtils.FindSniPosition(pkt, p), "SNI ofseti");
        }

        private static void Sni_SessionIdAndGrease()
        {
            byte[] pkt = TestPackets.IPv4Tcp(TestPackets.ClientHello(Sni, 32, true), 443, 1, 0, 8);
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.True(p.IsValid, "gecerli olmali");
            Assert.Equal(ExpectedSni(pkt, p), PacketUtils.FindSniPosition(pkt, p), "SNI ofseti");
        }

        private static void Sni_IPv6()
        {
            byte[] pkt = TestPackets.IPv6Tcp(TestPackets.ClientHello(Sni, 32, false), 443, 1);
            var p = PacketUtils.Parse(pkt, pkt.Length, true);
            Assert.True(p.IsValid, "gecerli olmali");
            Assert.Equal(ExpectedSni(pkt, p), PacketUtils.FindSniPosition(pkt, p), "SNI ofseti");
        }

        private static void Sni_Missing()
        {
            byte[] pkt = TestPackets.IPv4Tcp(TestPackets.ClientHello(null, 32, true), 443, 1, 0, 0);
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.Equal(-1, PacketUtils.FindSniPosition(pkt, p), "SNI yok");
        }

        private static void Sni_TruncatedBeforeExtensions()
        {
            // Yalnizca ilk 50 bayt (random'un ortasi) yakalanmis gibi.
            byte[] hello = TestPackets.ClientHello(Sni, 0, false);
            var part = new byte[50];
            Array.Copy(hello, part, part.Length);
            byte[] pkt = TestPackets.IPv4Tcp(part, 443, 1, 0, 0);
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.Equal(-1, PacketUtils.FindSniPosition(pkt, p), "kesik ClientHello");
        }

        private static void Sni_TruncatedBeforeName()
        {
            // Yuk, server_name uzantisinin basligindan hemen sonra biter (alan adi yok).
            byte[] hello = TestPackets.ClientHello(Sni, 0, false);
            int nameAt = TestPackets.IndexOf(hello, TestPackets.Ascii(Sni), 0);
            var part = new byte[nameAt];
            Array.Copy(hello, part, part.Length);
            byte[] pkt = TestPackets.IPv4Tcp(part, 443, 1, 0, 0);
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.Equal(-1, PacketUtils.FindSniPosition(pkt, p), "alan adi oncesinde kesik");
        }

        private static void Sni_GarbageNoThrow()
        {
            var rnd = new Random(12345);
            for (int n = 0; n < 500; n++)
            {
                var payload = new byte[1 + rnd.Next(300)];
                rnd.NextBytes(payload);
                if (payload.Length > 5) { payload[0] = 0x16; payload[1] = 0x03; payload[5] = 0x01; }
                byte[] pkt = TestPackets.IPv4Tcp(payload, 443, 1, 0, 0);
                var p = PacketUtils.Parse(pkt, pkt.Length, false);
                int pos = PacketUtils.FindSniPosition(pkt, p);
                Assert.True(pos == -1 || (pos > 0 && pos < p.PayloadLength),
                    "SNI ofseti yuk disinda: " + pos + " / " + p.PayloadLength);
            }
        }

        // ---------------------------------------------------------------
        // Split

        // Segmentlerin yukleri birlestirilince orijinal yuku vermeli; her segment
        // basligi gecerli uzunluk, kaydirilmis sira numarasi ve saglama toplamina sahip olmali.
        private static void CheckSegments(byte[] pkt, ParsedPacket p, List<Tuple<byte[], int, byte[]>> segs, int[] cuts)
        {
            Assert.NotNull(segs, "segment listesi");
            Assert.Equal(cuts.Length + 1, segs.Count, "segment sayisi");
            int start = 0;
            for (int i = 0; i < segs.Count; i++)
            {
                byte[] s = segs[i].Item1;
                int sLen = segs[i].Item2;
                int end = i < cuts.Length ? cuts[i] : p.PayloadLength;
                int segPayload = end - start;
                string tag = "segment " + i + ": ";

                Assert.Equal(p.PayloadOffset + segPayload, sLen, tag + "uzunluk");
                Assert.Equal(sLen, s.Length, tag + "dizi boyu");
                var sp = PacketUtils.Parse(s, sLen, p.IPv6);
                Assert.True(sp.IsValid, tag + "ayristirilabilmeli");
                Assert.Equal(segPayload, sp.PayloadLength, tag + "yuk uzunlugu");
                Assert.Equal((uint)(p.Seq + (uint)start), sp.Seq, tag + "sira numarasi");
                Assert.Equal(p.DstPort, sp.DstPort, tag + "hedef port");
                Assert.BytesEqual(pkt, p.PayloadOffset + start, s, sp.PayloadOffset, segPayload, tag + "yuk icerigi");

                if (!p.IPv6)
                {
                    // Kimlik, bayraklar, TTL, protokol, adresler degismemeli.
                    Assert.BytesEqual(pkt, 4, s, 4, 6, tag + "IPv4 alanlari");
                    Assert.BytesEqual(pkt, 12, s, 12, p.IpHeaderLen - 12, tag + "IPv4 adresleri");
                    Assert.True(TestPackets.IPv4HeaderChecksumOk(s), tag + "IPv4 saglama toplami");
                }
                else
                {
                    Assert.BytesEqual(pkt, 6, s, 6, 34, tag + "IPv6 alanlari");
                }
                // TCP: portlar, ack, veri ofseti, pencere, secenekler ayni. Bayraklar:
                // son parca orijinal; oncekilerde FIN (0x01) ve PSH (0x08) temiz (M15).
                Assert.BytesEqual(pkt, p.IpHeaderLen, s, p.IpHeaderLen, 4, tag + "portlar");
                Assert.BytesEqual(pkt, p.IpHeaderLen + 8, s, p.IpHeaderLen + 8, 5, tag + "TCP ack/ofset");
                int origFlags = pkt[p.IpHeaderLen + 13];
                int wantFlags = (i == segs.Count - 1) ? origFlags : (origFlags & ~0x09);
                Assert.Equal(wantFlags, s[p.IpHeaderLen + 13], tag + "TCP bayraklari");
                Assert.BytesEqual(pkt, p.IpHeaderLen + 14, s, p.IpHeaderLen + 14, 2, tag + "TCP pencere");
                Assert.BytesEqual(pkt, p.IpHeaderLen + 20, s, p.IpHeaderLen + 20, p.TcpHeaderLen - 20, tag + "TCP secenekleri");
                Assert.True(TestPackets.TcpChecksumOk(s, sLen, p.IPv6), tag + "TCP saglama toplami");

                Assert.Equal(NativeMethods.WINDIVERT_ADDRESS_SIZE, segs[i].Item3.Length, tag + "adres boyu");
                start = end;
            }
        }

        private static void Split_NoValidPositions()
        {
            // Hicbir gecerli kesim yoksa yerel koda inmeden null donmeli.
            ParsedPacket p;
            byte[] pkt = V4Hello(out p);
            var segs = PacketUtils.Split(pkt, pkt.Length, TestPackets.Addr(false), p,
                new List<int> { 0, -3, p.PayloadLength, p.PayloadLength + 10 });
            Assert.Null(segs, "gecerli pozisyon yok");
            Assert.Null(PacketUtils.Split(pkt, pkt.Length, TestPackets.Addr(false), p, new List<int>()), "bos liste");
        }

        private static void Split_IPv4_Sni()
        {
            byte[] pkt = TestPackets.IPv4Tcp(TestPackets.ClientHello(Sni, 32, false), 443, 0xFFFFFFF0, 0, 12);
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            byte[] original = (byte[])pkt.Clone();
            int sni = PacketUtils.FindSniPosition(pkt, p);
            var segs = PacketUtils.Split(pkt, pkt.Length, TestPackets.Addr(false), p, new List<int> { sni, sni + 3 });
            // Sira numarasi 2^32 sinirinda sarmali (0xFFFFFFF0 + ofset).
            CheckSegments(pkt, p, segs, new int[] { sni, sni + 3 });
            Assert.BytesEqual(original, 0, pkt, 0, pkt.Length, "orijinal paket degismemeli");
        }

        private static void Split_FiltersAndSorts()
        {
            ParsedPacket p;
            byte[] pkt = V4Hello(out p);
            var segs = PacketUtils.Split(pkt, pkt.Length, TestPackets.Addr(false), p,
                new List<int> { 7, 0, 2, 7, p.PayloadLength, 2 });
            CheckSegments(pkt, p, segs, new int[] { 2, 7 });
        }

        private static void Split_IPv6()
        {
            byte[] pkt = TestPackets.IPv6Tcp(TestPackets.ClientHello(Sni, 0, true), 443, 5000);
            var p = PacketUtils.Parse(pkt, pkt.Length, true);
            int sni = PacketUtils.FindSniPosition(pkt, p);
            var segs = PacketUtils.Split(pkt, pkt.Length, TestPackets.Addr(true), p, new List<int> { 1, sni });
            CheckSegments(pkt, p, segs, new int[] { 1, sni });
            for (int i = 0; i < segs.Count; i++)
            {
                int plen = (segs[i].Item1[4] << 8) | segs[i].Item1[5];
                Assert.Equal(segs[i].Item2 - 40, plen, "segment " + i + ": IPv6 payload length");
            }
        }

        // M15: FIN+PSH+ACK tasiyan veri paketi bolununce FIN/PSH yalnizca son
        // parcada kalmali; onceki parcalar yalnizca ACK tasimali.
        private static void Split_FinOnlyOnLast()
        {
            byte[] pkt = TestPackets.IPv4Tcp(TestPackets.Ascii("GET / HTTP/1.1\r\nHost: discord.com\r\n\r\n"), 80, 7000, 0, 0);
            pkt[20 + 13] = 0x19;                  // FIN+PSH+ACK
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.True(p.IsValid, "ornek HTTP paketi");
            var segs = PacketUtils.Split(pkt, pkt.Length, TestPackets.Addr(false), p, new List<int> { 2, 10 });
            CheckSegments(pkt, p, segs, new int[] { 2, 10 });
            Assert.Equal(0x10, segs[0].Item1[33], "1. parca yalnizca ACK");
            Assert.Equal(0x10, segs[1].Item1[33], "2. parca yalnizca ACK");
            Assert.Equal(0x19, segs[2].Item1[33], "son parca FIN+PSH+ACK");
        }

        // SYN ya da RST bayrakli paket yerel koda inmeden null donmeli (orijinal gider).
        private static void Split_SynRstNotSplit()
        {
            byte[] flagsList = { 0x02, 0x12, 0x04, 0x14 };
            foreach (byte f in flagsList)
            {
                byte[] pkt = TestPackets.IPv4Tcp(TestPackets.ClientHello(Sni, 0, false), 443, 1000, 0, 0);
                pkt[20 + 13] = f;
                var p = PacketUtils.Parse(pkt, pkt.Length, false);
                Assert.True(p.IsValid, "ornek paket");
                Assert.Null(PacketUtils.Split(pkt, pkt.Length, TestPackets.Addr(false), p, new List<int> { 1, 5 }),
                    "bayrak 0x" + f.ToString("X2") + " bolunmemeli");
            }
        }

        private static void SegmentFlags_ClearsFinPsh()
        {
            Assert.Equal(0x10, PacketUtils.SegmentFlags(0x19, false), "FIN+PSH+ACK, son degil");
            Assert.Equal(0x19, PacketUtils.SegmentFlags(0x19, true), "FIN+PSH+ACK, son");
            Assert.Equal(0x10, PacketUtils.SegmentFlags(0x18, false), "PSH+ACK, son degil");
            Assert.Equal(0x10, PacketUtils.SegmentFlags(0x10, false), "ACK degismez");
            Assert.Equal(0x30, PacketUtils.SegmentFlags(0x39, false), "URG korunur");
        }

        private static void CanSplitFlags_Basic()
        {
            Assert.True(PacketUtils.CanSplitFlags(0x10), "ACK");
            Assert.True(PacketUtils.CanSplitFlags(0x18), "PSH+ACK");
            Assert.True(PacketUtils.CanSplitFlags(0x19), "FIN+PSH+ACK");
            Assert.False(PacketUtils.CanSplitFlags(0x02), "SYN");
            Assert.False(PacketUtils.CanSplitFlags(0x12), "SYN+ACK");
            Assert.False(PacketUtils.CanSplitFlags(0x04), "RST");
            Assert.False(PacketUtils.CanSplitFlags(0x14), "RST+ACK");
        }

        // ---------------------------------------------------------------
        // BuildFakeClientHello

        private static void CheckFake(byte[] pkt, ParsedPacket p, Tuple<byte[], int, byte[]> fake, int ttl)
        {
            Assert.NotNull(fake, "sahte paket");
            byte[] f = fake.Item1;
            Assert.Equal(pkt.Length, fake.Item2, "sahte paket uzunlugu");
            int sni = PacketUtils.FindSniPosition(pkt, p);
            int nameAbs = p.PayloadOffset + sni;
            int nameLen = TestPackets.Ascii(Sni).Length;

            // Alan adi ayni uzunlukta, gecerli gorunumlu ve farkli bir adla degismeli
            // (orn. "discord.com" -> "www.ver.com").
            bool differs = false;
            for (int i = 0; i < nameLen; i++)
            {
                byte c = f[nameAbs + i];
                Assert.True((c >= (byte)'a' && c <= (byte)'z') || c == (byte)'.', "SNI bayti harf/nokta olmali: " + c);
                if (c != pkt[nameAbs + i]) differs = true;
            }
            Assert.True(differs, "SNI degismeli");
            Assert.Equal("www.", System.Text.Encoding.ASCII.GetString(f, nameAbs, 4), "sahte SNI 'www.' ile baslamali");
            Assert.Equal(".com", System.Text.Encoding.ASCII.GetString(f, nameAbs + nameLen - 4, 4), "sahte SNI '.com' ile bitmeli");
            // Alan adi disindaki yuk ayni kalmali.
            Assert.BytesEqual(pkt, p.PayloadOffset, f, p.PayloadOffset, sni, "SNI oncesi yuk");
            Assert.BytesEqual(pkt, nameAbs + nameLen, f, nameAbs + nameLen, pkt.Length - nameAbs - nameLen, "SNI sonrasi yuk");
            // Sira numarasi ayni (gercek ClientHello ile ayni akis konumu).
            Assert.BytesEqual(pkt, p.IpHeaderLen + 4, f, p.IpHeaderLen + 4, 4, "sira numarasi");

            if (!p.IPv6)
            {
                Assert.Equal(ttl, f[8], "IPv4 TTL");
                Assert.True(TestPackets.IPv4HeaderChecksumOk(f), "IPv4 saglama toplami");
            }
            else
            {
                Assert.Equal(ttl, f[7], "IPv6 hop limit");
            }
            Assert.True(TestPackets.TcpChecksumOk(f, fake.Item2, p.IPv6), "TCP saglama toplami");
        }

        private static void Fake_IPv4()
        {
            ParsedPacket p;
            byte[] pkt = V4Hello(out p);
            byte[] original = (byte[])pkt.Clone();
            var fake = PacketUtils.BuildFakeClientHello(pkt, pkt.Length, TestPackets.Addr(false), p, 5);
            CheckFake(pkt, p, fake, 5);
            Assert.BytesEqual(original, 0, pkt, 0, pkt.Length, "orijinal paket degismemeli");
        }

        private static void Fake_TtlClamp()
        {
            ParsedPacket p;
            byte[] pkt = V4Hello(out p);
            CheckFake(pkt, p, PacketUtils.BuildFakeClientHello(pkt, pkt.Length, TestPackets.Addr(false), p, 0), 1);
            CheckFake(pkt, p, PacketUtils.BuildFakeClientHello(pkt, pkt.Length, TestPackets.Addr(false), p, 200), 64);
        }

        private static void Fake_IPv6()
        {
            byte[] pkt = TestPackets.IPv6Tcp(TestPackets.ClientHello(Sni, 32, true), 443, 9);
            var p = PacketUtils.Parse(pkt, pkt.Length, true);
            CheckFake(pkt, p, PacketUtils.BuildFakeClientHello(pkt, pkt.Length, TestPackets.Addr(true), p, 7), 7);
        }

        private static void Fake_NoSni()
        {
            byte[] pkt = TestPackets.IPv4Tcp(TestPackets.ClientHello(null, 0, false), 443, 1, 0, 0);
            var p = PacketUtils.Parse(pkt, pkt.Length, false);
            Assert.Null(PacketUtils.BuildFakeClientHello(pkt, pkt.Length, TestPackets.Addr(false), p, 5), "SNI yok");
        }
    
        private static void SendUntil_All()
        {
            var items = new List<int> { 1, 2, 3 };
            var seen = new List<int>();
            int n = PacketUtils.SendUntilFailure(items, delegate(int x) { seen.Add(x); return true; });
            Assert.Equal(3, n, "gonderilen");
            Assert.Equal(3, seen.Count, "cagri sayisi");
            Assert.Equal(1, seen[0], "sira 0");
            Assert.Equal(3, seen[2], "sira 2");
        }

        private static void SendUntil_StopsAtFailure()
        {
            var items = new List<int> { 1, 2, 3, 4 };
            var seen = new List<int>();
            int n = PacketUtils.SendUntilFailure(items, delegate(int x) { seen.Add(x); return x != 3; });
            Assert.Equal(2, n, "basarili parca");
            // 3. parca denendi, 4. hic denenmedi.
            Assert.Equal(3, seen.Count, "denenen parca");
        }

        private static void SendUntil_FirstFails()
        {
            var items = new List<int> { 1, 2 };
            int calls = 0;
            int n = PacketUtils.SendUntilFailure(items, delegate(int x) { calls++; return false; });
            Assert.Equal(0, n, "basarili parca");
            Assert.Equal(1, calls, "yalnizca ilk parca denenir");
        }

        private static void SendUntil_NullEmpty()
        {
            Assert.Equal(0, PacketUtils.SendUntilFailure<int>(null, delegate(int x) { return true; }), "null liste");
            Assert.Equal(0, PacketUtils.SendUntilFailure(new List<int>(), null), "null gonderici");
            Assert.Equal(0, PacketUtils.SendUntilFailure(new List<int>(), delegate(int x) { return true; }), "bos liste");
        }
    }
}
