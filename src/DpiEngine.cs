// NewWRLDPI - Cekirdek motor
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

namespace NewWRLDPI
{
    internal sealed class DpiEngine : IDisposable
    {
        private readonly EngineOptions _opt;
        private IntPtr _handle = NativeMethods.INVALID_HANDLE_VALUE;
        private IntPtr _quicHandle = NativeMethods.INVALID_HANDLE_VALUE;
        private Thread _worker;
        private Thread _quicWorker;
        private volatile bool _running;
        private long _quicDropped;
        private long _faked;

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
            Emit("Strateji: " + _opt.Describe());

            _handle = NativeMethods.WinDivertOpen(filter, WinDivertLayer.Network, _opt.Priority, WinDivertFlags.None);
            if (_handle == NativeMethods.INVALID_HANDLE_VALUE)
            {
                int err = Marshal.GetLastWin32Error();
                throw new InvalidOperationException(DescribeOpenError(err));
            }

            _running = true;
            _worker = new Thread(Loop) { IsBackground = true, Name = "NewWRLDPI-Engine" };
            _worker.Start();

            // QUIC dusurme (opsiyonel) ikinci handle + thread.
            if (_opt.BlockQuic)
            {
                string qf = _opt.BuildQuicFilter();
                // Ana isleyiciden biraz dusuk oncelik.
                _quicHandle = NativeMethods.WinDivertOpen(qf, WinDivertLayer.Network, (short)(_opt.Priority - 10), WinDivertFlags.None);
                if (_quicHandle == NativeMethods.INVALID_HANDLE_VALUE)
                {
                    int qerr = Marshal.GetLastWin32Error();
                    Emit("UYARI: QUIC engelleme baslatilamadi (" + qerr + "). TCP bolme yine de calisiyor.");
                    _quicHandle = NativeMethods.INVALID_HANDLE_VALUE;
                }
                else
                {
                    Emit("QUIC engelleme aktif (UDP 443 dusuruluyor) — uygulamalar TCP'ye donecek.");
                    _quicWorker = new Thread(QuicLoop) { IsBackground = true, Name = "NewWRLDPI-Quic" };
                    _quicWorker.Start();
                }
            }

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
            try
            {
                if (_quicHandle != NativeMethods.INVALID_HANDLE_VALUE)
                    NativeMethods.WinDivertShutdown(_quicHandle, WinDivertShutdown.Both);
            }
            catch { }

            try { if (_worker != null) _worker.Join(2000); } catch { }
            try { if (_quicWorker != null) _quicWorker.Join(2000); } catch { }

            try
            {
                if (_handle != NativeMethods.INVALID_HANDLE_VALUE)
                {
                    NativeMethods.WinDivertClose(_handle);
                    _handle = NativeMethods.INVALID_HANDLE_VALUE;
                }
            }
            catch { }
            try
            {
                if (_quicHandle != NativeMethods.INVALID_HANDLE_VALUE)
                {
                    NativeMethods.WinDivertClose(_quicHandle);
                    _quicHandle = NativeMethods.INVALID_HANDLE_VALUE;
                }
            }
            catch { }
            Emit("Motor durdu. Islenen: " + _processed + ", bolunen: " + _modified + ", sahte: " + _faked + ", QUIC dusurulen: " + _quicDropped);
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

        // QUIC dusurme dongusu: eslesen UDP 443 paketlerini al ve YENIDEN GONDERME
        // (yani dusur). Boylece uygulamalar QUIC yerine TCP+TLS'e geri doner.
        private void QuicLoop()
        {
            int cap = NativeMethods.WINDIVERT_MTU_MAX;
            byte[] packet = new byte[cap];
            byte[] addr = new byte[NativeMethods.WINDIVERT_ADDRESS_SIZE];

            while (_running)
            {
                uint readLen;
                if (!NativeMethods.WinDivertRecv(_quicHandle, packet, (uint)cap, out readLen, addr))
                {
                    int err = Marshal.GetLastWin32Error();
                    if (!_running) break;
                    if (err == 232) break;   // handle kapaniyor
                    if (err == 122) continue; // yetersiz tampon
                    Thread.Sleep(1);
                    continue;
                }
                // Paketi geri gondermiyoruz => dusurulmus olur.
                _quicDropped++;
            }
        }

        // true doner ise paket zaten (bolunerek) gonderilmistir.
        private bool TrySplitAndSend(byte[] packet, int len, byte[] addr)
        {
            bool ipv6 = NativeMethods.AddrIPv6(addr);
            var parsed = PacketUtils.Parse(packet, len, ipv6);
            if (!parsed.IsValid) return false;

            bool isTls443 = parsed.DstPort == 443 && PacketUtils.LooksLikeClientHello(packet, parsed);
            bool isHttp80 = parsed.DstPort == 80; // HTTP istegi ilk yukte Host satiri tasir

            // Yalnizca el sikisma / istek paketlerini isle (opsiyonel).
            if (_opt.OnlyHandshake && !isTls443 && !isHttp80)
                return false;

            // Sahte (decoy) ClientHello ile desync: yalnizca TLS ClientHello icin.
            bool doFake = _opt.FakeDesync && isTls443;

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
            else if (_opt.Mode == SplitMode.SniMid)
            {
                // Ilk bayt + alan adinin ortasi: ad iki segmente yarim yarim duser.
                int nameLen;
                int sni = PacketUtils.FindSni(packet, parsed, out nameLen);
                if (sni > 0 && nameLen >= 2)
                {
                    positions.Add(1);
                    positions.Add(sni + nameLen / 2);
                }
            }
            if (positions.Count == 0 && _opt.Mode != SplitMode.SniBased)
            {
                positions.AddRange(_opt.FixedSplitPositions);
            }

            var segs = PacketUtils.Split(packet, len, addr, parsed, positions);

            // Ne sahte ne bolme uygulanabiliyorsa, paketi cagirana birak (degismeden gider).
            if (!doFake && (segs == null || segs.Count < 2))
                return false;

            uint sent;

            // 1) Once sahte ClientHello(lar) — DPI'i yanlis SNI ile kandir. Secili her
            //    yontem icin ayri bir sahte paket gider (sira: TTL, saglama, SEQ).
            if (doFake)
            {
                SendFake(packet, len, addr, parsed, FakeMethod.Ttl);
                SendFake(packet, len, addr, parsed, FakeMethod.BadChecksum);
                SendFake(packet, len, addr, parsed, FakeMethod.BadSeq);
                SendFake(packet, len, addr, parsed, FakeMethod.Md5Sig);
                SendFake(packet, len, addr, parsed, FakeMethod.NoAck);
            }

            // 2) Sonra gercek ClientHello — bolunmusse segmentler, degilse orijinal.
            if (segs != null && segs.Count >= 2)
            {
                // Ters sira: once son parca. Sunucu TCP geregi dogru birlestirir.
                if (_opt.ReverseFrag) segs.Reverse();
                foreach (var s in segs)
                {
                    if (!NativeMethods.WinDivertSend(_handle, s.Item1, (uint)s.Item2, out sent, s.Item3))
                        return false;
                }
                _modified++;
            }
            else
            {
                // Bolme yok ama sahte gonderildi: gercek paketi oldugu gibi yolla.
                if (!NativeMethods.WinDivertSend(_handle, packet, (uint)len, out sent, addr))
                    return false;
            }

            return true;
        }

        // Yontem secili degilse veya SNI bulunamadiysa hicbir sey gondermez.
        private void SendFake(byte[] packet, int len, byte[] addr, ParsedPacket parsed, FakeMethod method)
        {
            if ((_opt.FakeMethods & method) == 0) return;
            var fake = PacketUtils.BuildFakeClientHello(packet, len, addr, parsed, _opt.FakeTtl, method);
            if (fake == null) return;
            uint sent;
            NativeMethods.WinDivertSend(_handle, fake.Item1, (uint)fake.Item2, out sent, fake.Item3);
            _faked++;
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
