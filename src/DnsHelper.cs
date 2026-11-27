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

        public static string SetDns(string primary, string secondary)
        {
            var sb = new StringBuilder();
            foreach (string name in GetConnectedInterfaces())
            {
                sb.AppendLine(RunNetsh("interface ip set dns name=\"" + name + "\" static " + primary + " primary"));
                if (!string.IsNullOrEmpty(secondary))
                    sb.AppendLine(RunNetsh("interface ip add dns name=\"" + name + "\" " + secondary + " index=2"));
            }
            return "DNS ayarlandi (" + primary + (string.IsNullOrEmpty(secondary) ? "" : ", " + secondary) + ").";
        }

        public static string ResetDns()
        {
            foreach (string name in GetConnectedInterfaces())
                RunNetsh("interface ip set dns name=\"" + name + "\" dhcp");
            return "DNS otomatige (DHCP) donduruldu.";
        }
    }
}
