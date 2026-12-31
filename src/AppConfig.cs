// NewWRLDPI - Basit ayar saklama (harici bagimlilik olmadan)
// Ayarlar exe yanindaki config.ini dosyasinda anahtar=deger olarak tutulur.
// FromLines/ToLines saf (test edilir); Load/Save dosyaya baglar.
using System;
using System.Collections.Generic;
using System.IO;

namespace NewWRLDPI
{
    internal sealed class AppConfig
    {
        public string Profile = "Genel";
        public string SplitPositions = "1";   // virgulle ayrilmis
        public bool OnlyHandshake = true;
        public bool BlockQuic = true;
        public bool FakeDesync = true;
        public int FakeTtl = 5;
        // null = config.ini'de yok -> secili profilin varsayilani kullanilir
        // (eski kurulumlar guncellenince profil duzeltmelerini otomatik alsin).
        public FakeMethod? FakeMethods = null;
        public bool? ReverseFrag = null;
        public SplitMode? Mode = null;
        public bool HandleIPv6 = false;    // IPv6 TCP isleme (M1); deneysel, varsayilan kapali
        public bool MultiSegment = false;  // cok segmentli ClientHello takibi (M2); varsayilan kapali
        public bool AutoTtl = false;       // SYN-ACK'ten otomatik sahte paket TTL'i (M3); varsayilan kapali
        public bool HttpHostSplit = false; // HTTP istegini Host degeri uzerinden bol (M6); varsayilan kapali
        public bool DropInjected = false;  // gelen sahte RST / HTTP 30x suzme (M7); varsayilan kapali

        // DNS: auto = sondaya gore (Win11 DoH -> yerel stub -> dokunma).
        // Eski 'set_dns=0' -> system, 'set_dns=1' -> auto.
        public DnsMode DnsMode = DnsMode.Auto;
        public string DnsPrimary = "1.1.1.1";
        public string DnsSecondary = "8.8.8.8";
        public string DohEndpoints = "";          // bos = gomulu liste (DohEndpoint.Default)
        public bool StubFallback = true;          // DoH tamamen duserse eski (yurt) DNS'e dus
        public bool StubLocalToUpstream = true;   // yerel adlari (tek etiket, .local) yurt DNS'ine sor
        public int StubCacheMax = 2000;

        // Roblox erisimi (deneysel): yerel TLS relay + hosts yonlendirme (M11). Varsayilan kapali.
        public bool RobloxRelay = false;

        private static string Path
        {
            get { return System.IO.Path.Combine(AppContextDir(), "config.ini"); }
        }

        public static string AppContextDir()
        {
            return System.IO.Path.GetDirectoryName(
                System.Reflection.Assembly.GetExecutingAssembly().Location);
        }

        public static AppConfig Load()
        {
            try
            {
                if (!File.Exists(Path)) return new AppConfig();
                return FromLines(File.ReadAllLines(Path));
            }
            catch { return new AppConfig(); }
        }

        private static bool Flag(string s)
        {
            return s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
        }

        public static AppConfig FromLines(IEnumerable<string> lines)
        {
            var c = new AppConfig();
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var line in lines)
            {
                if (line == null) continue;
                var t = line.Trim();
                if (t.Length == 0 || t[0] == '#' || t[0] == ';') continue;
                int eq = t.IndexOf('=');
                if (eq <= 0) continue;
                map[t.Substring(0, eq).Trim()] = t.Substring(eq + 1).Trim();
            }
            string s;
            if (map.TryGetValue("profile", out s)) c.Profile = s;
            if (map.TryGetValue("split", out s)) c.SplitPositions = s;
            if (map.TryGetValue("only_handshake", out s)) c.OnlyHandshake = Flag(s);
            if (map.TryGetValue("block_quic", out s)) c.BlockQuic = Flag(s);
            if (map.TryGetValue("fake_desync", out s)) c.FakeDesync = Flag(s);
            if (map.TryGetValue("fake_ttl", out s)) { int tv; if (int.TryParse(s, out tv) && tv > 0) c.FakeTtl = tv; }
            if (map.TryGetValue("fake_method", out s)) c.FakeMethods = EngineOptions.ParseFakeMethods(s);
            if (map.TryGetValue("split_mode", out s)) c.Mode = EngineOptions.ParseSplitMode(s);
            if (map.TryGetValue("reverse_frag", out s)) c.ReverseFrag = Flag(s);
            if (map.TryGetValue("ipv6", out s)) c.HandleIPv6 = Flag(s);
            if (map.TryGetValue("multi_segment", out s)) c.MultiSegment = Flag(s);
            if (map.TryGetValue("auto_ttl", out s)) c.AutoTtl = Flag(s);
            if (map.TryGetValue("http_host_split", out s)) c.HttpHostSplit = Flag(s);
            if (map.TryGetValue("drop_injected", out s)) c.DropInjected = Flag(s);

            // Eski anahtar once, yeni anahtar varsa onu ezer.
            if (map.TryGetValue("set_dns", out s)) c.DnsMode = Flag(s) ? DnsMode.Auto : DnsMode.System;
            if (map.TryGetValue("dns_mode", out s)) c.DnsMode = DnsPolicy.ParseMode(s);
            if (map.TryGetValue("dns1", out s)) c.DnsPrimary = s;
            if (map.TryGetValue("dns2", out s)) c.DnsSecondary = s;
            if (map.TryGetValue("doh_endpoints", out s)) c.DohEndpoints = s;
            if (map.TryGetValue("stub_fallback", out s)) c.StubFallback = Flag(s);
            if (map.TryGetValue("stub_local_to_upstream", out s)) c.StubLocalToUpstream = Flag(s);
            if (map.TryGetValue("stub_cache_max", out s)) { int v; if (int.TryParse(s, out v) && v > 0) c.StubCacheMax = v; }
            if (map.TryGetValue("roblox_relay", out s)) c.RobloxRelay = Flag(s);
            return c;
        }

        public List<string> ToLines()
        {
            var lines = new List<string>
            {
                "# NewWRLDPI ayar dosyasi",
                "profile=" + Profile,
                "split=" + SplitPositions,
                "only_handshake=" + (OnlyHandshake ? "1" : "0"),
                "block_quic=" + (BlockQuic ? "1" : "0"),
                "fake_desync=" + (FakeDesync ? "1" : "0"),
                "fake_ttl=" + FakeTtl,
                "ipv6=" + (HandleIPv6 ? "1" : "0"),
                "multi_segment=" + (MultiSegment ? "1" : "0"),
                "auto_ttl=" + (AutoTtl ? "1" : "0"),
                "http_host_split=" + (HttpHostSplit ? "1" : "0"),
                "drop_injected=" + (DropInjected ? "1" : "0"),
                "# dns_mode: auto | system | doh_windows | local_stub",
                "dns_mode=" + DnsPolicy.ModeToString(DnsMode),
                "dns1=" + DnsPrimary,
                "dns2=" + DnsSecondary,
                "doh_endpoints=" + (DohEndpoints ?? ""),
                "stub_fallback=" + (StubFallback ? "1" : "0"),
                "stub_local_to_upstream=" + (StubLocalToUpstream ? "1" : "0"),
                "stub_cache_max=" + StubCacheMax,
                "# roblox_relay: Roblox erisimi (deneysel) - yerel TLS relay + hosts yonlendirme",
                "roblox_relay=" + (RobloxRelay ? "1" : "0")
            };
            // Yalnizca acikca secildiyse yaz; yoksa profil varsayilani gecerli kalir.
            if (FakeMethods.HasValue)
                lines.Add("fake_method=" + EngineOptions.FakeMethodsToString(FakeMethods.Value));
            if (ReverseFrag.HasValue)
                lines.Add("reverse_frag=" + (ReverseFrag.Value ? "1" : "0"));
            if (Mode.HasValue)
                lines.Add("split_mode=" + EngineOptions.SplitModeToString(Mode.Value));
            return lines;
        }

        // Profil varsayilanina esit secim icin null (config.ini'ye yazilmaz), farkliysa deger (U16).
        public static T? ExplicitOrNull<T>(T value, T profileDefault) where T : struct
        {
            if (EqualityComparer<T>.Default.Equals(value, profileDefault)) return null;
            return value;
        }

        // Arayuzdeki yontem / bolme turu / ters sira secimini ayarlara yazar (U16).
        // pin=false: secili profilin varsayilanina esit olan deger null kalir, boylece
        // sonraki surumdeki profil duzeltmeleri kullaniciya ulasir. pin=true (tarama sonucu):
        // deger her durumda acikca yazilir. method/mode null ise o alan degismez.
        public void SetStrategy(FakeMethod? method, SplitMode? mode, bool reverse, bool pin)
        {
            var d = EngineOptions.ForProfile(Profile);
            if (method.HasValue) FakeMethods = pin ? method : ExplicitOrNull(method.Value, d.FakeMethods);
            if (mode.HasValue) Mode = pin ? mode : ExplicitOrNull(mode.Value, d.Mode);
            ReverseFrag = pin ? (bool?)reverse : ExplicitOrNull(reverse, d.ReverseFrag);
        }

        public void Save()
        {
            try { File.WriteAllLines(Path, ToLines()); }
            catch { }
        }

        public EngineOptions ToEngineOptions()
        {
            var o = EngineOptions.ForProfile(Profile);
            o.OnlyHandshake = OnlyHandshake;
            o.BlockQuic = BlockQuic;
            o.FakeDesync = FakeDesync;
            o.FakeTtl = FakeTtl;
            o.HandleIPv6 = HandleIPv6;
            o.MultiSegment = MultiSegment;
            o.AutoTtl = AutoTtl;
            o.HttpHostSplit = HttpHostSplit;
            o.DropInjected = DropInjected;
            // Relay acikken motor, relay'in kendi trafigini (loopback + Roblox araligi) bolmesin.
            o.ExcludeRelayTraffic = RobloxRelay;
            if (FakeMethods.HasValue) o.FakeMethods = FakeMethods.Value;
            if (ReverseFrag.HasValue) o.ReverseFrag = ReverseFrag.Value;
            if (Mode.HasValue) o.Mode = Mode.Value;
            var pos = new List<int>();
            foreach (var part in (SplitPositions ?? "").Split(','))
            {
                int v;
                if (int.TryParse(part.Trim(), out v) && v > 0) pos.Add(v);
            }
            if (pos.Count > 0) o.FixedSplitPositions = pos;
            return o;
        }
    }
}
