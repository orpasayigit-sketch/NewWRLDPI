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
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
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

    internal enum TeardownAction
    {
        None,   // bu surec DNS'i degistirmemis
        Keep,   // Windows DoH korumasiz da calisiyor: kalici kalsin (852da41)
        Reset   // yedekten geri al
    }

    // Saf karar mantigi (test edilir).
    internal static class DnsPolicy
    {
        private const string StubNotShipped = "yerel DNS (DoH) bu sürümde henüz yok";

        // Motor durduktan sonra ne yapilacak. DoH sondasi motor ACIKKEN gecmisti
        // (parcalama DoH'un kendi TLS'ini de geciriyor olabilir); motor kapaliyken
        // korumasiz sonda gecmiyorsa DoH'u birakmak DNS'i oldurur -> geri al.
        public static TeardownAction OnTeardown(DnsMode modeApplied, bool unprotectedProbeOk)
        {
            switch (modeApplied)
            {
                case DnsMode.LocalStub: return TeardownAction.Reset;
                case DnsMode.DohWindows: return unprotectedProbeOk ? TeardownAction.Keep : TeardownAction.Reset;
                default: return TeardownAction.None;
            }
        }

        // DNS degistirilmek istendi ama sonda dustu; mevcut ayar bizim (onceki
        // calistirmadan, baska agdan) ve yedek varsa: o DoH artik erisilemez, geri al.
        // Kullanici acikca 'degistirme' dediyse dokunulmaz.
        // D13: sondanin dusmesi "ag henuz yok" da olabilir (onyuklemede servis); geri alma
        // yalnizca agin calistigina dair kanit varsa (networkWorks) yapilir.
        public static bool ShouldRevertToBackup(DnsMode requested, DnsMode decided, bool currentIsOurs, bool backupExists, bool networkWorks)
        {
            return requested != DnsMode.System && decided == DnsMode.System && currentIsOurs && backupExists && networkWorks;
        }

        // D13: acilis kurtarmasi (RecoverIfBroken) yedekten geri almali mi? 127.x'te
        // dinleyen yoksa ayar her durumda olu (kanit gerekmez); 1.1.1.1 gibi bir
        // cozumleyici cozmuyorsa yalnizca ag calisiyorsa (DHCP / eski statik DNS yanit
        // veriyor) "bizim DNS bozuk" denir. Kanit yoksa ag henuz hazir olmayabilir.
        public static bool ShouldRecoverWithBackup(bool loopbackWithoutListener, bool networkWorks)
        {
            return loopbackWithoutListener || networkWorks;
        }

        // D13: DoH istenmis, sonda dusmus ve agin calistigi da dogrulanamamissa (ag
        // henuz yok) DNS karari daha sonra yeniden denenmeli (servis modu).
        public static bool ShouldRetryApply(DnsMode requested, bool win11, bool windowsDohOk, bool networkWorks)
        {
            if (requested != DnsMode.DohWindows && requested != DnsMode.Auto) return false;
            return win11 && !windowsDohOk && !networkWorks;
        }

        // D13: agin calistigini sinamak icin yedekteki (kullanicinin) sunucular: statik
        // IPv4 listesi ve DHCP'nin verdigi sunucular. Bizim sunucularimiz (1.1.1.1 vb.,
        // 127.x) kanit sayilmaz; gecersiz girdiler atlanir; en cok 'max' adres.
        public static List<string> EvidenceServers(DnsBackupFile backup, int max)
        {
            var list = new List<string>();
            if (backup == null || backup.Interfaces == null || max <= 0) return list;
            foreach (var i in backup.Interfaces)
            {
                if (i == null) continue;
                var cand = new List<string>(i.V4Servers());
                cand.AddRange(i.DhcpV4Servers());
                foreach (string raw in cand)
                {
                    string s = raw == null ? "" : raw.Trim();
                    if (!DnsBackup.IsValidServer(s, false)) continue;
                    if (s.StartsWith("127.") || DnsBackup.IsOurs(new[] { s })) continue;
                    if (list.Contains(s)) continue;
                    list.Add(s);
                    if (list.Count >= max) return list;
                }
            }
            return list;
        }

        // Yedek yok (eski surum yazmamisti) ama DNS bizim ve sistem cozmuyor; DHCP'nin
        // verdigi sunucu duz sorguya yanit veriyorsa DHCP'ye donmek guvenlidir.
        public static bool ShouldHealWithoutBackup(bool currentIsOurs, bool systemResolves, bool dhcpServerResolves)
        {
            return currentIsOurs && !systemResolves && dhcpServerResolves;
        }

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
                    // stubDohOk, yerel DNS (Asama C) gelince DohSelector.ProbeAll ile dolacak;
                    // bu surumde hic sinanmaz, o yuzden "erisilemedi" degil "henuz yok" denir.
                    if (!stubDohOk) { reason = StubNotShipped + "; DNS değiştirilmedi."; return DnsMode.System; }
                    return DnsMode.LocalStub;

                default: // Auto
                    if (win11 && windowsDohOk) return DnsMode.DohWindows;
                    if (stubDohOk) return DnsMode.LocalStub;
                    reason = win11
                        ? "Windows DoH çözümleyicisine erişilemedi; " + StubNotShipped + "; bu ağda DNS değiştirilmiyor."
                        : "Windows 10'da Windows DoH yok; " + StubNotShipped + "; DNS değiştirilmiyor.";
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

    // D12: "netsh dns show encryption server=<ip>" ciktisinin sonucu.
    internal enum DohRegState
    {
        Verified,          // sablon kayitli, otomatik yukseltme acik
        AutoUpgradeOff,    // sablon kayitli ama otomatik yukseltme kapali (duz UDP 53 gider)
        NotRegistered,     // ciktida sablon yok (kayit yok / baska sablon)
        Unknown            // sablon var, otomatik yukseltme satiri okunamadi (yerellestirilmis cikti)
    }

    // D12: netsh ciktisini yorumlayan saf yardimcilar (test edilir).
    internal static class NetshDoh
    {
        // Ornek (Ingilizce Windows 11):
        //   Encryption settings for 1.1.1.1
        //   ------------------------------------------
        //   DNS-over-HTTPS template          : https://cloudflare-dns.com/dns-query
        //   Auto-upgrade                     : yes
        //   UDP-fallback                     : no
        // Etiketler Windows diline gore degisebilir; once etikete, bulunamazsa sablon
        // satirindan sonraki ilk "etiket : deger" satirina (netsh sirasi) bakilir.
        public static DohRegState ParseShowEncryption(string output, string template)
        {
            if (string.IsNullOrEmpty(output) || string.IsNullOrEmpty(template)) return DohRegState.NotRegistered;
            string[] lines = output.Replace("\r", "").Split('\n');
            int tplLine = -1;
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].IndexOf(template, StringComparison.OrdinalIgnoreCase) >= 0) { tplLine = i; break; }
            }
            if (tplLine < 0) return DohRegState.NotRegistered;

            // 1) etikete gore (Ingilizce "Auto-upgrade", Turkce olasi "Otomatik yukseltme")
            for (int i = 0; i < lines.Length; i++)
            {
                string label, value;
                if (!SplitLabel(lines[i], out label, out value)) continue;
                if (!IsAutoUpgradeLabel(label)) continue;
                int v = ParseYesNo(value);
                if (v > 0) return DohRegState.Verified;
                if (v == 0) return DohRegState.AutoUpgradeOff;
                return DohRegState.Unknown;
            }
            // 2) konuma gore: sablon satirindan sonraki ilk "etiket : deger" satiri
            for (int i = tplLine + 1; i < lines.Length; i++)
            {
                string label, value;
                if (!SplitLabel(lines[i], out label, out value)) continue;
                int v = ParseYesNo(value);
                if (v > 0) return DohRegState.Verified;
                if (v == 0) return DohRegState.AutoUpgradeOff;
                return DohRegState.Unknown;
            }
            return DohRegState.Unknown;
        }

        // D11: programdan onceki kaydi oku. Ciktida https:// sablonu yoksa kayit yok sayilir
        // (Registered = false). Sablon guvensizse null (bilgi yok; geri almada eskisi gibi silinir).
        // Otomatik yukseltme / UDP geri dusme okunamazsa "no" (Windows 11 hazir girdilerinin
        // degeri) kabul edilir.
        public static DohRegBackup ParseRegistration(string server, string output)
        {
            var r = new DohRegBackup { Server = server, Registered = false };
            if (string.IsNullOrEmpty(output)) return r;
            string[] lines = output.Replace("\r", "").Split('\n');
            int tplLine = -1;
            string tpl = null;
            for (int i = 0; i < lines.Length && tplLine < 0; i++)
            {
                int at = lines[i].IndexOf("https://", StringComparison.OrdinalIgnoreCase);
                if (at < 0) continue;
                int end = at;
                while (end < lines[i].Length && !char.IsWhiteSpace(lines[i][end])) end++;
                tpl = lines[i].Substring(at, end - at);
                tplLine = i;
            }
            if (tplLine < 0) return r;
            if (!DnsBackup.IsSafeDohTemplate(tpl)) return null;
            r.Registered = true;
            r.Template = tpl;
            r.AutoUpgrade = ReadFlag(lines, tplLine, false) > 0;
            r.UdpFallback = ReadFlag(lines, tplLine, true) > 0;
            return r;
        }

        // Once etikete gore; bulunamazsa sablon satirindan sonraki 1. (otomatik yukseltme)
        // ya da 2. (UDP geri dusme) "etiket : deger" satiri. 1 / 0 / -1 (okunamadi).
        private static int ReadFlag(string[] lines, int tplLine, bool udp)
        {
            for (int i = 0; i < lines.Length; i++)
            {
                string label, value;
                if (!SplitLabel(lines[i], out label, out value)) continue;
                bool match = udp ? IsUdpFallbackLabel(label) : IsAutoUpgradeLabel(label);
                if (match) return ParseYesNo(value);
            }
            int want = udp ? 2 : 1, n = 0;
            for (int i = tplLine + 1; i < lines.Length; i++)
            {
                string label, value;
                if (!SplitLabel(lines[i], out label, out value)) continue;
                n++;
                if (n == want) return ParseYesNo(value);
            }
            return -1;
        }

        private static bool IsUdpFallbackLabel(string label)
        {
            string l = label.ToLowerInvariant();
            return l.IndexOf("udp", StringComparison.Ordinal) >= 0;
        }

        private static bool SplitLabel(string line, out string label, out string value)
        {
            label = ""; value = "";
            if (line == null) return false;
            int c = line.IndexOf(':');
            if (c <= 0) return false;
            label = line.Substring(0, c).Trim();
            value = line.Substring(c + 1).Trim();
            return label.Length > 0 && value.Length > 0;
        }

        private static bool IsAutoUpgradeLabel(string label)
        {
            string l = label.ToLowerInvariant().Replace("-", "").Replace(" ", "");
            if (l.IndexOf("autoupgrade", StringComparison.Ordinal) >= 0) return true;
            if (l.IndexOf("otomatik", StringComparison.Ordinal) >= 0 &&
                (l.IndexOf("yükselt", StringComparison.Ordinal) >= 0 || l.IndexOf("yukselt", StringComparison.Ordinal) >= 0))
                return true;
            return false;
        }

        // 1 = acik, 0 = kapali, -1 = taninmadi.
        public static int ParseYesNo(string value)
        {
            if (value == null) return -1;
            string v = value.Trim().ToLowerInvariant();
            switch (v)
            {
                case "yes": case "evet": case "true": case "enabled": case "etkin":
                case "açık": case "acik": case "on": case "1":
                    return 1;
                case "no": case "hayır": case "hayir": case "false": case "disabled":
                case "devre dışı": case "devre disi": case "kapalı": case "kapali": case "off": case "0":
                    return 0;
                default:
                    return -1;
            }
        }

        // Kayit arayuze uygulanabilir mi? Bilinen "kapali"/"kayitsiz" reddedilir; yerellestirilmis
        // ciktida otomatik yukseltme okunamazsa (Unknown) sablon kayitli oldugu icin kabul edilir
        // ve cagiran uyari yazar.
        public static bool Usable(DohRegState st)
        {
            return st == DohRegState.Verified || st == DohRegState.Unknown;
        }
    }

    internal sealed class DnsApplyResult
    {
        public DnsMode Requested;
        public DnsMode ModeApplied = DnsMode.System;
        public string Primary = "1.1.1.1";   // Teardown'daki korumasiz sonda icin
        public bool StubRunning;
        public string Message = "";
        public bool RetrySuggested;          // D13: ag henuz yok gibi; servis daha sonra yeniden dener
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

        // Tum DNS degisiklikleri (Apply / ResetDns / RecoverIfBroken / SetDns) tek
        // sirada: surec ici kilit + surecler arasi adli mutex (GUI, servis ve arka
        // plan sureci ayni makinede ust uste gelebilir). Teardown _generation'i
        // artirir; uzun sondadan donen eski bir Apply artik uygulamaz.
        private static readonly object _sync = new object();
        private static int _generation;
        private const string CrossProcessMutex = @"Global\NewWRLDPI.Dns";
        private const int LockTimeoutMs = 20000;

        // D14: adli nesne acik ACL ile olusturulur (Administrators + SYSTEM tam denetim).
        // Varsayilan DACL'de SYSTEM servisinin olusturdugu mutex'i yonetici GUI tam
        // erisimle acamaz; kilit sessizce devre disi kaliyordu.
        internal static MutexSecurity BuildCrossProcessSecurity()
        {
            var sec = new MutexSecurity();
            sec.AddAccessRule(new MutexAccessRule(
                new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                MutexRights.FullControl, AccessControlType.Allow));
            sec.AddAccessRule(new MutexAccessRule(
                new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                MutexRights.FullControl, AccessControlType.Allow));
            return sec;
        }

        // Nesneyi olusturur ya da var olani acar. Eski surumun (varsayilan DACL ile)
        // olusturdugu nesne icin yalnizca bekleme/birakma haklariyla acmayi dener.
        internal static Mutex OpenOrCreateCrossProcess(string name)
        {
            bool createdNew;
            try
            {
                return new Mutex(false, name, out createdNew, BuildCrossProcessSecurity());
            }
            catch (UnauthorizedAccessException)
            {
                try { return Mutex.OpenExisting(name, MutexRights.Synchronize | MutexRights.Modify); }
                catch (UnauthorizedAccessException)
                {
                    // WaitOne/ReleaseMutex icin SYNCHRONIZE yeterli
                    return Mutex.OpenExisting(name, MutexRights.Synchronize);
                }
            }
        }

        // log: kilit alinamazsa nedeni yazilir (null olabilir). Kilit alinamazsa
        // davranis eskisi gibidir: yalnizca surec ici kilitle devam edilir.
        private static Mutex AcquireCrossProcess(Action<string> log)
        {
            Mutex m = null;
            try
            {
                m = OpenOrCreateCrossProcess(CrossProcessMutex);
                try
                {
                    if (!m.WaitOne(LockTimeoutMs))
                    {
                        m.Dispose();
                        if (log != null)
                            log("Uyarı: süreçler arası DNS kilidi " + (LockTimeoutMs / 1000) +
                                " sn içinde alınamadı (başka bir NewWRLDPI süreci DNS'i değiştiriyor olabilir); yalnızca süreç içi kilitle devam ediliyor.");
                        return null;
                    }
                }
                catch (AbandonedMutexException) { /* onceki sahip oldu; kilit bizde */ }
                return m;
            }
            catch (Exception ex)
            {
                if (m != null) { try { m.Dispose(); } catch { } }
                if (log != null)
                    log("Uyarı: süreçler arası DNS kilidi açılamadı (" + ex.GetType().Name + ": " + ex.Message +
                        "); yalnızca süreç içi kilitle devam ediliyor.");
                return null;   // mutex acilamadi: yalnizca surec ici kilitle devam
            }
        }

        // Donus metni olan girisler (SetDns / ResetDns) icin: kilit uyarisini sonuca ekle.
        private static string WithLockWarning(string warn, string msg)
        {
            if (string.IsNullOrEmpty(warn)) return msg;
            return msg + Environment.NewLine + warn;
        }

        private static void ReleaseCrossProcess(Mutex m)
        {
            if (m == null) return;
            try { m.ReleaseMutex(); } catch { }
            try { m.Dispose(); } catch { }
        }

        // Yedek makine capinda tek yerde durur: GUI (indirilenler), servis
        // (%ProgramFiles%) ve komut satiri ayni dosyayi gorur. Eski surumun exe
        // yanina yazdigi yedek varsa ilk okumada buraya tasinir.
        // U9: klasor korumali (ProtectedStore); yonetici olmayan bir hesabin birakabildigi
        // ya da degistirebildigi yedek dosyasina guvenilmez (geri alma netsh ile uygulanir).
        public static string BackupPath
        {
            get { return Path.Combine(ProtectedStore.DataDir, DnsBackup.FileName); }
        }

        public static string LegacyBackupPath
        {
            get { return Path.Combine(AppConfig.AppContextDir(), DnsBackup.FileName); }
        }

        public static DnsBackupFile LoadBackup()
        {
            return LoadBackup(null);
        }

        // Guvenilmeyen yedek (sahibi yonetici degil / baskasi yazabiliyor) yok sayilip
        // silinir; klasor korunamiyorsa yedek hic okunmaz (null = DHCP'ye geri alma).
        public static DnsBackupFile LoadBackup(Action<string> log)
        {
            string reason;
            if (!ProtectedStore.PrepareDir(ProtectedStore.DataDir, true, out reason))
            {
                if (log != null && File.Exists(BackupPath))
                    log("Güvenlik: DNS yedeği okunmadı; " + ProtectedStore.DataDir + " korunamadı: " + reason);
                return null;
            }
            DnsBackupFile b = null;
            if (!ProtectedStore.DiscardIfUntrusted(BackupPath, "DNS yedeği", log))
                b = DnsBackup.Load(BackupPath);
            if (b != null) return b;
            string legacy = LegacyBackupPath;
            if (string.Equals(legacy, BackupPath, StringComparison.OrdinalIgnoreCase)) return null;
            if (ProtectedStore.DiscardIfUntrusted(legacy, "eski konumdaki DNS yedeği", log)) return null;
            b = DnsBackup.Load(legacy);
            if (b != null)
            {
                try { SaveBackup(b); DnsBackup.Delete(legacy); } catch { }
            }
            return b;
        }

        // Korumali klasore yaz. Onceden birakilmis (yazilabilir) dosyanin uzerine yazmak
        // onun izinlerini korur; bu yuzden guvenilmeyen dosya once silinir, yazilan dosya
        // korunur. Klasor korunamazsa IOException: cagiran DNS'i degistirmez.
        private static void SaveBackup(DnsBackupFile f)
        {
            string reason;
            if (!ProtectedStore.PrepareDir(ProtectedStore.DataDir, true, out reason))
                throw new IOException("korumalı veri klasörü hazırlanamadı: " + reason);
            if (ProtectedStore.DiscardIfUntrusted(BackupPath, "DNS yedeği", null) && File.Exists(BackupPath))
                throw new IOException("güvenilmeyen DNS yedeği silinemedi");
            DnsBackup.Save(f, BackupPath);
            ProtectedStore.Harden(BackupPath, false, true);
        }

        private const int ProbeTimeoutMs = 3000;

        // ----------------------------------------------------------------
        // Uygulama: kapi + yedek + degisiklik
        // ----------------------------------------------------------------

        // Teardown her cagrida artirir. Servisin yeniden deneyicisi (D13) baslangicta
        // okudugu degeri Apply'a verir; servis durduktan sonra gelen deneme uygulanmaz.
        public static int Generation
        {
            get { return Thread.VolatileRead(ref _generation); }
        }

        public static DnsApplyResult Apply(AppConfig cfg, Action<string> log)
        {
            return Apply(cfg, log, Generation);
        }

        // gen: cagiranin gordugu Teardown kusagi; arada Teardown olduysa uygulanmaz.
        public static DnsApplyResult Apply(AppConfig cfg, Action<string> log, int gen)
        {
            if (log == null) log = delegate { };
            var res = new DnsApplyResult { Requested = cfg.DnsMode, Primary = cfg.DnsPrimary };
            if (cfg.DnsMode == DnsMode.System)
            {
                res.Message = "DNS değiştirilmedi (ayar: değiştirme).";
                log(res.Message);
                Current = res;
                return res;
            }

            if (gen != Generation)
            {
                res.Message = "DNS değiştirilmedi: motor durduruldu.";
                log(res.Message);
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

            // D13: DNS degistirilmeyecekse agin gercekten calisip calismadigina bak
            // (DHCP DNS'i ya da yedekteki eski statik sunucu duz sorguya yanit veriyor mu).
            // Kanit yoksa ag henuz hazir olmayabilir: eski ayar geri alinmaz, servis yeniden dener.
            bool netOk = true;
            if (decided == DnsMode.System)
            {
                DnsBackupFile evBackup = null;
                try { evBackup = LoadBackup(); } catch { }
                netOk = NetworkWorks(evBackup);
            }

            Mutex m = AcquireCrossProcess(log);
            try
            {
                lock (_sync)
                {
                    if (gen != _generation)
                    {
                        res.Message = "DNS değiştirilmedi: sonda sürerken motor durduruldu.";
                        log(res.Message);
                        return res;
                    }
                    switch (decided)
                    {
                        case DnsMode.DohWindows:
                            if (!BackupIfNeeded("doh_windows"))
                            {
                                // Yedek yoksa geri alma / kurtarma da yok: degisiklik yapilmaz.
                                res.ModeApplied = DnsMode.System;
                                res.Message = "DNS değiştirilmedi: mevcut DNS ayarı yedeklenemedi (" + BackupPath + ").";
                                break;
                            }
                            bool applied;
                            res.Message = SetDohWindows(cfg.DnsPrimary, cfg.DnsSecondary, out applied);
                            res.ModeApplied = applied ? DnsMode.DohWindows : DnsMode.System;
                            break;
                        case DnsMode.LocalStub:
                            res.ModeApplied = DnsMode.System;
                            res.Message = "DNS değiştirilmedi: yerel DNS bu sürümde henüz yok.";
                            break;
                        default:
                            res.ModeApplied = DnsMode.System;
                            res.Message = "DNS değiştirilmedi: " + why;
                            // Onceki calistirma (baska agda) DoH birakmis olabilir; sonda az once
                            // o cozumleyiciye erisilemedigini gosterdi -> birakmak DNS'i oldurur.
                            bool ours = DnsBackup.IsOurs(DnsBackup.CurrentV4Servers());
                            bool haveBackup = LoadBackup() != null;
                            if (DnsPolicy.ShouldRevertToBackup(cfg.DnsMode, decided, ours, haveBackup, netOk))
                            {
                                try { res.Message += " Önceki çalıştırmadan kalan DoH ayarı bu ağda erişilemez; eski ayara dönüldü: " + ResetDnsLocked(false); }
                                catch (Exception ex) { res.Message += " (eski DNS ayarına dönülemedi: " + ex.Message + ")"; }
                            }
                            else if (!netOk)
                            {
                                res.Message += ours && haveBackup
                                    ? " Ağın çalıştığı doğrulanamadı (ağ henüz hazır olmayabilir); önceki DNS ayarına dokunulmadı."
                                    : " Ağın çalıştığı doğrulanamadı (ağ henüz hazır olmayabilir).";
                            }
                            res.RetrySuggested = DnsPolicy.ShouldRetryApply(cfg.DnsMode, win11, winDohOk, netOk);
                            break;
                    }
                    Current = res;
                }
            }
            finally { ReleaseCrossProcess(m); }
            log(res.Message);
            return res;
        }

        // Bu surecin yaptigi degisikligi geri al. Motor DURDUKTAN sonra cagrilir.
        // Windows DoH: sonda motor acikken gecmisti (parcalama DoH'un TLS'ini de
        // geciriyor olabilir); simdi korumasiz yeniden sinanir. Geciyorsa kalici
        // kalir (852da41: GUI kapaninca Discord yine engellenmesin), gecmiyorsa
        // yedekten geri alinir — yoksa pencere kapaninca DNS olur. Yerel stub
        // modunda her zaman geri alinir (dinleyen kalmaz).
        public static void Teardown(Action<string> log)
        {
            if (log == null) log = delegate { };
            Interlocked.Increment(ref _generation);
            Mutex m = AcquireCrossProcess(log);
            try
            {
                lock (_sync)
                {
                    var cur = Current;
                    Current = null;
                    if (cur == null) return;
                    bool probeOk = false;
                    if (cur.ModeApplied == DnsMode.DohWindows)
                    {
                        string detail;
                        probeOk = ProbeWindowsStyleDoh(cur.Primary ?? "1.1.1.1", out detail);
                        log(probeOk
                            ? "DoH motor kapalıyken de erişilebilir; Windows DoH ayarı kalıyor (geri almak için 'DNS'i geri al')."
                            : "DoH motor kapalıyken erişilemiyor (" + detail + "); DNS ayarı geri alınıyor.");
                    }
                    if (DnsPolicy.OnTeardown(cur.ModeApplied, probeOk) != TeardownAction.Reset) return;
                    try { log("DNS geri alındı: " + ResetDnsLocked(true)); }
                    catch (Exception ex) { log("DNS geri alınamadı: " + ex.Message); }
                }
            }
            finally { ReleaseCrossProcess(m); }
        }

        // Onceki calistirmadan kalan BOZUK ayar varsa duzelt. "Bozuk": DNS bizim
        // sunucularimiza isaret ediyor ve (127.0.0.1'de dinleyen yok YA DA sistem
        // cozumlemesi calismiyor). Kullanicinin kendi elle yazdigi DNS'e dokunulmaz;
        // calisan DoH ayari da korunur. Yedek varsa yedekten; yoksa (eski surum
        // yazmamisti) yalnizca DHCP'nin verdigi DNS duz sorguya yanit veriyorsa DHCP'ye.
        public static bool RecoverIfBroken(Action<string> log)
        {
            if (log == null) log = delegate { };
            Mutex m = AcquireCrossProcess(log);
            try
            {
                lock (_sync)
                {
                    // Her giris noktasinda: guvenilmeyen yedek varsa günlüğe yaz ve sil (U9).
                    try { LoadBackup(log); } catch { }
                    var cur = DnsBackup.CurrentV4Servers();
                    if (!DnsBackup.IsOurs(cur)) return false;

                    bool loopback = false;
                    foreach (string s in cur) if (s.StartsWith("127.")) loopback = true;

                    bool broken;
                    if (loopback)
                        broken = DnsProbe.Port53Holder(IPAddress.Loopback) == null;
                    else
                    {
                        FlushDns();   // onbellekteki example.com yanlis "calisiyor" dedirtmesin
                        broken = !SystemResolves("example.com", 1500);
                    }
                    if (!broken) return false;

                    var backup = LoadBackup();
                    if (backup != null)
                    {
                        // D13: onyuklemede ag henuz yokken cozulmemesi "DNS bozuk" demek degil.
                        bool netOk = !loopback && NetworkWorks(backup);
                        if (!DnsPolicy.ShouldRecoverWithBackup(loopback, netOk))
                        {
                            log("DNS bizim sunucularda ve ad çözülmüyor, ama ağın çalıştığı doğrulanamadı (ağ henüz hazır olmayabilir). Dokunulmadı.");
                            return false;
                        }
                        log("Önceki çalıştırmadan kalan bozuk DNS ayarı geri alındı. " + ResetDnsLocked(false));
                        return true;
                    }
                    bool dhcpResolves = DhcpServerResolves();
                    if (!DnsPolicy.ShouldHealWithoutBackup(true, false, dhcpResolves))
                    {
                        log("DNS bizim sunucularda ve ad çözülmüyor; yedek yok, DHCP DNS'i de yanıt vermiyor (ağ yok olabilir). Dokunulmadı; gerekirse 'DNS'i geri al'.");
                        return false;
                    }
                    log("Eski sürümden kalan (yedeksiz) DNS ayarı DHCP'ye döndürüldü. " + ResetDnsLocked(false));
                    return true;
                }
            }
            catch (Exception ex)
            {
                log("DNS kurtarma denetimi yapılamadı: " + ex.Message);
                return false;
            }
            finally { ReleaseCrossProcess(m); }
        }

        // Bagli bir arayuzun DHCP'den aldigi DNS sunucusu duz UDP 53 sorgusuna yanit veriyor mu?
        private static bool DhcpServerResolves()
        {
            foreach (var ni in GetConnectedInterfaces())
            {
                foreach (string s in DnsBackup.ReadDhcp(ni.Id, false).Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    IPAddress ip;
                    if (!IPAddress.TryParse(s.Trim(), out ip)) continue;
                    try
                    {
                        var pr = DnsProbe.PlainResolve(ip, "example.com", DnsMessage.TypeA, 1500);
                        if (pr.Reachable && pr.Ips.Count > 0) return true;
                    }
                    catch { }
                }
            }
            return false;
        }

        // D13: ag calisiyor mu? DHCP'nin verdigi DNS ya da yedekteki (kullanicinin) eski
        // sunuculardan biri duz sorguya yanit veriyorsa evet. Bizim cozumleyicilerimiz
        // (1.1.1.1 vb.) kanit sayilmaz: sorulan zaten onlarin calisip calismadigi.
        private static bool NetworkWorks(DnsBackupFile backup)
        {
            try { if (DhcpServerResolves()) return true; } catch { }
            foreach (string s in DnsPolicy.EvidenceServers(backup, 4))
            {
                IPAddress ip;
                if (!IPAddress.TryParse(s, out ip)) continue;
                try
                {
                    var pr = DnsProbe.PlainResolve(ip, "example.com", DnsMessage.TypeA, 1500);
                    if (pr.Reachable && pr.Ips.Count > 0) return true;
                }
                catch { }
            }
            return false;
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

        // Mevcut ayari eski yedekle arayuz basina birlestirip yaz (DnsBackup.Merge):
        // bizim sunucularimizi tasiyan arayuz icin eski girdi korunur; ilk anlik
        // goruntude kullanicinin elle yazdigi genel DNS korunur (D9), 127.x kalintisi
        // "orijinal" diye kaydedilmez. false = yazilamadi; cagiran
        // DNS'i DEGISTIRMEZ (yedeksiz degisiklik geri alinamaz).
        public static bool BackupIfNeeded(string appliedMode)
        {
            try
            {
                var existing = LoadBackup();
                var fresh = DnsBackup.Snapshot(appliedMode);
                // D11: DoH kayitlarinin orijinali yalnizca ilk yedekte okunur (sonrasinda
                // gorulen kayit programin kendisinindir; Merge eski yedektekini korur).
                if (existing == null) fresh.DohRegs.AddRange(CaptureDohRegs());
                SaveBackup(DnsBackup.Merge(existing, fresh));
                return true;
            }
            catch { return false; }
        }

        // D11: programin dokunacagi sunucularin mevcut Windows DoH kayitlari. netsh
        // calismazsa / zaman asimina ugrarsa o sunucu listeye girmez (bilgi yok: geri
        // almada eskisi gibi silinir). Windows 10'da bu komut yok; liste bos doner.
        private static List<DohRegBackup> CaptureDohRegs()
        {
            var l = new List<DohRegBackup>();
            try { if (!IsWindows11()) return l; }
            catch { return l; }
            foreach (string s in DnsBackup.DohServers)
            {
                try
                {
                    int code;
                    string o = RunNetsh("dns show encryption server=" + s, out code);
                    if (code == -1) continue;
                    DohRegBackup r = NetshDoh.ParseRegistration(s, o);
                    if (r != null) l.Add(r);
                }
                catch { }
            }
            return l;
        }

        // D11: DoH kayitlarini programdan onceki hâline dondur (DnsBackup.DohRestorePlan):
        // onceden kayitli olan sunucu eski sablon / ayarlariyla geri yazilir, olmayanin
        // (ya da bilgi bulunmayanin) kaydi silinir. Donus: geri yazilan kayit sayisi.
        private static int RestoreDohRegs(DnsBackupFile backup)
        {
            int kept = 0;
            foreach (var st in DnsBackup.DohRestorePlan(backup))
            {
                if (st.Restore == null)
                {
                    RunNetsh("dns delete encryption server=" + st.Server);
                    continue;
                }
                string opts = " dohtemplate=" + st.Restore.Template
                    + " autoupgrade=" + (st.Restore.AutoUpgrade ? "yes" : "no")
                    + " udpfallback=" + (st.Restore.UdpFallback ? "yes" : "no");
                int code;
                RunNetsh("dns set encryption server=" + st.Server + opts, out code);
                if (code != 0) RunNetsh("dns add encryption server=" + st.Server + opts, out code);
                if (code == 0) kept++;
            }
            return kept;
        }

        // ----------------------------------------------------------------
        // netsh islemleri
        // ----------------------------------------------------------------

        private static string RunNetsh(string args)
        {
            int code;
            return RunNetsh(args, out code);
        }

        // D12: cikis kodu da doner (0 = basarili; zaman asimi / okunamazsa -1).
        private static string RunNetsh(string args, out int exitCode)
        {
            exitCode = -1;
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
                if (pr.WaitForExit(10000))
                {
                    try { exitCode = pr.ExitCode; } catch { exitCode = -1; }
                }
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
            bool changed;
            return SetDns(primary, secondary, out changed);
        }

        // changed: DNS gercekten degistirildi mi (--set-dns cikis kodu ve
        // dns-doh.ps1 sarmalayicisi icin).
        public static string SetDns(string primary, string secondary, out bool changed)
        {
            changed = false;
            if (DohTemplate(primary) == null)
                return "DNS değiştirilmedi: " + primary + " için DoH şablonu yok (1.1.1.1, 8.8.8.8 ya da 9.9.9.9 kullanın).";
            if (!IsWindows11())
                return "DNS değiştirilmedi: Windows DoH yalnızca Windows 11'de var.";
            string detail;
            if (!ProbeWindowsStyleDoh(primary, out detail))
                return "DNS değiştirilmedi: " + primary + " DoH erişilemiyor (" + detail + "). Bu ağ dış DNS'i kesiyor olabilir.";
            string warn = null;
            Mutex m = AcquireCrossProcess(delegate(string w) { warn = w; });
            try
            {
                lock (_sync)
                {
                    if (!BackupIfNeeded("doh_windows"))
                        return WithLockWarning(warn, "DNS değiştirilmedi: mevcut DNS ayarı yedeklenemedi (" + BackupPath + ").");
                    return WithLockWarning(warn, SetDohWindows(primary, secondary, out changed));
                }
            }
            finally { ReleaseCrossProcess(m); }
        }

        // Windows 11 yerlesik DoH: sablonlari kaydet (autoupgrade=yes, udpfallback=no),
        // arayuzlerin DNS'ini statik yap. validate=no: netsh ulasilamayan sunucuda takilmasin.
        // D12: kayit "netsh dns show encryption" ile dogrulanmadan arayuze dokunulmaz (yoksa
        // arayuz duz UDP 53 ile 1.1.1.1'e gider ama kullanici "sifreli" gorur). applied = en az
        // bir arayuzun DNS'i gercekten degisti.
        private static string SetDohWindows(string primary, string secondary, out bool applied)
        {
            applied = false;
            if (string.IsNullOrEmpty(secondary))
                secondary = primary == "1.1.1.1" ? "8.8.8.8" : "1.1.1.1";

            string detail;
            if (!RegisterDoh(primary, DohTemplate(primary), out detail))
                return "DNS değiştirilmedi: Windows DoH kaydı yapılamadı (" + primary + ": " + detail + ").";
            var warn = new List<string>();
            if (detail.Length > 0) warn.Add(primary + ": " + detail);

            // Ikincil dogrulanamazsa arayuze yazilmaz (sifresiz yedek sunucu = sizinti).
            bool useSecondary = false;
            if (secondary != primary)
            {
                useSecondary = RegisterDoh(secondary, DohTemplate(secondary), out detail);
                if (!useSecondary) warn.Add("ikincil " + secondary + " kullanılmadı (" + detail + ")");
                else if (detail.Length > 0) warn.Add(secondary + ": " + detail);
            }

            var ifs = GetConnectedInterfaces();
            if (ifs.Count == 0)
                return "DNS değiştirilmedi: bağlı ağ arayüzü bulunamadı.";
            int okIfs = 0;
            var okList = new List<NetworkInterface>();
            foreach (var ni in ifs)
            {
                int code;
                string o = RunNetsh("interface ip set dns name=\"" + ni.Name + "\" static " + primary + " primary validate=no", out code);
                if (code != 0) { warn.Add(ni.Name + ": DNS ayarlanamadı (" + Short(o, code) + ")"); continue; }
                okIfs++;
                okList.Add(ni);
                if (useSecondary)
                {
                    o = RunNetsh("interface ip add dns name=\"" + ni.Name + "\" " + secondary + " index=2 validate=no", out code);
                    if (code != 0) warn.Add(ni.Name + ": ikincil DNS eklenemedi (" + Short(o, code) + ")");
                }
            }
            if (okIfs == 0)
            {
                // Hicbir arayuz degismedi: kayitli sablonlar zararsiz, DNS eski hâlinde.
                return "DNS değiştirilmedi: hiçbir arayüze DNS yazılamadı. " + string.Join("; ", warn.ToArray());
            }
            applied = true;

            // IPv6 DNS'i de sifreli Cloudflare'e ayarla (v6 sizintisini onle). Kayit
            // dogrulanamazsa v6 DNS'e dokunulmaz (eski hâlinde kalir; duz UDP ile Cloudflare'a gitmez).
            const string v6 = "2606:4700:4700::1111";
            if (RegisterDoh(v6, "https://cloudflare-dns.com/dns-query", out detail))
            {
                foreach (var ni in okList)
                {
                    int code;
                    string o = RunNetsh("interface ipv6 set dns name=\"" + ni.Name + "\" static " + v6 + " primary validate=no", out code);
                    if (code != 0) warn.Add(ni.Name + ": IPv6 DNS ayarlanamadı (" + Short(o, code) + ")");
                }
            }
            else warn.Add("IPv6 DNS değiştirilmedi (" + detail + ")");

            FlushDns();
            string msg = "DNS şifreli (Windows DoH) olarak ayarlandı ve kayıt doğrulandı: " + primary
                + (useSecondary ? ", " + secondary : "") + " (" + okIfs + "/" + ifs.Count + " arayüz).";
            if (warn.Count > 0) msg += " Uyarı: " + string.Join("; ", warn.ToArray());
            return msg;
        }

        private static string Short(string output, int code)
        {
            string o = (output ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
            if (o.Length > 120) o = o.Substring(0, 120) + "…";
            return "netsh kod " + code + (o.Length > 0 ? ": " + o : "");
        }

        // Yerel stub modu: tum arayuzler 127.0.0.1 / ::1 (yurt agi bunu engelleyemez).
        public static void SetLocalStubDns(string v4, bool v6Loopback)
        {
            if (!BackupIfNeeded("local_stub"))
                throw new IOException("mevcut DNS ayarı yedeklenemedi (" + BackupPath + "); DNS değiştirilmedi.");
            // D11: yalnizca programin ekledigi kayitlar kalkar; Windows'un / kullanicinin kayitlari kalir.
            RestoreDohRegs(LoadBackup());
            foreach (var ni in GetConnectedInterfaces())
            {
                RunNetsh("interface ip set dns name=\"" + ni.Name + "\" static " + v4 + " primary validate=no");
                if (v6Loopback)
                    RunNetsh("interface ipv6 set dns name=\"" + ni.Name + "\" static ::1 primary validate=no");
            }
            FlushDns();
        }

        // D12: sablonu kaydet ve dogrula. "add" basarisizsa (Windows 11'de 1.1.1.1 vb. zaten
        // autoupgrade=no ile kayitli gelir) ya da dogrulama otomatik yukseltmeyi kapali
        // gosterirse "set" ile guncellenir. true = arayuze yazilabilir; detail bos degilse uyari.
        private static bool RegisterDoh(string ip, string tpl, out string detail)
        {
            detail = "";
            if (tpl == null) { detail = "DoH şablonu yok"; return false; }
            string opts = " dohtemplate=" + tpl + " autoupgrade=yes udpfallback=no";
            int code;
            RunNetsh("dns add encryption server=" + ip + opts, out code);
            bool setTried = false;
            if (code != 0)
            {
                RunNetsh("dns set encryption server=" + ip + opts, out code);
                setTried = true;
            }
            string shown = RunNetsh("dns show encryption server=" + ip);
            DohRegState st = NetshDoh.ParseShowEncryption(shown, tpl);
            if (!NetshDoh.Usable(st) && !setTried)
            {
                RunNetsh("dns set encryption server=" + ip + opts, out code);
                shown = RunNetsh("dns show encryption server=" + ip);
                st = NetshDoh.ParseShowEncryption(shown, tpl);
            }
            switch (st)
            {
                case DohRegState.Verified:
                    return true;
                case DohRegState.Unknown:
                    detail = "şablon kayıtlı, otomatik yükseltme netsh çıktısından okunamadı";
                    return true;
                case DohRegState.AutoUpgradeOff:
                    detail = "otomatik yükseltme kapalı kaldı";
                    return false;
                default:
                    detail = "şablon kaydı görünmüyor (" + Short(shown, code) + ")";
                    return false;
            }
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
            string warn = null;
            Mutex m = AcquireCrossProcess(delegate(string w) { warn = w; });
            try { lock (_sync) return WithLockWarning(warn, ResetDnsLocked(true)); }
            finally { ReleaseCrossProcess(m); }
        }

        // Kilit altinda cagrilir. Plan saf (DnsBackup.RestorePlan): yedekteki her
        // arayuz, kapali olsa da, geri yuklenir; yedekte olmayana dokunulmaz; bizim
        // sunucularimizdan olusan statik liste yalnizca yedekte kullanicinin diye
        // isaretliyse geri yazilir (D9), aksi halde DHCP.
        // honorUserOurs: elle geri alma ("DNS'i geri al", --reset-dns, dns-doh.ps1 -Reset) ve
        // Teardown true verir. Otomatik yollar (RecoverIfBroken, Apply'daki ShouldRevertToBackup
        // dali) false verir: o sunucularin bu agda calismadigini az once gordu; isaretli liste
        // (orn. v1.2 oncesinden kalan statik 1.1.1.1) geri yazilirsa internet kesik kalir (D7).
        private static string ResetDnsLocked(bool honorUserOurs)
        {
            var backup = LoadBackup();
            var up = new List<KeyValuePair<string, string>>();
            foreach (var ni in GetConnectedInterfaces()) up.Add(new KeyValuePair<string, string>(ni.Name, ni.Id));
            var plan = DnsBackup.RestorePlan(backup, up, honorUserOurs);
            int restoredStatic = 0;
            foreach (var st in plan)
            {
                if (st.V4 != null)
                {
                    RunNetsh("interface ip set dns name=\"" + st.Name + "\" static " + st.V4[0] + " primary validate=no");
                    for (int i = 1; i < st.V4.Length; i++)
                        RunNetsh("interface ip add dns name=\"" + st.Name + "\" " + st.V4[i] + " index=" + (i + 1) + " validate=no");
                    restoredStatic++;
                }
                else
                    RunNetsh("interface ip set dns name=\"" + st.Name + "\" dhcp");

                if (st.V6 != null)
                {
                    RunNetsh("interface ipv6 set dns name=\"" + st.Name + "\" static " + st.V6[0] + " primary validate=no");
                    for (int i = 1; i < st.V6.Length; i++)
                        RunNetsh("interface ipv6 add dns name=\"" + st.Name + "\" " + st.V6[i] + " index=" + (i + 1) + " validate=no");
                }
                else
                    RunNetsh("interface ipv6 set dns name=\"" + st.Name + "\" dhcp");
            }
            // D11: Windows'un / kullanicinin onceden var olan DoH kayitlari geri yazilir,
            // yalnizca programin ekledikleri silinir (yedek yoksa ya da D11 oncesiyse hepsi silinir).
            int dohKept = RestoreDohRegs(backup);
            FlushDns();
            DnsBackup.Delete(BackupPath);
            DnsBackup.Delete(LegacyBackupPath);
            Current = null;
            string dohMsg = dohKept > 0
                ? "DoH kayıtları önceki hâline döndürüldü (" + dohKept + " önceden var olan kayıt korundu)."
                : "DoH kayıtları kaldırıldı.";
            return backup == null
                ? "DNS otomatiğe (DHCP) döndürüldü ve " + dohMsg
                : "DNS yedekten geri yüklendi (" + plan.Count + " arayüz, " + restoredStatic + " statik, diğerleri DHCP); " + dohMsg;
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
