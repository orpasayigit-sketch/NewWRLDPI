// NewWRLDPI - HostsFile testleri (Roblox adlarini 127.0.0.1'e yonlendiren hosts blogu)
//
// Saf parcalar (BuildBlock/StripBlock/Merge) ve dosya gidis-donus (gecici dosyada).
using System;
using System.IO;

namespace NewWRLDPI.Tests
{
    internal static class HostsFileTests
    {
        public static void Register()
        {
            TestRunner.Add("HostsFile.DefaultHosts: www.roblox.com dahil, kucuk harf, tekrarsiz", DefaultHosts);
            TestRunner.Add("HostsFile.BuildBlock: isaretciler + her ad icin yonlendirme satiri", BuildBlock);
            TestRunner.Add("HostsFile.StripBlock: blogu cikarir, diger satirlari korur", StripRemoves);
            TestRunner.Add("HostsFile.StripBlock: blok yoksa icerik degismez", StripNoBlock);
            TestRunner.Add("HostsFile.Merge: ilgisiz satirlari korur, blok ekler", MergeKeeps);
            TestRunner.Add("HostsFile.Merge: iki kez = tek blok (idempotent)", MergeIdempotent);
            TestRunner.Add("HostsFile.Apply/Remove: gecici dosyada gidis-donus", ApplyRemoveRoundTrip);
        }

        private static int Count(string haystack, string needle)
        {
            int n = 0, i = 0;
            while ((i = haystack.IndexOf(needle, i, StringComparison.Ordinal)) >= 0) { n++; i += needle.Length; }
            return n;
        }

        private static void DefaultHosts()
        {
            string[] h = HostsFile.DefaultHosts;
            Assert.True(h != null && h.Length > 0, "varsayilan liste bos olmamali");
            bool hasWww = false, hasApex = false;
            var seen = new System.Collections.Generic.Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (string s in h)
            {
                if (s == "www.roblox.com") hasWww = true;
                if (s == "roblox.com") hasApex = true;
                Assert.Equal(s.ToLowerInvariant(), s, "kucuk harf: " + s);
                Assert.False(seen.ContainsKey(s), "tekrar yok: " + s);
                seen[s] = true;
            }
            Assert.True(hasWww, "www.roblox.com olmali");
            Assert.True(hasApex, "roblox.com olmali");
        }

        private static void BuildBlock()
        {
            string b = HostsFile.BuildBlock(new string[] { "www.roblox.com", "apis.roblox.com" }, "127.0.0.1");
            Assert.True(b.IndexOf(HostsFile.BeginMarker, StringComparison.Ordinal) >= 0, "baslangic isareti");
            Assert.True(b.IndexOf(HostsFile.EndMarker, StringComparison.Ordinal) >= 0, "bitis isareti");
            Assert.True(b.IndexOf("127.0.0.1 www.roblox.com", StringComparison.Ordinal) >= 0, "www satiri");
            Assert.True(b.IndexOf("127.0.0.1 apis.roblox.com", StringComparison.Ordinal) >= 0, "apis satiri");
        }

        private static void StripRemoves()
        {
            string content = "1.2.3.4 keep.example\r\n" +
                HostsFile.BeginMarker + "\r\n127.0.0.1 www.roblox.com\r\n" + HostsFile.EndMarker + "\r\n" +
                "5.6.7.8 also.keep\r\n";
            string s = HostsFile.StripBlock(content);
            Assert.True(s.IndexOf(HostsFile.BeginMarker, StringComparison.Ordinal) < 0, "baslangic gitti");
            Assert.True(s.IndexOf("www.roblox.com", StringComparison.Ordinal) < 0, "yonlendirme satiri gitti");
            Assert.True(s.IndexOf("keep.example", StringComparison.Ordinal) >= 0, "ilk satir korundu");
            Assert.True(s.IndexOf("also.keep", StringComparison.Ordinal) >= 0, "son satir korundu");
        }

        private static void StripNoBlock()
        {
            string content = "1.2.3.4 keep.example\r\n10.0.0.1 other\r\n";
            string s = HostsFile.StripBlock(content);
            Assert.True(s.IndexOf("keep.example", StringComparison.Ordinal) >= 0, "satir korundu");
            Assert.True(s.IndexOf("other", StringComparison.Ordinal) >= 0, "satir korundu 2");
        }

        private static void MergeKeeps()
        {
            string content = "1.2.3.4 keep.example\r\n";
            string m = HostsFile.Merge(content, new string[] { "www.roblox.com" }, "127.0.0.1");
            Assert.True(m.IndexOf("keep.example", StringComparison.Ordinal) >= 0, "ilgisiz satir korundu");
            Assert.True(m.IndexOf("127.0.0.1 www.roblox.com", StringComparison.Ordinal) >= 0, "blok eklendi");
            Assert.Equal(1, Count(m, HostsFile.BeginMarker), "tek baslangic");
        }

        private static void MergeIdempotent()
        {
            string content = "1.2.3.4 keep.example\r\n";
            string once = HostsFile.Merge(content, new string[] { "www.roblox.com", "apis.roblox.com" }, "127.0.0.1");
            string twice = HostsFile.Merge(once, new string[] { "www.roblox.com", "apis.roblox.com" }, "127.0.0.1");
            Assert.Equal(1, Count(twice, HostsFile.BeginMarker), "ikinci merge tek blok birakir");
            Assert.Equal(1, Count(twice, "127.0.0.1 www.roblox.com"), "www satiri bir kez");
        }

        private static void ApplyRemoveRoundTrip()
        {
            string tmp = Path.GetTempFileName();
            try
            {
                File.WriteAllText(tmp, "1.1.1.1 keep.example\r\n");
                HostsFile.Apply(tmp, new string[] { "www.roblox.com" }, "127.0.0.1");
                string after = File.ReadAllText(tmp);
                Assert.True(after.IndexOf("127.0.0.1 www.roblox.com", StringComparison.Ordinal) >= 0, "uygulandi");
                Assert.True(after.IndexOf("keep.example", StringComparison.Ordinal) >= 0, "mevcut korundu");

                HostsFile.Apply(tmp, new string[] { "www.roblox.com" }, "127.0.0.1");
                Assert.Equal(1, Count(File.ReadAllText(tmp), HostsFile.BeginMarker), "ikinci uygulama tek blok");

                HostsFile.Remove(tmp);
                string removed = File.ReadAllText(tmp);
                Assert.True(removed.IndexOf(HostsFile.BeginMarker, StringComparison.Ordinal) < 0, "blok kaldirildi");
                Assert.True(removed.IndexOf("keep.example", StringComparison.Ordinal) >= 0, "mevcut hala korundu");
            }
            finally { try { File.Delete(tmp); } catch { } }
        }
    }
}
