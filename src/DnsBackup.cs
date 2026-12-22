// NewWRLDPI - DNS ayar yedegi (dns-yedek.ini)
//
// DNS degistirilmeden once her arayuzun mevcut DNS sunuculari kayit defterinden
// okunup yedeklenir; geri alma bu yedekten yapilir (DHCP'ye zorlamak yerine).
// Kayit defteri kullanilir cunku Turkce Windows'ta netsh ciktisi ayristirilamaz.
// Serilestirme/ayristirma saf; Snapshot() kayit defterini okur.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using Microsoft.Win32;

namespace NewWRLDPI
{
    internal sealed class DnsIfaceBackup
    {
        public string Name;
        public string Guid;
        public string V4 = "dhcp";      // "dhcp" ya da "ip,ip"
        public string V6 = "dhcp";
        public string DhcpV4 = "";      // DHCP'nin verdigi sunucular (bilgi; upstream icin)
        // D9: statik liste bizim sunucularimiza benzese de (1.1.1.1, 8.8.8.8 ...) kullanicinin
        // kendi elle yazdigi ayar; geri almada oldugu gibi geri yazilir.
        public bool V4User;
        public bool V6User;

        public bool V4IsDhcp { get { return IsDhcp(V4); } }
        public bool V6IsDhcp { get { return IsDhcp(V6); } }
        public string[] V4Servers() { return Split(V4); }
        public string[] V6Servers() { return Split(V6); }
        public string[] DhcpV4Servers() { return Split(DhcpV4); }

        private static bool IsDhcp(string s)
        {
            return string.IsNullOrEmpty(s) || s.Trim().Equals("dhcp", StringComparison.OrdinalIgnoreCase);
        }

        private static string[] Split(string s)
        {
            if (IsDhcp(s)) return new string[0];
            var l = new List<string>();
            foreach (string p in s.Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries))
                l.Add(p.Trim());
            return l.ToArray();
        }
    }

    // D11: programdan onceki Windows DoH kaydi ("netsh dns show encryption server=<ip>").
    // Registered = false: sunucunun kaydi yoktu (geri almada silinir).
    internal sealed class DohRegBackup
    {
        public string Server;
        public bool Registered;
        public string Template = "";
        public bool AutoUpgrade;
        public bool UdpFallback;
    }

    // D11: geri almada bir sunucunun DoH kaydi icin yapilacak is. Restore null = sil.
    internal sealed class DohRestoreStep
    {
        public string Server;
        public DohRegBackup Restore;
    }

    internal sealed class DnsBackupFile
    {
        private const string Header = "# NewWRLDPI DNS yedegi";

        public DateTime Created = DateTime.Now;
        public string AppliedMode = "";
        public List<DnsIfaceBackup> Interfaces = new List<DnsIfaceBackup>();
        // D11: yalnizca ilk yedekte (program hicbir seyi degistirmeden once) doldurulur.
        public List<DohRegBackup> DohRegs = new List<DohRegBackup>();

        public string Serialize()
        {
            var sb = new StringBuilder();
            sb.AppendLine(Header);
            sb.AppendLine("created=" + Created.ToString("o", CultureInfo.InvariantCulture));
            sb.AppendLine("applied_mode=" + (AppliedMode ?? ""));
            // D11: "doh=<ip>|-" (kayit yoktu) ya da "doh=<ip>|<sablon>|<yes/no>|<yes/no>".
            // Eski surumler bu satirlari yok sayar.
            foreach (var d in DohRegs)
            {
                if (d == null || !DnsBackup.IsDohServer(d.Server)) continue;
                if (!d.Registered) { sb.AppendLine("doh=" + d.Server + "|-"); continue; }
                if (!DnsBackup.IsSafeDohTemplate(d.Template)) continue;
                sb.AppendLine("doh=" + d.Server + "|" + d.Template + "|" + (d.AutoUpgrade ? "yes" : "no") + "|" + (d.UdpFallback ? "yes" : "no"));
            }
            foreach (var i in Interfaces)
            {
                sb.AppendLine("[iface]");
                sb.AppendLine("name=" + (i.Name ?? ""));
                sb.AppendLine("guid=" + (i.Guid ?? ""));
                sb.AppendLine("v4=" + (string.IsNullOrEmpty(i.V4) ? "dhcp" : i.V4));
                sb.AppendLine("v6=" + (string.IsNullOrEmpty(i.V6) ? "dhcp" : i.V6));
                sb.AppendLine("dhcp_v4=" + (i.DhcpV4 ?? ""));
                // Yalnizca isaretliyse yazilir: eski yedeklerle bicim ayni kalir.
                if (i.V4User) sb.AppendLine("v4_user=1");
                if (i.V6User) sb.AppendLine("v6_user=1");
            }
            return sb.ToString();
        }

        public static DnsBackupFile Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            var f = new DnsBackupFile();
            bool seen = false;
            DnsIfaceBackup cur = null;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.TrimEnd('\r').Trim();
                if (line.Length == 0) continue;
                if (line == Header) { seen = true; continue; }
                if (line[0] == '#') continue;
                if (line == "[iface]")
                {
                    cur = new DnsIfaceBackup();
                    f.Interfaces.Add(cur);
                    seen = true;
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                string v = line.Substring(eq + 1).Trim();
                if (cur == null)
                {
                    if (k == "created")
                    {
                        seen = true;
                        DateTime dt;
                        if (DateTime.TryParseExact(v, "o", CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dt))
                            f.Created = dt;
                    }
                    else if (k == "applied_mode") { f.AppliedMode = v; seen = true; }
                    else if (k == "doh")
                    {
                        DohRegBackup d = DnsBackup.ParseDohLine(v);
                        if (d != null && DnsBackup.FindDoh(f, d.Server) == null) f.DohRegs.Add(d);
                    }
                }
                else
                {
                    switch (k)
                    {
                        case "name": cur.Name = v; break;
                        case "guid": cur.Guid = v; break;
                        case "v4": cur.V4 = v; break;
                        case "v6": cur.V6 = v; break;
                        case "dhcp_v4": cur.DhcpV4 = v; break;
                        case "v4_user": cur.V4User = v == "1"; break;
                        case "v6_user": cur.V6User = v == "1"; break;
                    }
                }
            }
            return seen ? f : null;
        }
    }

    // ResetDns'in bir arayuz icin yapacagi is: V4/V6 null = DHCP, degilse statik liste.
    internal sealed class RestoreStep
    {
        public string Name;
        public string Guid;
        public string[] V4;
        public string[] V6;
    }

    internal static class DnsBackup
    {
        public const string FileName = "dns-yedek.ini";
        public const string ProgramDataDir = "NewWRLDPI";

        // Programin kendisinin yazdigi sunucular. Mevcut ayar tamamen bunlardan
        // olusuyorsa "bizim" sayilir; yedek uzerine yazilmaz.
        private static readonly HashSet<string> Ours = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "127.0.0.1", "127.0.0.2", "::1",
            "1.1.1.1", "1.0.0.1", "8.8.8.8", "8.8.4.4", "9.9.9.9", "149.112.112.112",
            "2606:4700:4700::1111"
        };

        // D11: programin DoH kaydini ekledigi / guncelledigi sunucular (DnsHelper.SetDohWindows).
        public static readonly string[] DohServers = { "1.1.1.1", "8.8.8.8", "9.9.9.9", "2606:4700:4700::1111" };

        public static bool IsDohServer(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (string d in DohServers)
                if (string.Equals(d, s, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        // netsh "dohtemplate=" argumanina guvenle girebilecek sablon: https://, bosluk,
        // tirnak ve denetim karakteri yok, makul uzunlukta (U9: yedek dosyasina tam guvenilmez).
        public static bool IsSafeDohTemplate(string t)
        {
            if (string.IsNullOrEmpty(t) || t.Length > 256) return false;
            if (!t.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || t.Length <= 8) return false;
            foreach (char c in t)
                if (c <= 0x20 || c == '"' || c == 0x7F || c == '|') return false;
            return true;
        }

        // "doh=" satirinin degeri: "<ip>|-" ya da "<ip>|<sablon>|<yes/no>|<yes/no>".
        // Gecersiz / bilinmeyen sunucu -> null (o sunucu icin bilgi yok sayilir).
        public static DohRegBackup ParseDohLine(string v)
        {
            if (string.IsNullOrEmpty(v)) return null;
            string[] p = v.Split('|');
            if (p.Length < 2) return null;
            string server = p[0].Trim();
            if (!IsDohServer(server)) return null;
            if (p.Length == 2 && p[1].Trim() == "-")
                return new DohRegBackup { Server = server, Registered = false };
            if (p.Length != 4) return null;
            string tpl = p[1].Trim();
            if (!IsSafeDohTemplate(tpl)) return null;
            string au = p[2].Trim().ToLowerInvariant();
            string uf = p[3].Trim().ToLowerInvariant();
            if ((au != "yes" && au != "no") || (uf != "yes" && uf != "no")) return null;
            return new DohRegBackup { Server = server, Registered = true, Template = tpl, AutoUpgrade = au == "yes", UdpFallback = uf == "yes" };
        }

        public static DohRegBackup FindDoh(DnsBackupFile f, string server)
        {
            if (f == null || f.DohRegs == null) return null;
            foreach (var d in f.DohRegs)
                if (d != null && string.Equals(d.Server, server, StringComparison.OrdinalIgnoreCase)) return d;
            return null;
        }

        // D11: geri almada DoH kayitlari plani (saf). Yedekte programdan once kayitli
        // gorunen sunucu (Windows 11'in hazir girdileri ya da kullanicinin kendi kaydi)
        // eski sablon ve ayarlariyla geri yazilir; kaydi olmayan ya da hakkinda bilgi
        // bulunmayan (yedek yok / D11 oncesi yedek) sunucunun kaydi eskisi gibi silinir.
        public static List<DohRestoreStep> DohRestorePlan(DnsBackupFile backup)
        {
            var plan = new List<DohRestoreStep>();
            foreach (string s in DohServers)
            {
                DohRegBackup d = FindDoh(backup, s);
                bool keep = d != null && d.Registered && IsSafeDohTemplate(d.Template);
                plan.Add(new DohRestoreStep { Server = s, Restore = keep ? d : null });
            }
            return plan;
        }

        public static bool IsOurs(IEnumerable<string> servers)
        {
            if (servers == null) return false;
            bool any = false;
            foreach (string s in servers)
            {
                if (string.IsNullOrEmpty(s)) continue;
                any = true;
                if (!Ours.Contains(s.Trim())) return false;
            }
            return any;
        }

        // Statik liste tamamen bizim sunucularimizdan olusuyorsa bu "orijinal ayar"
        // degil, onceki calistirmanin kalintisidir: yedege DHCP yazilir. Aksi halde
        // geri yukleme 1.1.1.1'i statik birakir ve DNS'i kesen agda internet gitmis olur.
        public static void NormalizeOurs(DnsIfaceBackup b)
        {
            if (b == null) return;
            if (!b.V4IsDhcp && IsOurs(b.V4Servers())) b.V4 = "dhcp";
            if (!b.V6IsDhcp && IsOurs(b.V6Servers())) b.V6 = "dhcp";
        }

        // Listede yerel stub adresi (127.x / ::1) var mi? Bu adresler yalnizca program
        // calisirken yanit verir; kalinti olarak geri yazilirsa internet kesilir.
        public static bool HasLoopback(IEnumerable<string> servers)
        {
            if (servers == null) return false;
            foreach (string raw in servers)
            {
                if (string.IsNullOrEmpty(raw)) continue;
                string s = raw.Trim();
                if (s.StartsWith("127.") || s == "::1") return true;
            }
            return false;
        }

        // D9: eski yedekte karsiligi olmayan arayuzun ilk anlik goruntusu. Bu ayari
        // program degistirmedi (degistirseydi once yedeklerdi): kullanicinin elle yazdigi
        // genel DNS (1.1.1.1, 8.8.8.8, 9.9.9.9 ...) oldugu gibi saklanir ve "kullanicinin"
        // diye isaretlenir. Yalnizca yerel stub kalintisi (127.x / ::1) DHCP'ye cevrilir.
        public static DnsIfaceBackup FromFirstSnapshot(DnsIfaceBackup f)
        {
            if (f == null) return null;
            var b = new DnsIfaceBackup { Name = f.Name, Guid = f.Guid, V4 = f.V4, V6 = f.V6, DhcpV4 = f.DhcpV4 };
            if (!b.V4IsDhcp && IsOurs(b.V4Servers()))
            {
                if (HasLoopback(b.V4Servers())) b.V4 = "dhcp";
                else b.V4User = true;
            }
            if (!b.V6IsDhcp && IsOurs(b.V6Servers()))
            {
                if (HasLoopback(b.V6Servers())) b.V6 = "dhcp";
                else b.V6User = true;
            }
            return b;
        }

        // Yeni anlik goruntuyu eski yedekle arayuz basina birlestir:
        //  - arayuz su an bizim sunucularimizi tasiyorsa ve eski yedekte varsa eski
        //    girdi korunur (gercek orijinal orada; program onu degistirdi),
        //  - eski yedekte olup yeni goruntude olmayan (kapali) arayuz kalir,
        //  - geri kalan icin yeni goruntu kullanilir (D9: FromFirstSnapshot; kullanicinin
        //    elle yazdigi genel DNS korunur, yalnizca 127.x / ::1 kalintisi DHCP olur).
        public static DnsBackupFile Merge(DnsBackupFile existing, DnsBackupFile fresh)
        {
            var m = new DnsBackupFile();
            m.AppliedMode = fresh != null ? fresh.AppliedMode : (existing != null ? existing.AppliedMode : "");
            if (existing != null) m.Created = existing.Created;
            // D11: DoH kayitlarinin "orijinali" ilk yedektedir; sonraki goruntuler programin
            // kendi kaydini gorur. Eski yedek varsa (D11 oncesi, bilgisiz olsa bile) o korunur.
            DnsBackupFile dohSrc = existing != null ? existing : fresh;
            if (dohSrc != null && dohSrc.DohRegs != null) m.DohRegs.AddRange(dohSrc.DohRegs);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (fresh != null)
            {
                foreach (var f in fresh.Interfaces)
                {
                    DnsIfaceBackup old = existing == null ? null : Find(existing, f.Guid, f.Name);
                    bool oursNow = (!f.V4IsDhcp && IsOurs(f.V4Servers())) || (!f.V6IsDhcp && IsOurs(f.V6Servers()));
                    DnsIfaceBackup pick;
                    if (old != null && oursNow)
                        pick = old;
                    else
                        pick = FromFirstSnapshot(f);
                    m.Interfaces.Add(pick);
                    seen.Add(Key(pick));
                }
            }
            if (existing != null)
                foreach (var o in existing.Interfaces)
                    if (!seen.Contains(Key(o))) { m.Interfaces.Add(o); seen.Add(Key(o)); }
            return m;
        }

        private static string Key(DnsIfaceBackup b)
        {
            return string.IsNullOrEmpty(b.Guid) ? ("name:" + b.Name) : ("guid:" + b.Guid);
        }

        private static DnsIfaceBackup Find(DnsBackupFile f, string guid, string name)
        {
            foreach (var x in f.Interfaces)
                if (!string.IsNullOrEmpty(guid) && string.Equals(x.Guid, guid, StringComparison.OrdinalIgnoreCase)) return x;
            foreach (var x in f.Interfaces)
                if (string.IsNullOrEmpty(x.Guid) && string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase)) return x;
            return null;
        }

        // Geri yukleme plani (saf). upIfaces: (ad, guid) su an bagli arayuzler.
        //  - yedek varsa yedekteki HER arayuz geri yuklenir (kapali olsa da; netsh adla kabul eder),
        //    yedekte olmayan arayuze dokunulmaz; ad guid ile eslesen guncel addan alinir;
        //  - bizim sunucularimizdan olusan statik liste geri yazilmaz (DHCP); yalnizca
        //    yedekte kullanicinin diye isaretliyse (D9) yazilir, 127.x / ::1 hicbir zaman;
        //  - yedek yoksa bagli arayuzlerin hepsi DHCP.
        // honorUserOurs=false (otomatik kurtarma yollari): bizim sunucularimiza benzeyen liste
        // kullanicinin diye isaretli olsa da DHCP'ye doner; cagiran bu sunucularin bu agda
        // calismadigini az once gordu (D9 takibi: v1.2 oncesinden kalan statik 1.1.1.1).
        public static List<RestoreStep> RestorePlan(DnsBackupFile backup, IList<KeyValuePair<string, string>> upIfaces)
        {
            return RestorePlan(backup, upIfaces, true);
        }

        public static List<RestoreStep> RestorePlan(DnsBackupFile backup, IList<KeyValuePair<string, string>> upIfaces, bool honorUserOurs)
        {
            var plan = new List<RestoreStep>();
            if (backup == null)
            {
                if (upIfaces != null)
                    foreach (var u in upIfaces)
                        if (IsSafeIfaceName(u.Key)) plan.Add(new RestoreStep { Name = u.Key, Guid = u.Value });
                return plan;
            }
            foreach (var b in backup.Interfaces)
            {
                var s = new RestoreStep { Name = b.Name, Guid = b.Guid };
                if (upIfaces != null && !string.IsNullOrEmpty(b.Guid))
                    foreach (var u in upIfaces)
                        if (string.Equals(u.Value, b.Guid, StringComparison.OrdinalIgnoreCase)) { s.Name = u.Key; break; }
                if (!IsSafeIfaceName(s.Name)) continue;
                string[] v4 = b.V4Servers();
                string[] v6 = b.V6Servers();
                // Gecersiz bir girdi varsa (bozuk/degistirilmis yedek) o aile DHCP'ye doner:
                // netsh argumanina IP adresinden baska hicbir sey girmez.
                s.V4 = (v4.Length == 0 || !RestorableOurs(v4, b.V4User && honorUserOurs) || !AllValidServers(v4, false)) ? null : v4;
                s.V6 = (v6.Length == 0 || !RestorableOurs(v6, b.V6User && honorUserOurs) || !AllValidServers(v6, true)) ? null : v6;
                plan.Add(s);
            }
            return plan;
        }

        // Bizim sunucularimiza benzemeyen liste her zaman geri yazilabilir; benzeyen
        // liste yalnizca kullanicinin diye isaretliyse ve yerel stub adresi icermiyorsa.
        private static bool RestorableOurs(string[] servers, bool userMarked)
        {
            if (!IsOurs(servers)) return true;
            return userMarked && !HasLoopback(servers);
        }

        // netsh "name=\"...\"" argumanina guvenle girebilecek arayuz adi: bos degil,
        // tirnak ve denetim karakteri yok, makul uzunlukta (U9).
        public static bool IsSafeIfaceName(string name)
        {
            if (string.IsNullOrEmpty(name) || name.Length > 256) return false;
            foreach (char c in name)
                if (c == '"' || c < 0x20 || c == 0x7F) return false;
            return true;
        }

        // Tek bir DNS sunucu girdisi: yalnizca IP karakterleri ve dogru aileden gecerli adres.
        // IPv4 tam dort parcali olmali ("1" ya da "1.2.3" gibi kisaltmalar reddedilir).
        public static bool IsValidServer(string s, bool v6)
        {
            if (string.IsNullOrEmpty(s) || s.Length > 45) return false;
            foreach (char c in s)
            {
                bool ok = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F') || c == '.' || c == ':';
                if (!ok) return false;
            }
            IPAddress ip;
            if (!IPAddress.TryParse(s, out ip)) return false;
            if (v6) return ip.AddressFamily == AddressFamily.InterNetworkV6;
            return ip.AddressFamily == AddressFamily.InterNetwork && s.Split('.').Length == 4;
        }

        public static bool AllValidServers(string[] servers, bool v6)
        {
            if (servers == null) return false;
            foreach (string s in servers)
                if (!IsValidServer(s, v6)) return false;
            return true;
        }

        public static DnsBackupFile Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                return DnsBackupFile.Parse(File.ReadAllText(path, Encoding.UTF8));
            }
            catch { return null; }
        }

        public static void Save(DnsBackupFile f, string path)
        {
            File.WriteAllText(path, f.Serialize(), Encoding.UTF8);
        }

        public static void Delete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        private const string V4Key = @"SYSTEM\CurrentControlSet\Services\Tcpip\Parameters\Interfaces\";
        private const string V6Key = @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters\Interfaces\";

        // Kayit defterinden statik DNS sunucularini oku; bos = DHCP.
        public static string ReadStatic(string ifaceGuid, bool v6)
        {
            return ReadValue((v6 ? V6Key : V4Key) + ifaceGuid, "NameServer");
        }

        public static string ReadDhcp(string ifaceGuid, bool v6)
        {
            return ReadValue((v6 ? V6Key : V4Key) + ifaceGuid, "DhcpNameServer");
        }

        private static string ReadValue(string key, string name)
        {
            try
            {
                using (var k = Registry.LocalMachine.OpenSubKey(key))
                {
                    if (k == null) return "";
                    object o = k.GetValue(name);
                    string s = o == null ? "" : o.ToString().Trim();
                    // Kayit defteri virgul ya da bosluk ayirir; biz virgul kullaniyoruz.
                    return s.Replace(' ', ',');
                }
            }
            catch { return ""; }
        }

        // Baglantisi "Up" olan, loopback/tunel olmayan tum arayuzlerin mevcut DNS ayari.
        public static DnsBackupFile Snapshot(string appliedMode)
        {
            var f = new DnsBackupFile();
            f.AppliedMode = appliedMode ?? "";
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                var b = new DnsIfaceBackup();
                b.Name = ni.Name;
                b.Guid = ni.Id;
                string v4 = ReadStatic(ni.Id, false);
                string v6 = ReadStatic(ni.Id, true);
                b.V4 = v4.Length == 0 ? "dhcp" : v4;
                b.V6 = v6.Length == 0 ? "dhcp" : v6;
                b.DhcpV4 = ReadDhcp(ni.Id, false);
                f.Interfaces.Add(b);
            }
            return f;
        }

        // Yedekteki arayuzlerin mevcut (kayit defteri) v4 sunuculari — "bizim mi" denetimi icin.
        public static List<string> CurrentV4Servers()
        {
            var l = new List<string>();
            foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                if (ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                string s = ReadStatic(ni.Id, false);
                if (s.Length == 0) continue;
                foreach (string p in s.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) l.Add(p.Trim());
            }
            return l;
        }
    }
}
