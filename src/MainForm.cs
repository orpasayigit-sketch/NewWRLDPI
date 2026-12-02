// NewWRLDPI - Grafik arayuz (WinForms)
using System;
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
        private CheckBox _setDns;
        private ComboBox _dns;
        private Button _btnStart, _btnStop, _btnServiceInstall, _btnServiceRemove, _btnBackground, _btnDnsReset;
        private Label _status;
        private TextBox _log;

        public MainForm()
        {
            _cfg = AppConfig.Load();
            BuildUi();
            ApplyConfigToUi();
        }

        private void BuildUi()
        {
            Text = "NewWRLDPI — DPI Engel Asma Araci";
            Size = new Size(640, 640);
            MinimumSize = new Size(560, 560);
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

            _setDns = new CheckBox
            {
                Left = ctlX, Top = y, Width = 160,
                Text = "DNS'i şifrele (DoH):", Checked = true, ForeColor = Color.Gainsboro
            };
            Controls.Add(_setDns);
            _dns = new ComboBox { Left = ctlX + 150, Top = y - 2, Width = 150, DropDownStyle = ComboBoxStyle.DropDownList };
            _dns.Items.AddRange(DnsHelper.Resolvers);
            _dns.SelectedIndex = 0;
            Controls.Add(_dns);
            y += 40;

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
                try { AppendLog(DnsHelper.ResetDns()); }
                catch (Exception ex) { AppendLog("DNS geri alınamadı: " + ex.Message); }
            };
            Controls.Add(_btnDnsReset);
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

            FormClosing += (s, e) => { SaveUiToConfig(); StopEngine(); };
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
            _setDns.Checked = _cfg.SetDnsOnStart;
            int di = Array.IndexOf(DnsHelper.Resolvers, _cfg.DnsPrimary);
            if (di >= 0) _dns.SelectedIndex = di;
        }

        private void ApplyProfileDefaults()
        {
            var o = EngineOptions.ForProfile(_profile.Text);
            _split.Text = string.Join(",", o.FixedSplitPositions);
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
            _cfg.SetDnsOnStart = _setDns.Checked;
            _cfg.DnsPrimary = _dns.Text;
            _cfg.Save();
        }

        private void AppendLog(string msg)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(AppendLog), msg); return; }
            _log.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + msg + Environment.NewLine);
        }

        private void StartEngine()
        {
            if (_engine != null) return;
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

                if (_setDns.Checked)
                {
                    try { AppendLog(DnsHelper.SetDns(_dns.Text, "")); }
                    catch (Exception ex) { AppendLog("DNS ayarlanamadı: " + ex.Message); }
                }

                var opt = _cfg.ToEngineOptions();
                _engine = new DpiEngine(opt);
                _engine.Log += AppendLog;
                _engine.Stats += (p, m) => UpdateStatus("çalışıyor — işlenen: " + p + ", bölünen: " + m);
                _engine.Start();

                _btnStart.Enabled = false;
                _btnStop.Enabled = true;
                _profile.Enabled = _split.Enabled = false;
                UpdateStatus("çalışıyor");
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

        private void StopEngine()
        {
            // Motoru durdur. DNS (DoH) ayarini BILEREK geri almiyoruz: sistem
            // ayari kalici olmali, yoksa pencere kapaninca DNS kacirmasi geri
            // gelip erisim yeniden engellenir. DNS'i normale dondurmek icin
            // "DNS'i geri al" dugmesini kullanin.
            try { if (_engine != null) _engine.Stop(); } catch { }
            _engine = null;
            ReleaseLock();
            if (_btnStop != null)
            {
                _btnStart.Enabled = true;
                _btnStop.Enabled = false;
                _profile.Enabled = _split.Enabled = true;
            }
            UpdateStatus("durduruldu");
        }

        private void ReleaseLock()
        {
            InstanceLock l = _lock;
            _lock = null;
            if (l != null) l.Dispose();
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
            SaveUiToConfig();
            // Servis kurulurken penceredeki motor calisiyorsa once durdur;
            // aksi halde servis kilidi alamaz ve baslatilamaz.
            if (install && _engine != null)
            {
                AppendLog("Penceredeki motor durduruluyor (servis devralacak).");
                StopEngine();
            }
            try
            {
                string msg = install ? ServiceControl.Install() : ServiceControl.Uninstall();
                AppendLog(msg);
                MessageBox.Show(msg, "Servis", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AppendLog("Servis işlemi hatası: " + ex.Message);
                MessageBox.Show(ex.Message, "Servis hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void UpdateStatus(string s)
        {
            if (InvokeRequired) { BeginInvoke(new Action<string>(UpdateStatus), s); return; }
            _status.Text = "Durum: " + s;
        }
    }
}
