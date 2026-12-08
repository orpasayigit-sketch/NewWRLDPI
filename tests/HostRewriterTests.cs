// NewWRLDPI - HostRewriter testleri (yalnizca istek basligindaki Host satiri yeniden yazilir)
using System;
using System.Collections.Generic;
using System.Text;

namespace NewWRLDPI.Tests
{
    internal static class HostRewriterTests
    {
        private const string Find = "clientsettingscdn.roblox.com";
        private const string Repl = "clientsettings.roblox.com";

        public static void Register()
        {
            TestRunner.Add("HostRewriter: Host satiri yoksa degismeden gecer", NoMatch);
            TestRunner.Add("HostRewriter: gercek Host basligi yeniden yazma", RealHostHeader);
            TestRunner.Add("HostRewriter: sinirda bolunmus baslik (iki parca)", SplitTwo);
            TestRunner.Add("HostRewriter: bayt bayt beslenen istek", ByteByByte);
            TestRunner.Add("HostRewriter: Host buyuk/kucuk harf ve :port", CaseAndPort);
            TestRunner.Add("HostRewriter: govdedeki ad degismez (Content-Length korunur)", BodyUntouched);
            TestRunner.Add("HostRewriter: govde sonu bekletilmez", BodyNotHeld);
            TestRunner.Add("HostRewriter: keep-alive ikinci istek de yeniden yazilir", KeepAlive);
            TestRunner.Add("HostRewriter: chunked sonrasi dokunmadan gecer", ChunkedPassthrough);
            TestRunner.Add("HostRewriter: baska Host ve diger basliklar degismez", OtherHost);
            TestRunner.Add("HostRewriter: tamamlanmamis baslik flush'ta aynen cikar", PartialFlush);
        }

        // Parcalari sirayla besleyip tum ciktiyi (Flush dahil) string olarak toplar.
        private static string Run(HostRewriter rw, params string[] chunks)
        {
            var all = new List<byte>();
            foreach (string c in chunks)
            {
                byte[] b = Encoding.ASCII.GetBytes(c);
                all.AddRange(rw.Process(b, b.Length));
            }
            all.AddRange(rw.Flush());
            return Encoding.ASCII.GetString(all.ToArray());
        }

        private static string Get(string host)
        {
            return "GET /v2/client-version/WindowsPlayer HTTP/1.1\r\n"
                 + "Host: " + host + "\r\n"
                 + "User-Agent: Roblox/WinInet\r\n\r\n";
        }

        private static void NoMatch()
        {
            var rw = new HostRewriter(Find, Repl);
            string req = "GET / HTTP/1.1\r\nUser-Agent: x\r\n\r\n";
            Assert.Equal(req, Run(rw, req), "Host yok");
        }

        private static void RealHostHeader()
        {
            var rw = new HostRewriter(Find, Repl);
            Assert.Equal(Get(Repl), Run(rw, Get(Find)), "Host basligi cevrildi");
        }

        private static void SplitTwo()
        {
            var rw = new HostRewriter(Find, Repl);
            string req = Get(Find);
            int cut = req.IndexOf("cdn.roblox", StringComparison.Ordinal);
            Assert.Equal(Get(Repl), Run(rw, req.Substring(0, cut), req.Substring(cut)), "iki parca sinir");
        }

        private static void ByteByByte()
        {
            var rw = new HostRewriter(Find, Repl);
            var parts = new List<string>();
            foreach (char ch in Get(Find)) parts.Add(ch.ToString());
            Assert.Equal(Get(Repl), Run(rw, parts.ToArray()), "bayt bayt");
        }

        private static void CaseAndPort()
        {
            var rw = new HostRewriter(Find, Repl);
            string req = "GET / HTTP/1.1\r\nhost: ClientSettingsCDN.roblox.com:443\r\n\r\n";
            Assert.Equal("GET / HTTP/1.1\r\nhost: clientsettings.roblox.com:443\r\n\r\n", Run(rw, req), "harf + port");
        }

        private static void BodyUntouched()
        {
            var rw = new HostRewriter(Find, Repl);
            string body = "x=" + Find;
            string req = "POST /a HTTP/1.1\r\nHost: " + Find + "\r\nContent-Length: " + body.Length + "\r\n\r\n" + body;
            string exp = "POST /a HTTP/1.1\r\nHost: " + Repl + "\r\nContent-Length: " + body.Length + "\r\n\r\n" + body;
            Assert.Equal(exp, Run(rw, req), "govde ayni");
        }

        private static void BodyNotHeld()
        {
            var rw = new HostRewriter(Find, Repl);
            string req = "POST /a HTTP/1.1\r\nHost: x\r\nContent-Length: 3\r\n\r\nabc";
            byte[] b = Encoding.ASCII.GetBytes(req);
            byte[] o = rw.Process(b, b.Length);
            Assert.Equal(req, Encoding.ASCII.GetString(o), "govde hemen gonderildi");
            Assert.Equal(0, rw.Flush().Length, "bekleyen yok");
        }

        private static void KeepAlive()
        {
            var rw = new HostRewriter(Find, Repl);
            string r1 = "POST /a HTTP/1.1\r\nHost: " + Find + "\r\nContent-Length: 4\r\n\r\n\r\n\r\n";
            string e1 = "POST /a HTTP/1.1\r\nHost: " + Repl + "\r\nContent-Length: 4\r\n\r\n\r\n\r\n";
            Assert.Equal(e1 + Get(Repl), Run(rw, r1 + Get(Find)), "iki istek");
        }

        private static void ChunkedPassthrough()
        {
            var rw = new HostRewriter(Find, Repl);
            string r1 = "POST /a HTTP/1.1\r\nHost: " + Find + "\r\nTransfer-Encoding: chunked\r\n\r\n";
            string rest = "3\r\nabc\r\n0\r\n\r\n" + Get(Find);
            string e1 = "POST /a HTTP/1.1\r\nHost: " + Repl + "\r\nTransfer-Encoding: chunked\r\n\r\n";
            Assert.Equal(e1 + rest, Run(rw, r1 + rest), "chunked sonrasi aynen");
        }

        private static void OtherHost()
        {
            var rw = new HostRewriter(Find, Repl);
            string req = "GET / HTTP/1.1\r\nHost: www.roblox.com\r\nReferer: https://" + Find + "/\r\n\r\n";
            Assert.Equal(req, Run(rw, req), "baska host");
        }

        private static void PartialFlush()
        {
            var rw = new HostRewriter(Find, Repl);
            Assert.Equal("GET / HTTP/1.1\r\nHost: " + Find, Run(rw, "GET / HTTP/1.1\r\nHost: " + Find), "yarim baslik");
        }
    }
}
