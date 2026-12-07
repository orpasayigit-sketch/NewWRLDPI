// NewWRLDPI - hosts dosyasi yoneticisi (Roblox adlarini yerel relay'e yonlendirir)
//
// Yonlendirme icin WinDivert yerine hosts dosyasini kullaniriz: guvenli taraf hatasi.
// WinDivert ile paket yeniden yonlendirme yanlis giderse TUM ag kesilebilir ve relay'in
// kendi cikis baglantisiyla dongu olusur; hosts yontemi hata durumunda yalnizca Roblox
// adlarini etkiler (relay olu ise 127.0.0.1:443'te dinleyen olmaz -> yalnizca Roblox
// acilmaz, internet degil). Roblox adlari 127.0.0.1'e eslenir; relay 127.0.0.1:443'te
// dinler, GERCEK IP'yi hosts'u ATLAYARAK (sifreli DNS) cozer (bkz. TlsRelay.ResolveClean).
//
// BuildBlock/StripBlock/Merge saftir (test edilir). Apply/Remove dosya I/O (gecici
// dosyayla test edilir; gercek yol icin yonetici gerekir).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace NewWRLDPI
{
    internal static class HostsFile
    {
        public const string BeginMarker = "# NewWRLDPI-Roblox basla";
        public const string EndMarker = "# NewWRLDPI-Roblox bitir";
        public const string DefaultRedirectIp = "127.0.0.1";
        private const string NL = "\r\n";

        // Roblox web sitesi + giris + oyun icin onemli adlar. Joker yok (hosts desteklemez),
        // bu yuzden acik liste; eksik cikan adlar sonradan eklenebilir. *.rbxcdn.com (varlik
        // CDN'i, Akamai) kasten disarida: engellenmez ve relay'den gecmesine gerek yok.
        public static readonly string[] DefaultHosts = new string[]
        {
            "roblox.com",
            "www.roblox.com",
            "web.roblox.com",
            "api.roblox.com",
            "apis.roblox.com",
            "auth.roblox.com",
            "users.roblox.com",
            "friends.roblox.com",
            "games.roblox.com",
            "gamejoin.roblox.com",
            "catalog.roblox.com",
            "avatar.roblox.com",
            "thumbnails.roblox.com",
            "assetdelivery.roblox.com",
            "assetgame.roblox.com",
            "clientsettings.roblox.com",
            "clientsettingscdn.roblox.com",
            "realtime.roblox.com",
            "chat.roblox.com",
            "presence.roblox.com",
            "accountsettings.roblox.com",
            "accountinformation.roblox.com",
            "economy.roblox.com",
            "inventory.roblox.com",
            "badges.roblox.com",
            "groups.roblox.com",
            "notifications.roblox.com",
            "points.roblox.com",
            "premiumfeatures.roblox.com",
            "textfilter.roblox.com",
            "contacts.roblox.com",
            "locale.roblox.com",
            "trades.roblox.com",
            "abtesting.roblox.com",
            "develop.roblox.com"
        };

        public static string BuildBlock(IEnumerable<string> hosts, string ip)
        {
            if (string.IsNullOrEmpty(ip)) ip = DefaultRedirectIp;
            var sb = new StringBuilder();
            sb.Append(BeginMarker).Append(NL);
            if (hosts != null)
                foreach (string h in hosts)
                {
                    if (string.IsNullOrEmpty(h)) continue;
                    sb.Append(ip).Append(' ').Append(h).Append(NL);
                }
            sb.Append(EndMarker);
            return sb.ToString();
        }

        // Icerikteki (varsa) bizim blogumuzu (isaretciler dahil) cikarir; digerlerini korur.
        public static string StripBlock(string content)
        {
            if (string.IsNullOrEmpty(content)) return "";
            string[] lines = content.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n');
            var kept = new List<string>();
            bool skipping = false;
            foreach (string raw in lines)
            {
                string line = raw;
                string trimmed = line.Trim();
                if (!skipping && trimmed == BeginMarker) { skipping = true; continue; }
                if (skipping)
                {
                    if (trimmed == EndMarker) skipping = false;
                    continue;
                }
                kept.Add(line);
            }
            // Sondaki bos satirlari kirp; CRLF ile birlestir.
            int end = kept.Count;
            while (end > 0 && kept[end - 1].Trim().Length == 0) end--;
            var sb = new StringBuilder();
            for (int i = 0; i < end; i++)
            {
                sb.Append(kept[i]);
                sb.Append(NL);
            }
            return sb.ToString();
        }

        // Mevcut icerige (varsa eski blogu silip) guncel blogu ekler. Idempotent.
        public static string Merge(string content, IEnumerable<string> hosts, string ip)
        {
            string baseText = StripBlock(content);
            // StripBlock sonrasi her satir CRLF ile biter; bastaki bosluklari koru.
            string trimmedEnd = baseText.TrimEnd('\r', '\n');
            string block = BuildBlock(hosts, ip);
            if (trimmedEnd.Length == 0) return block + NL;
            return trimmedEnd + NL + NL + block + NL;
        }

        // ---- dosya I/O (gercek yol icin yonetici; testlerde gecici dosya) ----

        public static string HostsPath
        {
            get
            {
                string win = Environment.GetEnvironmentVariable("SystemRoot");
                if (string.IsNullOrEmpty(win)) win = @"C:\Windows";
                return Path.Combine(win, @"System32\drivers\etc\hosts");
            }
        }

        public static void Apply(string path, IEnumerable<string> hosts, string ip)
        {
            string current = File.Exists(path) ? File.ReadAllText(path) : "";
            string merged = Merge(current, hosts, ip);
            File.WriteAllText(path, merged, new UTF8Encoding(false));
        }

        public static void Remove(string path)
        {
            if (!File.Exists(path)) return;
            string current = File.ReadAllText(path);
            if (current.IndexOf(BeginMarker, StringComparison.Ordinal) < 0) return;
            string stripped = StripBlock(current);
            File.WriteAllText(path, stripped, new UTF8Encoding(false));
        }

        public static bool IsApplied(string path)
        {
            try
            {
                return File.Exists(path) &&
                    File.ReadAllText(path).IndexOf(BeginMarker, StringComparison.Ordinal) >= 0;
            }
            catch { return false; }
        }

        // Varsayilan yol + varsayilan adlar + 127.0.0.1 ile uygula/kaldir (uretim).
        public static void ApplyDefault() { Apply(HostsPath, DefaultHosts, DefaultRedirectIp); }
        public static void RemoveDefault() { Remove(HostsPath); }
        public static bool IsAppliedDefault() { return IsApplied(HostsPath); }
    }
}
