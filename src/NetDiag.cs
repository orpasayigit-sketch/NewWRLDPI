// NewWRLDPI - "Tanı": agin neyi nasil engelledigini olcer, tani-raporu.txt yazar
//
// Bolumler: sistem DNS, duz DNS (53), DoH uclari, Discord/Roblox erisimi
// (motor kapali), UDP cikisi, TTL izi, motor/surucu. Her sonda zaman asimli,
// bolumler paralel; toplam ~30 s. Render/Summarize/UdpVerdict saf (test edilir).
// Rapor LAN/yurt/genel IP icerir; kullanici adi ya da makine adi icermez.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace NewWRLDPI
{
    internal sealed class DiagTarget
    {
        public string Host = "";
        public string SystemIps = "-";
        public string DohIps = "-";
        public Sinkhole Sinkhole = Sinkhole.None;
        public string Tcp443Ip = "";
        public ConnResult Tcp443 = ConnResult.Timeout;
        public bool Tcp443Tested;
        public string Tcp443Detail = "";
        public string CertInfo = "";
        public string Http80Line = "";
        public string Fingerprint;
    }

    internal sealed class DiagData
    {
        public string Version = AppVersion.Current;
        public string WindowsVersion = "";
        public bool Win11;
        public string EngineState = "";
        public DateTime When = DateTime.Now;

        public List<string> SystemRows = new List<string>();
        public List<string> PlainRows = new List<string>();
        public bool ExternalUdp53Tested;
        public bool ExternalUdp53Blocked;
        public List<string> DohRows = new List<string>();
        public int DohTotal, DohOkCount;
        public List<string> DohWorking = new List<string>();
        public string WindowsStyleDohLine = "";
        public List<DiagTarget> Targets = new List<DiagTarget>();
        public string ControlTcp443 = "-";
        public List<string> UdpRows = new List<string>();
        public int UdpOk, UdpTotal;
        public List<string> Hops = new List<string>();
        public string WinDivert = "-";
        public string OtherTools = "-";
        public string DnsTools = "-";
        public List<string> Notes = new List<string>();

        // Derin kopya: zaman asiminda Run kopyayi dondurur; geciken bolumler
        // asil nesneye yazmaya devam eder, Render/Summarize kopyayi okur
        // ("Collection was modified" olmaz).
        public DiagData Clone()
        {
            var c = new DiagData();
            c.Version = Version; c.WindowsVersion = WindowsVersion; c.Win11 = Win11; c.EngineState = EngineState; c.When = When;
            c.SystemRows = new List<string>(SystemRows);
            c.PlainRows = new List<string>(PlainRows);
            c.ExternalUdp53Tested = ExternalUdp53Tested; c.ExternalUdp53Blocked = ExternalUdp53Blocked;
            c.DohRows = new List<string>(DohRows);
            c.DohTotal = DohTotal; c.DohOkCount = DohOkCount;
            c.DohWorking = new List<string>(DohWorking);
            c.WindowsStyleDohLine = WindowsStyleDohLine;
            c.Targets = new List<DiagTarget>();
            foreach (var t in Targets)
                c.Targets.Add(new DiagTarget
                {
                    Host = t.Host, SystemIps = t.SystemIps, DohIps = t.DohIps, Sinkhole = t.Sinkhole,
                    Tcp443Ip = t.Tcp443Ip, Tcp443 = t.Tcp443, Tcp443Tested = t.Tcp443Tested, Tcp443Detail = t.Tcp443Detail,
                    CertInfo = t.CertInfo, Http80Line = t.Http80Line, Fingerprint = t.Fingerprint
                });
            c.ControlTcp443 = ControlTcp443;
            c.UdpRows = new List<string>(UdpRows);
            c.UdpOk = UdpOk; c.UdpTotal = UdpTotal;
            c.Hops = new List<string>(Hops);
            c.WinDivert = WinDivert; c.OtherTools = OtherTools; c.DnsTools = DnsTools;
            c.Notes = new List<string>(Notes);
            return c;
        }
    }

    internal static class NetDiag
    {
        public const string FileName = "tani-raporu.txt";
        private const int OverallMs = 30000;

        public static readonly string[] TargetHosts = { "discord.com", "gateway.discord.gg", "www.roblox.com" };
        private static readonly string[] PlainNames = { "example.com", "discord.com", "www.roblox.com" };
        private static readonly string[] PublicDns = { "1.1.1.1", "8.8.8.8", "9.9.9.9" };
        private static readonly string[] DnsToolNames = { "dnscrypt-proxy", "AdGuardHome", "warp-svc", "AcrylicService", "nextdns", "yogadns", "Technitium.DnsServer" };

        // ----------------------------------------------------------------
        // Saf kisim
        // ----------------------------------------------------------------

        public static string UdpVerdict(int ok, int total)
        {
            if (total <= 0) return "?";
            if (ok == 0) return "KAPALI";
            if (ok < total) return "KISMİ";
            return "AÇIK";
        }

        private static string Key(string host)
        {
            string h = host ?? "";
            if (h.StartsWith("www.")) h = h.Substring(4);
            int dot = h.IndexOf('.');
            return dot > 0 ? h.Substring(0, dot) : h;
        }

        private static bool IsSink(Sinkhole s)
        {
            return s == Sinkhole.Nxdomain || s == Sinkhole.PrivateIp || s == Sinkhole.TibHijack || s == Sinkhole.SameIpForAll;
        }

        private static string SinkShort(DiagTarget t)
        {
            switch (t.Sinkhole)
            {
                case Sinkhole.Nxdomain: return "SINKHOLE(nxdomain)";
                case Sinkhole.PrivateIp: return "SINKHOLE(özel IP " + t.SystemIps + ")";
                case Sinkhole.TibHijack: return "SINKHOLE(TİB " + t.SystemIps + ")";
                case Sinkhole.SameIpForAll: return "SINKHOLE(tüm hedefler aynı IP " + t.SystemIps + ")";
                case Sinkhole.DiffersFromDoh: return "OK? (DoH'tan farklı, CDN olabilir)";
                case Sinkhole.NoAnswer: return "YANIT YOK";
                case Sinkhole.HostsRelay: return "hosts → yerel relay (" + t.SystemIps + ", engel değil)";
                case Sinkhole.HostsStale: return "bayat hosts bloğu (" + t.SystemIps + ", relay çalışmıyor)";
                default: return "OK";
            }
        }

        private static string TcpIp(DiagTarget t)
        {
            if (!string.IsNullOrEmpty(t.Tcp443Ip)) return t.Tcp443Ip;
            string s = t.DohIps != null && t.DohIps != "-" ? t.DohIps : t.SystemIps;
            if (string.IsNullOrEmpty(s) || s == "-") return "?";
            int c = s.IndexOf(',');
            return c > 0 ? s.Substring(0, c) : s;
        }

        private const string Unmeasured = "ölçülemedi";

        public static string Udp53Verdict(DiagData d)
        {
            if (!d.ExternalUdp53Tested) return Unmeasured;
            return d.ExternalUdp53Blocked ? "ENGELLİ" : "AÇIK";
        }

        // U10: Roblox relay acikken hosts blogumuz Roblox adlarini 127.0.0.1'e esler; sistem
        // cozumlemesinde gorulen bu adres bizim yonlendirmemizdir, DNS sinkhole degil. Yalnizca
        // blok uygulanmissa, ad blok listesindeyse ve TUM sistem adresleri loopback ise dogru.
        public static bool IsRelayRedirect(string host, List<IPAddress> sysIps, bool hostsApplied, string[] relayHosts)
        {
            if (!hostsApplied || string.IsNullOrEmpty(host) || sysIps == null || sysIps.Count == 0 || relayHosts == null) return false;
            bool listed = false;
            foreach (string h in relayHosts)
                if (string.Equals(h, host.TrimEnd('.'), StringComparison.OrdinalIgnoreCase)) { listed = true; break; }
            if (!listed) return false;
            foreach (var a in sysIps) if (a == null || !IPAddress.IsLoopback(a)) return false;
            return true;
        }

        // U14: hosts blogu uygulanmis ama 127.0.0.1:443'te dinleyen yoksa blok bayattir (onceki
        // calismadan kaldi: surec Gorev Yoneticisi'nden kapatildi, relay coktu). Relay yalnizca
        // IPAddress.Loopback'e baglanir; 0.0.0.0:443'te dinleyen baska bir program da 127.0.0.1'e
        // gelen baglantiyi kabul eder, onu da "dinleyen var" sayariz (bayat demek icin kanit yok).
        public static bool IsRelayListening(IPEndPoint[] listeners, int port)
        {
            if (listeners == null) return false;
            foreach (var ep in listeners)
            {
                if (ep == null || ep.Port != port) continue;
                if (IPAddress.Loopback.Equals(ep.Address) || IPAddress.Any.Equals(ep.Address)) return true;
            }
            return false;
        }

        // Sistemdeki TCP dinleyicileri okunamazsa "dinleyen var" kabul edilir (eski U10 davranisi:
        // relay hukmu); yanlislikla "bayat" denip kullanici yaniltilmasin.
        private static bool RelayListeningNow()
        {
            try
            {
                return IsRelayListening(IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners(),
                                        RobloxRelayPort);
            }
            catch { return true; }
        }

        // RobloxRelayHost.RelayPort ile ayni (NetDiag test derlemesine RobloxRelayHost girmez).
        public const int RobloxRelayPort = 443;

        // TCP 443 sondasinin adresi: once DoH'un ozel olmayan adresi, sonra sistemin. Hedef
        // yerel relay'e yonlendirilmisse sistem adresi (127.0.0.1) relay'in kendisidir; agi
        // olcmez, bu yuzden yalnizca DoH adresi kullanilir (yoksa null: olculmez).
        public static IPAddress PickTcpIp(List<IPAddress> doh, List<IPAddress> sys, bool relay)
        {
            if (doh != null) foreach (var a in doh) if (a != null && !SinkholeDetector.IsSpecialRange(a)) return a;
            if (relay) return null;
            if (sys != null) foreach (var a in sys) if (a != null && !SinkholeDetector.IsSpecialRange(a)) return a;
            if (sys != null && sys.Count > 0) return sys[0];
            return null;
        }

        // Is parcacigi govdesi: ne olursa olsun olayi isaretler; beklenmeyen hata
        // ThreadPool'da yakalanmamis kalip sureci dusurmesin.
        public static void Guarded(Action body, ManualResetEvent ev, Action<string> onError)
        {
            try { body(); }
            catch (Exception ex) { if (onError != null) { try { onError(ex.Message); } catch { } } }
            finally { if (ev != null) ev.Set(); }
        }

        public static List<string> Summarize(DiagData d)
        {
            var o = new List<string>();
            o.Add("ozet.dis_udp53: " + Udp53Verdict(d));
            o.Add("ozet.doh: " + d.DohOkCount + "/" + d.DohTotal + " çalışıyor (" +
                (d.DohWorking.Count == 0 ? "hiçbiri" : string.Join(", ", d.DohWorking.ToArray())) + ")");
            o.Add("ozet.udp_cikis: " + UdpVerdict(d.UdpOk, d.UdpTotal));

            bool anySink = false, anyRst = false, anyConnFail = false, anyTls = false;
            var relayed = new List<string>();
            var stale = new List<string>();
            int measured = 0;
            bool allOk = d.Targets.Count > 0;
            string fp = null;
            foreach (var t in d.Targets)
            {
                string k = Key(t.Host);
                o.Add("ozet." + k + ".dns: " + SinkShort(t));
                if (IsSink(t.Sinkhole)) { anySink = true; allOk = false; }
                if (t.Sinkhole == Sinkhole.HostsRelay) relayed.Add(t.Host);
                if (t.Sinkhole == Sinkhole.HostsStale) stale.Add(t.Host);
                if (fp == null && !string.IsNullOrEmpty(t.Fingerprint)) fp = t.Fingerprint;
                // Zaman asiminda sonda hic calismamis olabilir; varsayilan Timeout'u
                // RST diye yorumlamak yanlis "SNI engeli" hukmu verir.
                if (!t.Tcp443Tested && t.Tcp443 != ConnResult.DnsFail)
                {
                    o.Add("ozet." + k + ".tcp443: " + Unmeasured);
                    allOk = false;
                    continue;
                }
                measured++;
                o.Add("ozet." + k + ".tcp443: " + ConnTest.Short(t.Tcp443));
                if (t.Tcp443 == ConnResult.Reset || t.Tcp443 == ConnResult.Timeout) anyRst = true;
                if (t.Tcp443 == ConnResult.ConnectTimeout) anyConnFail = true;
                if (t.Tcp443 == ConnResult.TlsError) anyTls = true;
                if (t.Tcp443 != ConnResult.Ok) allOk = false;
            }

            // Guvenlik duvari SSL denetimi yapiyorsa sahte sertifikanin vereni onu ele verir
            // (FortiGate CA'si gibi) — hedef ya da DoH satirlarinda gorunur.
            if (fp == null)
            {
                var pool = new StringBuilder();
                foreach (var t in d.Targets) pool.Append(t.CertInfo ?? "").Append('\n');
                foreach (string r in d.DohRows) pool.Append(r).Append('\n');
                string low = pool.ToString().ToLowerInvariant();
                if (low.IndexOf("fortinet", StringComparison.Ordinal) >= 0 || low.IndexOf("fortigate", StringComparison.Ordinal) >= 0)
                    fp = "FortiGate (SSL denetimi sertifikası)";
                else if (low.IndexOf("sophos", StringComparison.Ordinal) >= 0)
                    fp = "Sophos (SSL denetimi sertifikası)";
                else if (low.IndexOf("palo alto", StringComparison.Ordinal) >= 0)
                    fp = "Palo Alto (SSL denetimi sertifikası)";
            }

            var kinds = new List<string>();
            if (anySink) kinds.Add("DNS sinkhole");
            if (anyRst) kinds.Add("TLS RST/düşürme (SNI engeli)");
            if (anyTls) kinds.Add("TLS sertifika müdahalesi (SSL denetimi)");
            if (anyConnFail) kinds.Add("TCP bağlanamıyor (IP engeli olabilir)");
            string kind;
            bool nothingMeasured = measured == 0 && !anySink;
            if (d.Targets.Count == 0 || nothingMeasured) kind = Unmeasured;
            else if (kinds.Count == 0) kind = allOk ? "engel görünmüyor" : "belirsiz";
            else kind = string.Join(" + ", kinds.ToArray());
            if (fp != null) kind += " [imza: " + fp + "]";
            o.Add("ozet.engel_turu: " + kind);
            if (relayed.Count > 0)
                o.Add("ozet.relay: " + string.Join(", ", relayed.ToArray()) +
                    " hosts ile yerel relay'e yönlendiriliyor (roblox_relay); DNS hükmü verilmedi, tcp443 yalnızca DoH adresiyle ölçülür.");
            if (stale.Count > 0)
                o.Add("ozet.hosts_bayat: " + string.Join(", ", stale.ToArray()) +
                    " önceki çalışmadan kalan NewWRLDPI hosts bloğuyla ölü 127.0.0.1'e yönlendiriliyor (relay çalışmıyor); " +
                    "Roblox bu yüzden açılmaz. Servis/arka plan süreci yoksa pencereyi yeniden açın ya da 'Başlat'a basın, blok temizlenir.");

            string advice;
            if (d.Targets.Count == 0 || nothingMeasured)
                advice = "Hedef sondaları tamamlanamadı (zaman aşımı); Tanı'yı Discord/Roblox kapalıyken yeniden çalıştırın.";
            else if (anySink)
            {
                // Yerel DNS (local_stub) bu surumde yok; var olmayan bir mod onerilmez.
                advice = d.DohOkCount > 0
                    ? "DNS'i şifreleyin: DNS modunu Otomatik bırakın (Windows 11: Windows DoH). Windows 10'da yerel DNS henüz yok, raporu iletin. Ardından 'Otomatik bul'."
                    : "DNS sinkhole var ama hiçbir DoH ucuna erişilemiyor; parçalama tek başına yetmez (Aşama 2: tünel). Raporu iletin.";
            }
            else if (anyConnFail && !anyRst)
                advice = "Gerçek IP'ye TCP bile kurulamıyor: IP engeli olabilir; parçalama işe yaramaz. Aşama 2 için bu raporu iletin.";
            else if (anyRst || anyTls)
                advice = "'Otomatik bul' ile çalışan parçalama yöntemini arayın (önce yalnız bölme, sonra sahte paket).";
            else if (allOk && stale.Count > 0)
                advice = "Ağ engeli görünmüyor; Roblox'u bozan önceki çalışmadan kalan hosts bloğu (ozet.hosts_bayat). " +
                    "Pencereyi yeniden açın ya da 'Başlat'a basın; servis kuruluysa servisi yeniden başlatın.";
            else if (allOk)
                advice = "Engel görünmüyor; uygulamayı tepsiden tamamen kapatıp yeniden açın.";
            else
                advice = "Raporu geliştiriciye iletin.";
            o.Add("ozet.oneri: " + advice);
            return o;
        }

        public static string Render(DiagData d)
        {
            var sb = new StringBuilder();
            sb.AppendLine("NewWRLDPI Tanı Raporu");
            sb.AppendLine("surum: " + d.Version + "        tarih: " + d.When.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("windows: " + d.WindowsVersion + (d.Win11 ? " (Windows 11)" : " (Windows 10 ya da eski)"));
            sb.AppendLine("motor: " + d.EngineState);
            sb.AppendLine();
            sb.AppendLine("## 1. Sistem DNS");
            foreach (string s in d.SystemRows) sb.AppendLine(s);
            sb.AppendLine();
            sb.AppendLine("## 2. Düz DNS (UDP 53)");
            foreach (string s in d.PlainRows) sb.AppendLine(s);
            sb.AppendLine("udp53.dis_erisim: " + Udp53Verdict(d));
            sb.AppendLine();
            sb.AppendLine("## 3. DoH");
            foreach (string s in d.DohRows) sb.AppendLine(s);
            if (d.WindowsStyleDohLine.Length > 0) sb.AppendLine(d.WindowsStyleDohLine);
            sb.AppendLine("doh.calisan: " + (d.DohWorking.Count == 0 ? "-" : string.Join(", ", d.DohWorking.ToArray())));
            sb.AppendLine();
            sb.AppendLine("## 4. Discord / Roblox erişimi (motor kapalı)");
            foreach (var t in d.Targets)
            {
                string lbl = SinkholeDetector.Label(t.Sinkhole);
                sb.AppendLine("hedef[" + t.Host + "].ip_sistem: " + t.SystemIps + (lbl.Length > 0 ? " " + lbl : ""));
                sb.AppendLine("hedef[" + t.Host + "].ip_doh: " + t.DohIps);
                sb.AppendLine("tcp443[" + TcpIp(t) + " SNI=" + t.Host + "]: " + ConnTest.Short(t.Tcp443) + (t.Tcp443Detail.Length > 0 ? "  " + t.Tcp443Detail : ""));
                if (!string.IsNullOrEmpty(t.CertInfo)) sb.AppendLine("tcp443[" + TcpIp(t) + "].sertifika: " + t.CertInfo);
                if (!string.IsNullOrEmpty(t.Http80Line)) sb.AppendLine("http80[" + TcpIp(t) + " Host=" + t.Host + "]: " + t.Http80Line);
                sb.AppendLine("http80.engel_sayfasi: " + (string.IsNullOrEmpty(t.Fingerprint) ? "-" : t.Fingerprint));
            }
            sb.AppendLine("kontrol[example.com].tcp443: " + d.ControlTcp443);
            sb.AppendLine();
            sb.AppendLine("## 5. UDP çıkışı");
            foreach (string s in d.UdpRows) sb.AppendLine(s);
            sb.AppendLine("udp.cikis: " + UdpVerdict(d.UdpOk, d.UdpTotal));
            sb.AppendLine();
            sb.AppendLine("## 6. Yol (TTL probu)");
            if (d.Hops.Count == 0) sb.AppendLine("hop: -");
            for (int i = 0; i < d.Hops.Count; i++) sb.AppendLine("hop[" + (i + 1) + "]: " + d.Hops[i]);
            sb.AppendLine();
            sb.AppendLine("## 7. Motor / sürücü");
            sb.AppendLine("windivert: " + d.WinDivert);
            sb.AppendLine("diger_araclar: " + (string.IsNullOrEmpty(d.OtherTools) ? "-" : d.OtherTools));
            sb.AppendLine("dns_araclari: " + (string.IsNullOrEmpty(d.DnsTools) ? "-" : d.DnsTools));
            if (d.Notes.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("## Notlar");
                foreach (string s in d.Notes) sb.AppendLine(s);
            }
            sb.AppendLine();
            sb.AppendLine("## ÖZET");
            foreach (string s in Summarize(d)) sb.AppendLine(s);
            return sb.ToString();
        }

        // ----------------------------------------------------------------
        // Ag kismi
        // ----------------------------------------------------------------

        public static string Save(DiagData d)
        {
            string text = Render(d);
            string path = Path.Combine(AppConfig.AppContextDir(), FileName);
            try { File.WriteAllText(path, text, new UTF8Encoding(true)); return path; }
            catch
            {
                path = Path.Combine(Path.GetTempPath(), FileName);
                File.WriteAllText(path, text, new UTF8Encoding(true));
                return path;
            }
        }

        public static string RunningProcesses(string[] names)
        {
            var found = new List<string>();
            foreach (string name in names)
            {
                try
                {
                    Process[] ps = Process.GetProcessesByName(name);
                    if (ps.Length > 0) found.Add(name + ".exe");
                    foreach (var p in ps) p.Dispose();
                }
                catch { }
            }
            return string.Join(", ", found.ToArray());
        }

        // engineState / winDivert / otherTools: cagiran verir (DpiEngine/StrategyScan'e bagimlilik yok).
        public static DiagData Run(Action<string> log, string engineState, string winDivert, string otherTools)
        {
            if (log == null) log = delegate { };
            var d = new DiagData();
            d.EngineState = engineState ?? "?";
            d.WinDivert = string.IsNullOrEmpty(winDivert) ? "-" : winDivert.Replace("\r", " ").Replace("\n", " ").Trim();
            d.OtherTools = otherTools ?? "";
            d.DnsTools = RunningProcesses(DnsToolNames);
            d.Win11 = DnsHelper.IsWindows11();
            d.WindowsVersion = WindowsVersion();
            object gate = new object();

            // ~20 bloklayan sonda ayni anda kuyruga girer; ThreadPool'un yavas
            // is parcacigi eklemesi (saniyede ~1) sahte ZAMAN ASIMI uretmesin.
            try
            {
                int w, c; ThreadPool.GetMinThreads(out w, out c);
                if (w < 32) ThreadPool.SetMinThreads(32, c);
            }
            catch { }

            var done = new List<ManualResetEvent>();
            Action<string, Action> section = (name, body) =>
            {
                var ev = new ManualResetEvent(false);
                done.Add(ev);
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try { body(); }
                    catch (Exception ex) { lock (gate) d.Notes.Add(name + ": HATA " + ex.Message); }
                    finally { ev.Set(); }
                });
            };

            var dohIpsByHost = new Dictionary<string, List<IPAddress>>();
            var dohReady = new ManualResetEvent(false);

            section("sistem", () => SystemSection(d, gate));
            section("doh", () =>
            {
                try { DohSection(d, gate, dohIpsByHost); }
                finally { dohReady.Set(); }
            });
            section("duz-dns", () => PlainSection(d, gate));
            section("hedefler", () =>
            {
                dohReady.WaitOne(12000);
                TargetSection(d, gate, dohIpsByHost);
            });
            section("udp", () => UdpSection(d, gate));

            log("Tanı: sondalar çalışıyor (en çok ~30 s)...");
            var sw = Stopwatch.StartNew();
            foreach (var ev in done)
            {
                int left = OverallMs - (int)sw.ElapsedMilliseconds;
                if (left <= 0 || !ev.WaitOne(left))
                {
                    lock (gate) d.Notes.Add("ZAMAN AŞIMI: bazı bölümler " + (OverallMs / 1000) + " s içinde tamamlanmadı; satırlar eksik olabilir.");
                    break;
                }
            }
            // Zaman asiminda geciken bolumler d'ye yazmaya devam eder; cagiran
            // kopyayi okur (Render/Summarize kilitsiz dolasir).
            DiagData snap;
            lock (gate) snap = d.Clone();

            // TTL izi en sona: hedef IP'si gerekir, kisa tutulur.
            try
            {
                string ip = null;
                if (snap.Targets.Count > 0) ip = TcpIp(snap.Targets[0]);
                IPAddress a;
                if (ip != null && IPAddress.TryParse(ip, out a))
                    snap.Hops = DnsProbe.TtlTrace(a, 6, 800);
            }
            catch { }
            log("Tanı bitti (" + (sw.ElapsedMilliseconds / 1000) + " s).");
            return snap;
        }

        private static string WindowsVersion()
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    if (k == null) return Environment.OSVersion.VersionString;
                    string build = Convert.ToString(k.GetValue("CurrentBuild"));
                    string disp = Convert.ToString(k.GetValue("DisplayVersion"));
                    string prod = Convert.ToString(k.GetValue("ProductName"));
                    return "10.0." + build + " " + disp + " (" + prod + ")";
                }
            }
            catch { return Environment.OSVersion.VersionString; }
        }

        private static void SystemSection(DiagData d, object gate)
        {
            var rows = new List<string>();
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                var p = ni.GetIPProperties();
                string tag = "adapter[" + ni.Name + "]";
                var v4 = new List<string>();
                foreach (var u in p.UnicastAddresses)
                    if (u.Address.AddressFamily == AddressFamily.InterNetwork) v4.Add(u.Address + "/" + u.IPv4Mask);
                var gw = new List<string>();
                foreach (var g in p.GatewayAddresses) gw.Add(g.Address.ToString());
                rows.Add(tag + ".ipv4: " + Join(v4) + "  gw " + Join(gw));
                var dns4 = new List<string>(); var dns6 = new List<string>();
                foreach (var a in p.DnsAddresses)
                    (a.AddressFamily == AddressFamily.InterNetwork ? dns4 : dns6).Add(a.ToString());
                string st4 = DnsBackup.ReadStatic(ni.Id, false);
                string st6 = DnsBackup.ReadStatic(ni.Id, true);
                rows.Add(tag + ".dns_v4: " + Join(dns4) + (st4.Length == 0 ? " (dhcp)" : " (statik)"));
                rows.Add(tag + ".dns_v6: " + Join(dns6) + (st6.Length == 0 ? " (dhcp)" : " (statik)"));
                string dhcp = DnsBackup.ReadDhcp(ni.Id, false);
                if (dhcp.Length > 0) rows.Add(tag + ".dns_dhcp: " + dhcp);
                if (!string.IsNullOrEmpty(p.DnsSuffix)) rows.Add(tag + ".suffix: " + p.DnsSuffix);
            }
            rows.Add("doh.windows: " + (d.Win11 ? "destekleniyor" : "desteklenmiyor (Windows 10)"));
            foreach (string r in DohRegistrations()) rows.Add(r);
            var b = DnsHelper.LoadBackup();
            rows.Add("yedek: " + (b == null ? "yok" : "dns-yedek.ini var (" + b.Created.ToString("yyyy-MM-dd HH:mm") + ", mode=" + b.AppliedMode + ", " + b.Interfaces.Count + " arayüz)"));
            string holder = DnsProbe.Port53Holder(IPAddress.Loopback);
            rows.Add("yerel_dns[127.0.0.1:53]: " + (holder ?? "dinleyen yok"));
            rows.Add("proxy: " + ProxyInfo());
            lock (gate) d.SystemRows.AddRange(rows);
        }

        private static List<string> DohRegistrations()
        {
            var rows = new List<string>();
            try
            {
                var psi = new ProcessStartInfo("netsh", "dns show encryption")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                using (var p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(5000);
                    string server = null;
                    foreach (string raw in o.Split('\n'))
                    {
                        string line = raw.Trim();
                        if (line.Length == 0) continue;
                        int i = line.IndexOf("https://", StringComparison.OrdinalIgnoreCase);
                        if (i >= 0)
                        {
                            rows.Add("doh.windows.kayit[" + (server ?? "?") + "]: " + line.Substring(i).Trim());
                            server = null;
                        }
                        else
                        {
                            string[] parts = line.Split(' ');
                            string last = parts[parts.Length - 1];
                            IPAddress ip;
                            if (IPAddress.TryParse(last, out ip)) server = last;
                        }
                    }
                }
            }
            catch { }
            if (rows.Count == 0) rows.Add("doh.windows.kayit: yok");
            return rows;
        }

        private static string ProxyInfo()
        {
            string user = "-";
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Internet Settings"))
                {
                    if (k != null)
                    {
                        object en = k.GetValue("ProxyEnable");
                        object srv = k.GetValue("ProxyServer");
                        object pac = k.GetValue("AutoConfigURL");
                        user = "ProxyEnable=" + (en ?? "0") + (srv != null ? " server=" + srv : "") + (pac != null ? " pac=" + pac : "");
                    }
                }
            }
            catch { }
            string winhttp = "-";
            try
            {
                var psi = new ProcessStartInfo("netsh", "winhttp show proxy")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                using (var p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(5000);
                    var keep = new List<string>();
                    foreach (string raw in o.Split('\n'))
                    {
                        string l = raw.Trim();
                        if (l.Length == 0 || l.StartsWith("-")) continue;
                        if (l.IndexOf("WinHTTP", StringComparison.OrdinalIgnoreCase) >= 0 && l.IndexOf(':') < 0) continue;
                        keep.Add(l);
                    }
                    if (keep.Count > 0) winhttp = string.Join(" ", keep.ToArray());
                }
            }
            catch { }
            return "kullanici[" + user + "] winhttp[" + winhttp + "]";
        }

        private static void DohSection(DiagData d, object gate, Dictionary<string, List<IPAddress>> dohIpsByHost)
        {
            var eps = DohEndpoint.Default();
            var pairs = new List<KeyValuePair<DohEndpoint, IPAddress>>();
            foreach (var e in eps) foreach (var ip in e.BootstrapIps) pairs.Add(new KeyValuePair<DohEndpoint, IPAddress>(e, ip));
            var rows = new string[pairs.Count];
            var okFlags = new bool[pairs.Count];
            var evs = new ManualResetEvent[pairs.Count];
            for (int i = 0; i < pairs.Count; i++)
            {
                int idx = i;
                evs[i] = new ManualResetEvent(false);
                ThreadPool.QueueUserWorkItem(_ => Guarded(() =>
                {
                    var e = pairs[idx].Key; var ip = pairs[idx].Value;
                    var client = new DohClient();
                    byte[] q = DnsMessage.BuildQuery("discord.com", DnsMessage.TypeA, DnsProbe.RandomId(), false);
                    string err;
                    var sw = Stopwatch.StartNew();
                    byte[] resp = client.Exchange(e.Host, e.Path, ip, q, 3000, out err);
                    var r = resp == null ? null : DnsMessage.Parse(resp);
                    if (r != null && r.Rcode == 0)
                    {
                        okFlags[idx] = true;
                        var ips = r.Addresses();
                        rows[idx] = "doh[" + e.Label(ip) + "].discord.com: OK " + JoinIps(ips) + " (" + sw.ElapsedMilliseconds + " ms)";
                        lock (gate) if (!dohIpsByHost.ContainsKey("discord.com") && ips.Count > 0) dohIpsByHost["discord.com"] = ips;
                    }
                    else
                    {
                        string why = r != null ? "rcode " + r.Rcode : err;
                        // DohClient TLS hatasina sertifikayi zaten ekler; yinelemeyelim.
                        if (resp == null && client.LastCertInfo.Length > 0 && why.IndexOf("sertifika:", StringComparison.Ordinal) < 0)
                            why += " [" + client.LastCertInfo + "]";
                        rows[idx] = "doh[" + e.Label(ip) + "].discord.com: BAŞARISIZ " + why;
                    }
                }, evs[idx], msg => { rows[idx] = "doh[" + pairs[idx].Key.Label(pairs[idx].Value) + "].discord.com: HATA " + msg; }));
            }
            foreach (var ev in evs) ev.WaitOne(6000);

            // Windows'un kendisinin yapacagi alisveris (1.1.1.1 + SNI cloudflare-dns.com).
            string detail;
            bool winOk = DnsHelper.ProbeWindowsStyleDoh("1.1.1.1", out detail);
            string winLine = "doh.windows_stili[1.1.1.1 SNI=cloudflare-dns.com]: " + (winOk ? "OK" : "BAŞARISIZ (" + detail + ")");

            // Ilk calisan ucla diger hedeflerin DoH adresleri + kontrol alani.
            DohEndpoint firstEp = null; IPAddress firstIp = null;
            for (int i = 0; i < pairs.Count; i++) if (okFlags[i]) { firstEp = pairs[i].Key; firstIp = pairs[i].Value; break; }
            if (firstEp != null)
            {
                var client = new DohClient();
                var names = new List<string>(TargetHosts); names.Add("example.com");
                foreach (string host in names)
                {
                    bool have; lock (gate) have = dohIpsByHost.ContainsKey(host);
                    if (have) continue;
                    string err;
                    byte[] resp = client.Exchange(firstEp.Host, firstEp.Path, firstIp, DnsMessage.BuildQuery(host, DnsMessage.TypeA, DnsProbe.RandomId(), false), 3000, out err);
                    var r = resp == null ? null : DnsMessage.Parse(resp);
                    if (r != null) lock (gate) dohIpsByHost[host] = r.Addresses();
                }
            }

            lock (gate)
            {
                d.DohTotal = pairs.Count;
                for (int i = 0; i < pairs.Count; i++)
                {
                    d.DohRows.Add(rows[i] ?? ("doh[" + pairs[i].Key.Label(pairs[i].Value) + "].discord.com: ZAMAN AŞIMI"));
                    if (okFlags[i]) { d.DohOkCount++; d.DohWorking.Add(pairs[i].Key.Label(pairs[i].Value)); }
                }
                d.WindowsStyleDohLine = winLine;
            }
        }

        private static void PlainSection(DiagData d, object gate)
        {
            var servers = new List<string>();
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                foreach (string s in DnsBackup.ReadDhcp(ni.Id, false).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    if (!servers.Contains(s)) servers.Add(s);
            }
            int localCount = servers.Count;
            foreach (string s in PublicDns) if (!servers.Contains(s)) servers.Add(s);

            var rows = new string[servers.Count][];
            var reach = new bool[servers.Count];
            var evs = new ManualResetEvent[servers.Count];
            for (int i = 0; i < servers.Count; i++)
            {
                int idx = i;
                evs[i] = new ManualResetEvent(false);
                ThreadPool.QueueUserWorkItem(_ => Guarded(() =>
                {
                    rows[idx] = new string[PlainNames.Length];
                    IPAddress srv;
                    if (!IPAddress.TryParse(servers[idx], out srv)) return;
                    for (int n = 0; n < PlainNames.Length; n++)
                    {
                        var pr = DnsProbe.PlainResolve(srv, PlainNames[n], DnsMessage.TypeA, 1500);
                        string tag = "udp53[" + servers[idx] + "]." + PlainNames[n] + ": ";
                        if (!pr.Reachable)
                        {
                            rows[idx][n] = tag + pr.Error;
                            if (n == 0) break;   // sunucu hic yanit vermiyor; kalanlari bekleme
                            continue;
                        }
                        reach[idx] = true;
                        if (pr.Rcode == DnsMessage.RcodeNxdomain) rows[idx][n] = tag + "NXDOMAIN " + SinkholeDetector.Label(Sinkhole.Nxdomain);
                        else if (pr.Ips.Count == 0) rows[idx][n] = tag + "rcode " + pr.Rcode + ", adres yok";
                        else
                        {
                            string lbl = "";
                            foreach (var ip in pr.Ips)
                                if (SinkholeDetector.IsSpecialRange(ip)) { lbl = " " + SinkholeDetector.Label(SinkholeDetector.IsTib(ip) ? Sinkhole.TibHijack : Sinkhole.PrivateIp); break; }
                            rows[idx][n] = tag + "OK " + pr.IpsText() + " (" + pr.RttMs + " ms)" + lbl;
                        }
                    }
                }, evs[idx], msg => { lock (gate) d.Notes.Add("duz-dns[" + servers[idx] + "]: HATA " + msg); }));
            }
            foreach (var ev in evs) ev.WaitOne(10000);

            bool anyPublic = false;
            lock (gate)
            {
                for (int i = 0; i < servers.Count; i++)
                {
                    if (rows[i] == null) { d.PlainRows.Add("udp53[" + servers[i] + "]: ZAMAN AŞIMI"); continue; }
                    foreach (string r in rows[i]) if (r != null) d.PlainRows.Add(r);
                    if (i >= localCount && reach[i]) anyPublic = true;
                }
                d.ExternalUdp53Tested = true;
                d.ExternalUdp53Blocked = !anyPublic;
            }
        }

        private static void TargetSection(DiagData d, object gate, Dictionary<string, List<IPAddress>> dohIpsByHost)
        {
            // Sistem cozumlemesi (uygulamalarin gordugu).
            var sysIps = new Dictionary<string, List<IPAddress>>();
            var sysRcode = new Dictionary<string, int>();
            var names = new List<string>(TargetHosts); names.Add("example.com");
            // Adlar paralel cozulur: bozuk DNS'te 4 x 4 s art arda beklemek 30 s
            // genel sinirini asiyordu.
            var resEvs = new List<ManualResetEvent>();
            foreach (string host in names)
            {
                string h = host;
                var rev = new ManualResetEvent(false); resEvs.Add(rev);
                ThreadPool.QueueUserWorkItem(_ => Guarded(() =>
                {
                    var l = new List<IPAddress>(); int rc = 0;
                    try
                    {
                        IAsyncResult ar = Dns.BeginGetHostAddresses(h, null, null);
                        if (ar.AsyncWaitHandle.WaitOne(4000))
                        {
                            foreach (var a in Dns.EndGetHostAddresses(ar))
                                if (a.AddressFamily == AddressFamily.InterNetwork) l.Add(a);
                        }
                        else rc = -1;
                    }
                    catch (SocketException ex) { rc = ex.SocketErrorCode == SocketError.HostNotFound ? DnsMessage.RcodeNxdomain : -1; }
                    catch { rc = -1; }
                    lock (sysIps) { sysIps[h] = l; sysRcode[h] = rc; }
                }, rev, null));
            }
            foreach (var rev in resEvs) rev.WaitOne(4500);
            lock (sysIps)
                foreach (string host in names)
                    if (!sysIps.ContainsKey(host)) { sysIps[host] = new List<IPAddress>(); sysRcode[host] = -1; }

            // U10: relay'in hosts blogu uygulanmis mi (okunamazsa false: eski davranis).
            bool hostsApplied = HostsFile.IsAppliedDefault();
            // U14: blok var ama relay dinlemiyorsa bayat; yalnizca blok varken bakilir.
            bool relayListening = hostsApplied && RelayListeningNow();

            var targets = new List<DiagTarget>();
            var evs = new List<ManualResetEvent>();
            foreach (string host in TargetHosts)
            {
                var t = new DiagTarget { Host = host };
                targets.Add(t);
                List<IPAddress> doh; lock (gate) dohIpsByHost.TryGetValue(host, out doh);
                List<IPAddress> ctl; lock (gate) dohIpsByHost.TryGetValue("example.com", out ctl);
                if (ctl == null || ctl.Count == 0) ctl = sysIps["example.com"];
                List<IPAddress> other = null;
                foreach (string o in TargetHosts) if (o != host) { other = sysIps[o]; break; }
                t.SystemIps = JoinIps(sysIps[host]);
                t.DohIps = doh == null ? "-" : JoinIps(doh);
                bool relay = IsRelayRedirect(host, sysIps[host], hostsApplied, HostsFile.DefaultHosts);
                t.Sinkhole = relay ? (relayListening ? Sinkhole.HostsRelay : Sinkhole.HostsStale)
                    : SinkholeDetector.Classify(sysRcode[host], sysIps[host], doh, ctl, other);

                IPAddress ip = PickTcpIp(doh, sysIps[host], relay);
                if (ip == null && relay)
                {
                    // Olculmedi (Tcp443Tested=false): ozet "ölçülemedi" der, engel hukmu vermez.
                    t.Tcp443Detail = relayListening
                        ? "ölçülmedi: hosts yerel relay'e yönlendiriyor, DoH adresi yok"
                        : "ölçülmedi: bayat hosts bloğu (relay çalışmıyor), DoH adresi yok";
                    continue;
                }
                if (ip == null) { t.Tcp443 = ConnResult.DnsFail; t.Tcp443Detail = "IP yok"; continue; }
                t.Tcp443Ip = ip.ToString();
                var ev = new ManualResetEvent(false); evs.Add(ev);
                var tt = t; var tip = ip;
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        string detail, cert;
                        tt.Tcp443 = ConnTest.TestIp(tip, tt.Host, 5000, out detail, out cert);
                        tt.Tcp443Tested = true;
                        tt.Tcp443Detail = detail;
                        tt.CertInfo = cert;
                        string err;
                        var h = HttpProbe.Get80(tip, tt.Host, 4000, out err);
                        if (h == null) tt.Http80Line = err;
                        else
                        {
                            tt.Http80Line = h.StatusLine + (h.Location.Length > 0 ? "  Location: " + h.Location : "") + (h.Server.Length > 0 ? "  Server: " + h.Server : "")
                                + (h.BodyStart.Length > 0 ? "  ilk300: \"" + h.BodyStart.Replace("\r", " ").Replace("\n", " ") + "\"" : "");
                            tt.Fingerprint = HttpProbe.Fingerprint(h);
                        }
                    }
                    catch (Exception ex) { tt.Tcp443Detail = ex.Message; }
                    finally { ev.Set(); }
                });
            }
            string ctlLine = "-";
            if (sysIps["example.com"].Count > 0)
            {
                string det, cert;
                var r = ConnTest.TestIp(sysIps["example.com"][0], "example.com", 5000, out det, out cert);
                ctlLine = ConnTest.Short(r) + "  " + det;
            }
            foreach (var ev in evs) ev.WaitOne(10000);
            lock (gate)
            {
                d.Targets.AddRange(targets);
                d.ControlTcp443 = ctlLine;
            }
        }

        private static void UdpSection(DiagData d, object gate)
        {
            var probes = new[]
            {
                new[] { "stun.l.google.com", "19302", "74.125.250.129" },
                new[] { "stun.cloudflare.com", "3478", "" },
                new[] { "stun1.l.google.com", "19302", "" }
            };
            var rows = new List<string>();
            int ok = 0, total = 0;
            foreach (var p in probes)
            {
                IPAddress ip = null;
                try
                {
                    IAsyncResult ar = Dns.BeginGetHostAddresses(p[0], null, null);
                    if (ar.AsyncWaitHandle.WaitOne(3000))
                        foreach (var a in Dns.EndGetHostAddresses(ar)) if (a.AddressFamily == AddressFamily.InterNetwork) { ip = a; break; }
                }
                catch { }
                if (ip == null && p[2].Length > 0) ip = IPAddress.Parse(p[2]);
                if (ip == null) { rows.Add("stun[" + p[0] + ":" + p[1] + "]: ad çözülemedi, atlandı"); continue; }
                total++;
                var ep = DnsProbe.StunBinding(ip, int.Parse(p[1]), 3000);
                if (ep != null) { ok++; rows.Add("stun[" + p[0] + ":" + p[1] + " → " + ip + "]: OK genel adres " + ep); }
                else rows.Add("stun[" + p[0] + ":" + p[1] + " → " + ip + "]: ZAMAN AŞIMI");
            }
            lock (gate)
            {
                d.UdpRows.AddRange(rows);
                d.UdpOk = ok; d.UdpTotal = total;
            }
        }

        private static string Join(List<string> l) { return l.Count == 0 ? "-" : string.Join(", ", l.ToArray()); }
        private static string JoinIps(List<IPAddress> l)
        {
            if (l == null || l.Count == 0) return "-";
            var s = new List<string>(); foreach (var ip in l) s.Add(ip.ToString());
            return string.Join(",", s.ToArray());
        }
    }
}
