// NewWRLDPI - DoH uclari (ad, SNI, yol, onyukleme IP'leri)
//
// Onyukleme IP'leri sistem DNS'i calismadan baglanmayi saglar. Cloudflare'in
// cloudflare-dns.com adi 1.1.1.1 yerine genel CDN IP'lerinde (104.16.x) de
// yanit verir; "genel DNS'i engelle" kurallari genelde 1.1.1.1/8.8.8.8'i hedefler,
// CDN IP'lerini kesmek yuzlerce siteyi bozar. Host = null ise SNI gonderilmez
// ve sertifika IP'ye gore dogrulanir (1.1.1.1 ve 8.8.8.8 bunu destekler).
using System;
using System.Collections.Generic;
using System.Net;

namespace NewWRLDPI
{
    internal sealed class DohEndpoint
    {
        public string Name;                 // rapor/etiket adi
        public string Host;                 // SNI + sertifika adi; null = IP ile
        public string Path = "/dns-query";
        public List<IPAddress> BootstrapIps = new List<IPAddress>();

        public string Label(IPAddress ip)
        {
            return (Host ?? "SNI yok") + "@" + ip;
        }

        private static DohEndpoint Make(string host, string path, params string[] ips)
        {
            var e = new DohEndpoint { Name = host ?? ips[0], Host = host, Path = path };
            foreach (string s in ips) e.BootstrapIps.Add(IPAddress.Parse(s));
            return e;
        }

        // Deneme sirasi: engellenmesi zor olandan kolay olana.
        public static List<DohEndpoint> Default()
        {
            return new List<DohEndpoint>
            {
                Make("cloudflare-dns.com", "/dns-query", "104.16.248.249", "104.16.249.249"),
                Make("dns.adguard-dns.com", "/dns-query", "94.140.14.14", "94.140.15.15"),
                Make("dns.mullvad.net", "/dns-query", "194.242.2.2"),
                Make("dns.quad9.net", "/dns-query", "9.9.9.9", "149.112.112.112"),
                Make("dns.google", "/dns-query", "8.8.8.8", "8.8.4.4"),
                Make("doh.opendns.com", "/dns-query", "146.112.41.2"),
                Make(null, "/dns-query", "1.1.1.1"),
                Make(null, "/dns-query", "8.8.8.8")
            };
        }
    }
}
