// NewWRLDDPI - Windows Servis modu ve servis kurulum yardimcisi
using System;
using System.Diagnostics;
using System.ServiceProcess;

namespace NewWRLDDPI
{
    // Servis olarak calisirken motoru baslatan/durduran barindirici.
    internal sealed class DpiService : ServiceBase
    {
        public const string SERVICE_NAME = "NewWRLDDPI";
        private DpiEngine _engine;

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
                var cfg = AppConfig.Load();

                // DNS/DoH gerekliyse (Turkiye'de sart) servis basinda uygula.
                if (cfg.SetDnsOnStart)
                {
                    try { TryEventLog(DnsHelper.SetDns(cfg.DnsPrimary, cfg.DnsSecondary), EventLogEntryType.Information); }
                    catch (Exception dex) { TryEventLog("DNS/DoH ayarlanamadi: " + dex.Message, EventLogEntryType.Warning); }
                }

                var opt = cfg.ToEngineOptions();
                _engine = new DpiEngine(opt);
                _engine.Log += m => TryEventLog(m, EventLogEntryType.Information);
                _engine.Start();
            }
            catch (Exception ex)
            {
                TryEventLog("Baslatma hatasi: " + ex.Message, EventLogEntryType.Error);
                throw;
            }
        }

        protected override void OnStop()
        {
            try { if (_engine != null) _engine.Stop(); } catch { }
            _engine = null;
        }

        protected override void OnShutdown() { OnStop(); }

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
    internal static class ServiceControl
    {
        private static string ExePath
        {
            get { return System.Reflection.Assembly.GetExecutingAssembly().Location; }
        }

        private static string RunSc(string args)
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
                p.WaitForExit(15000);
                return (o + e).Trim();
            }
        }

        public static string Install()
        {
            // binPath, --service argumani ile exe'yi isaret eder. Ic tirnaklar kacisli.
            string bin = "\\\"" + ExePath + "\\\" --service";
            string name = DpiService.SERVICE_NAME;
            RunSc("create " + name + " binPath= \"" + bin + "\" start= auto DisplayName= \"NewWRLDDPI DPI Engel Asma\"");
            RunSc("description " + name + " \"Giden TLS/HTTP istek paketlerini bolerek DPI engellemesini asar.\"");
            string start = RunSc("start " + name);
            return "Servis kuruldu ve baslatildi.\n" + start;
        }

        public static string Uninstall()
        {
            string name = DpiService.SERVICE_NAME;
            RunSc("stop " + name);
            string del = RunSc("delete " + name);
            return "Servis durduruldu ve kaldirildi.\n" + del;
        }
    }
}
