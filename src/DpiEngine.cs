// NewWRLDDPI - Cekirdek motor
//
// WinDivert ile giden TCP paketlerini yakalar, hedef porttaki ilk yuk
// tasiyan segmenti (TLS ClientHello / HTTP istegi) birden fazla gecerli
// TCP segmentine boler ve yeniden gonderir. Diger tum paketler oldugu
// gibi geri gonderilir. Amac: tek-pakette-sunucu-adi arayan DPI
// eslestiricilerini etkisizlestirerek engellenen servislere erisimi
// yeniden mumkun kilmak.
using System;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace NewWRLDDPI
{
    internal sealed class DpiEngine : IDisposable
    {
        private readonly EngineOptions _opt;
        private IntPtr _handle = NativeMethods.INVALID_HANDLE_VALUE;
        private Thread _worker;
        private volatile bool _running;

        // Log ve istatistik olaylari (UI icin). Thread-dan cagrilir.
        public event Action<string> Log;
        public event Action<long, long> Stats; // (islenen paket, bolunen paket)

        private long _processed;
        private long _modified;

        public bool IsRunning { get { return _running; } }
        public string ProfileName { get { return _opt.ProfileName; } }

        public DpiEngine(EngineOptions opt)
        {
            if (opt == null) throw new ArgumentNullException("opt");
            _opt = opt;
        }

        private void Emit(string msg)
        {
            var h = Log;
            if (h != null) h(msg);
        }

        public void Start()
        {
            if (_running) return;

            string filter = _opt.BuildFilter();
            Emit("Filtre: " + filter);
            Emit("Profil: " + _opt.ProfileName + "  |  mod: " + _opt.Mode);

            _handle = NativeMethods.WinDivertOpen(filter, WinDivertLayer.Network, _opt.Priority, WinDivertFlags.None);
            if (_handle == NativeMethods.INVALID_HANDLE_VALUE)
            {
                int err = Marshal.GetLastWin32Error();
                throw new InvalidOperationException(DescribeOpenError(err));
            }

            _running = true;
            _worker = new Thread(Loop) { IsBackground = true, Name = "NewWRLDDPI-Engine" };
            _worker.Start();
            Emit("Motor basladi. Engellenen servislere baglanmayi deneyebilirsiniz.");
        }

        public void Stop()
        {
            if (!_running) return;
            _running = false;
            try
            {
                if (_handle != NativeMethods.INVALID_HANDLE_VALUE)
                    NativeMethods.WinDivertShutdown(_handle, WinDivertShutdown.Both);
            }
            catch { }

            try { if (_worker != null) _worker.Join(2000); } catch { }

            try
            {
                if (_handle != NativeMethods.INVALID_HANDLE_VALUE)
                {
                    NativeMethods.WinDivertClose(_handle);
                    _handle = NativeMethods.INVALID_HANDLE_VALUE;
                }
            }
            catch { }
            Emit("Motor durdu. Islenen: " + _processed + ", bolunen: " + _modified);
        }

        private void Loop()
        {
            int cap = NativeMethods.WINDIVERT_MTU_MAX;
            byte[] packet = new byte[cap];
            byte[] addr = new byte[NativeMethods.WINDIVERT_ADDRESS_SIZE];

            while (_running)
            {
                uint readLen;
                if (!NativeMethods.WinDivertRecv(_handle, packet, (uint)cap, out readLen, addr))
                {
                    int err = Marshal.GetLastWin32Error();
                    if (!_running) break;
                    // ERROR_NO_DATA (232) = handle kapatiliyor; ERROR_INSUFFICIENT_BUFFER (122) atla
                    if (err == 232) break;
                    if (err == 122) continue;
                    Thread.Sleep(1);
                    continue;
                }

                _processed++;
                bool handled = false;

                try
                {
                    handled = TrySplitAndSend(packet, (int)readLen, addr);
                }
                catch (Exception ex)
                {
                    Emit("Isleme hatasi (paket oldugu gibi gonderiliyor): " + ex.Message);
                    handled = false;
                }

                if (!handled)
                {
                    // Degistirmeden geri gonder.
                    uint sent;
                    NativeMethods.WinDivertSend(_handle, packet, readLen, out sent, addr);
                }

                if ((_processed & 0x3F) == 0)
                {
                    var hs = Stats;
                    if (hs != null) hs(_processed, _modified);
                }
            }

            var hs2 = Stats;
            if (hs2 != null) hs2(_processed, _modified);
        }

        // true doner ise paket zaten (bolunerek) gonderilmistir.
        private bool TrySplitAndSend(byte[] packet, int len, byte[] addr)
        {
            bool ipv6 = NativeMethods.AddrIPv6(addr);
            var parsed = PacketUtils.Parse(packet, len, ipv6);
            if (!parsed.IsValid) return false;

            // Yalnizca el sikisma / istek paketlerini isle (opsiyonel).
            if (_opt.OnlyHandshake)
            {
                bool isTls443 = parsed.DstPort == 443 && PacketUtils.LooksLikeClientHello(packet, parsed);
                bool isHttp80 = parsed.DstPort == 80; // HTTP istegi ilk yukte Host satiri tasir
                if (!isTls443 && !isHttp80) return false;
            }

            // Bolme pozisyonlarini belirle.
            var positions = new System.Collections.Generic.List<int>();
            if (_opt.Mode == SplitMode.SniBased || _opt.Mode == SplitMode.Both)
            {
                int sni = PacketUtils.FindSniPosition(packet, parsed);
                if (sni > 0)
                {
                    positions.Add(sni);
                    // SNI'nin hemen oncesine de bir kesim ekleyerek etiketi bol.
                    if (sni + 3 < parsed.PayloadLength) positions.Add(sni + 3);
                }
            }
            if (positions.Count == 0 &&
                (_opt.Mode == SplitMode.FixedPositions || _opt.Mode == SplitMode.Both))
            {
                positions.AddRange(_opt.FixedSplitPositions);
            }
            if (positions.Count == 0) return false;

            var segs = PacketUtils.Split(packet, len, addr, parsed, positions);
            if (segs == null || segs.Count < 2) return false;

            foreach (var s in segs)
            {
                uint sent;
                if (!NativeMethods.WinDivertSend(_handle, s.Item1, (uint)s.Item2, out sent, s.Item3))
                    return false; // gonderim basarisiz -> cagirana birak
            }

            _modified++;
            return true;
        }

        private static string DescribeOpenError(int err)
        {
            switch (err)
            {
                case 5: return "Erisim engellendi (5): Programi Yonetici olarak calistirin.";
                case 2: return "WinDivert surucu dosyalari bulunamadi (2): WinDivert.dll / WinDivert64.sys exe yaninda olmali.";
                case 87: return "Gecersiz filtre/parametre (87).";
                case 577: return "Surucu imzasi dogrulanamadi (577).";
                case 654: return "Uyumsuz WinDivert surucusu yuklu (654): sistemi yeniden baslatmayi deneyin.";
                case 1275: return "Surucu guvenlik yazilimi tarafindan engellendi (1275).";
                case 1753: return "Base Filtering Engine servisi devre disi (1753): BFE servisini baslatin.";
                default: return "WinDivert acilamadi. Hata kodu: " + err;
            }
        }

        public void Dispose() { Stop(); }
    }
}
