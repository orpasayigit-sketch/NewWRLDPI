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
        // volatile: tarama sirasinda strateji motor kapatilmadan degistirilir (SetOptions).
        private volatile EngineOptions _opt;
        private IntPtr _handle = NativeMethods.INVALID_HANDLE_VALUE;
        private IntPtr _quicHandle = NativeMethods.INVALID_HANDLE_VALUE;
        private IntPtr _ttlHandle = NativeMethods.INVALID_HANDLE_VALUE;
        private IntPtr _rstHandle = NativeMethods.INVALID_HANDLE_VALUE;
        private Thread _worker;
        private Thread _quicWorker;
        private Thread _ttlWorker;
        private Thread _rstWorker;
        private volatile bool _running;
        private long _quicDropped;
        private long _faked;
        private long _multiSeg;
        // Cok segmentli ClientHello takibi (M2); yalnizca Loop is parcacigindan kullanilir.
        private readonly HelloTracker _hello = new HelloTracker();
        // Otomatik TTL (M3): sunucu adresi -> SYN-ACK TTL'i (sniff dongusu yazar).
        private readonly AutoTtlTable _ttlTable = new AutoTtlTable();
        private long _autoTtlUsed;
        private long _autoTtlSkipped;
        // Gelen sahte RST / HTTP 30x suzme (M7) sayaclari.
        private long _injectedDropped;
        private long _injectedPassed;
        private long _injectedNoRequest;
        // M7 takibi: akis -> son ClientHello / HTTP istegi ani (motor dongusu yazar,
        // RST dongusu okur). Yalnizca bu pencere icindeki supheli paket dusurulur.
        private readonly RecentRequestTable _recent = new RecentRequestTable();
        private volatile bool _injectWatch;

        // Log ve istatistik olaylari (UI icin). Thread-dan cagrilir.
        public event Action<string> Log;
        public event Action<long, long> Stats; // (islenen paket, bolunen paket)

        // Sayaclar birden fazla is parcacigindan yazilip Stop / Stats tarafindan okunur:
        // artirma Interlocked.Increment, okuma Interlocked.Read ile (M9; 32 bit surecte
        // 64 bit long okumasi bolunebilir).
        private long _processed;
        private long _modified;
        // Bolunmus paketin bir kismi gonderilebildi, kalani gonderilemedi (M9).
        private long _partialSend;

        public bool IsRunning { get { return _running; } }
        public string ProfileName { get { return _opt.ProfileName; } }

        public DpiEngine(EngineOptions opt)
        {
            if (opt == null) throw new ArgumentNullException("opt");
            _opt = opt;
        }

        // Calisan motorun stratejisini degistirir (bolme / sahte paket ayarlari).
        // Yakalama filtresi ve QUIC engeli Start aninda belirlenir, burada degismez.
        // Boylece otomatik tarama WinDivert'i her aday icin yeniden acip kapatmaz.
        public void SetOptions(EngineOptions opt)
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

            _handle = OpenWithRecovery(filter, _opt.Priority);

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

            // Otomatik TTL (opsiyonel): SYN-ACK'leri yalnizca dinleyen (SNIFF) ucuncu
            // isleyici. Paketler bekletilmez/degistirilmez; acilamazsa sabit TTL kullanilir.
            if (_opt.AutoTtl)
            {
                string tf = _opt.BuildAutoTtlFilter();
                _ttlHandle = NativeMethods.WinDivertOpen(tf, WinDivertLayer.Network, _opt.Priority, WinDivertFlags.Sniff);
                if (_ttlHandle == NativeMethods.INVALID_HANDLE_VALUE)
                {
                    int terr = Marshal.GetLastWin32Error();
                    Emit("UYARI: Otomatik TTL baslatilamadi (" + terr + "). Sabit TTL (" + _opt.FakeTtl + ") kullanilacak.");
                    _ttlHandle = NativeMethods.INVALID_HANDLE_VALUE;
                }
                else
                {
                    Emit("Otomatik TTL aktif (sunucu SYN-ACK TTL'inden; bilinmiyorsa TTL=" + _opt.FakeTtl + ").");
                    _ttlWorker = new Thread(AutoTtlLoop) { IsBackground = true, Name = "NewWRLDPI-AutoTtl" };
                    _ttlWorker.Start();
                }
            }

            // Gelen sahte RST / HTTP 30x suzme (opsiyonel, M7): dorduncu isleyici.
            // Acilamazsa yalnizca uyari; bolme ve sahte paket etkilenmez.
            if (_opt.DropInjected)
            {
                string rf = _opt.BuildInjectedFilter();
                _rstHandle = NativeMethods.WinDivertOpen(rf, WinDivertLayer.Network, _opt.Priority, WinDivertFlags.None);
                if (_rstHandle == NativeMethods.INVALID_HANDLE_VALUE)
                {
                    int rerr = Marshal.GetLastWin32Error();
                    Emit("UYARI: Gelen sahte RST suzme baslatilamadi (" + rerr + "). TCP bolme yine de calisiyor.");
                    _rstHandle = NativeMethods.INVALID_HANDLE_VALUE;
                }
                else
                {
                    Emit("Gelen sahte RST / HTTP 30x suzme aktif (IPv4, IP kimligi 0-" + PacketUtils.MaxInjectedIpId
                        + ", yalnizca son " + (RecentRequestTable.WindowMs / 1000) + " sn icinde istek gonderilen baglantilar).");
                    _injectWatch = true;
                    _rstWorker = new Thread(InjectedLoop) { IsBackground = true, Name = "NewWRLDPI-Rst" };
                    _rstWorker.Start();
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
            try
            {
                if (_ttlHandle != NativeMethods.INVALID_HANDLE_VALUE)
                    NativeMethods.WinDivertShutdown(_ttlHandle, WinDivertShutdown.Both);
            }
            catch { }
            try
            {
                if (_rstHandle != NativeMethods.INVALID_HANDLE_VALUE)
                    NativeMethods.WinDivertShutdown(_rstHandle, WinDivertShutdown.Both);
            }
            catch { }

            try { if (_worker != null) _worker.Join(2000); } catch { }
            try { if (_quicWorker != null) _quicWorker.Join(2000); } catch { }
            try { if (_ttlWorker != null) _ttlWorker.Join(2000); } catch { }
            try { if (_rstWorker != null) _rstWorker.Join(2000); } catch { }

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
            try
            {
                if (_ttlHandle != NativeMethods.INVALID_HANDLE_VALUE)
                {
                    NativeMethods.WinDivertClose(_ttlHandle);
                    _ttlHandle = NativeMethods.INVALID_HANDLE_VALUE;
                }
            }
            catch { }
            try
            {
                if (_rstHandle != NativeMethods.INVALID_HANDLE_VALUE)
                {
                    NativeMethods.WinDivertClose(_rstHandle);
                    _rstHandle = NativeMethods.INVALID_HANDLE_VALUE;
                }
            }
            catch { }
            _ttlTable.Clear();
            _injectWatch = false;
            _recent.Clear();
            if (_opt.DropInjected)
                Emit("Sahte RST / HTTP 30x: dusurulen " + Interlocked.Read(ref _injectedDropped)
                    + ", denetimden gecip iletilen " + Interlocked.Read(ref _injectedPassed)
                    + " (bunlarin " + Interlocked.Read(ref _injectedNoRequest) + " tanesi imzaya uyup yakin zamanda istek gonderilmemis baglantidan).");
            if (_opt.AutoTtl)
                Emit("Otomatik TTL: kullanilan " + Interlocked.Read(ref _autoTtlUsed)
                    + ", sunucu yakin diye atlanan " + Interlocked.Read(ref _autoTtlSkipped) + ".");
            long partial = Interlocked.Read(ref _partialSend);
            if (partial > 0)
                Emit("Yarim kalan bolunmus gonderim: " + partial + " (orijinal yeniden gonderilmedi; TCP yeniden iletti).");
            Emit("Motor durdu. Islenen: " + Interlocked.Read(ref _processed) + ", bolunen: " + Interlocked.Read(ref _modified)
                + ", sahte: " + Interlocked.Read(ref _faked) + ", coklu segment: " + Interlocked.Read(ref _multiSeg)
                + ", QUIC dusurulen: " + Interlocked.Read(ref _quicDropped));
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

                long processed = Interlocked.Increment(ref _processed);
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

                if ((processed & 0x3F) == 0)
                {
                    var hs = Stats;
                    if (hs != null) hs(processed, Interlocked.Read(ref _modified));
                }
            }

            var hs2 = Stats;
            if (hs2 != null) hs2(Interlocked.Read(ref _processed), Interlocked.Read(ref _modified));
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
                Interlocked.Increment(ref _quicDropped);
            }
        }

        // Otomatik TTL dongusu: SNIFF isleyicisi paketin KOPYASINI verir; gercek
        // paket zaten yoluna devam eder, bu yuzden burada hicbir sey gonderilmez.
        private void AutoTtlLoop()
        {
            int cap = NativeMethods.WINDIVERT_MTU_MAX;
            byte[] packet = new byte[cap];
            byte[] addr = new byte[NativeMethods.WINDIVERT_ADDRESS_SIZE];

            while (_running)
            {
                uint readLen;
                if (!NativeMethods.WinDivertRecv(_ttlHandle, packet, (uint)cap, out readLen, addr))
                {
                    int err = Marshal.GetLastWin32Error();
                    if (!_running) break;
                    if (err == 232) break;   // handle kapaniyor
                    if (err == 122) continue; // yetersiz tampon
                    Thread.Sleep(1);
                    continue;
                }
                try
                {
                    int n = (int)Math.Min(readLen, (uint)cap);
                    _ttlTable.Observe(packet, n, NativeMethods.AddrIPv6(addr), Environment.TickCount);
                }
                catch { }
            }
        }

        // Gelen sahte RST / HTTP 30x dongusu (M7): filtreye uyan paket kullanici modunda
        // PacketUtils.LooksLikeInjectedBlock ile yeniden denetlenir; uyarsa YENIDEN
        // GONDERILMEZ (dusurulur), uymazsa ya da denetim hata verirse degistirilmeden iletilir.
        private void InjectedLoop()
        {
            int cap = NativeMethods.WINDIVERT_MTU_MAX;
            byte[] packet = new byte[cap];
            byte[] addr = new byte[NativeMethods.WINDIVERT_ADDRESS_SIZE];

            while (_running)
            {
                uint readLen;
                if (!NativeMethods.WinDivertRecv(_rstHandle, packet, (uint)cap, out readLen, addr))
                {
                    int err = Marshal.GetLastWin32Error();
                    if (!_running) break;
                    if (err == 232) break;   // handle kapaniyor
                    if (err == 122) continue; // yetersiz tampon
                    Thread.Sleep(1);
                    continue;
                }
                bool drop = false;
                try
                {
                    int n = (int)Math.Min(readLen, (uint)cap);
                    if (PacketUtils.LooksLikeInjectedBlock(packet, n))
                    {
                        // Yalnizca motorun son birkac saniyede ClientHello / HTTP istegi
                        // gonderdigi akis: sonradan gelen gercek RST'lere (Linux
                        // sunucularinda kimlik 0) dokunulmaz.
                        drop = _recent.IsRecent(packet, n, Environment.TickCount);
                        if (!drop) Interlocked.Increment(ref _injectedNoRequest);
                    }
                }
                catch { drop = false; }

                if (drop)
                {
                    Interlocked.Increment(ref _injectedDropped);
                    continue;
                }
                Interlocked.Increment(ref _injectedPassed);
                uint sent;
                NativeMethods.WinDivertSend(_rstHandle, packet, readLen, out sent, addr);
            }
        }

        // TTL yontemli sahte paketin TTL'i. 0 = gonderme (sunucu cok yakin).
        // Otomatik TTL kapaliysa ya da sunucunun SYN-ACK'i gorulmediyse FakeTtl.
        private int ResolveFakeTtl(byte[] packet, int len, ParsedPacket parsed, EngineOptions opt)
        {
            if (!opt.AutoTtl) return opt.FakeTtl;
            int observed;
            if (!_ttlTable.TryGet(packet, len, parsed.IPv6, Environment.TickCount, out observed))
                return opt.FakeTtl;
            int t = AutoTtl.ComputeFakeTtl(observed);
            if (t <= 0)
            {
                Interlocked.Increment(ref _autoTtlSkipped);
                return 0;
            }
            Interlocked.Increment(ref _autoTtlUsed);
            return t;
        }

        // true doner ise paket zaten (bolunerek) gonderilmistir.
        private bool TrySplitAndSend(byte[] packet, int len, byte[] addr)
        {
            bool ipv6 = NativeMethods.AddrIPv6(addr);
            var parsed = PacketUtils.Parse(packet, len, ipv6);
            if (!parsed.IsValid) return false;

            bool isTls443 = parsed.DstPort == 443 && PacketUtils.LooksLikeClientHello(packet, parsed);
            // M6: yalnizca istek satiriyla baslayan segment (Host satirini tasiyan ilk yuk)
            // "istek" sayilir; govde / yukleme verisi only_handshake=1 iken bolunmez.
            bool isHttp80 = parsed.DstPort == 80 && PacketUtils.LooksLikeHttpRequest(packet, parsed);

            // M7 takibi: RST suzme aciksa istegin gonderildigi ani akis tablosuna yaz
            // (bolme / sahte paket uygulansin ya da uygulanmasin). Hata paketi etkilemez.
            if (_injectWatch && (isTls443 || isHttp80))
            {
                try { _recent.Remember(packet, len, Environment.TickCount); } catch { }
            }

            // Cok segmentli ClientHello (M2): SNI'si ilk segmentte olmayan akisi isaretle;
            // devam segmentini SNI uzerinden isle. Kapaliysa tablo bosaltilir.
            var opt = _opt;
            if (!opt.MultiSegment)
            {
                if (_hello.Count > 0) _hello.Clear();
            }
            else if (parsed.DstPort == 443)
            {
                int now = Environment.TickCount;
                if (isTls443)
                {
                    _hello.Remember(packet, parsed, now);
                }
                else
                {
                    int contSni, contNameLen;
                    if (_hello.TryContinue(packet, parsed, now, out contSni, out contNameLen))
                        return SendContinuation(packet, len, addr, parsed, contSni, contNameLen, opt);
                }
            }

            // Yalnizca el sikisma / istek paketlerini isle (opsiyonel).
            if (_opt.OnlyHandshake && !isTls443 && !isHttp80)
                return false;

            // Sahte (decoy) ClientHello ile desync: yalnizca TLS ClientHello icin.
            bool doFake = _opt.FakeDesync && isTls443;

            // Bolme pozisyonlarini belirle.
            var positions = new System.Collections.Generic.List<int>();
            bool hostSplit = false;
            if (isHttp80 && opt.HttpHostSplit)
            {
                // HTTP Host degeri uzerinden (SNI bolmesinin karsiligi): adin basi + ortasi.
                int hostLen;
                int host = PacketUtils.FindHttpHost(packet, parsed, out hostLen);
                if (host > 0)
                {
                    positions.Add(host);
                    if (hostLen >= 2) positions.Add(host + hostLen / 2);
                    hostSplit = true;
                }
            }
            // Host'a gore kesim belirlendiyse SNI / sabit pozisyon aranmaz.
            if (!hostSplit && (_opt.Mode == SplitMode.SniBased || _opt.Mode == SplitMode.Both))
            {
                int sni = PacketUtils.FindSniPosition(packet, parsed);
                if (sni > 0)
                {
                    positions.Add(sni);
                    // SNI'nin hemen oncesine de bir kesim ekleyerek etiketi bol.
                    if (sni + 3 < parsed.PayloadLength) positions.Add(sni + 3);
                }
            }
            else if (!hostSplit && _opt.Mode == SplitMode.SniMid)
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
            if (!hostSplit && positions.Count == 0 && _opt.Mode != SplitMode.SniBased)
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
                return SendSegments(segs);
            }
            else
            {
                // Bolme yok ama sahte gonderildi: gercek paketi oldugu gibi yolla.
                if (!NativeMethods.WinDivertSend(_handle, packet, (uint)len, out sent, addr))
                    return false;
            }

            return true;
        }

        // Bolunmus segmentleri sirayla gonderir (M9). Hicbiri gidemediyse false: cagiran
        // orijinali degistirmeden yollar. En az biri gittiyse true: orijinal yeniden
        // GONDERILMEZ (ayni baytlar bolunmemis halde ikinci kez kabloya cikip DPI'a tam
        // ClientHello gostermesin); eksik kalan parcalari istemcinin TCP'si yeniden iletir.
        private bool SendSegments(System.Collections.Generic.List<Tuple<byte[], int, byte[]>> segs)
        {
            IntPtr h = _handle;
            int ok = PacketUtils.SendUntilFailure(segs, delegate(Tuple<byte[], int, byte[]> sg)
            {
                uint n;
                return NativeMethods.WinDivertSend(h, sg.Item1, (uint)sg.Item2, out n, sg.Item3);
            });
            if (ok <= 0) return false;
            if (ok < segs.Count)
            {
                int err = Marshal.GetLastWin32Error();
                // Yalnizca ilk olay gunluge yazilir (her pakette gunluk tasmasin); toplam Stop'ta.
                if (Interlocked.Increment(ref _partialSend) == 1)
                    Emit("UYARI: bolunmus paketin " + ok + "/" + segs.Count + " parcasi gonderildi, kalani gonderilemedi ("
                        + ErrCode(err) + "). Orijinal yeniden gonderilmedi; eksik kisim TCP tarafindan yeniden iletilecek.");
                return true;
            }
            Interlocked.Increment(ref _modified);
            return true;
        }

        // Cok segmentli ClientHello'nun SNI'yi tasiyan devam segmenti (M2): once
        // secili yontemlerle sahte devam segment(ler)i, sonra SNI uzerinden bolunmus
        // gercek segment. Hicbir sey uygulanamazsa false (paket degismeden gider).
        // Gercek segment hic gonderilemezse de false: cagiran orijinali yeniden yollar;
        // bir kismi gittiyse orijinal yeniden gonderilmez (SendSegments, M9).
        private bool SendContinuation(byte[] packet, int len, byte[] addr, ParsedPacket parsed,
            int sniPos, int nameLen, EngineOptions opt)
        {
            var positions = new System.Collections.Generic.List<int>();
            if (opt.Mode == SplitMode.SniBased || opt.Mode == SplitMode.Both)
            {
                positions.Add(sniPos);       // 0 ise Split tarafindan atlanir
                positions.Add(sniPos + 3);
            }
            else if (opt.Mode == SplitMode.SniMid && nameLen >= 2)
            {
                positions.Add(sniPos + nameLen / 2);
            }

            var segs = PacketUtils.Split(packet, len, addr, parsed, positions);
            bool doFake = opt.FakeDesync && opt.FakeMethods != FakeMethod.None;
            if (!doFake && (segs == null || segs.Count < 2))
                return false;

            if (doFake)
            {
                FakeMethod[] order = { FakeMethod.Ttl, FakeMethod.BadChecksum, FakeMethod.BadSeq, FakeMethod.Md5Sig, FakeMethod.NoAck };
                foreach (var m in order)
                {
                    if ((opt.FakeMethods & m) == 0) continue;
                    int ttl = opt.FakeTtl;
                    if (m == FakeMethod.Ttl)
                    {
                        ttl = ResolveFakeTtl(packet, len, parsed, opt);
                        if (ttl <= 0) continue;   // sunucu cok yakin: TTL'li sahte paket ulasirdi
                    }
                    var fake = PacketUtils.BuildFakeSegment(packet, len, addr, parsed, ttl, m, sniPos, nameLen);
                    if (fake == null) continue;
                    uint fs;
                    NativeMethods.WinDivertSend(_handle, fake.Item1, (uint)fake.Item2, out fs, fake.Item3);
                    Interlocked.Increment(ref _faked);
                }
            }

            uint sent;
            if (segs != null && segs.Count >= 2)
            {
                if (opt.ReverseFrag) segs.Reverse();
                if (!SendSegments(segs)) return false;
            }
            else
            {
                if (!NativeMethods.WinDivertSend(_handle, packet, (uint)len, out sent, addr))
                    return false;
            }
            Interlocked.Increment(ref _multiSeg);
            return true;
        }

        // Yontem secili degilse veya SNI bulunamadiysa hicbir sey gondermez.
        private void SendFake(byte[] packet, int len, byte[] addr, ParsedPacket parsed, FakeMethod method)
        {
            var opt = _opt;
            if ((opt.FakeMethods & method) == 0) return;
            int ttl = opt.FakeTtl;
            if (method == FakeMethod.Ttl)
            {
                ttl = ResolveFakeTtl(packet, len, parsed, opt);
                if (ttl <= 0) return;   // sunucu cok yakin: TTL'li sahte paket ulasirdi
            }
            var fake = PacketUtils.BuildFakeClientHello(packet, len, addr, parsed, ttl, method);
            if (fake == null) return;
            uint sent;
            NativeMethods.WinDivertSend(_handle, fake.Item1, (uint)fake.Item2, out sent, fake.Item3);
            Interlocked.Increment(ref _faked);
        }

        // WinDivert'i acar. Onceki calismadan kalma surucu / WFP nesneleri yuzunden
        // gecici hata alinirsa birkac kez dener; duzelmezse bos duran eski surucuyu
        // durdurup (sc stop WinDivert) yeniden yukletir. Kalici hatada istisna firlatir.
        private IntPtr OpenWithRecovery(string filter, short priority)
        {
            int err = 0;
            for (int attempt = 1; attempt <= 7; attempt++)
            {
                IntPtr h = NativeMethods.WinDivertOpen(filter, WinDivertLayer.Network, priority, WinDivertFlags.None);
                if (h != NativeMethods.INVALID_HANDLE_VALUE)
                {
                    if (attempt > 1) Emit("WinDivert " + attempt + ". denemede acildi.");
                    return h;
                }
                err = Marshal.GetLastWin32Error();
                if (!IsTransientOpenError(err)) break;

                Emit("WinDivert acilamadi (" + ErrCode(err) + "), yeniden deneniyor (" + attempt + "/7)...");
                if (attempt == 3)
                {
                    // Tek ornek kilidi sayesinde bu noktada baska bir NewWRLDPI motoru
                    // calismiyor; surucuyu kullanan baska bir arac varsa durdurma
                    // zaten basarisiz olur ve surucu yerinde kalir.
                    Emit("Onceki calismadan kalan WinDivert surucusu durduruluyor (sc stop WinDivert)...");
                    RunSc("stop WinDivert");
                    Thread.Sleep(2000);
                }
                else
                {
                    Thread.Sleep(800);
                }
            }
            throw new InvalidOperationException(DescribeOpenError(err) + DriverDiagnostics());
        }

        // Windows Filtreleme Platformu (0x8032xxxx) ve surucu servisinin gecis
        // durumlarindan kaynaklanan, yeniden denemeyle gecebilen hatalar.
        private static bool IsTransientOpenError(int err)
        {
            if ((unchecked((uint)err) >> 16) == 0x8032) return true;
            switch (err)
            {
                case 31:    // ERROR_GEN_FAILURE
                case 170:   // ERROR_BUSY
                case 1056:  // ERROR_SERVICE_ALREADY_RUNNING
                case 1061:  // ERROR_SERVICE_CANNOT_ACCEPT_CTRL
                case 1072:  // ERROR_SERVICE_MARKED_FOR_DELETE
                    return true;
                default:
                    return false;
            }
        }

        private static string ErrCode(int err)
        {
            return err < 0 ? "0x" + unchecked((uint)err).ToString("X8") : err.ToString();
        }

        private static string RunSc(string args)
        {
            try
            {
                var psi = new System.Diagnostics.ProcessStartInfo("sc.exe", args)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };
                using (var p = System.Diagnostics.Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(10000);
                    return o;
                }
            }
            catch (Exception ex) { return "sc calistirilamadi: " + ex.Message; }
        }

        // Hata mesajina eklenen kisa surucu durumu (uzaktan teshis icin).
        internal static string DriverDiagnostics()
        {
            var sb = new System.Text.StringBuilder();
            foreach (string args in new string[] { "query WinDivert", "qc WinDivert" })
            {
                foreach (string raw in RunSc(args).Split('\n'))
                {
                    string line = raw.Trim();
                    if (line.Length == 0) continue;
                    if (line.IndexOf("STATE", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        line.IndexOf("BINARY_PATH_NAME", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        line.IndexOf("FAILED", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        sb.Append(" | ").Append(line);
                    }
                }
            }
            return sb.Length > 0 ? "  [WinDivert surucusu" + sb + "]" : "";
        }

        private static string DescribeOpenError(int err)
        {
            if ((unchecked((uint)err) >> 16) == 0x8032)
            {
                return "WinDivert acilamadi: Windows Filtreleme Platformu hatasi " + ErrCode(err) + ". "
                    + "Onceki calismadan kalan surucu ya da baska bir WinDivert araci (GoodbyeDPI, zapret, bazi VPN'ler) "
                    + "cakisiyor. Diger araclari kapatin; duzelmezse BILGISAYARI YENIDEN BASLATIP tekrar deneyin.";
            }
            switch (err)
            {
                case 5: return "Erisim engellendi (5): Programi Yonetici olarak calistirin.";
                case 2: return "WinDivert surucu dosyalari bulunamadi (2): WinDivert.dll / WinDivert64.sys exe yaninda olmali.";
                case 87: return "Gecersiz filtre/parametre (87).";
                case 577: return "Surucu imzasi dogrulanamadi (577).";
                case 654: return "Uyumsuz WinDivert surucusu yuklu (654): sistemi yeniden baslatmayi deneyin.";
                case 1275: return "Surucu guvenlik yazilimi tarafindan engellendi (1275).";
                case 1753: return "Base Filtering Engine servisi devre disi (1753): BFE servisini baslatin.";
                case 1072: return "WinDivert surucu servisi silinmek uzere isaretli (1072): bilgisayari yeniden baslatin.";
                default: return "WinDivert acilamadi. Hata kodu: " + ErrCode(err);
            }
        }

        public void Dispose() { Stop(); }
    }
}
