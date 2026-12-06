// NewWRLDPI - SinkholeDetector testleri (DNS yanitinin sahte/yonlendirilmis olup olmadigi)
using System;
using System.Collections.Generic;
using System.Net;

namespace NewWRLDPI.Tests
{
    internal static class SinkholeDetectorTests
    {
        public static void Register()
        {
            TestRunner.Add("Sinkhole.IsSpecialRange: ozel/yerel araliklar", Special);
            TestRunner.Add("Sinkhole.IsSpecialRange: genel adresler degil", NotSpecial);
            TestRunner.Add("Sinkhole.Classify: NXDOMAIN bilinen alan -> Nxdomain", Nx);
            TestRunner.Add("Sinkhole.Classify: ozel IP -> PrivateIp", Priv);
            TestRunner.Add("Sinkhole.Classify: 195.175.x -> TibHijack", Tib);
            TestRunner.Add("Sinkhole.Classify: DoH ile kesisiyor -> None", Overlap);
            TestRunner.Add("Sinkhole.Classify: hedefler ayni IP, kontrol farkli -> SameIpForAll", Same);
            TestRunner.Add("Sinkhole.Classify: DoH'tan farkli genel IP -> DiffersFromDoh (hukum degil)", Differs);
            TestRunner.Add("Sinkhole.Classify: yanit yok -> NoAnswer", None);
            TestRunner.Add("Sinkhole.Label: Turkce etiket", Label);
        }

        private static List<IPAddress> Ips(params string[] s)
        {
            var l = new List<IPAddress>();
            foreach (string x in s) l.Add(IPAddress.Parse(x));
            return l;
        }

        private static void Special()
        {
            foreach (string ip in new[] { "0.0.0.0", "10.1.2.3", "172.16.0.1", "172.31.255.255", "192.168.1.1", "127.0.0.1", "169.254.1.1", "100.64.0.1", "195.175.254.2" })
                Assert.True(SinkholeDetector.IsSpecialRange(IPAddress.Parse(ip)), ip + " ozel olmali");
        }

        private static void NotSpecial()
        {
            foreach (string ip in new[] { "162.159.128.233", "172.32.0.1", "172.15.0.1", "100.63.0.1", "100.128.0.1", "8.8.8.8", "195.174.1.1" })
                Assert.False(SinkholeDetector.IsSpecialRange(IPAddress.Parse(ip)), ip + " ozel olmamali");
        }

        private static void Nx()
        {
            var r = SinkholeDetector.Classify(3, Ips(), Ips("162.159.128.233"), Ips("93.184.216.34"), null);
            Assert.Equal((int)Sinkhole.Nxdomain, (int)r, "nxdomain");
        }

        private static void Priv()
        {
            var r = SinkholeDetector.Classify(0, Ips("10.20.0.99"), Ips("162.159.128.233"), Ips("93.184.216.34"), null);
            Assert.Equal((int)Sinkhole.PrivateIp, (int)r, "ozel ip");
        }

        private static void Tib()
        {
            var r = SinkholeDetector.Classify(0, Ips("195.175.254.2"), Ips("162.159.128.233"), Ips("93.184.216.34"), null);
            Assert.Equal((int)Sinkhole.TibHijack, (int)r, "TIB");
        }

        private static void Overlap()
        {
            var r = SinkholeDetector.Classify(0, Ips("162.159.138.232", "162.159.128.233"), Ips("162.159.128.233"), Ips("93.184.216.34"), null);
            Assert.Equal((int)Sinkhole.None, (int)r, "kesisim");
        }

        private static void Same()
        {
            // Hedef ve diger hedef ayni genel IP'ye, kontrol baska IP'ye cozuluyor: engel sunucusu.
            var r = SinkholeDetector.Classify(0, Ips("185.1.1.1"), Ips("162.159.128.233"), Ips("93.184.216.34"), Ips("185.1.1.1"));
            Assert.Equal((int)Sinkhole.SameIpForAll, (int)r, "ayni ip");
        }

        private static void Differs()
        {
            var r = SinkholeDetector.Classify(0, Ips("185.1.1.1"), Ips("162.159.128.233"), Ips("93.184.216.34"), Ips("104.16.1.1"));
            Assert.Equal((int)Sinkhole.DiffersFromDoh, (int)r, "farkli ama hukum yok");
            // DoH yaniti yoksa karsilastirma yapilamaz -> None.
            r = SinkholeDetector.Classify(0, Ips("185.1.1.1"), null, Ips("93.184.216.34"), null);
            Assert.Equal((int)Sinkhole.None, (int)r, "DoH yoksa None");
        }

        private static void None()
        {
            var r = SinkholeDetector.Classify(0, Ips(), Ips("162.159.128.233"), Ips("93.184.216.34"), null);
            Assert.Equal((int)Sinkhole.NoAnswer, (int)r, "bos yanit");
            r = SinkholeDetector.Classify(-1, null, null, null, null);
            Assert.Equal((int)Sinkhole.NoAnswer, (int)r, "null");
        }

        private static void Label()
        {
            Assert.Equal("", SinkholeDetector.Label(Sinkhole.None), "None bos");
            Assert.True(SinkholeDetector.Label(Sinkhole.PrivateIp).IndexOf("SINKHOLE") >= 0, "etiket SINKHOLE icerir");
            Assert.True(SinkholeDetector.Label(Sinkhole.Nxdomain).IndexOf("nxdomain") >= 0, "nxdomain etiketi");
        }
    }
}
