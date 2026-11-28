// NewWRLDDPI - DNS yardimcisi (opsiyonel)
//
// Bazi engellemeler DNS zehirlemesine dayanir. Bu yardimci, aktif ag
// baglantilarinin DNS sunucusunu secilen bir cozumleyiciye ayarlar veya
// otomatige (DHCP) geri dondurur. Tamamen geri alinabilir; netsh kullanir.
using System;
using System.Diagnostics;
using System.Text;

namespace NewWRLDDPI
{
    internal static class DnsHelper
    {
        // Yaygin, sansurden bagimsiz cozumleyiciler (kullanici secebilir).
        public static readonly string[] Resolvers =
        {
            "1.1.1.1",   // Cloudflare
            "8.8.8.8",   // Google
            "9.9.9.9"    // Quad9
        };

        private static string RunNetsh(string args)
        {
            var psi = new ProcessStartInfo("netsh", args)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using (var pr = Process.Start(psi))
            {
                string o = pr.StandardOutput.ReadToEnd();
                string e = pr.StandardError.ReadToEnd();
                pr.WaitForExit(10000);
                return (o + e).Trim();
            }
        }

        // "IP Yapilandirmasi" altinda baglanti gorunen tum arayuzlerin adlarini al.
        private static System.Collections.Generic.List<string> GetConnectedInterfaces()
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (var ni in System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up) continue;
                var t = ni.NetworkInterfaceType;
                if (t == System.Net.NetworkInformation.NetworkInterfaceType.Loopback) continue;
                if (t == System.Net.NetworkInformation.NetworkInterfaceType.Tunnel) continue;
                list.Add(ni.Name);
            }
            return list;
        }

        // Bir cozumleyici IP'si icin DoH (DNS-over-HTTPS) sablonu.
        private static string DohTemplate(string ip)
        {
            switch (ip)
            {
                case "1.1.1.1":
                case "1.0.0.1":
                    return "https://cloudflare-dns.com/dns-query";
                case "8.8.8.8":
                case "8.8.4.4":
                    return "https://dns.google/dns-query";
                case "9.9.9.9":
                case "149.112.112.112":
                    return "https://dns.quad9.net/dns-query";
                default:
                    return null;
            }
        }

        // Secilen cozumleyiciyi DoH (sifreli) olarak ayarlar. Turkiye'de duz DNS
        // (port 53) kacirildigi icin sifreli DoH sarttir; udpfallback=no ile
        // kacirilan duz DNS'e geri dusulmez.
        public static string SetDns(string primary, string secondary)
        {
            if (string.IsNullOrEmpty(secondary))
                secondary = primary == "1.1.1.1" ? "8.8.8.8" : "1.1.1.1";

            // DoH sablonlarini kaydet (autoupgrade=yes, udpfallback=no).
            RegisterDoh(primary);
            RegisterDoh(secondary);

            foreach (string name in GetConnectedInterfaces())
            {
                RunNetsh("interface ip set dns name=\"" + name + "\" static " + primary + " primary");
                RunNetsh("interface ip add dns name=\"" + name + "\" " + secondary + " index=2");
            }

            // IPv6 DNS'i de sifreli Cloudflare'e ayarla (v6 sizintisini onle).
            RegisterDohV6("2606:4700:4700::1111");
            foreach (string name in GetConnectedInterfaces())
                RunNetsh("interface ipv6 set dns name=\"" + name + "\" static 2606:4700:4700::1111 primary");

            FlushDns();
            return "DNS sifreli (DoH) olarak ayarlandi: " + primary + ", " + secondary + ".";
        }

        private static void RegisterDoh(string ip)
        {
            string tpl = DohTemplate(ip);
            if (tpl == null) return;
            RunNetsh("dns add encryption server=" + ip + " dohtemplate=" + tpl + " autoupgrade=yes udpfallback=no");
        }

        private static void RegisterDohV6(string ip)
        {
            RunNetsh("dns add encryption server=" + ip + " dohtemplate=https://cloudflare-dns.com/dns-query autoupgrade=yes udpfallback=no");
        }

        private static void FlushDns()
        {
            try
            {
                var psi = new ProcessStartInfo("ipconfig", "/flushdns")
                { UseShellExecute = false, CreateNoWindow = true };
                using (var p = Process.Start(psi)) { p.WaitForExit(5000); }
            }
            catch { }
        }

        public static string ResetDns()
        {
            foreach (string name in GetConnectedInterfaces())
            {
                RunNetsh("interface ip set dns name=\"" + name + "\" dhcp");
                RunNetsh("interface ipv6 set dns name=\"" + name + "\" dhcp");
            }
            foreach (string ip in new string[] { "1.1.1.1", "8.8.8.8", "9.9.9.9", "2606:4700:4700::1111" })
                RunNetsh("dns delete encryption server=" + ip);
            FlushDns();
            return "DNS otomatige (DHCP) donduruldu ve DoH kayitlari kaldirildi.";
        }
    }
}
