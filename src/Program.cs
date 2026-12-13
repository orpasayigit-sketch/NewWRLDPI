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
                    // Cikis kodu: 0 = servis kuruldu ve calisiyor, 1 = kurulamadi ya
                    // da baslatilamadi (U5). guncelle.ps1 bunu denetler.
                    try
                    {
                        bool ok;
                        WriteCliLine(ServiceControl.Install(out ok));
                        return ok ? 0 : 1;
                    }
                    catch (Exception ex)
                    {
                        WriteCliLine("Servis kurulamadi: " + ex.Message);
                        return 1;
                    }

                case "--uninstall-service":
                    // Cikis kodu: 0 = kaldirildi (ya da zaten yoktu), 1 = kaldirilamadi.
                    try
                    {
                        bool ok;
                        WriteCliLine(ServiceControl.Uninstall(out ok));
                        return ok ? 0 : 1;
                    }
                    catch (Exception ex)
                    {
                        WriteCliLine("Servis kaldirilamadi: " + ex.Message);
                        return 1;
                    }

                case "--set-dns":
                {
                    // Cikis kodu: 0 = DNS degistirildi, 1 = degistirilmedi (kapi
                    // gecmedi / yedeklenemedi). dns-doh.ps1 bunu denetler.
                    bool changed;
                    string msg;
                    try
                    {
                        msg = DnsHelper.SetDns(args.Length > 1 ? args[1] : "1.1.1.1",
                            args.Length > 2 ? args[2] : "", out changed);
                    }
                    catch (Exception ex)
                    {
                        msg = "DNS değiştirilemedi: " + ex.Message;
                        changed = false;
                    }
                    WriteCliLine(msg);
                    return changed ? 0 : 1;
                }

                case "--reset-dns":
                    try
                    {
                        WriteCliLine(DnsHelper.ResetDns());
                        return 0;
                    }
                    catch (Exception ex)
                    {
                        WriteCliLine("DNS geri alınamadı: " + ex.Message);
                        return 1;
                    }

                case "--tani":
                    return RunDiagCli();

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

                // Onceki calistirmadan bozuk DNS kaldiysa duzelt.
                try { DnsHelper.RecoverIfBroken(null); } catch { }

                var engine = new DpiEngine(cfg.ToEngineOptions());
                engine.Start();

                // Roblox erisimi (deneysel): relay 127.0.0.1:443 + hosts yonlendirme.
                RobloxRelayHost relayHost = null;
                if (cfg.RobloxRelay)
                {
                    relayHost = new RobloxRelayHost(null);
                    relayHost.Start();
                }
                else
                {
                    RobloxRelayHost.RecoverIfBroken(null);
                }

                // DNS karari motor basladiktan sonra (sonda motorun parcalamasindan gecer).
                try { DnsHelper.Apply(cfg, null); } catch { }

                // Arka plan modu: surec kapaninca motoru durdur; yerel DNS stub
                // modundaysa DNS'i yedekten geri yukle (Windows DoH kalici kalir).
                RobloxRelayHost relayRef = relayHost;
                System.Action cleanup = () =>
                {
                    try { if (relayRef != null) relayRef.Stop(); } catch { }
                    try { engine.Stop(); } catch { }
                    try { DnsHelper.Teardown(null); } catch { }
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

        // Ag tanisi: tani-raporu.txt yazar, ozeti mesaj kutusunda gosterir
        // (exe winexe oldugu icin konsol ciktisi gorunmez).
        private static int RunDiagCli()
        {
            string engineState;
            InstanceLock probe = InstanceLock.TryAcquire();
            if (probe == null) engineState = "servis / arka planda çalışıyor (kilit dolu)";
            else { probe.Dispose(); engineState = "kapalı"; }
            try
            {
                string winDivert;
                try { winDivert = DpiEngine.DriverDiagnostics(); } catch (Exception ex) { winDivert = ex.Message; }
                DiagData d = NetDiag.Run(null, engineState, winDivert, StrategyScan.ConflictingTools());
                string path = NetDiag.Save(d);
                var sb = new System.Text.StringBuilder();
                sb.AppendLine("Tanı raporu kaydedildi:");
                sb.AppendLine(path);
                sb.AppendLine();
                foreach (string line in NetDiag.Summarize(d)) sb.AppendLine(line);
                sb.AppendLine();
                sb.AppendLine("Bu dosyayı geliştiriciye iletin.");
                try { MessageBox.Show(sb.ToString(), "NewWRLDPI Tanı", MessageBoxButtons.OK, MessageBoxIcon.Information); }
                catch { Console.WriteLine(sb.ToString()); }
                return 0;
            }
            catch (Exception ex)
            {
                try { MessageBox.Show("Tanı başarısız: " + ex.Message, "NewWRLDPI Tanı", MessageBoxButtons.OK, MessageBoxIcon.Error); }
                catch { Console.WriteLine(ex.Message); }
                return 1;
            }
        }

        // Komut satiri iletisini standart cikisa UTF-8 olarak yazar. Exe penceresiz
        // (winexe) oldugu icin cikis yalnizca yonlendirildiginde (dns-doh.ps1
        // Start-Process -RedirectStandardOutput, ya da "> dosya") gorunur; kod
        // sayfasina bagli kalmamak icin kodlama sabittir.
        private static void WriteCliLine(string msg)
        {
            try
            {
                var w = new System.IO.StreamWriter(Console.OpenStandardOutput(), new System.Text.UTF8Encoding(false));
                w.WriteLine(msg);
                w.Flush();
            }
            catch { }
        }

        private static void PrintHelp()
        {
            string help =
                "NewWRLDPI " + AppVersion.Current + " — DPI engel asma araci\n\n" +
                "Kullanim:\n" +
                "  NewWRLDPI.exe                 Grafik arayuzu acar\n" +
                "  NewWRLDPI.exe --background    Penceresiz calisir (kapatilana kadar)\n" +
                "  NewWRLDPI.exe --service       Windows servisi olarak calisir\n" +
                "  NewWRLDPI.exe --install-service    Servisi Program Files'a kurar ve baslatir (basarisizsa cikis kodu 1)\n" +
                "  NewWRLDPI.exe --uninstall-service  Servisi kaldirir (basarisizsa cikis kodu 1)\n" +
                "  NewWRLDPI.exe --set-dns 1.1.1.1    DNS'i Windows DoH olarak ayarlar (erisilebiliyorsa; degismezse cikis kodu 1)\n" +
                "  NewWRLDPI.exe --reset-dns          DNS'i yedekten / otomatige geri alir\n" +
                "  NewWRLDPI.exe --tani               Ag tanisi yapar, tani-raporu.txt yazar\n\n" +
                "Not: Yonetici haklari gereklidir.";
            try { MessageBox.Show(help, "Yardim", MessageBoxButtons.OK, MessageBoxIcon.Information); }
            catch { Console.WriteLine(help); }
        }
    }
}
