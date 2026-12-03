// NewWRLDPI - Giris noktasi
//
// Kullanim modlari:
//   (argumansiz)     -> grafik arayuz (GUI)
//   --background     -> penceresiz, tek sefer calistir (kapatilana kadar surer)
//   --service        -> Windows servisi olarak calis (SCM tarafindan cagrilir)
//   --install-service / --uninstall-service -> servisi kur / kaldir
//   --set-dns <ip> / --reset-dns
//   --help           -> yardim
using System;
using System.Windows.Forms;

namespace NewWRLDPI
{
    internal static class Program
    {
        [STAThread]
        private static int Main(string[] args)
        {
            // WinDivert.dll ve .sys dosyalarinin exe klasorunde aranmasini sagla.
            try { NativeMethods.SetDllDirectory(AppConfig.AppContextDir()); } catch { }

            string mode = args.Length > 0 ? args[0].ToLowerInvariant() : "";

            switch (mode)
            {
                case "--service":
                    DpiService.RunAsService();
                    return 0;

                case "--background":
                    return RunBackground();

                case "--install-service":
                    try
                    {
                        Console.WriteLine(ServiceControl.Install());
                        return 0;
                    }
                    catch (Exception ex)
                    {
                        // Cikis kodu guncelle.ps1 tarafindan denetlenir.
                        Console.WriteLine("Servis kurulamadi: " + ex.Message);
                        return 1;
                    }

                case "--uninstall-service":
                    Console.WriteLine(ServiceControl.Uninstall());
                    return 0;

                case "--set-dns":
                    Console.WriteLine(DnsHelper.SetDns(args.Length > 1 ? args[1] : "1.1.1.1",
                        args.Length > 2 ? args[2] : ""));
                    return 0;

                case "--reset-dns":
                    Console.WriteLine(DnsHelper.ResetDns());
                    return 0;

                case "--help":
                case "-h":
                case "/?":
                    PrintHelp();
                    return 0;

                default:
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    Application.Run(new MainForm());
                    return 0;
            }
        }

        // Arka plan surecinin tek ornek kilidi; surec bitene kadar tutulur
        // (statik alan, cop toplayicinin taniticiyi kapatmasini onler).
        private static InstanceLock _backgroundLock;

        // Penceresiz tek-sefer calisma: motoru baslat, proses sonlandirilana
        // kadar beklet. (Gorev Yoneticisi'nden sonlandirinca durur.)
        private static int RunBackground()
        {
            // Tek ornek kilidi: servis ya da baska bir pencere motoru zaten
            // calistiriyorsa ikinci motoru baslatma (cift bolme olur).
            _backgroundLock = InstanceLock.TryAcquire();
            if (_backgroundLock == null)
            {
                try
                {
                    MessageBox.Show(InstanceLock.BUSY_MESSAGE, "NewWRLDPI",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
                catch { }
                return 2;
            }

            try
            {
                var cfg = AppConfig.Load();

                // DNS/DoH gerekliyse arka plan basinda uygula.
                if (cfg.SetDnsOnStart)
                {
                    try { DnsHelper.SetDns(cfg.DnsPrimary, cfg.DnsSecondary); } catch { }
                }

                var engine = new DpiEngine(cfg.ToEngineOptions());
                engine.Start();

                // Arka plan modu: surec kapaninca motoru durdur VE DNS'i eski haline
                // dondur (DoH kaldir). Yani arka plan = gecici koruma; kalici koruma
                // icin "Servis olarak kur" kullanilmali (servis DNS'i geri almaz).
                bool dnsApplied = cfg.SetDnsOnStart;
                System.Action cleanup = () =>
                {
                    try { engine.Stop(); } catch { }
                    if (dnsApplied) { try { DnsHelper.ResetDns(); } catch { } }
                };
                AppDomain.CurrentDomain.ProcessExit += (s, e) => cleanup();
                Console.CancelKeyPress += (s, e) => cleanup();

                // Suresiz bekle.
                System.Threading.Thread.Sleep(System.Threading.Timeout.Infinite);
                return 0;
            }
            catch (Exception ex)
            {
                try { _backgroundLock.Dispose(); } catch { }
                try
                {
                    MessageBox.Show("Arka plan motoru baslatilamadi:\n" + ex.Message,
                        "NewWRLDPI", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
                return 1;
            }
        }

        private static void PrintHelp()
        {
            string help =
                "NewWRLDPI — DPI engel asma araci\n\n" +
                "Kullanim:\n" +
                "  NewWRLDPI.exe                 Grafik arayuzu acar\n" +
                "  NewWRLDPI.exe --background    Penceresiz calisir (kapatilana kadar)\n" +
                "  NewWRLDPI.exe --service       Windows servisi olarak calisir\n" +
                "  NewWRLDPI.exe --install-service    Servisi Program Files'a kurar ve baslatir\n" +
                "  NewWRLDPI.exe --uninstall-service  Servisi kaldirir\n" +
                "  NewWRLDPI.exe --set-dns 1.1.1.1    DNS sunucusunu ayarlar\n" +
                "  NewWRLDPI.exe --reset-dns          DNS'i otomatige dondurur\n\n" +
                "Not: Yonetici haklari gereklidir.";
            try { MessageBox.Show(help, "Yardim", MessageBoxButtons.OK, MessageBoxIcon.Information); }
            catch { Console.WriteLine(help); }
        }
    }
}
