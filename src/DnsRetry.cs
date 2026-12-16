// NewWRLDPI - Servis modunda DNS kararini yeniden deneme (D13)
//
// Otomatik baslayan servis onyuklemede, DHCP/yonlendirme hazir olmadan DNS kararini
// verir: DoH sondasi duser ve DNS degistirilmez. Ag sonradan gelse de kullanici oturum
// boyunca ISS'nin (kacirilan) DNS'inde kalirdi. Apply "ag henuz yok gibi" derse
// (DnsApplyResult.RetrySuggested) karar her IntervalMs'de bir ve ag adresi degistiginde
// (NetworkChange.NetworkAddressChanged, kisa gecikmeyle) yeniden verilir; en cok
// MaxAttempts kez. Servis durunca (Dispose + DnsHelper.Teardown) bekleyen deneme
// uygulanmaz: Apply, baslangicta okunan Teardown kusagini (generation) denetler.
using System;
using System.Net.NetworkInformation;
using System.Threading;

namespace NewWRLDPI
{
    internal sealed class DnsApplyRetry : IDisposable
    {
        public const int IntervalMs = 60000;
        public const int NetworkChangeDelayMs = 5000;
        public const int MaxAttempts = 30;

        private readonly AppConfig _cfg;
        private readonly Action<string> _log;
        private readonly int _generation;
        private readonly object _sync = new object();
        private Timer _timer;
        private bool _listening;
        private bool _disposed;
        private bool _pending;   // yeniden deneme zamanlandi
        private int _retries;
        private int _running;    // 1 = deneme suruyor (Interlocked)

        public DnsApplyRetry(AppConfig cfg, Action<string> log, int generation)
        {
            _cfg = cfg;
            if (log == null) log = delegate { };
            _log = log;
            _generation = generation;
        }

        // Ilk karar (servis OnStart'tan, ayri is parcaciginda cagrilir).
        public void Run()
        {
            Attempt();
        }

        private void Attempt()
        {
            if (Interlocked.CompareExchange(ref _running, 1, 0) != 0) return;
            try
            {
                lock (_sync)
                {
                    if (_disposed) return;
                    _pending = false;
                }
                DnsApplyResult res = DnsHelper.Apply(_cfg, _log, _generation);
                bool retry = res != null && res.RetrySuggested;
                lock (_sync)
                {
                    if (_disposed) return;
                    if (!retry)
                    {
                        StopListening();
                        return;
                    }
                    if (_retries >= MaxAttempts)
                    {
                        _log("DNS: ağ " + MaxAttempts + " denemede de doğrulanamadı; yeniden deneme bırakıldı (servisi yeniden başlatın).");
                        StopListening();
                        return;
                    }
                    _retries++;
                    if (_retries == 1)
                        _log("DNS: ağ henüz hazır değil gibi; DNS kararı " + (IntervalMs / 1000) + " sn'de bir ve ağ değiştiğinde yeniden denenecek (en çok " + MaxAttempts + " kez).");
                    StartListening();
                    _pending = true;
                    _timer.Change(IntervalMs, Timeout.Infinite);
                }
            }
            catch (Exception ex)
            {
                _log("DNS ayarlanamadı: " + ex.Message);
            }
            finally
            {
                Interlocked.Exchange(ref _running, 0);
            }
        }

        private void OnTimer(object state)
        {
            Attempt();
        }

        private void OnAddressChanged(object sender, EventArgs e)
        {
            lock (_sync)
            {
                if (_disposed || !_pending || _timer == null) return;
                // DHCP / yonlendirme otursun diye kisa gecikme; art arda olaylar tek denemeye iner.
                _timer.Change(NetworkChangeDelayMs, Timeout.Infinite);
            }
        }

        // _sync altinda cagrilir.
        private void StartListening()
        {
            if (_timer == null)
                _timer = new Timer(OnTimer, null, Timeout.Infinite, Timeout.Infinite);
            if (!_listening)
            {
                try
                {
                    NetworkChange.NetworkAddressChanged += OnAddressChanged;
                    _listening = true;
                }
                catch { /* olay yoksa yalnizca zamanlayici */ }
            }
        }

        // _sync altinda cagrilir.
        private void StopListening()
        {
            _pending = false;
            if (_listening)
            {
                try { NetworkChange.NetworkAddressChanged -= OnAddressChanged; } catch { }
                _listening = false;
            }
            if (_timer != null)
            {
                try { _timer.Dispose(); } catch { }
                _timer = null;
            }
        }

        public void Dispose()
        {
            lock (_sync)
            {
                if (_disposed) return;
                _disposed = true;
                StopListening();
            }
        }
    }
}
