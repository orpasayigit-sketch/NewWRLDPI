// NewWRLDPI - SniTools testleri (saf: sahte SNI, Roblox IP araligi, ClientHello SNI ayristirma)
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace NewWRLDPI.Tests
{
    internal static class SniToolsTests
    {
        public static void Register()
        {
            TestRunner.Add("SniTools.FakeSni: ayni uzunluk, ikinci-son etiket degisir", FakeSniBasic);
            TestRunner.Add("SniTools.FakeSni: gercekten farkli, nokta yapisi korunur", FakeSniDiffers);
            TestRunner.Add("SniTools.FakeSni: tek etiket / bos / null", FakeSniEdge);
            TestRunner.Add("SniTools.IsRobloxIp: 128.116.0.0/16 ici/disi", IsRoblox);
            TestRunner.Add("SniTools.IsInRanges: ozel CIDR listesi", InRanges);
            TestRunner.Add("SniTools.ParseClientHelloSni: SNI'yi okur", ParseSni);
            TestRunner.Add("SniTools.ParseClientHelloSni: onceki uzanti olsa da okur", ParseSniSecond);
            TestRunner.Add("SniTools.ParseClientHelloSni: SNI uzantisi yoksa null", ParseNoSni);
            TestRunner.Add("SniTools.ParseClientHelloSni: bozuk / kirpik / handshake degil -> null", ParseGarbage);
        }

        private static void FakeSniBasic()
        {
            string f = SniTools.FakeSni("www.roblox.com");
            Assert.Equal("www.roblox.com".Length, f.Length, "uzunluk korunur");
            Assert.Equal("www.xxxxxx.com", f, "ikinci-son etiket x");
        }

        private static void FakeSniDiffers()
        {
            string f = SniTools.FakeSni("gamejoin.roblox.com");
            Assert.Equal("gamejoin.roblox.com".Length, f.Length, "uzunluk");
            Assert.True(f != "gamejoin.roblox.com", "farkli");
            Assert.Equal("gamejoin", f.Split('.')[0], "ilk etiket korunur");
            Assert.Equal("com", f.Split('.')[2], "son etiket korunur");
            Assert.True(f.IndexOf("roblox") < 0, "roblox gizlenir: " + f);
        }

        private static void FakeSniEdge()
        {
            Assert.Equal(6, SniTools.FakeSni("roblox").Length, "tek etiket uzunlugu korunur");
            Assert.True(SniTools.FakeSni("roblox").IndexOf("roblox") < 0, "tek etiket degisir");
            Assert.Equal("", SniTools.FakeSni(""), "bos");
            Assert.Null(SniTools.FakeSni(null), "null");
        }

        private static void IsRoblox()
        {
            Assert.True(SniTools.IsRobloxIp(IPAddress.Parse("128.116.5.3")), "128.116.5.3 ici");
            Assert.True(SniTools.IsRobloxIp(IPAddress.Parse("128.116.0.0")), "ag adresi ici");
            Assert.True(SniTools.IsRobloxIp(IPAddress.Parse("128.116.255.255")), "yayin adresi ici");
            Assert.False(SniTools.IsRobloxIp(IPAddress.Parse("128.117.0.1")), "komsu /16 disi");
            Assert.False(SniTools.IsRobloxIp(IPAddress.Parse("10.0.0.1")), "ozel disi");
        }

        private static void InRanges()
        {
            var cidrs = new List<string> { "128.116.0.0/16", "1.2.3.0/24" };
            Assert.True(SniTools.IsInRanges(IPAddress.Parse("1.2.3.200"), cidrs), "1.2.3.0/24 ici");
            Assert.False(SniTools.IsInRanges(IPAddress.Parse("1.2.4.1"), cidrs), "/24 disi");
            Assert.False(SniTools.IsInRanges(IPAddress.Parse("1.2.3.1"), new List<string>()), "bos liste");
            Assert.False(SniTools.IsInRanges(null, cidrs), "null ip");
            Assert.True(SniTools.IsInRanges(IPAddress.Parse("1.2.3.4"), new List<string> { "bozuk", "1.2.3.0/24" }), "bozuk CIDR atlanir");
        }

        // --- ClientHello kurucu (test yardimcisi) ---
        private static byte[] BuildClientHello(string sni, bool includeSni, bool dummyFirst)
        {
            var ext = new List<byte>();
            if (dummyFirst)
            {
                // sahte uzanti: tip 0x0017 (extended_master_secret benzeri), bos
                ext.AddRange(new byte[] { 0x00, 0x17, 0x00, 0x00 });
            }
            if (includeSni)
            {
                byte[] name = Encoding.ASCII.GetBytes(sni);
                var sniData = new List<byte>();
                // server_name_list
                int listLen = 1 + 2 + name.Length;
                sniData.Add((byte)(listLen >> 8)); sniData.Add((byte)listLen);
                sniData.Add(0x00); // host_name
                sniData.Add((byte)(name.Length >> 8)); sniData.Add((byte)name.Length);
                sniData.AddRange(name);
                ext.Add(0x00); ext.Add(0x00); // type server_name
                ext.Add((byte)(sniData.Count >> 8)); ext.Add((byte)sniData.Count);
                ext.AddRange(sniData);
            }

            var body = new List<byte>();
            body.Add(0x03); body.Add(0x03);                 // client version TLS1.2
            body.AddRange(new byte[32]);                    // random
            body.Add(0x00);                                 // session_id len 0
            body.Add(0x00); body.Add(0x02); body.Add(0x13); body.Add(0x01); // ciphers: len2 + 1 suite
            body.Add(0x01); body.Add(0x00);                 // compression: len1 + null
            body.Add((byte)(ext.Count >> 8)); body.Add((byte)ext.Count);
            body.AddRange(ext);

            var hs = new List<byte>();
            hs.Add(0x01);                                   // ClientHello
            hs.Add((byte)(body.Count >> 16)); hs.Add((byte)(body.Count >> 8)); hs.Add((byte)body.Count);
            hs.AddRange(body);

            var rec = new List<byte>();
            rec.Add(0x16); rec.Add(0x03); rec.Add(0x01);    // handshake, TLS1.0 record
            rec.Add((byte)(hs.Count >> 8)); rec.Add((byte)hs.Count);
            rec.AddRange(hs);
            return rec.ToArray();
        }

        private static void ParseSni()
        {
            byte[] ch = BuildClientHello("www.roblox.com", true, false);
            Assert.Equal("www.roblox.com", SniTools.ParseClientHelloSni(ch, ch.Length), "SNI okunur");
        }

        private static void ParseSniSecond()
        {
            byte[] ch = BuildClientHello("gamejoin.roblox.com", true, true);
            Assert.Equal("gamejoin.roblox.com", SniTools.ParseClientHelloSni(ch, ch.Length), "onceki uzantidan sonra SNI");
        }

        private static void ParseNoSni()
        {
            byte[] ch = BuildClientHello("x", false, true);
            Assert.Null(SniTools.ParseClientHelloSni(ch, ch.Length), "SNI yok -> null");
        }

        private static void ParseGarbage()
        {
            Assert.Null(SniTools.ParseClientHelloSni(null, 0), "null");
            Assert.Null(SniTools.ParseClientHelloSni(new byte[] { 0x16, 0x03 }, 2), "cok kisa");
            byte[] ch = BuildClientHello("www.roblox.com", true, false);
            Assert.Null(SniTools.ParseClientHelloSni(ch, 12), "kirpik uzunluk -> null");
            byte[] app = (byte[])ch.Clone(); app[0] = 0x17; // application_data
            Assert.Null(SniTools.ParseClientHelloSni(app, app.Length), "handshake degil -> null");
        }
    }
}
