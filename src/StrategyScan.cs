// NewWRLDPI - Otomatik strateji taramasi
//
// Hangi yontemin ise yaradigi saglayiciya, hatta ve hatta sunucunun uzakligina
// gore degisir. Bu tarama aday stratejileri SIRAYLA dener: her biri icin motoru
// o ayarla baslatir, Discord ve Roblox'a gercek bir TLS el sikismasi yapar,
// motoru durdurur ve sonucu yazar. Ilk aday "motor kapali"dir: o da geciyorsa
// hatta SNI engeli yoktur ve tarama anlamsizdir.
using System;
using System.Collections.Generic;
using System.Threading;

namespace NewWRLDPI
{
    internal sealed class ScanCandidate
    {
        public string Name;
        public bool EngineOn = true;
        public SplitMode Mode = SplitMode.Both;
        public int[] Fixed = new int[] { 1 };
        public bool Reverse = false;
        public FakeMethod Methods = FakeMethod.None;   // None = sahte paket yok
        public int Ttl = 5;

        public EngineOptions ToOptions()
        {
            var o = new EngineOptions { ProfileName = "Tarama" };
            o.Mode = Mode;
            o.FixedSplitPositions = new List<int>(Fixed);
            o.ReverseFrag = Reverse;
            o.FakeDesync = Methods != FakeMethod.None;
            o.FakeMethods = Methods;
            o.FakeTtl = Ttl;
            o.OnlyHandshake = true;
            o.BlockQuic = false;   // test yalnizca TCP kullanir; UDP'ye dokunma
            return o;
        }
    }

    internal sealed class ScanResult
    {
        public ScanCandidate Candidate;
        public ConnResult[] Results;
        public bool AllOk;
        public string Line;   // rapor satiri
    }

    internal static class StrategyScan
    {
        // Biri Cloudflare arkasinda (yakin sunucu), digeri kendi aginda (uzak sunucu).
        public static readonly string[] Hosts = { "discord.com", "www.roblox.com" };
        private static readonly string[] HostLabels = { "discord", "roblox" };

        private const int TimeoutMs = 5000;

        // Sira onemlidir: en az mudahaleli yontem once; ilk gecen aday onerilir.
        public static List<ScanCandidate> Candidates()
        {
            var list = new List<ScanCandidate>();
            list.Add(new ScanCandidate { Name = "Motor kapali (yalniz DNS/DoH)", EngineOn = false });

            // --- yalnizca bolme ---
            list.Add(new ScanCandidate { Name = "Bolme: SNI" });
            list.Add(new ScanCandidate { Name = "Bolme: SNI, ters sira", Reverse = true });
            list.Add(new ScanCandidate { Name = "Bolme: 2. bayt, ters sira", Mode = SplitMode.FixedPositions, Fixed = new int[] { 2 }, Reverse = true });
            list.Add(new ScanCandidate { Name = "Bolme: 1 + SNI ortasi", Mode = SplitMode.SniMid });
            list.Add(new ScanCandidate { Name = "Bolme: 1 + SNI ortasi, ters sira", Mode = SplitMode.SniMid, Reverse = true });

            // --- TTL'den bagimsiz sahte paketler ---
            list.Add(new ScanCandidate { Name = "Sahte SEQ + bolme SNI", Methods = FakeMethod.BadSeq });
            list.Add(new ScanCandidate { Name = "Sahte saglama + bolme SNI", Methods = FakeMethod.BadChecksum });
            list.Add(new ScanCandidate { Name = "Sahte SEQ+saglama + bolme 2, ters (GoodbyeDPI -9)", Methods = FakeMethod.BadSeq | FakeMethod.BadChecksum, Mode = SplitMode.FixedPositions, Fixed = new int[] { 2 }, Reverse = true });
            list.Add(new ScanCandidate { Name = "Sahte MD5 + bolme SNI", Methods = FakeMethod.Md5Sig });
            list.Add(new ScanCandidate { Name = "Sahte MD5 + 1 + SNI ortasi, ters", Methods = FakeMethod.Md5Sig, Mode = SplitMode.SniMid, Reverse = true });
            list.Add(new ScanCandidate { Name = "Sahte ACK'siz + bolme SNI", Methods = FakeMethod.NoAck });
            list.Add(new ScanCandidate { Name = "Sahte SEQ+saglama+MD5 + 1 + SNI ortasi, ters", Methods = FakeMethod.BadSeq | FakeMethod.BadChecksum | FakeMethod.Md5Sig, Mode = SplitMode.SniMid, Reverse = true });

            // --- dusuk TTL (mesafeye bagli; her deger ayri denenir) ---
            foreach (int ttl in new int[] { 2, 3, 4, 5, 6, 8, 10 })
                list.Add(new ScanCandidate { Name = "Sahte TTL=" + ttl + " + bolme SNI", Methods = FakeMethod.Ttl, Ttl = ttl });

            return list;
        }

        // Sonuclari bozabilecek, ayni anda calisan diger DPI araclari (surec adlari).
        private static readonly string[] OtherTools = { "goodbyedpi", "winws", "winws2", "ciadpi", "byedpi" };

        // Calisan diger DPI araclarinin adlarini dondurur; yoksa bos dize.
        public static string ConflictingTools()
        {
            var found = new List<string>();
            foreach (string name in OtherTools)
            {
                try
                {
                    System.Diagnostics.Process[] ps = System.Diagnostics.Process.GetProcessesByName(name);
                    if (ps.Length > 0) found.Add(name + ".exe");
                    foreach (var p in ps) p.Dispose();
                }
                catch { }
            }
            return string.Join(", ", found.ToArray());
        }

        // Adaylari sirayla dener. 'log' her satir icin cagrilir (is parcacigindan).
        //
        // WinDivert yalnizca BIR kez acilir; adaylar arasinda motor kapatilmaz,
        // stratejisi degistirilir (DpiEngine.SetOptions). Surucuyu art arda acip
        // kapatmak bazi makinelerde Windows Filtreleme Platformu hatasina yol aciyor.
        //
        // Motor acilamazsa (yonetici degil, surucu sorunu) o ana kadarki sonuclar
        // doner ve 'error' doldurulur.
        public static List<ScanResult> Run(Action<string> log, Func<bool> cancelled, out string error)
        {
            error = null;
            var results = new List<ScanResult>();
            List<ScanCandidate> cands = Candidates();
            DpiEngine engine = null;

            try
            {
                for (int i = 0; i < cands.Count; i++)
                {
                    if (cancelled()) break;
                    ScanCandidate c = cands[i];
                    var r = new ScanResult { Candidate = c, Results = new ConnResult[Hosts.Length], AllOk = true };

                    if (c.EngineOn)
                    {
                        if (engine == null)
                        {
                            engine = new DpiEngine(c.ToOptions());
                            engine.Log += m =>
                            {
                                // Yalnizca acilis sorunlarini goster; gerisi tabloyu kirletir.
                                if (m.StartsWith("WinDivert") || m.StartsWith("Onceki")) log("    " + m);
                            };
                            try { engine.Start(); }
                            catch (Exception ex)
                            {
                                engine = null;
                                error = ex.Message;
                                break;
                            }
                        }
                        else
                        {
                            engine.SetOptions(c.ToOptions());
                        }
                        Thread.Sleep(250);   // onceki adayin paketleri bosalsin
                    }

                    for (int h = 0; h < Hosts.Length; h++)
                    {
                        string detail;
                        // Her adayda farkli sunucu IP'si (bkz. ConnTest.TestHostEx).
                        r.Results[h] = ConnTest.TestHostEx(Hosts[h], TimeoutMs, i, out detail);
                        if (r.Results[h] != ConnResult.Ok) r.AllOk = false;
                    }

                    var sb = new System.Text.StringBuilder();
                    sb.Append("[" + (i + 1).ToString("00") + "/" + cands.Count.ToString("00") + "] ");
                    sb.Append(r.AllOk ? "GECTI  " : "KALDI  ");
                    for (int h = 0; h < Hosts.Length; h++)
                        sb.Append((HostLabels[h] + ":" + ConnTest.Short(r.Results[h])).PadRight(21));
                    sb.Append("| " + c.Name);
                    r.Line = sb.ToString();
                    log(r.Line);
                    results.Add(r);

                    // Motor olmadan da geciyorsa hatta SNI engeli yok; gerisi bilgi vermez.
                    if (!c.EngineOn && r.AllOk) break;
                }
            }
            finally
            {
                if (engine != null)
                {
                    try { engine.Stop(); } catch { }
                }
            }
            return results;
        }

        // Onerilecek aday: motoru kullanan ve tum adresleri gecen ilk aday.
        public static ScanCandidate Best(List<ScanResult> results)
        {
            foreach (ScanResult r in results)
                if (r.Candidate.EngineOn && r.AllOk) return r.Candidate;
            return null;
        }
    }
}
