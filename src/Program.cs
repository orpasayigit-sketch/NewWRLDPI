// NewWRLDDPI - Giris noktasi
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

namespace NewWRLDDPI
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
                    Console.WriteLine(ServiceControl.Install());
                    return 0;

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

        // Penceresiz tek-sefer calisma: motoru baslat, proses sonlandirilana
        // kadar beklet. (Gorev Yoneticisi'nden sonlandirinca durur.)
        private static int RunBackground()
        {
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

                // Ctrl+C / kapatma durumunda temiz durdur.
                AppDomain.CurrentDomain.ProcessExit += (s, e) => { try { engine.Stop(); } catch { } };
                Console.CancelKeyPress += (s, e) => { try { engine.Stop(); } catch { } };

                // Suresiz bekle.
                System.Threading.Thread.Sleep(System.Threading.Timeout.Infinite);
                return 0;
            }
            catch (Exception ex)
            {
                try
                {
                    MessageBox.Show("Arka plan motoru baslatilamadi:\n" + ex.Message,
                        "NewWRLDDPI", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                catch { }
                return 1;
            }
        }

        private static void PrintHelp()
        {
            string help =
                "NewWRLDDPI — DPI engel asma araci\n\n" +
                "Kullanim:\n" +
                "  NewWRLDDPI.exe                 Grafik arayuzu acar\n" +
                "  NewWRLDDPI.exe --background    Penceresiz calisir (kapatilana kadar)\n" +
                "  NewWRLDDPI.exe --service       Windows servisi olarak calisir\n" +
                "  NewWRLDDPI.exe --install-service    Servisi kurar ve baslatir\n" +
                "  NewWRLDDPI.exe --uninstall-service  Servisi kaldirir\n" +
                "  NewWRLDDPI.exe --set-dns 1.1.1.1    DNS sunucusunu ayarlar\n" +
                "  NewWRLDDPI.exe --reset-dns          DNS'i otomatige dondurur\n\n" +
                "Not: Yonetici haklari gereklidir.";
            try { MessageBox.Show(help, "Yardim", MessageBoxButtons.OK, MessageBoxIcon.Information); }
            catch { Console.WriteLine(help); }
        }
    }
}
