// NewWRLDPI - Basit ayar saklama (harici bagimlilik olmadan)
// Ayarlar exe yanindaki config.ini dosyasinda anahtar=deger olarak tutulur.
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
        public bool HandleIPv6 = false;    // IPv6 TCP isleme (M1); deneme asamasinda, varsayilan kapali
        public bool MultiSegment = false;  // cok segmentli ClientHello takibi (M2); varsayilan kapali
        public bool SetDnsOnStart = true;  // Turkiye'de DNS kacirmasi yaygin; DoH varsayilan acik
        public string DnsPrimary = "1.1.1.1";
        public string DnsSecondary = "8.8.8.8";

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
            var c = new AppConfig();
            try
            {
                if (!File.Exists(Path)) return c;
                var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var line in File.ReadAllLines(Path))
                {
                    var t = line.Trim();
                    if (t.Length == 0 || t[0] == '#' || t[0] == ';') continue;
                    int eq = t.IndexOf('=');
                    if (eq <= 0) continue;
                    map[t.Substring(0, eq).Trim()] = t.Substring(eq + 1).Trim();
                }
                string s;
                if (map.TryGetValue("profile", out s)) c.Profile = s;
                if (map.TryGetValue("split", out s)) c.SplitPositions = s;
                if (map.TryGetValue("only_handshake", out s)) c.OnlyHandshake = s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
                if (map.TryGetValue("block_quic", out s)) c.BlockQuic = s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
                if (map.TryGetValue("fake_desync", out s)) c.FakeDesync = s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
                if (map.TryGetValue("fake_ttl", out s)) { int tv; if (int.TryParse(s, out tv) && tv > 0) c.FakeTtl = tv; }
                if (map.TryGetValue("fake_method", out s)) c.FakeMethods = EngineOptions.ParseFakeMethods(s);
                if (map.TryGetValue("split_mode", out s)) c.Mode = EngineOptions.ParseSplitMode(s);
                if (map.TryGetValue("reverse_frag", out s)) c.ReverseFrag = s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
                if (map.TryGetValue("ipv6", out s)) c.HandleIPv6 = s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
                if (map.TryGetValue("multi_segment", out s)) c.MultiSegment = s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
                if (map.TryGetValue("set_dns", out s)) c.SetDnsOnStart = s == "1" || s.Equals("true", StringComparison.OrdinalIgnoreCase);
                if (map.TryGetValue("dns1", out s)) c.DnsPrimary = s;
                if (map.TryGetValue("dns2", out s)) c.DnsSecondary = s;
            }
            catch { }
            return c;
        }

        public void Save()
        {
            try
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
                    "set_dns=" + (SetDnsOnStart ? "1" : "0"),
                    "dns1=" + DnsPrimary,
                    "dns2=" + DnsSecondary
                };
                // Yalnizca acikca secildiyse yaz; yoksa profil varsayilani gecerli kalir.
                if (FakeMethods.HasValue)
                    lines.Add("fake_method=" + EngineOptions.FakeMethodsToString(FakeMethods.Value));
                if (ReverseFrag.HasValue)
                    lines.Add("reverse_frag=" + (ReverseFrag.Value ? "1" : "0"));
                if (Mode.HasValue)
                    lines.Add("split_mode=" + EngineOptions.SplitModeToString(Mode.Value));
                File.WriteAllLines(Path, lines);
            }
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
