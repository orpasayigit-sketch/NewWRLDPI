// NewWRLDPI - HttpProbe testleri (engel sayfasi yaniti ayristirma ve imza)
using System;
using System.Text;

namespace NewWRLDPI.Tests
{
    internal static class HttpProbeTests
    {
        public static void Register()
        {
            TestRunner.Add("HttpProbe.Parse: durum, Location, Server, ilk 300", Parse);
            TestRunner.Add("HttpProbe.Parse: bozuk/bos -> null", ParseBad);
            TestRunner.Add("HttpProbe.Fingerprint: FortiGate", Forti);
            TestRunner.Add("HttpProbe.Fingerprint: Sophos / Palo Alto / Check Point / Umbrella", Others);
            TestRunner.Add("HttpProbe.Fingerprint: TIB/BTK", Tib);
            TestRunner.Add("HttpProbe.Fingerprint: normal yanit -> null", Clean);
            TestRunner.Add("HttpProbe.BuildGet: Host basligi", Get);
        }

        private static HttpProbeResult P(string s) { return HttpProbe.Parse(Encoding.UTF8.GetBytes(s)); }

        private static void Parse()
        {
            var r = P("HTTP/1.1 302 Found\r\nLocation: http://10.20.0.1:8008/block?u=x\r\nServer: nginx\r\n\r\n<html>engellendi</html>");
            Assert.NotNull(r, "sonuc");
            Assert.Equal("HTTP/1.1 302 Found", r.StatusLine, "durum satiri");
            Assert.Equal(302, r.Status, "durum kodu");
            Assert.Equal("http://10.20.0.1:8008/block?u=x", r.Location, "Location");
            Assert.Equal("nginx", r.Server, "Server");
            Assert.Equal("<html>engellendi</html>", r.BodyStart, "govde basi");
            string longBody = new string('x', 1000);
            r = P("HTTP/1.1 200 OK\r\n\r\n" + longBody);
            Assert.Equal(300, r.BodyStart.Length, "ilk 300 ile sinirli");
        }

        private static void ParseBad()
        {
            Assert.Null(HttpProbe.Parse(null), "null");
            Assert.Null(HttpProbe.Parse(new byte[0]), "bos");
            Assert.Null(P("merhaba"), "HTTP degil");
        }

        private static void Forti()
        {
            Assert.Equal("FortiGate", HttpProbe.Fingerprint(P("HTTP/1.1 200 OK\r\n\r\n<title>Web Page Blocked</title>FortiGuard")), "FortiGuard");
            Assert.Equal("FortiGate", HttpProbe.Fingerprint(P("HTTP/1.1 303 See Other\r\nLocation: https://fw.yurt:1003/fgtauth?abc\r\n\r\n")), "fgtauth");
        }

        private static void Others()
        {
            Assert.Equal("Sophos", HttpProbe.Fingerprint(P("HTTP/1.1 403 Forbidden\r\n\r\nSophos Web Filtering blocked")), "Sophos");
            Assert.Equal("Palo Alto", HttpProbe.Fingerprint(P("HTTP/1.1 503 OK\r\n\r\nPalo Alto Networks URL Filtering")), "Palo Alto");
            Assert.Equal("Check Point", HttpProbe.Fingerprint(P("HTTP/1.1 200 OK\r\n\r\n<body>UserCheck Portal</body>")), "Check Point");
            Assert.Equal("Cisco Umbrella", HttpProbe.Fingerprint(P("HTTP/1.1 302 Found\r\nLocation: https://block.opendns.com/?url=x\r\n\r\n")), "Umbrella");
        }

        private static void Tib()
        {
            Assert.Equal("TİB/BTK", HttpProbe.Fingerprint(P("HTTP/1.1 200 OK\r\n\r\nBu siteye erişim engellendi")), "erisim engellendi");
            Assert.Equal("TİB/BTK", HttpProbe.Fingerprint(P("HTTP/1.1 302 Found\r\nLocation: http://195.175.254.2/\r\n\r\n")), "195.175.254");
        }

        private static void Clean()
        {
            Assert.Null(HttpProbe.Fingerprint(P("HTTP/1.1 301 Moved\r\nLocation: https://discord.com/\r\nServer: cloudflare\r\n\r\n")), "normal yonlendirme");
            Assert.Null(HttpProbe.Fingerprint(null), "null");
        }

        private static void Get()
        {
            string req = Encoding.ASCII.GetString(HttpProbe.BuildGet("discord.com"));
            Assert.True(req.StartsWith("GET / HTTP/1.1\r\n"), "istek satiri");
            Assert.True(req.IndexOf("\r\nHost: discord.com\r\n") >= 0, "Host");
            Assert.True(req.IndexOf("\r\nConnection: close\r\n") >= 0, "close");
            Assert.True(req.EndsWith("\r\n\r\n"), "bitis");
        }
    }
}
