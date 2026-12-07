// NewWRLDPI - HostRewriter testleri (akis tabanli bayt desen degistirme)
using System;
using System.Collections.Generic;
using System.Text;

namespace NewWRLDPI.Tests
{
    internal static class HostRewriterTests
    {
        public static void Register()
        {
            TestRunner.Add("HostRewriter: eslesme yoksa degismeden gecer", NoMatch);
            TestRunner.Add("HostRewriter: tek parcada tam eslesme", SingleChunk);
            TestRunner.Add("HostRewriter: sinirda bolunmus eslesme (iki parca)", SplitTwo);
            TestRunner.Add("HostRewriter: bayt bayt beslenen eslesme", ByteByByte);
            TestRunner.Add("HostRewriter: coklu eslesme", Multiple);
            TestRunner.Add("HostRewriter: kismi benzeyen ama eslesmeyen kuyruk flush'ta cikar", PartialTail);
            TestRunner.Add("HostRewriter: gercek Host basligi yeniden yazma", RealHostHeader);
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

        private static void NoMatch()
        {
            var rw = new HostRewriter("abc", "X");
            Assert.Equal("hello world", Run(rw, "hello world"), "eslesme yok");
        }

        private static void SingleChunk()
        {
            var rw = new HostRewriter("abc", "X");
            Assert.Equal("1X2X3", Run(rw, "1abc2abc3"), "tek parca coklu");
        }

        private static void SplitTwo()
        {
            var rw = new HostRewriter("clientsettingscdn.roblox.com", "clientsettings.roblox.com");
            // "clientsettings" | "cdn.roblox.com" sinirinda bolunmus
            Assert.Equal("Host: clientsettings.roblox.com\r\n",
                Run(rw, "Host: clientsettings", "cdn.roblox.com\r\n"), "iki parca sinir");
        }

        private static void ByteByByte()
        {
            var rw = new HostRewriter("abc", "XY");
            var parts = new List<string>();
            foreach (char ch in "zzabcz") parts.Add(ch.ToString());
            Assert.Equal("zzXYz", Run(rw, parts.ToArray()), "bayt bayt");
        }

        private static void Multiple()
        {
            var rw = new HostRewriter("aa", "b");
            Assert.Equal("bbb", Run(rw, "aaaaaa"), "coklu bitisik");
        }

        private static void PartialTail()
        {
            var rw = new HostRewriter("abcd", "X");
            // "xyab" -> "ab" _find'in on-eki, bekletilir; eslesme tamamlanmaz -> flush'ta aynen cikar
            Assert.Equal("xyab", Run(rw, "xyab"), "kismi kuyruk korunur");
        }

        private static void RealHostHeader()
        {
            var rw = new HostRewriter("clientsettingscdn.roblox.com", "clientsettings.roblox.com");
            string req = "GET /v2/client-version/WindowsPlayer HTTP/1.1\r\n"
                       + "Host: clientsettingscdn.roblox.com\r\n"
                       + "User-Agent: Roblox/WinInet\r\n\r\n";
            string exp = "GET /v2/client-version/WindowsPlayer HTTP/1.1\r\n"
                       + "Host: clientsettings.roblox.com\r\n"
                       + "User-Agent: Roblox/WinInet\r\n\r\n";
            Assert.Equal(exp, Run(rw, req), "Host basligi cevrildi");
        }
    }
}
