// NewWRLDPI - Windows Servis modu ve servis kurulum yardimcisi
using System;
using System.Diagnostics;
using System.IO;
using System.ServiceProcess;

namespace NewWRLDPI
{
    // Servis olarak calisirken motoru baslatan/durduran barindirici.
    internal sealed class DpiService : ServiceBase
    {
        public const string SERVICE_NAME = "NewWRLDPI";
        private DpiEngine _engine;
        private RobloxRelayHost _relay;
        private InstanceLock _lock;
        private DnsApplyRetry _dnsRetry;

        public DpiService()
        {
            ServiceName = SERVICE_NAME;
            CanStop = true;
            CanShutdown = true;
            AutoLog = true;
        }

        protected override void OnStart(string[] args)
        {
            try
            {
                // Tek ornek kilidi: GUI ya da arka plan sureci motoru zaten
                // calistiriyorsa servis ikinci bir motor baslatmaz.
                _lock = InstanceLock.TryAcquire();
                if (_lock == null)
                    throw new InvalidOperationException(InstanceLock.BUSY_MESSAGE);

                var cfg = AppConfig.Load();

                // Onceki calistirmadan bozuk DNS kaldiysa duzelt.
                try { DnsHelper.RecoverIfBroken(m => TryEventLog(m, EventLogEntryType.Warning)); } catch { }

                var opt = cfg.ToEngineOptions();
                _engine = new DpiEngine(opt);
                _engine.Log += m => TryEventLog(m, EventLogEntryType.Information);
                _engine.Start();

                // Roblox erisimi (deneysel): relay 127.0.0.1:443 + hosts yonlendirme.
                // Kapaliysa onceki calismadan kalan hosts blogunu temizle.
                if (cfg.RobloxRelay)
                {
                    _relay = new RobloxRelayHost(m => TryEventLog(m, EventLogEntryType.Information));
                    _relay.Start();
                }
                else
                {
                    RobloxRelayHost.RecoverIfBroken(m => TryEventLog(m, EventLogEntryType.Information));
                }

                // DNS karari motor basladiktan sonra, SCM'nin 30 s sinirina
                // takilmamak icin ayri is parcaciginda (sondalar surebilir).
                // D13: onyuklemede ag henuz yoksa karar daha sonra yeniden verilir.
                RequestAdditionalTime(20000);
                var retry = new DnsApplyRetry(cfg, m => TryEventLog(m, EventLogEntryType.Information), DnsHelper.Generation);
                _dnsRetry = retry;
                System.Threading.ThreadPool.QueueUserWorkItem(state =>
                {
                    try { retry.Run(); }
                    catch (Exception dex) { TryEventLog("DNS ayarlanamadi: " + dex.Message, EventLogEntryType.Warning); }
                });
            }
            catch (Exception ex)
            {
                TryEventLog("Baslatma hatasi: " + ex.Message, EventLogEntryType.Error);
                try { if (_relay != null) _relay.Stop(); } catch { }
                _relay = null;
                try { if (_engine != null) _engine.Stop(); } catch { }
                _engine = null;
                ReleaseLock();
                throw;
            }
        }

        protected override void OnStop()
        {
            try { if (_relay != null) _relay.Stop(); } catch { }
            _relay = null;
            try { if (_engine != null) _engine.Stop(); } catch { }
            _engine = null;
            // D13: bekleyen DNS yeniden denemesi durdurulur (Teardown kusagi da gecikmis denemeyi engeller).
            try { if (_dnsRetry != null) _dnsRetry.Dispose(); } catch { }
            _dnsRetry = null;
            // Yerel DNS stub modundaysa DNS yedekten geri yuklenir (dinleyen kalmaz).
            try { DnsHelper.Teardown(m => TryEventLog(m, EventLogEntryType.Information)); } catch { }
            ReleaseLock();
        }

        protected override void OnShutdown() { OnStop(); }

        private void ReleaseLock()
        {
            InstanceLock l = _lock;
            _lock = null;
            if (l != null) l.Dispose();
        }

        private static void TryEventLog(string msg, EventLogEntryType type)
        {
            try { EventLog.WriteEntry(SERVICE_NAME, msg, type); } catch { }
        }

        public static void RunAsService()
        {
            ServiceBase.Run(new DpiService());
        }
    }

    // sc.exe uzerinden servis kurar/kaldirir (ek bagimlilik gerektirmez).
    //
    // Guvenlik (U2): Servis SYSTEM yetkisiyle calisir. Exe'nin o an durdugu
    // klasor (orn. Indirilenler) kullanici tarafindan yazilabilir oldugu icin
    // servisi oradan calistirmak yerel yetki yukseltmeye aciktir (exe ya da
    // WinDivert.dll degistirilebilir). Bu yuzden kurulumda gerekli dosyalar
    // yalnizca yoneticilerin yazabildigi %ProgramFiles%\NewWRLDPI klasorune
    // kopyalanir ve servis oradan calistirilir.
    internal static class ServiceControl
    {
        // Servisle birlikte kopyalanan dosyalar (config.ini varsa ayrica).
        private static readonly string[] InstallFiles =
        {
            "NewWRLDPI.exe", "WinDivert.dll", "WinDivert64.sys"
        };

        private static string ExePath
        {
            get { return System.Reflection.Assembly.GetExecutingAssembly().Location; }
        }

        // Servis dosyalarinin kurulacagi korumali klasor.
        public static string InstallDir
        {
            get
            {
                string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                if (string.IsNullOrEmpty(pf))
                    pf = Environment.GetEnvironmentVariable("ProgramFiles");
                if (string.IsNullOrEmpty(pf))
                    throw new InvalidOperationException("Program Files klasoru bulunamadi.");
                return Path.Combine(pf, "NewWRLDPI");
            }
        }

        private static string RunSc(string args)
        {
            int code;
            return RunSc(args, out code);
        }

        // sc.exe'yi calistirir; ciktiyi dondurur, cikis kodunu (Win32 hata kodu,
        // 0 = basarili) code'a yazar. Surec baslatilamaz ya da 15 sn icinde
        // bitmezse code = ScPolicy.SC_NOT_RUN.
        private static string RunSc(string args, out int code)
        {
            code = ScPolicy.SC_NOT_RUN;
            try
            {
                var psi = new ProcessStartInfo("sc.exe", args)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (var p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    string e = p.StandardError.ReadToEnd();
                    if (p.WaitForExit(15000)) code = p.ExitCode;
                    return (o + e).Trim();
                }
            }
            catch (Exception ex)
            {
                return "sc.exe calistirilamadi: " + ex.Message;
            }
        }

        // Servisi kurar ve baslatir. ok = servis kuruldu VE calisiyor (U5:
        // sc ciktisi artik denetleniyor; --install-service bunu cikis koduna
        // cevirir). Dosya kopyalama gibi sc disi hatalar istisna olarak atilir.
        public static string Install(out bool ok)
        {
            ok = false;
            string name = DpiService.SERVICE_NAME;
            string srcDir = AppConfig.AppContextDir();
            string dstDir = InstallDir;

            // Eski servis varsa durdur ve sil; calisan exe kilitli olur ve
            // yerine kopyalanamaz, ayrica "create" var olan servisi guncellemez.
            StopAndDelete(name);

            // Dosyalari korumali klasore kopyala. Basarisiz olursa servisi
            // guvensiz klasorden kurmak yerine kurulumu durdur.
            if (!SameDir(srcDir, dstDir))
            {
                foreach (string f in InstallFiles)
                {
                    string src = SourceOf(srcDir, f);
                    if (!File.Exists(src))
                        throw new FileNotFoundException("Kurulum icin gerekli dosya bulunamadi: " + src);
                }
                Directory.CreateDirectory(dstDir);
                foreach (string f in InstallFiles)
                    CopyWithRetry(SourceOf(srcDir, f), Path.Combine(dstDir, f));

                // Ayarlar (pencerede kaydedilen config.ini) servise tasinir.
                string cfg = Path.Combine(srcDir, "config.ini");
                if (File.Exists(cfg))
                    CopyWithRetry(cfg, Path.Combine(dstDir, "config.ini"));
            }

            string exe = Path.Combine(dstDir, "NewWRLDPI.exe");
            // binPath, --service argumani ile exe'yi isaret eder. Ic tirnaklar kacisli.
            string bin = "\\\"" + exe + "\\\" --service";
            int code;
            string created = RunSc("create " + name + " binPath= \"" + bin + "\" start= auto DisplayName= \"NewWRLDPI DPI Engel Asma\"", out code);
            if (!ScPolicy.CreateOk(code))
                return "Servis kurulamadı.\n" + ScPolicy.Describe("sc create", code, created);

            RunSc("description " + name + " \"Giden TLS/HTTP istek paketlerini bolerek DPI engellemesini asar.\"");

            // Cokme sonrasi otomatik yeniden baslatma. Ayarlanamazsa kurulum
            // yine gecerli; yalnizca uyari eklenir.
            string warn = "";
            string fail = RunSc(ScPolicy.FailureArgs(name), out code);
            if (code != 0)
                warn = "\nUyarı: çökme sonrası yeniden başlatma ayarlanamadı. " + ScPolicy.Describe("sc failure", code, fail);

            string start = RunSc("start " + name, out code);
            string info = "Konum: " + dstDir + "\n" +
                "(Servis ayarlari bu klasordeki config.ini'den okunur; ayar degistirince servisi yeniden kurun.)";
            if (!ScPolicy.StartOk(code))
                return "Servis kuruldu ama başlatılamadı.\n" + info + "\n" +
                    ScPolicy.Describe("sc start", code, start) + warn;

            // sc start, OnStart bitmeden doner; motor baslatilamazsa (orn.
            // WinDivert yuklenemedi, motor zaten calisiyor) servis hemen durur.
            string state = WaitRunning(name, 20);
            if (state != null)
                return "Servis kuruldu ama çalışmıyor (durum: " + state + ").\n" + info + "\n" +
                    "Sebep için Olay Görüntüleyicisi > Windows Günlükleri > Uygulama (kaynak NewWRLDPI) kaydına bakın." + warn;

            ok = true;
            return "Servis kuruldu ve baslatildi.\n" + info + warn;
        }

        // Servisin Running durumuna gecmesini en fazla seconds sn bekler.
        // Calisiyorsa null, degilse son durumun adini dondurur.
        private static string WaitRunning(string name, int seconds)
        {
            try
            {
                using (var sc = new ServiceController(name))
                {
                    try { sc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(seconds)); }
                    catch (System.ServiceProcess.TimeoutException) { }
                    sc.Refresh();
                    if (sc.Status == ServiceControllerStatus.Running) return null;
                    return sc.Status.ToString();
                }
            }
            catch (InvalidOperationException ex) { return "sorgulanamadi: " + ex.Message; }
            catch (System.ComponentModel.Win32Exception ex) { return "sorgulanamadi: " + ex.Message; }
        }

        // Servisi durdurup siler, artiklari temizler. ok = servis silindi
        // (ya da zaten yoktu).
        public static string Uninstall(out bool ok)
        {
            string name = DpiService.SERVICE_NAME;
            int code;
            string del = StopAndDelete(name, out code);
            ok = ScPolicy.DeleteOk(code);
            string msg;
            if (code == ScPolicy.ERROR_SERVICE_DOES_NOT_EXIST)
                msg = "Servis zaten kurulu değil.";
            else if (code == ScPolicy.ERROR_SERVICE_MARKED_FOR_DELETE)
                msg = "Servis durduruldu; Windows onu açık pencereler kapanınca silecek.\n" + ScPolicy.Hint(code);
            else if (ok)
                msg = "Servis durduruldu ve kaldirildi.\n" + del;
            else
                msg = "Servis kaldırılamadı.\n" + ScPolicy.Describe("sc delete", code, del);

            // Servis hala kayitliysa (orn. yetki yok) calisiyor olabilir; relay'in
            // kullandigi hosts/kok CA'ya ve kurulum klasorune dokunma.
            if (!ok) return msg;

            // Roblox erisimi artiklari: hosts yonlendirmesini kaldir, yerel kök CA'yi sil.
            try { HostsFile.RemoveDefault(); } catch { }
            try { msg += "\n" + CertAuthority.UninstallRoot(); } catch { }

            // Kurulum klasorunu temizle (bu exe oradan calismiyorsa).
            string dstDir;
            try { dstDir = InstallDir; }
            catch { return msg; }
            if (Directory.Exists(dstDir) && !SameDir(AppConfig.AppContextDir(), dstDir))
            {
                if (TryDeleteDir(dstDir))
                    msg += "\nKurulum klasoru silindi: " + dstDir;
                else
                    msg += "\nKurulum klasoru silinemedi (surucu hala yuklu olabilir), elle silebilirsiniz: " + dstDir;
            }
            return msg;
        }

        // Exe yeniden adlandirilmis olabilir; calisan exe'nin kendisi kopyalanir.
        private static string SourceOf(string srcDir, string file)
        {
            if (file == "NewWRLDPI.exe") return ExePath;
            return Path.Combine(srcDir, file);
        }

        private static string StopAndDelete(string name)
        {
            int code;
            return StopAndDelete(name, out code);
        }

        // Servisi durdurup (durana kadar en fazla 15 sn bekleyerek) siler.
        // code = "sc delete" cikis kodu.
        private static string StopAndDelete(string name, out int code)
        {
            try
            {
                using (var sc = new ServiceController(name))
                {
                    if (sc.Status != ServiceControllerStatus.Stopped)
                    {
                        if (sc.Status != ServiceControllerStatus.StopPending) sc.Stop();
                        sc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15));
                    }
                }
            }
            catch (InvalidOperationException) { /* servis yok ya da durdurulamadi */ }
            catch (System.ServiceProcess.TimeoutException) { }
            catch (System.ComponentModel.Win32Exception) { }
            return RunSc("delete " + name, out code);
        }

        // Servis sureci durduktan sonra exe/surucu dosyasi kisa bir sure kilitli
        // kalabilir; birkac kez dener. Hedef zaten ayni icerikteyse (orn.
        // WinDivert64.sys surucu yukluyken kilitli) kopyalama gerekmez.
        private static void CopyWithRetry(string src, string dst)
        {
            Exception last = null;
            for (int i = 0; i < 10; i++)
            {
                try
                {
                    File.Copy(src, dst, true);
                    return;
                }
                catch (IOException ex) { last = ex; }
                catch (UnauthorizedAccessException ex) { last = ex; }
                if (FilesEqual(src, dst)) return;
                System.Threading.Thread.Sleep(500);
            }
            throw new IOException("Dosya kopyalanamadi: " + dst + " (" + (last != null ? last.Message : "") + ")");
        }

        private static bool FilesEqual(string a, string b)
        {
            try
            {
                if (!File.Exists(a) || !File.Exists(b)) return false;
                byte[] x = File.ReadAllBytes(a);
                byte[] y = File.ReadAllBytes(b);
                if (x.Length != y.Length) return false;
                for (int i = 0; i < x.Length; i++)
                    if (x[i] != y[i]) return false;
                return true;
            }
            catch { return false; }
        }

        private static bool TryDeleteDir(string dir)
        {
            for (int i = 0; i < 6; i++)
            {
                try
                {
                    Directory.Delete(dir, true);
                    return true;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                System.Threading.Thread.Sleep(500);
            }
            return !Directory.Exists(dir);
        }

        private static bool SameDir(string a, string b)
        {
            try
            {
                string fa = Path.GetFullPath(a).TrimEnd('\\', '/');
                string fb = Path.GetFullPath(b).TrimEnd('\\', '/');
                return string.Equals(fa, fb, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }
    }
}
