// NewWRLDPI - Grafik arayuz (WinForms)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace NewWRLDPI
{
    internal sealed class MainForm : Form
    {
        private readonly AppConfig _cfg;
        private DpiEngine _engine;
        private InstanceLock _lock;

        private ComboBox _profile;
        private TextBox _split;
        private CheckBox _onlyHandshake;
        private CheckBox _blockQuic;
        private CheckBox _fakeDesync;
        private TextBox _fakeTtl;
        private ComboBox _fakeMethod;
        private ComboBox _splitMode;
        private CheckBox _reverseFrag;
        private ComboBox _dnsMode;
        private ComboBox _dns;
        private CheckBox _robloxRelay;
        private RobloxRelayHost _relay;

        // "DNS" listesi (ad <-> deger ayni sirada).
        private static readonly string[] DnsModeNames =
        {
            "Otomatik",
            "Değiştirme",
            "Windows DoH",
            "Yerel DNS (DoH)"
        };
        private static readonly DnsMode[] DnsModeValues =
        {
            DnsMode.Auto,
            DnsMode.System,
            DnsMode.DohWindows,
            DnsMode.LocalStub
        };
        private Button _btnStart, _btnStop, _btnServiceInstall, _btnServiceRemove, _btnBackground, _btnDnsReset, _btnTest, _btnScan, _btnDiag;

        // Otomatik tarama durumu.
        private bool _scanning;
        private volatile bool _scanCancel;
        // Tani surerken true (yalnizca arayuz is parcaciginda okunur/yazilir).
        private bool _diagRunning;
        // U15: DNS geri alma / servis kur-kaldir is parcaciginda surerken true
        // (yalnizca arayuz is parcaciginda okunur/yazilir).
        private bool _busyOp;
        private bool _pinStrategy;   // tarama sonucu uygulandi: yontem acikca config.ini'ye yazilsin (U16)

        // "Sahte paket yöntemi" listesindeki secenekler (ad <-> deger ayni sirada).
        // Listede olmayan bir bilesim (config.ini / tarama sonucu) "Özel: ..." olarak eklenir.
        private readonly List<string> _methodNames = new List<string>
        {
            "Düşük TTL",
            "Hatalı SEQ + sağlama (TTL'siz)",
            "Yalnız hatalı SEQ",
            "Yalnız hatalı sağlama",
            "MD5 imzalı",
            "ACK'siz",
            "TTL + SEQ + sağlama"
        };
        private readonly List<FakeMethod> _methodValues = new List<FakeMethod>
        {
            FakeMethod.Ttl,
            FakeMethod.BadSeq | FakeMethod.BadChecksum,
            FakeMethod.BadSeq,
            FakeMethod.BadChecksum,
            FakeMethod.Md5Sig,
            FakeMethod.NoAck,
            FakeMethod.Ttl | FakeMethod.BadSeq | FakeMethod.BadChecksum
        };

        // "Bölme yeri" listesi (ad <-> deger ayni sirada).
        private static readonly string[] SplitModeNames =
        {
            "Önce SNI, yoksa sabit pozisyon",
            "Yalnız SNI üzerinden",
            "Yalnız sabit pozisyon",
            "1. bayt + SNI ortası"
        };
        private static readonly SplitMode[] SplitModeValues =
        {
            SplitMode.Both,
            SplitMode.SniBased,
            SplitMode.FixedPositions,
            SplitMode.SniMid
        };
        private Label _status;
        private TextBox _log;

        public MainForm()
        {
            _cfg = AppConfig.Load();
            BuildUi();
            ApplyConfigToUi();
            // Onceki calistirmadan bozuk DNS kaldiysa (orn. surec oldurulmus) duzelt.
            // Pencere gosterildikten sonra: tanitici (handle) olusmadan log yazilirsa
            // InvokeRequired false doner ve TextBox yanlis is parcaciginda olusur.
            Shown += (s, e) =>
            {
                // U14: once (UI is parcaciginda, kisa dosya islemi) bayat Roblox hosts blogu.
                // Is parcacigina koyulmaz: kilit orada tutulurken basilan Baslat "zaten calisiyor" derdi.
                RecoverStaleRelayHosts();
                System.Threading.ThreadPool.QueueUserWorkItem(state =>
                {
                    try { DnsHelper.RecoverIfBroken(AppendLog); } catch { }
                });
            };
        }

        // U14: baska motor yoksa (tek ornek kilidi alinabiliyorsa) onceki calismadan kalan Roblox
        // hosts blogunu kaldirir. Kilit doluysa (servis / arka plan relay'i calisiyor olabilir) ya
        // da bu penceredeki motor aciksa hosts'a dokunulmaz.
        private void RecoverStaleRelayHosts()
        {
            if (_engine != null || _relay != null) return;
            InstanceLock probe = InstanceLock.TryAcquire();
            if (probe == null) return;
            try { RobloxRelayHost.RecoverStaleHosts(AppendLog); }
            finally { probe.Dispose(); }
        }

        private void BuildUi()
        {
            Text = "NewWRLDPI — DPI Engel Asma Araci";
            Size = new Size(640, 810);
            MinimumSize = new Size(560, 720);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9f);
            BackColor = Color.FromArgb(30, 32, 38);
            ForeColor = Color.Gainsboro;

            int x = 16, y = 14, ctlX = 150, ctlW = 440;

            AddLabel("İnternet sağlayıcı:", x, y + 3);
            _profile = new ComboBox { Left = ctlX, Top = y, Width = 200, DropDownStyle = ComboBoxStyle.DropDownList };
            _profile.Items.AddRange(EngineOptions.KnownProfiles);
            _profile.SelectedIndexChanged += (s, e) => ApplyProfileDefaults();
            Controls.Add(_profile);
            y += 34;

            AddLabel("Bölme pozisyonları:", x, y + 3);
            _split = new TextBox { Left = ctlX, Top = y, Width = 200, Text = "1" };
            Controls.Add(_split);
            AddHint("(virgülle, örn: 1,3)", ctlX + 210, y + 3);
            y += 34;

            AddLabel("Bölme yeri:", x, y + 3);
            _splitMode = new ComboBox { Left = ctlX, Top = y, Width = 220, DropDownStyle = ComboBoxStyle.DropDownList };
            _splitMode.Items.AddRange(SplitModeNames);
            _splitMode.SelectedIndex = 0;
            Controls.Add(_splitMode);
            _reverseFrag = new CheckBox
            {
                Left = ctlX + 235, Top = y, Width = 200,
                Text = "Parçaları ters sırada gönder", ForeColor = Color.Gainsboro
            };
            Controls.Add(_reverseFrag);
            y += 32;

            _onlyHandshake = new CheckBox
            {
                Left = ctlX, Top = y, Width = ctlW,
                Text = "Yalnızca TLS/HTTP istek paketlerini işle (önerilir)",
                Checked = true, ForeColor = Color.Gainsboro
            };
            Controls.Add(_onlyHandshake);
            y += 30;

            _blockQuic = new CheckBox
            {
                Left = ctlX, Top = y, Width = ctlW,
                Text = "QUIC engelle (UDP 443) — Discord/Roblox uygulamaları için",
                Checked = true, ForeColor = Color.Gainsboro
            };
            Controls.Add(_blockQuic);
            y += 30;

            _fakeDesync = new CheckBox
            {
                Left = ctlX, Top = y, Width = 300,
                Text = "Sahte paket desync (inatçı DPI için)",
                Checked = true, ForeColor = Color.Gainsboro
            };
            Controls.Add(_fakeDesync);
            AddLabel("TTL:", ctlX + 300, y + 2);
            _fakeTtl = new TextBox { Left = ctlX + 340, Top = y, Width = 50, Text = "5" };
            Controls.Add(_fakeTtl);
            y += 32;

            AddLabel("Sahte paket yöntemi:", x, y + 3);
            _fakeMethod = new ComboBox { Left = ctlX, Top = y, Width = 300, DropDownStyle = ComboBoxStyle.DropDownList };
            _fakeMethod.Items.AddRange(_methodNames.ToArray());
            _fakeMethod.SelectedIndex = 0;
            Controls.Add(_fakeMethod);
            y += 32;

            AddLabel("DNS:", x, y + 3);
            _dnsMode = new ComboBox { Left = ctlX, Top = y, Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            _dnsMode.Items.AddRange(DnsModeNames);
            _dnsMode.SelectedIndex = 0;
            Controls.Add(_dnsMode);
            _dns = new ComboBox { Left = ctlX + 160, Top = y, Width = 110, DropDownStyle = ComboBoxStyle.DropDownList };
            _dns.Items.AddRange(DnsHelper.Resolvers);
            _dns.SelectedIndex = 0;
            Controls.Add(_dns);
            AddHint("Erişilemiyorsa DNS değişmez", ctlX + 280, y + 3);
            y += 34;

            _robloxRelay = new CheckBox
            {
                Left = ctlX, Top = y, Width = ctlW,
                Text = "Roblox erişimi (deneysel) — yerel sertifika + 443 yönlendirme",
                Checked = false, ForeColor = Color.Gainsboro
            };
            Controls.Add(_robloxRelay);
            y += 30;
            AddHint("İlk açılışta bu makineye yerel bir kök sertifika kurulur; 'Servisi kaldır' kaldırır.", ctlX, y);
            y += 24;

            _btnStart = MakeButton("Başlat", ctlX, y, Color.FromArgb(46, 160, 67));
            _btnStart.Click += (s, e) => StartEngine();
            Controls.Add(_btnStart);

            _btnStop = MakeButton("Durdur", ctlX + 150, y, Color.FromArgb(200, 60, 60));
            _btnStop.Enabled = false;
            _btnStop.Click += (s, e) => StopEngine();
            Controls.Add(_btnStop);

            _btnBackground = MakeButton("Arka planda çalıştır", ctlX + 300, y, Color.FromArgb(70, 90, 140));
            _btnBackground.Width = 150;
            _btnBackground.Click += (s, e) => RunInBackground();
            Controls.Add(_btnBackground);
            y += 44;

            _btnServiceInstall = MakeButton("Servis olarak kur", ctlX, y, Color.FromArgb(60, 70, 90));
            _btnServiceInstall.Width = 145;
            _btnServiceInstall.Click += (s, e) => ServiceAction(true);
            Controls.Add(_btnServiceInstall);

            _btnServiceRemove = MakeButton("Servisi kaldır", ctlX + 150, y, Color.FromArgb(60, 70, 90));
            _btnServiceRemove.Width = 145;
            _btnServiceRemove.Click += (s, e) => ServiceAction(false);
            Controls.Add(_btnServiceRemove);

            _btnDnsReset = MakeButton("DNS'i geri al", ctlX + 300, y, Color.FromArgb(90, 70, 50));
            _btnDnsReset.Width = 150;
            _btnDnsReset.Click += (s, e) =>
            {
                // Tarama DNS'i kendisi ayarlar ve sonuclari ona dayanir; arada geri
                // almak sonucu bozar (dugme zaten kilitli, bu ikinci kontrol).
                if (_scanning)
                {
                    AppendLog("Tarama sürerken DNS geri alınamaz; önce 'Taramayı durdur'a basın.");
                    return;
                }
                ResetDnsAsync();
            };
            Controls.Add(_btnDnsReset);
            y += 44;

            _btnTest = MakeButton("Bağlantıyı test et", ctlX, y, Color.FromArgb(50, 110, 120));
            _btnTest.Width = 145;
            _btnTest.Click += (s, e) => RunConnTest();
            Controls.Add(_btnTest);

            _btnScan = MakeButton("Otomatik bul", ctlX + 150, y, Color.FromArgb(130, 90, 160));
            _btnScan.Width = 145;
            _btnScan.Click += (s, e) => RunScan();
            Controls.Add(_btnScan);

            _btnDiag = MakeButton("Tanı (rapor)", ctlX + 300, y, Color.FromArgb(120, 100, 40));
            _btnDiag.Width = 150;
            _btnDiag.Click += (s, e) => RunDiag();
            Controls.Add(_btnDiag);
            y += 44;

            _status = new Label
            {
                Left = x, Top = y, Width = 600, Height = 20,
                Text = "Durum: hazır", ForeColor = Color.Khaki
            };
            Controls.Add(_status);
            y += 26;

            _log = new TextBox
            {
                Left = x, Top = y, Width = 600, Height = 240,
                Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
                BackColor = Color.FromArgb(20, 22, 26), ForeColor = Color.LightGreen,
                Font = new Font("Consolas", 8.5f),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom
            };
            Controls.Add(_log);

            FormClosing += (s, e) =>
            {
                // U15: DNS geri alma / servis islemi yarida kesilirse bir arayuz geri alinmis,
                // digeri hala 1.1.1.1'de kalabilir. Kullanici kapatirken bekle; Windows
                // kapanisi gibi diger nedenlerde engelleme.
                if (_busyOp && e.CloseReason == CloseReason.UserClosing)
                {
                    e.Cancel = true;
                    AppendLog("İşlem sürüyor (DNS / servis); bitince pencereyi kapatabilirsiniz.");
                    return;
                }
                _scanCancel = true; SaveUiToConfig(); StopEngine();
            };
            AppendLog("NewWRLDPI hazır. Sağlayıcınızı seçip 'Başlat'a basın.");
            AppendLog("Not: Program Yönetici hakları ile çalışmalıdır.");
        }

        private Label AddLabel(string text, int left, int top)
        {
            var l = new Label { Text = text, Left = left, Top = top, Width = 135, ForeColor = Color.Gainsboro };
            Controls.Add(l);
            return l;
        }
        private void AddHint(string text, int left, int top)
        {
            Controls.Add(new Label { Text = text, Left = left, Top = top, Width = 200, ForeColor = Color.Gray });
        }
        private Button MakeButton(string text, int left, int top, Color back)
        {
            return new Button
            {
                Text = text, Left = left, Top = top, Width = 140, Height = 34,
                FlatStyle = FlatStyle.Flat, BackColor = back, ForeColor = Color.White
            };
        }

        private void ApplyConfigToUi()
        {
            int idx = Array.IndexOf(EngineOptions.KnownProfiles, _cfg.Profile);
            _profile.SelectedIndex = idx >= 0 ? idx : 0;
            _split.Text = _cfg.SplitPositions;
            _onlyHandshake.Checked = _cfg.OnlyHandshake;
            _blockQuic.Checked = _cfg.BlockQuic;
            _fakeDesync.Checked = _cfg.FakeDesync;
            _fakeTtl.Text = _cfg.FakeTtl.ToString();
            // Yontem/ters sira config.ini'de yoksa profil varsayilani kalir
            // (yukarida profil secilince ApplyProfileDefaults ayarladi).
            if (_cfg.FakeMethods.HasValue) SelectMethod(_cfg.FakeMethods.Value);
            if (_cfg.ReverseFrag.HasValue) _reverseFrag.Checked = _cfg.ReverseFrag.Value;
            if (_cfg.Mode.HasValue) SelectSplitMode(_cfg.Mode.Value);
            int mi = Array.IndexOf(DnsModeValues, _cfg.DnsMode);
            _dnsMode.SelectedIndex = mi >= 0 ? mi : 0;
            int di = Array.IndexOf(DnsHelper.Resolvers, _cfg.DnsPrimary);
            if (di >= 0) _dns.SelectedIndex = di;
            _robloxRelay.Checked = _cfg.RobloxRelay;
        }

        private void ApplyProfileDefaults()
        {
            // Kullanici profili degistirdi: tarama sonucunun sabitlenmesi biter (U16).
            _pinStrategy = false;
            var o = EngineOptions.ForProfile(_profile.Text);
            _split.Text = string.Join(",", o.FixedSplitPositions);
            SelectMethod(o.FakeMethods);
            SelectSplitMode(o.Mode);
            _reverseFrag.Checked = o.ReverseFrag;
        }

        private void SelectMethod(FakeMethod m)
        {
            int i = _methodValues.IndexOf(m);
            if (i < 0)
            {
                // Listede olmayan bilesim: "Özel" olarak ekle ki kaydedince bozulmasin.
                _methodValues.Add(m);
                _methodNames.Add("Özel: " + EngineOptions.FakeMethodsToString(m));
                _fakeMethod.Items.Add(_methodNames[_methodNames.Count - 1]);
                i = _methodValues.Count - 1;
            }
            _fakeMethod.SelectedIndex = i;
        }

        private void SelectSplitMode(SplitMode m)
        {
            int i = Array.IndexOf(SplitModeValues, m);
            _splitMode.SelectedIndex = i >= 0 ? i : 0;
        }

        private void SaveUiToConfig()
        {
            _cfg.Profile = _profile.Text;
            _cfg.SplitPositions = _split.Text;
            _cfg.OnlyHandshake = _onlyHandshake.Checked;
            _cfg.BlockQuic = _blockQuic.Checked;
            _cfg.FakeDesync = _fakeDesync.Checked;
            int ttlv;
            if (int.TryParse(_fakeTtl.Text.Trim(), out ttlv) && ttlv > 0 && ttlv <= 64) _cfg.FakeTtl = ttlv;
            // Profil varsayilanina esit secim config.ini'ye yazilmaz (U16); tarama sonucu sabitlenir.
            FakeMethod? method = null;
            if (_fakeMethod.SelectedIndex >= 0) method = _methodValues[_fakeMethod.SelectedIndex];
            SplitMode? mode = null;
            if (_splitMode.SelectedIndex >= 0) mode = SplitModeValues[_splitMode.SelectedIndex];
            _cfg.SetStrategy(method, mode, _reverseFrag.Checked, _pinStrategy);
            if (_dnsMode.SelectedIndex >= 0) _cfg.DnsMode = DnsModeValues[_dnsMode.SelectedIndex];
            _cfg.DnsPrimary = _dns.Text;
            _cfg.RobloxRelay = _robloxRelay.Checked;
            _cfg.Save();
        }

        private void AppendLog(string msg)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(AppendLog), msg); return; }
            _log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + msg + Environment.NewLine);
        }

        private void StartEngine()
        {
            if (_engine != null || _busyOp) return;
            try
            {
                SaveUiToConfig();

                // Tek ornek kilidi: servis ya da arka plan sureci motoru zaten
                // calistiriyorsa ikinci motoru baslatma (cift bolme olur).
                _lock = InstanceLock.TryAcquire();
                if (_lock == null)
                {
                    AppendLog("Başlatılmadı: motor zaten başka bir örnekte (servis / arka plan) çalışıyor.");
                    MessageBox.Show(InstanceLock.BUSY_MESSAGE, "Zaten çalışıyor",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                WarnConflictingTools();

                var opt = _cfg.ToEngineOptions();
                _engine = new DpiEngine(opt);
                _engine.Log += AppendLog;
                _engine.Stats += (p, m) => UpdateStatus("çalışıyor — işlenen: " + p + ", bölünen: " + m);
                _engine.Start();

                _btnStart.Enabled = false;
                _btnStop.Enabled = true;
                SetStrategyControls(false);
                UpdateStatus("çalışıyor");

                // Roblox erisimi (deneysel): relay 127.0.0.1:443 + hosts yonlendirme.
                // Kapaliysa onceki calismadan kalan hosts blogunu temizle.
                // Senkron baslat (Program/ServiceMode gibi): Stop yalnizca UI is parcaciginda
                // cagrildigi icin Start/Stop yarisi olusmaz, bayat hosts kaydi kalmaz.
                if (_cfg.RobloxRelay)
                {
                    _relay = new RobloxRelayHost(AppendLog);
                    try { _relay.Start(); } catch (Exception rex) { AppendLog("Roblox: " + rex.Message); }
                }
                else
                {
                    RobloxRelayHost.RecoverIfBroken(AppendLog);
                }

                // DNS, motor basladiktan SONRA: DoH sondasi da motorun ClientHello
                // parcalamasindan gecsin (cloudflare-dns.com SNI'si sik engellenir).
                ApplyDnsAsync();
            }
            catch (Exception ex)
            {
                try { if (_engine != null) _engine.Stop(); } catch { }
                _engine = null;
                ReleaseLock();
                AppendLog("HATA: " + ex.Message);
                MessageBox.Show(ex.Message, "Başlatılamadı", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // DNS ayarini is parcaciginda uygular (sondalar birkac saniye surebilir);
        // sonucu log'a yazar. Erisilemeyen cozumleyiciye ASLA gecilmez.
        private void ApplyDnsAsync()
        {
            AppendLog("DNS denetleniyor (" + DnsModeNames[Math.Max(0, _dnsMode.SelectedIndex)] + ")...");
            System.Threading.ThreadPool.QueueUserWorkItem(state =>
            {
                try { DnsHelper.Apply(_cfg, AppendLog); }
                catch (Exception ex) { AppendLog("DNS ayarlanamadı: " + ex.Message); }
            });
        }

        private void StopEngine()
        {
            // Motoru durdur. Windows DoH ayarini BILEREK geri almiyoruz: sistem
            // ayari kalici olmali, yoksa pencere kapaninca DNS kacirmasi geri
            // gelip erisim yeniden engellenir. DNS'i normale dondurmek icin
            // "DNS'i geri al" dugmesini kullanin. Yerel DNS stub modunda ise
            // dinleyen kalmayacagi icin Teardown DNS'i yedekten geri yukler.
            try { if (_relay != null) _relay.Stop(); } catch { }
            _relay = null;
            try { if (_engine != null) _engine.Stop(); } catch { }
            _engine = null;
            ReleaseLock();
            try { DnsHelper.Teardown(AppendLog); } catch { }
            if (_btnStop != null)
            {
                // U15: DNS geri alma surerken Durdur'a basildiysa Baslat kilitli kalsin.
                _btnStart.Enabled = !_busyOp;
                _btnStop.Enabled = false;
                SetStrategyControls(true);
            }
            UpdateStatus("durduruldu");
        }

        // Motor calisirken (ya da tarama surerken) etkisiz kalacak ayarlari kilitle.
        private void SetStrategyControls(bool enabled)
        {
            _profile.Enabled = _split.Enabled = _splitMode.Enabled = enabled;
            _fakeMethod.Enabled = _reverseFrag.Enabled = _fakeDesync.Enabled = _fakeTtl.Enabled = enabled;
        }

        private void ReleaseLock()
        {
            InstanceLock l = _lock;
            _lock = null;
            if (l != null) l.Dispose();
        }

        // Discord/Roblox adreslerine TLS el sikismasi dener; sonucu log'a yazar.
        // Ag islemleri arayuzu dondurmasin diye is parcaciginda calisir.
        private void RunConnTest()
        {
            _btnTest.Enabled = false;

            // Test hangi motorun arkasindan geciyor? Bu penceredeki motor degilse,
            // tek ornek kilidini yoklayarak servis/arka plan surecini anla.
            string where;
            if (_engine != null && _engine.IsRunning)
            {
                where = "bu penceredeki motor çalışıyor";
            }
            else
            {
                InstanceLock probe = InstanceLock.TryAcquire();
                if (probe == null)
                {
                    where = "motor servis / arka planda çalışıyor; sonuç ONUN kayıtlı ayarını gösterir, bu penceredeki seçimi değil";
                }
                else
                {
                    // U14: motor yok -> bayat Roblox hosts blogu test sonucunu bozmasin.
                    try { RobloxRelayHost.RecoverStaleHosts(AppendLog); }
                    finally { probe.Dispose(); }
                    where = "DİKKAT: motor çalışmıyor; sonuç korumasız hattı gösterir";
                }
            }
            AppendLog("Bağlantı testi başladı (" + where + ")...");

            System.Threading.ThreadPool.QueueUserWorkItem(state =>
            {
                try
                {
                    int ok = 0;
                    foreach (string host in ConnTest.Hosts)
                    {
                        string detail;
                        bool good;
                        try { good = ConnTest.TestHost(host, 6000, out detail); }
                        catch (Exception ex) { good = false; detail = ex.Message; }
                        if (good) ok++;
                        AppendLog((good ? "  BAŞARILI   " : "  BAŞARISIZ  ") + host + "  " + detail);
                    }
                    int total = ConnTest.Hosts.Length;
                    AppendLog("Test bitti: " + ok + "/" + total + " başarılı." + (ok < total
                        ? " Çalışan yöntemi bulmak için 'Otomatik bul'a basın."
                        : ""));
                    // Test surerken tarama ya da Tani baslamis olabilir; dugmeyi onlar acar.
                    BeginInvoke(new Action(() => { _btnTest.Enabled = !_scanning && !_diagRunning; }));
                }
                catch { /* pencere test surerken kapandi */ }
            });
        }

        // Agin neyi nasil engelledigini olcer, tani-raporu.txt yazar (NetDiag).
        // Motor kapali olcer: rapor korumasiz hatti gostermeli.
        private void RunDiag()
        {
            // Tani motor KAPALI olcer; tarama kendi motorunu acik tutar ve Tani
            // trafigi tarama sonucunu bozar (sonuc config.ini'ye uygulanir).
            if (_scanning)
            {
                AppendLog("Tarama sürerken Tanı çalıştırılamaz; tarama bitince (ya da 'Taramayı durdur' sonrası) yeniden deneyin.");
                return;
            }
            if (_diagRunning || _busyOp) return;
            _diagRunning = true;
            _btnDiag.Enabled = false;
            _btnTest.Enabled = false;
            _btnScan.Enabled = false;
            if (_engine != null)
            {
                AppendLog("Penceredeki motor durduruluyor (tanı korumasız hattı ölçer).");
                StopEngine();
            }
            string engineState;
            InstanceLock probe = InstanceLock.TryAcquire();
            if (probe == null) engineState = "servis / arka planda çalışıyor (kilit dolu) — rapor ONUN arkasından ölçüldü";
            else
            {
                // U14: motor yok -> bayat Roblox hosts blogu Roblox satirlarini bozmasin.
                try { RobloxRelayHost.RecoverStaleHosts(AppendLog); }
                finally { probe.Dispose(); }
                engineState = "kapalı";
            }
            AppendLog("Tanı başladı (" + engineState + "). ~30 s sürer; Discord/Roblox'u bu sırada açmayın.");

            System.Threading.ThreadPool.QueueUserWorkItem(state =>
            {
                try
                {
                    string winDivert;
                    try { winDivert = DpiEngine.DriverDiagnostics(); } catch (Exception ex) { winDivert = ex.Message; }
                    DiagData d = NetDiag.Run(AppendLog, engineState, winDivert, StrategyScan.ConflictingTools());
                    string path = NetDiag.Save(d);
                    foreach (string line in NetDiag.Summarize(d)) AppendLog("  " + line);
                    AppendLog("Tanı raporu kaydedildi: " + path);
                    AppendLog("Bu dosyayı geliştiriciye iletin (LAN/yurt IP'leri içerir; kullanıcı adı içermez).");
                }
                catch (Exception ex) { AppendLog("Tanı HATASI: " + ex.Message); }
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        _diagRunning = false;
                        // U15: Tani surerken baslayan DNS geri alma bitene kadar kilitli kalsinlar.
                        _btnDiag.Enabled = !_busyOp;
                        _btnTest.Enabled = true;
                        _btnScan.Enabled = !_busyOp;
                    }));
                }
                catch { /* pencere kapandi */ }
            });
        }

        // Aday stratejileri sirayla dener (StrategyScan) ve ilk calisani arayuze uygular.
        // Tarama surerken dugme "Taramayı durdur" olur.
        private void RunScan()
        {
            if (_scanning)
            {
                _scanCancel = true;
                AppendLog("Tarama durduruluyor (sıradaki deneme bitince)...");
                return;
            }
            if (_diagRunning)
            {
                AppendLog("Tanı sürerken tarama başlatılamaz; Tanı bitince yeniden deneyin.");
                return;
            }
            if (_busyOp)
            {
                AppendLog("DNS / servis işlemi sürerken tarama başlatılamaz; bitince yeniden deneyin.");
                return;
            }

            if (_engine != null)
            {
                AppendLog("Penceredeki motor durduruluyor (tarama kendi motorunu kullanır).");
                StopEngine();
            }

            // Tarama motoru art arda acip kapatir; baska bir motor calisiyorsa
            // sonuclar karisir. Kilit tarama boyunca tutulur.
            _lock = InstanceLock.TryAcquire();
            if (_lock == null)
            {
                AppendLog("Tarama başlatılamadı: motor servis / arka planda çalışıyor. "
                    + "Önce 'Servisi kaldır'a basın (ya da arka plan sürecini Görev Yöneticisi'nden kapatın), sonra yeniden deneyin.");
                MessageBox.Show("Tarama için motorun başka yerde çalışmıyor olması gerekir.\n\n"
                    + "Önce 'Servisi kaldır'a basın (ya da arka plan sürecini kapatın), sonra 'Otomatik bul'a yeniden basın.",
                    "Otomatik bul", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            // U14: kilit bizde, baska motor/relay yok -> bayat Roblox hosts blogu www.roblox.com'u
            // olu 127.0.0.1'e esler ve her adayda roblox:BAGLANAMADI cikar; taramadan once kaldir.
            RobloxRelayHost.RecoverStaleHosts(AppendLog);

            SaveUiToConfig();
            var scanCfg = _cfg;

            _scanning = true;
            _scanCancel = false;
            SetScanUi(true);
            AppendLog("Otomatik tarama başladı: " + StrategyScan.Candidates().Count
                + " yöntem sırayla denenecek (1-3 dk). Bu sırada Discord/Roblox'u kullanmayın.");
            WarnConflictingTools();

            System.Threading.ThreadPool.QueueUserWorkItem(state =>
            {
                List<ScanResult> results = null;
                string error = null;
                // Tarama DNS cozumlemesine dayanir; DNS karari taramadan ONCE, ama bu
                // is parcaciginda (sonda + netsh ~10 s; UI donmasin). Motor kapali:
                // sonda korumasiz hatti olcer.
                try { DnsHelper.Apply(scanCfg, AppendLog); }
                catch (Exception ex) { AppendLog("DNS ayarlanamadı: " + ex.Message); }
                try
                {
                    string runError;
                    results = StrategyScan.Run(AppendLog, () => _scanCancel, out runError);
                    error = runError;
                }
                catch (Exception ex) { error = ex.Message; }
                try { BeginInvoke(new Action(() => FinishScan(results, error))); }
                catch { /* pencere tarama surerken kapandi */ }
            });
        }

        // GoodbyeDPI / zapret gibi baska bir DPI araci ayni anda calisiyorsa hem
        // WinDivert'te cakisir hem de test sonuclarini bozar; kullaniciyi uyar.
        private void WarnConflictingTools()
        {
            string tools = StrategyScan.ConflictingTools();
            if (tools.Length > 0)
                AppendLog("UYARI: Başka bir DPI aracı çalışıyor (" + tools + "). Sonuçları bozar ve WinDivert'te "
                    + "çakışabilir; önce onu kapatın / servisini kaldırın.");
        }

        private void SetScanUi(bool scanning)
        {
            _btnScan.Text = scanning ? "Taramayı durdur" : "Otomatik bul";
            _btnStart.Enabled = !scanning;
            _btnTest.Enabled = !scanning;
            _btnBackground.Enabled = !scanning;
            _btnServiceInstall.Enabled = !scanning;
            _btnServiceRemove.Enabled = !scanning;
            // Tani motor kapali olcmeli; DNS'i geri almak taramanin DNS kararini bozar.
            _btnDiag.Enabled = !scanning && !_diagRunning;
            _btnDnsReset.Enabled = !scanning;
            SetStrategyControls(!scanning);
            UpdateStatus(scanning ? "otomatik tarama sürüyor" : "hazır");
        }

        private void FinishScan(List<ScanResult> results, string error)
        {
            ReleaseLock();
            _scanning = false;
            SetScanUi(false);

            if (results == null) results = new List<ScanResult>();
            SaveScanReport(results, error);

            if (error != null)
            {
                AppendLog("Tarama HATASI (motor açılamadı, yöntemler denenemedi): " + error);
                return;
            }
            if (results.Count == 0)
            {
                AppendLog("Tarama iptal edildi.");
                return;
            }

            ScanResult first = results[0];
            if (!first.Candidate.EngineOn && first.AllOk)
            {
                AppendLog("SONUÇ: Motor KAPALIYKEN de bağlanıyor — bu hatta şu an SNI engeli görünmüyor, "
                    + "DNS/DoH yeterli. Uygulama yine açılmıyorsa tamamen kapatıp (tepsiden) yeniden açın.");
                return;
            }

            ScanCandidate best = StrategyScan.Best(results);
            if (best == null)
            {
                AppendLog("SONUÇ: Denenen " + results.Count + " yöntemden hiçbiri iki adresi birden geçemedi"
                    + (_scanCancel ? " (tarama yarıda durduruldu)" : "")
                    + ". Yukarıdaki tabloyu (ya da exe yanındaki tarama-sonucu.txt dosyasını) geliştiriciye iletin.");
                return;
            }

            // Calisan yontemi arayuze ve config.ini'ye uygula.
            SelectSplitMode(best.Mode);
            _split.Text = string.Join(",", best.Fixed);
            _reverseFrag.Checked = best.Reverse;
            _fakeDesync.Checked = best.Methods != FakeMethod.None;
            if (best.Methods != FakeMethod.None) SelectMethod(best.Methods);
            _fakeTtl.Text = best.Ttl.ToString();
            _pinStrategy = true;   // tarama sonucu profil varsayilanina esit olsa da acikca yazilsin
            SaveUiToConfig();

            AppendLog("SONUÇ: ÇALIŞAN YÖNTEM BULUNDU ve ayarlara uygulandı → " + best.Name);
            AppendLog("Şimdi 'Servis olarak kur' (kalıcı) ya da 'Başlat' (yalnız pencere açıkken) deyin.");
        }

        // Tarama tablosunu exe yanina yazar (paylasmak icin). Yazilamazsa sessizce gecer.
        private void SaveScanReport(List<ScanResult> results, string error)
        {
            try
            {
                var lines = new List<string>();
                lines.Add("NewWRLDPI otomatik tarama - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                lines.Add("Secili profil: " + _profile.Text);
                string tools = StrategyScan.ConflictingTools();
                if (tools.Length > 0) lines.Add("Calisan diger DPI araclari: " + tools);
                foreach (ScanResult r in results) lines.Add(r.Line);
                if (error != null) lines.Add("HATA: " + error);
                string path = System.IO.Path.Combine(AppConfig.AppContextDir(), "tarama-sonucu.txt");
                System.IO.File.WriteAllLines(path, lines.ToArray());
                AppendLog("Tarama raporu kaydedildi: " + path);
            }
            catch { }
        }

        private void RunInBackground()
        {
            SaveUiToConfig();
            // Bu penceredeki motor calisiyorsa once durdur; yoksa arka plan
            // sureci kilidi alamaz ve hemen kapanir.
            if (_engine != null)
            {
                AppendLog("Penceredeki motor durduruluyor (arka plan süreci devralacak).");
                StopEngine();
            }
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo(
                    System.Reflection.Assembly.GetExecutingAssembly().Location, "--background")
                { UseShellExecute = true, Verb = "runas" };
                System.Diagnostics.Process.Start(psi);
                AppendLog("Arka plan süreci başlatıldı. Bu pencereyi kapatabilirsiniz.");
                MessageBox.Show("Arka planda (penceresiz) çalışmaya başladı.\n" +
                    "Durdurmak için Görev Yöneticisi'nden NewWRLDPI'yi sonlandırın.",
                    "Arka plan", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex) { AppendLog("Arka plan başlatılamadı: " + ex.Message); }
        }

        private void ServiceAction(bool install)
        {
            if (_busyOp) return;
            if (_scanning)
            {
                AppendLog("Tarama sürerken servis kurulamaz / kaldırılamaz; önce 'Taramayı durdur'a basın.");
                return;
            }
            SaveUiToConfig();
            // Servis kurulurken penceredeki motor calisiyorsa once durdur;
            // aksi halde servis kilidi alamaz ve baslatilamaz.
            if (install && _engine != null)
            {
                AppendLog("Penceredeki motor durduruluyor (servis devralacak).");
                StopEngine();
            }
            // U15: sc dizisi (durdur/sil beklemesi, kopyalama denemeleri, "Running" beklemesi)
            // onlarca saniye surebilir; arayuz donmasin diye is parcaciginda.
            AppendLog(install ? "Servis kuruluyor..." : "Servis kaldırılıyor...");
            BeginBusy(install ? "servis kuruluyor…" : "servis kaldırılıyor…");
            System.Threading.ThreadPool.QueueUserWorkItem(state =>
            {
                bool ok = false;
                string msg;
                try { msg = install ? ServiceControl.Install(out ok) : ServiceControl.Uninstall(out ok); }
                catch (Exception ex) { ok = false; msg = "Servis işlemi hatası: " + ex.Message; }
                EndBusyAsync(msg, ok ? "Servis" : "Servis hatası", ok);
            });
        }

        // U15: "DNS'i geri al" is parcaciginda. ResetDns, arka planda Apply suruyorsa
        // surecler arasi kilit icin 20 sn'ye kadar bekler, sonra her arayuz icin netsh calistirir.
        private void ResetDnsAsync()
        {
            if (_busyOp) return;
            AppendLog("DNS geri alınıyor...");
            BeginBusy("DNS geri alınıyor…");
            System.Threading.ThreadPool.QueueUserWorkItem(state =>
            {
                string msg;
                bool ok = true;
                try { msg = DnsHelper.ResetDns(); }
                catch (Exception ex) { ok = false; msg = "DNS geri alınamadı: " + ex.Message; }
                // Basarili geri almada eskisi gibi yalnizca log (pencere acilmaz).
                EndBusyAsync(msg, ok ? null : "DNS hatası", ok);
            });
        }

        // U15: uzun islem baslarken cakisan dugmeleri kilitler (UI is parcaciginda cagrilir).
        private void BeginBusy(string status)
        {
            _busyOp = true;
            _btnDnsReset.Enabled = false;
            _btnServiceInstall.Enabled = false;
            _btnServiceRemove.Enabled = false;
            _btnStart.Enabled = false;
            _btnScan.Enabled = false;
            _btnBackground.Enabled = false;
            _btnDiag.Enabled = false;
            UpdateStatus(status);
        }

        // U15: is parcacigindan cagrilir; sonucu UI is parcaciginda yazar, dugmeleri
        // o anki duruma (motor / tarama / Tani) gore acar. title null ise pencere gosterilmez.
        private void EndBusyAsync(string msg, string title, bool ok)
        {
            try
            {
                BeginInvoke(new Action(() =>
                {
                    _busyOp = false;
                    bool idle = !_scanning;
                    _btnDnsReset.Enabled = idle;
                    _btnServiceInstall.Enabled = idle;
                    _btnServiceRemove.Enabled = idle;
                    _btnBackground.Enabled = idle;
                    _btnStart.Enabled = idle && _engine == null;
                    _btnScan.Enabled = !_diagRunning;
                    _btnDiag.Enabled = idle && !_diagRunning;
                    UpdateStatus(_engine != null ? "çalışıyor" : "hazır");
                    AppendLog(msg);
                    if (title != null)
                        MessageBox.Show(msg, title, MessageBoxButtons.OK,
                            ok ? MessageBoxIcon.Information : MessageBoxIcon.Error);
                }));
            }
            catch { /* pencere kapandi */ }
        }

        private void UpdateStatus(string s)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(UpdateStatus), s); return; }
            _status.Text = "Durum: " + s;
        }
    }
}
