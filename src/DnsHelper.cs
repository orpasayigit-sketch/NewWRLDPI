// NewWRLDPI - DNS yardimcisi: mod karari, guvenlik kapisi, yedek, kurtarma
//
// Turkiye'de operatorler duz DNS'i (53) kacirir; bazi yurt/kurum aglari ise
// DIS DNS'E ERISIMI TAMAMEN KESER. Ikinci durumda sistem DNS'ini 1.1.1.1'e
// cevirmek interneti oldurur. Bu yuzden:
//   1. DNS degistirilmeden once hedefe GERCEKTEN ulasilabildigi sinanir (kapi).
//   2. Mevcut ayar yedeklenir (dns-yedek.ini); geri alma yedekten yapilir.
//   3. Onceki calistirmadan bozuk kalan ayar acilista kendiliginden duzeltilir.
// Modlar: System (dokunma), DohWindows (Win11 yerlesik DoH), LocalStub
// (127.0.0.1:53 -> DoH; bkz. LocalDnsStub), Auto (sondaya gore sec).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using Microsoft.Win32;

namespace NewWRLDPI
{
    internal enum DnsMode
    {
        System = 0,      // degistirme
        DohWindows,      // Windows 11 yerlesik DoH (netsh dns add encryption)
        LocalStub,       // yerel DNS stub -> DoH
        Auto             // sondaya gore sec
    }

    // Saf karar mantigi (test edilir).
    internal static class DnsPolicy
    {
        public static DnsMode Decide(DnsMode requested, bool win11, bool windowsDohOk, bool stubDohOk, out string reason)
        {
            reason = "";
            switch (requested)
            {
                case DnsMode.System:
                    reason = "ayar: değiştirme";
                    return DnsMode.System;

                case DnsMode.DohWindows:
                    if (!win11) { reason = "Windows DoH yalnızca Windows 11'de var; bu Windows 10. 'Yerel DNS' modunu deneyin."; return DnsMode.System; }
                    if (!windowsDohOk) { reason = "Windows DoH çözümleyicisine (1.1.1.1 vb.) erişilemiyor; bu ağ dış DNS'i kesiyor olabilir."; return DnsMode.System; }
                    return DnsMode.DohWindows;

                case DnsMode.LocalStub:
                    if (!stubDohOk) { reason = "hiçbir DoH ucuna erişilemedi; yerel DNS başlatılmadı."; return DnsMode.System; }
                    return DnsMode.LocalStub;

                default: // Auto
                    if (win11 && windowsDohOk) return DnsMode.DohWindows;
                    if (stubDohOk) return DnsMode.LocalStub;
                    reason = win11
                        ? "ne Windows DoH ne de başka bir DoH ucuna erişilebildi; bu ağda DNS değiştirilmiyor."
                        : "Windows 10'da Windows DoH yok ve hiçbir DoH ucuna erişilemedi; DNS değiştirilmiyor.";
                    return DnsMode.System;
            }
        }

        public static DnsMode ParseMode(string s)
        {
            if (s == null) return DnsMode.Auto;
            switch (s.Trim().ToLowerInvariant())
            {
                case "system": return DnsMode.System;
                case "doh_windows": return DnsMode.DohWindows;
                case "local_stub": return DnsMode.LocalStub;
                default: return DnsMode.Auto;
            }
        }

        public static string ModeToString(DnsMode m)
        {
            switch (m)
            {
                case DnsMode.System: return "system";
                case DnsMode.DohWindows: return "doh_windows";
                case DnsMode.LocalStub: return "local_stub";
                default: return "auto";
            }
        }
    }

    internal sealed class DnsApplyResult
    {
        public DnsMode Requested;
        public DnsMode ModeApplied = DnsMode.System;
        public bool StubRunning;
        public string Message = "";
    }

    internal static class DnsHelper
    {
        // Yaygin, sansurden bagimsiz cozumleyiciler (kullanici secebilir).
        public static readonly string[] Resolvers =
        {
            "1.1.1.1",   // Cloudflare
            "8.8.8.8",   // Google
            "9.9.9.9"    // Quad9
        };

        // Bu surecin son Apply sonucu (Teardown bunu kullanir).
        public static DnsApplyResult Current;

        public static string BackupPath
        {
            get { return Path.Combine(AppConfig.AppContextDir(), DnsBackup.FileName); }
        }

        private const int ProbeTimeoutMs = 3000;

        // ----------------------------------------------------------------
        // Uygulama: kapi + yedek + degisiklik
        // ----------------------------------------------------------------

        public static DnsApplyResult Apply(AppConfig cfg, Action<string> log)
        {
            if (log == null) log = delegate { };
            var res = new DnsApplyResult { Requested = cfg.DnsMode };
            if (cfg.DnsMode == DnsMode.System)
            {
                res.Message = "DNS değiştirilmedi (ayar: değiştirme).";
                log(res.Message);
                Current = res;
                return res;
            }

            bool win11 = IsWindows11();
            bool winDohOk = false;
            if (win11 && (cfg.DnsMode == DnsMode.DohWindows || cfg.DnsMode == DnsMode.Auto))
            {
                string detail;
                var sw = Stopwatch.StartNew();
                winDohOk = ProbeWindowsStyleDoh(cfg.DnsPrimary, out detail);
                log(winDohOk
                    ? "DoH doğrulandı (" + cfg.DnsPrimary + ", " + sw.ElapsedMilliseconds + " ms)."
                    : "DoH sondası başarısız (" + cfg.DnsPrimary + "): " + detail);
            }
            else if (!win11 && cfg.DnsMode == DnsMode.DohWindows)
            {
                log("Windows 10 algılandı; yerleşik DoH yok.");
            }

            bool stubDohOk = false;   // LocalStub (Asama C) eklenince DohSelector.ProbeAll ile dolar.

            string why;
            DnsMode decided = DnsPolicy.Decide(cfg.DnsMode, win11, winDohOk, stubDohOk, out why);
            switch (decided)
            {
                case DnsMode.DohWindows:
                    BackupIfNeeded("doh_windows");
                    res.ModeApplied = DnsMode.DohWindows;
                    res.Message = SetDohWindows(cfg.DnsPrimary, cfg.DnsSecondary);
                    break;
                case DnsMode.LocalStub:
                    res.ModeApplied = DnsMode.System;
                    res.Message = "DNS değiştirilmedi: yerel DNS bu sürümde henüz yok.";
                    break;
                default:
                    res.ModeApplied = DnsMode.System;
                    res.Message = "DNS değiştirilmedi: " + why;
                    break;
            }
            log(res.Message);
            Current = res;
            return res;
        }

        // Bu surecin yaptigi degisikligi geri al. Windows DoH kalici birakilir
        // (GUI kapaninca Discord yine engellenmesin — bkz. 852da41); yalnizca
        // yerel stub modunda DNS geri yuklenir (dinleyen kalmayacagi icin).
        public static void Teardown(Action<string> log)
        {
            var cur = Current;
            Current = null;
            if (cur == null || cur.ModeApplied != DnsMode.LocalStub) return;
            try
            {
                string msg = ResetDns();
                if (log != null) log("DNS geri alındı: " + msg);
            }
            catch (Exception ex)
            {
                if (log != null) log("DNS geri alınamadı: " + ex.Message);
            }
        }

        // Onceki calistirmadan kalan BOZUK ayar varsa duzelt. "Bozuk": DNS bizim
        // sunucularimiza isaret ediyor ve (127.0.0.1'de dinleyen yok YA DA sistem
        // cozumlemesi calismiyor). Kullanicinin kendi elle yazdigi DNS'e dokunulmaz;
        // calisan DoH ayari da korunur.
        public static bool RecoverIfBroken(Action<string> log)
        {
            try
            {
                var backup = DnsBackup.Load(BackupPath);
                if (backup == null) return false;
                var cur = DnsBackup.CurrentV4Servers();
                if (!DnsBackup.IsOurs(cur)) return false;

                bool loopback = false;
                foreach (string s in cur) if (s.StartsWith("127.")) loopback = true;

                bool broken;
                if (loopback)
                    broken = DnsProbe.Port53Holder(IPAddress.Loopback) == null;
                else
                    broken = !SystemResolves("example.com", 1500);

                if (!broken) return false;
                string msg = ResetDns();
                if (log != null) log("Önceki çalıştırmadan kalan bozuk DNS ayarı geri alındı. " + msg);
                return true;
            }
            catch (Exception ex)
            {
                if (log != null) log("DNS kurtarma denetimi yapılamadı: " + ex.Message);
                return false;
            }
        }

        private static bool SystemResolves(string host, int timeoutMs)
        {
            try
            {
                IAsyncResult ar = Dns.BeginGetHostAddresses(host, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) return false;
                return Dns.EndGetHostAddresses(ar).Length > 0;
            }
            catch { return false; }
        }

        // ----------------------------------------------------------------
        // Sondalar
        // ----------------------------------------------------------------

        public static bool IsWindows11()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k == null) return false;
                    int build;
                    return int.TryParse(Convert.ToString(k.GetValue("CurrentBuild")), out build) && build >= 22000;
                }
            }
            catch { return false; }
        }

        // Windows'un kendisinin yapacagi DoH alisverisinin aynisi: cozumleyici IP'sine
        // baglan, SNI = sablon alan adi. Basarisizsa Windows DoH ayari interneti keser.
        public static bool ProbeWindowsStyleDoh(string resolverIp, out string detail)
        {
            detail = "";
            string tpl = DohTemplate(resolverIp);
            IPAddress ip;
            if (tpl == null || !IPAddress.TryParse(resolverIp, out ip)) { detail = "bilinmeyen çözümleyici " + resolverIp; return false; }
            Uri u = new Uri(tpl);
            var client = new DohClient();
            byte[] q = DnsMessage.BuildQuery("example.com", DnsMessage.TypeA, DnsProbe.RandomId(), false);
            string err;
            byte[] resp = client.Exchange(u.Host, u.AbsolutePath, ip, q, ProbeTimeoutMs, out err);
            if (resp == null) { detail = err; return false; }
            var r = DnsMessage.Parse(resp);
            if (r == null) { detail = "bozuk DoH yanıtı"; return false; }
            detail = "OK";
            return true;
        }

        // ----------------------------------------------------------------
        // Yedek
        // ----------------------------------------------------------------

        // Mevcut ayar bizim degilse (ya da yedek yoksa) yedekle; bizimse yalnizca modu guncelle.
        public static void BackupIfNeeded(string appliedMode)
        {
            try
            {
                var existing = DnsBackup.Load(BackupPath);
                var cur = DnsBackup.CurrentV4Servers();
                if (existing == null || !DnsBackup.IsOurs(cur))
                {
                    DnsBackup.Save(DnsBackup.Snapshot(appliedMode), BackupPath);
                }
                else
                {
                    existing.AppliedMode = appliedMode;
                    DnsBackup.Save(existing, BackupPath);
                }
            }
            catch { }
        }

        // ----------------------------------------------------------------
        // netsh islemleri
        // ----------------------------------------------------------------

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

        // Bagli, loopback/tunel olmayan arayuzler (ad, kimlik).
        private static List<NetworkInterface> GetConnectedInterfaces()
        {
            var list = new List<NetworkInterface>();
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                var t = ni.NetworkInterfaceType;
                if (t == NetworkInterfaceType.Loopback) continue;
                if (t == NetworkInterfaceType.Tunnel) continue;
                list.Add(ni);
            }
            return list;
        }

        // Bir cozumleyici IP'si icin DoH sablonu.
        public static string DohTemplate(string ip)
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

        // Komut satiri (--set-dns) girisi: kapidan gecer, yedekler, uygular.
        public static string SetDns(string primary, string secondary)
        {
            if (!IsWindows11())
                return "DNS değiştirilmedi: Windows DoH yalnızca Windows 11'de var.";
            string detail;
            if (!ProbeWindowsStyleDoh(primary, out detail))
                return "DNS değiştirilmedi: " + primary + " DoH erişilemiyor (" + detail + "). Bu ağ dış DNS'i kesiyor olabilir.";
            BackupIfNeeded("doh_windows");
            return SetDohWindows(primary, secondary);
        }

        // Windows 11 yerlesik DoH: sablonlari kaydet (autoupgrade=yes, udpfallback=no),
        // arayuzlerin DNS'ini statik yap. validate=no: netsh ulasilamayan sunucuda takilmasin.
        private static string SetDohWindows(string primary, string secondary)
        {
            if (string.IsNullOrEmpty(secondary))
                secondary = primary == "1.1.1.1" ? "8.8.8.8" : "1.1.1.1";

            RegisterDoh(primary);
            RegisterDoh(secondary);

            var ifs = GetConnectedInterfaces();
            foreach (var ni in ifs)
            {
                RunNetsh("interface ip set dns name=\"" + ni.Name + "\" static " + primary + " primary validate=no");
                RunNetsh("interface ip add dns name=\"" + ni.Name + "\" " + secondary + " index=2 validate=no");
            }

            // IPv6 DNS'i de sifreli Cloudflare'e ayarla (v6 sizintisini onle).
            RegisterDohV6("2606:4700:4700::1111");
            foreach (var ni in ifs)
                RunNetsh("interface ipv6 set dns name=\"" + ni.Name + "\" static 2606:4700:4700::1111 primary validate=no");

            FlushDns();
            return "DNS şifreli (Windows DoH) olarak ayarlandı: " + primary + ", " + secondary + ".";
        }

        // Yerel stub modu: tum arayuzler 127.0.0.1 / ::1 (yurt agi bunu engelleyemez).
        public static void SetLocalStubDns(string v4, bool v6Loopback)
        {
            BackupIfNeeded("local_stub");
            foreach (string ip in new[] { "1.1.1.1", "8.8.8.8", "9.9.9.9", "2606:4700:4700::1111" })
                RunNetsh("dns delete encryption server=" + ip);
            foreach (var ni in GetConnectedInterfaces())
            {
                RunNetsh("interface ip set dns name=\"" + ni.Name + "\" static " + v4 + " primary validate=no");
                if (v6Loopback)
                    RunNetsh("interface ipv6 set dns name=\"" + ni.Name + "\" static ::1 primary validate=no");
            }
            FlushDns();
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

        // Geri al: yedek varsa oradaki ayara (statik ya da DHCP), yoksa DHCP'ye.
        public static string ResetDns()
        {
            var backup = DnsBackup.Load(BackupPath);
            int restoredStatic = 0;
            foreach (var ni in GetConnectedInterfaces())
            {
                DnsIfaceBackup b = null;
                if (backup != null)
                    foreach (var x in backup.Interfaces)
                        if (x.Guid == ni.Id || x.Name == ni.Name) { b = x; break; }

                if (b != null && !b.V4IsDhcp)
                {
                    string[] s = b.V4Servers();
                    RunNetsh("interface ip set dns name=\"" + ni.Name + "\" static " + s[0] + " primary validate=no");
                    for (int i = 1; i < s.Length; i++)
                        RunNetsh("interface ip add dns name=\"" + ni.Name + "\" " + s[i] + " index=" + (i + 1) + " validate=no");
                    restoredStatic++;
                }
                else
                    RunNetsh("interface ip set dns name=\"" + ni.Name + "\" dhcp");

                if (b != null && !b.V6IsDhcp)
                {
                    string[] s = b.V6Servers();
                    RunNetsh("interface ipv6 set dns name=\"" + ni.Name + "\" static " + s[0] + " primary validate=no");
                    for (int i = 1; i < s.Length; i++)
                        RunNetsh("interface ipv6 add dns name=\"" + ni.Name + "\" " + s[i] + " index=" + (i + 1) + " validate=no");
                }
                else
                    RunNetsh("interface ipv6 set dns name=\"" + ni.Name + "\" dhcp");
            }
            foreach (string ip in new[] { "1.1.1.1", "8.8.8.8", "9.9.9.9", "2606:4700:4700::1111" })
                RunNetsh("dns delete encryption server=" + ip);
            FlushDns();
            DnsBackup.Delete(BackupPath);
            Current = null;
            return backup == null
                ? "DNS otomatiğe (DHCP) döndürüldü ve DoH kayıtları kaldırıldı."
                : "DNS yedekten geri yüklendi (" + restoredStatic + " statik, diğerleri DHCP); DoH kayıtları kaldırıldı.";
        }

        // Tani raporu icin kisa durum satiri.
        public static string Describe()
        {
            var cur = Current;
            if (cur == null) return "uygulanmadı";
            return DnsPolicy.ModeToString(cur.ModeApplied) + (cur.StubRunning ? " (stub dinliyor)" : "");
        }
    }
}
