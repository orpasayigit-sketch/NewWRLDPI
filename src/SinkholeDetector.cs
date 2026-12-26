// NewWRLDPI - DNS sinkhole tespiti (saf)
//
// Yurt/operator DNS'i engelli alan adi icin NXDOMAIN, ozel bir IP (engel
// sayfasi sunucusu), TIB'in 195.175.x adresi ya da tum engelli adlar icin
// ayni genel IP dondurebilir. Duz DNS yaniti DoH yanitiyla karsilastirilir.
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

namespace NewWRLDPI
{
    internal enum Sinkhole
    {
        None = 0,
        Nxdomain,        // bilinen alan adi icin "yok" dendi
        PrivateIp,       // ozel/yerel araliga cozuldu
        SameIpForAll,    // engelli hedefler ayni IP'ye, kontrol baska IP'ye
        TibHijack,       // 195.175.x (TIB/BTK engel sunucusu)
        DiffersFromDoh,  // DoH'tan farkli genel IP (CDN farki olabilir; hukum degil)
        NoAnswer,        // hic adres yok
        HostsRelay,      // U10: bizim hosts blogumuz adi yerel relay'e (127.0.0.1) yonlendiriyor; engel degil
        HostsStale       // U14: hosts blogumuz duruyor ama 127.0.0.1:443'te dinleyen yok (bayat blok); ag engeli degil
    }

    internal static class SinkholeDetector
    {
        public static bool IsSpecialRange(IPAddress ip)
        {
            if (ip == null) return false;
            if (ip.AddressFamily != AddressFamily.InterNetwork) return IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.IPv6Any);
            byte[] b = ip.GetAddressBytes();
            if (b[0] == 0) return true;                                   // 0.0.0.0/8
            if (b[0] == 10) return true;                                  // 10/8
            if (b[0] == 127) return true;                                 // 127/8
            if (b[0] == 169 && b[1] == 254) return true;                  // 169.254/16
            if (b[0] == 172 && b[1] >= 16 && b[1] <= 31) return true;     // 172.16/12
            if (b[0] == 192 && b[1] == 168) return true;                  // 192.168/16
            if (b[0] == 100 && b[1] >= 64 && b[1] <= 127) return true;    // 100.64/10
            if (b[0] == 195 && b[1] == 175) return true;                  // TIB
            return false;
        }

        public static bool IsTib(IPAddress ip)
        {
            if (ip == null || ip.AddressFamily != AddressFamily.InterNetwork) return false;
            byte[] b = ip.GetAddressBytes();
            return b[0] == 195 && b[1] == 175;
        }

        // plain: duz DNS'in (yurt) hedefe verdigi adresler; doh: guvenilir DoH yaniti;
        // control: duz DNS'in engelsiz kontrol alanina (example.com) verdigi adresler;
        // otherPlain: duz DNS'in BASKA bir engelli hedefe verdigi adresler.
        public static Sinkhole Classify(int rcode, List<IPAddress> plain, List<IPAddress> doh,
                                        List<IPAddress> control, List<IPAddress> otherPlain)
        {
            if (rcode == DnsMessage.RcodeNxdomain) return Sinkhole.Nxdomain;
            if (plain == null || plain.Count == 0) return Sinkhole.NoAnswer;
            foreach (var ip in plain) if (IsTib(ip)) return Sinkhole.TibHijack;
            foreach (var ip in plain) if (IsSpecialRange(ip)) return Sinkhole.PrivateIp;
            if (doh != null && Overlaps(plain, doh)) return Sinkhole.None;
            if (otherPlain != null && otherPlain.Count > 0 && SameSet(plain, otherPlain)
                && control != null && control.Count > 0 && !Overlaps(plain, control))
                return Sinkhole.SameIpForAll;
            if (doh == null || doh.Count == 0) return Sinkhole.None;
            return Sinkhole.DiffersFromDoh;
        }

        public static string Label(Sinkhole s)
        {
            switch (s)
            {
                case Sinkhole.Nxdomain: return "→ SINKHOLE(nxdomain)";
                case Sinkhole.PrivateIp: return "→ SINKHOLE(özel IP)";
                case Sinkhole.SameIpForAll: return "→ SINKHOLE(tüm hedefler aynı IP)";
                case Sinkhole.TibHijack: return "→ SINKHOLE(TİB 195.175.x)";
                case Sinkhole.DiffersFromDoh: return "→ DoH'tan farklı (CDN olabilir)";
                case Sinkhole.NoAnswer: return "→ yanıt yok";
                case Sinkhole.HostsRelay: return "→ hosts → yerel relay (NewWRLDPI, engel değil)";
                case Sinkhole.HostsStale: return "→ bayat hosts bloğu (relay çalışmıyor; NewWRLDPI, ağ engeli değil)";
                default: return "";
            }
        }

        private static bool Overlaps(List<IPAddress> a, List<IPAddress> b)
        {
            foreach (var x in a) foreach (var y in b) if (x.Equals(y)) return true;
            return false;
        }

        private static bool SameSet(List<IPAddress> a, List<IPAddress> b)
        {
            if (a.Count != b.Count) return false;
            foreach (var x in a) { bool f = false; foreach (var y in b) if (x.Equals(y)) { f = true; break; } if (!f) return false; }
            return true;
        }
    }
}
