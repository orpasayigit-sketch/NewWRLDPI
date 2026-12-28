// NewWRLDPI - Motor ayarlari ve ISP profilleri
using System;
using System.Collections.Generic;

namespace NewWRLDPI
{
    // Bolme pozisyonunun nasil secilecegi.
    internal enum SplitMode
    {
        FixedPositions = 0, // sabit yuk-ici pozisyonlar (ornegin {1})
        SniBased = 1,       // TLS ClientHello icindeki SNI uzerinden
        Both = 2,           // once SNI, bulunamazsa sabit pozisyonlar
        SniMid = 3          // 1. bayt + alan adinin ORTASI (SNI yoksa sabit pozisyonlar)
    }

    // Sahte (decoy) ClientHello'nun sunucuya ulasmamasi / sunucuca atilmasi icin
    // kullanilan yontem(ler). Birden fazlasi secilirse her biri icin AYRI bir
    // sahte paket gonderilir (GoodbyeDPI'daki gibi).
    [Flags]
    internal enum FakeMethod
    {
        None = 0,
        Ttl = 1,         // dusuk TTL: paket yolda olur (TTL yanlissa sunucuya ulasip baglantiyi bozabilir)
        BadSeq = 2,      // gecmis SEQ/ACK: sunucu pencere disi diye atar (TTL'den bagimsiz)
        BadChecksum = 4, // hatali TCP saglama toplami: sunucu atar (TTL'den bagimsiz)
        Md5Sig = 8,      // TCP MD5 imza secenegi (RFC 2385): anahtarsiz sunucu atar, DPI kabul eder
        NoAck = 16       // ACK bayragi yok: kurulu baglantida sunucu atar
    }

    internal sealed class EngineOptions
    {
        // Hangi hedef portlar islenecek (varsayilan: HTTPS 443 + HTTP 80).
        public List<int> Ports = new List<int> { 80, 443 };

        // Sabit bolme pozisyonlari (yuk ici). SNI bulunamazsa / FixedPositions modunda.
        public List<int> FixedSplitPositions = new List<int> { 1 };

        public SplitMode Mode = SplitMode.Both;

        // Yalnizca TLS ClientHello / HTTP istek paketlerini isle (performans icin).
        // Kapaliysa porttaki ilk yuk tasiyan tum paketler bolunur.
        public bool OnlyHandshake = true;

        // QUIC'i (giden UDP 443) dusur. Discord/Roblox gibi uygulamalar genelde
        // once QUIC dener; QUIC'te SNI engeli oldugunda baglanamazlar. UDP 443
        // dusurulunce uygulama TCP+TLS'e geri doner ve bolme teknigi devreye girer.
        // Not: Yalnizca UDP 443 dusurulur; sesli sohbet (farkli UDP portlari) etkilenmez.
        public bool BlockQuic = true;

        // Sahte paket (TTL) desync: gercek ClientHello'dan ONCE, ayni TCP sira
        // numarasiyla ama SNI'si degistirilmis ve DUSUK TTL'li sahte bir ClientHello
        // gonderilir. Sahte paket DPI'a ulasir ama dusuk TTL yuzunden sunucuya
        // varmadan yolda olur; DPI akisi yanlis SNI ile isaretler, ardindan gelen
        // gercek (bolunmus) ClientHello'yu artik engellemez. TTNET/Turk Telekom gibi
        // segmentleri birlestiren DPI'lar icin segment bolme tek basina yetmez; bu sart.
        public bool FakeDesync = true;

        // Sahte paketin TTL degeri. DPI'a ulasip sunucuya ulasmayacak kadar: ~3-8.
        public int FakeTtl = 5;

        // Otomatik TTL (M3): sunucunun SYN-ACK TTL'inden atlama sayisini tahmin edip
        // TTL yontemli sahte paketin TTL'ini ona gore sec (AutoTtl). Sunucu cok
        // yakinsa TTL'li sahte paket atlanir; SYN-ACK gorulmemisse FakeTtl kullanilir.
        // Yalnizca 'ttl' yontemini etkiler. Yeni: varsayilan KAPALI (config.ini: auto_ttl=1).
        public bool AutoTtl = false;

        // Sahte paketin hangi yontem(ler)le "zararsiz" kilinacagi. Sabit TTL her
        // hatta guvenli degildir: sunucu FakeTtl atlamadan yakinsa sahte paket
        // sunucuya ulasir ve el sikismayi bozar (Vodafone'da Discord uygulamasinin
        // acilmamasi). BadSeq/BadChecksum mesafeden bagimsizdir.
        public FakeMethod FakeMethods = FakeMethod.Ttl;

        // Bolunmus segmentleri ters sirada gonder (once son parca). Sirali
        // birlestirme yapan DPI'lari sasirtir; sunucu TCP geregi dogru toplar.
        public bool ReverseFrag = false;

        // IPv6 TCP baglantilarini da isle. WinDivert filtresinde "ip" yalnizca IPv4
        // demektir; bu kapaliyken IPv6 uzerinden giden ClientHello'lar hic yakalanmaz
        // (DoH AAAA kayitlarini da cozdugu icin IPv6'li hatlarda baglantilar
        // korumasiz gider). Uzanti basligi tasiyan IPv6 paketleri ayristirilamaz ve
        // oldugu gibi gecirilir. Yeni: varsayilan KAPALI (config.ini: ipv6=1).
        public bool HandleIPv6 = false;

        // Cok segmentli ClientHello (M2): SNI ilk TCP segmentinde degilse (orn.
        // Chrome'un ML-KEM'li ~1,7 KB ClientHello'su) akisi kisa sure izleyip devam
        // segmentini SNI uzerinden boler ve ona da sahte paket gonderir. Kapaliyken
        // devam segmenti oldugu gibi gider (eski davranis). Yeni: varsayilan KAPALI
        // (config.ini: multi_segment=1).
        public bool MultiSegment = false;

        // HTTP (port 80) istegini Host basligi degerinin uzerinden bol (M6): kesimler
        // alan adinin basina ve ortasina duser (SNI bolmesinin HTTP karsiligi). Host
        // bulunamazsa ya da kapaliyken eski davranis: SNI'siz pakette sabit pozisyonlar
        // ('sni' modunda HTTP bolunmez). Yeni: varsayilan KAPALI (config.ini: http_host_split=1).
        public bool HttpHostSplit = false;

        // Gelen sahte RST / HTTP 30x suzme (M7): DPI'in sunucu adina enjekte ettigi
        // (IPv4 kimligi 0..15) RST ve port 80 yonlendirmelerini dusur; gercek sunucu
        // yaniti gelirse baglanti surer. Yalnizca IPv4. Gercek bir sunucu da kucuk
        // kimlik kullaniyorsa onun RST'si dusurulur (baglanti zaman asimina kadar bekler).
        // Yeni: varsayilan KAPALI (config.ini: drop_injected=1).
        public bool DropInjected = false;

        // WinDivert isleyici onceligi (daha yuksek = daha once). 0 = varsayilan.
        public short Priority = 0;

        // Roblox relay acikken: relay'in KENDI giden TLS'ini motor BOLMEMELI, yoksa sahte
        // paket enjeksiyonu relay'in sahte-SNI el sikismasini bozar ("SSPI cagrisi basarisiz").
        // Bu bayrak loopback'i (127/8; relay sunucu tarafi) ve Roblox IP araligini
        // (128.116/16; relay'in cikisi) filtreden cikarir. Aralik SniTools.DefaultRanges ile ayni.
        public bool ExcludeRelayTraffic = false;

        // Profil adi (yalnizca bilgi/log amacli).
        public string ProfileName = "Genel";

        // Yakalama filtresi dizesini WinDivert filtre dilinde uret.
        public string BuildFilter()
        {
            // outbound and tcp and payload var ve port listesinde
            var portConds = new List<string>();
            foreach (int p in Ports)
                portConds.Add("tcp.DstPort == " + p);
            string portPart = portConds.Count > 0 ? "(" + string.Join(" or ", portConds) + ")" : "tcp";
            string ipPart = HandleIPv6 ? "(ip or ipv6)" : "ip";
            string filter = "outbound and " + ipPart + " and tcp and tcp.PayloadLength > 0 and " + portPart;
            if (ExcludeRelayTraffic)
            {
                // Relay'in KENDI giden trafigini filtreden cikar. ONEMLI: WinDivert 2.x filtre dili
                // "not (ip.DstAddr >= A and ip.DstAddr <= B)" ve CIDR ("A/8") bicimlerini REDDEDER
                // (WinDivertHelperCompileFilter ile dogrulandi: hata 87 -> motor hic acilmaz). Araligi
                // DIŞLAMAK icin De Morgan esdegeri tek-parantez bicimi derlenir:
                //   not (x >= A and x <= B)  ==  (x < A or x > B)
                // 127/8: relay sunucu tarafi (loopback). 128.116/16: relay'in Roblox cikisi (SniTools
                // araligiyla ayni). 104.16.248.249: relay'in DoH cozumleme ucu (TlsRelay.ResolveDoh) ->
                // bolunmesin ki cozumleme hizli/dogru olsun; yoksa her ad icin 4 sn DoH-hatasi + UDP yedegi.
                //
                // M13: WinDivert'te paketin tasimadigi katmanin alanina yapilan karsilastirma
                // (IPv6 pakette ip.DstAddr) operatorden bagimsiz YANLIS doner; dislama kosulsuz
                // eklenirse ipv6=1 iken tum IPv6 paketleri filtreden duser. Bu yuzden IPv4
                // dislamasi yalnizca IPv4 dalina uygulanir; IPv6'da yalnizca loopback (::1)
                // dislanir (relay yalnizca IPv4 loopback'te dinler ve IPv4 ile cikar).
                string v4Exclude = "(ip.DstAddr < 127.0.0.0 or ip.DstAddr > 127.255.255.255)"
                                 + " and (ip.DstAddr < 128.116.0.0 or ip.DstAddr > 128.116.255.255)"
                                 + " and ip.DstAddr != 104.16.248.249";
                if (HandleIPv6)
                    filter += " and ((ipv6 and ipv6.DstAddr != ::1) or (ip and " + v4Exclude + "))";
                else
                    filter += " and " + v4Exclude;
            }
            return filter;
        }

        // Otomatik TTL icin sunucudan gelen SYN-ACK'leri yalnizca dinleme (sniff) filtresi.
        public string BuildAutoTtlFilter()
        {
            var portConds = new List<string>();
            foreach (int p in Ports)
                portConds.Add("tcp.SrcPort == " + p);
            string portPart = portConds.Count > 0 ? "(" + string.Join(" or ", portConds) + ")" : "tcp";
            string ipPart = HandleIPv6 ? "(ip or ipv6)" : "ip";
            return "inbound and " + ipPart + " and tcp and tcp.Syn and tcp.Ack and " + portPart;
        }

        // Gelen sahte RST / HTTP 30x icin filtre (M7). PacketUtils.LooksLikeInjectedBlock
        // ile ayni kosullar; eslesen paket kullanici modunda bir kez daha denetlenir.
        // Not: ">=" / "<=" ve "not (...)" kullanilmaz (bkz. BuildFilter); aralik
        // dislamasi De Morgan bicimiyle yazilir. Payload baytlari ondalik: H T T P / 3 0.
        public string BuildInjectedFilter()
        {
            return "inbound and ip and tcp and ip.Id < " + (PacketUtils.MaxInjectedIpId + 1)
                + " and (tcp.SrcPort == 443 or tcp.SrcPort == 80)"
                + " and (tcp.Rst or (tcp.SrcPort == 80 and tcp.PayloadLength > 10"
                + " and tcp.Payload[0] == 72 and tcp.Payload[1] == 84 and tcp.Payload[2] == 84"
                + " and tcp.Payload[3] == 80 and tcp.Payload[9] == 51 and tcp.Payload[10] == 48))"
                + " and (ip.SrcAddr < 10.0.0.0 or ip.SrcAddr > 10.255.255.255)"
                + " and (ip.SrcAddr < 127.0.0.0 or ip.SrcAddr > 127.255.255.255)"
                + " and (ip.SrcAddr < 169.254.0.0 or ip.SrcAddr > 169.254.255.255)"
                + " and (ip.SrcAddr < 172.16.0.0 or ip.SrcAddr > 172.31.255.255)"
                + " and (ip.SrcAddr < 192.168.0.0 or ip.SrcAddr > 192.168.255.255)";
        }

        // QUIC dusurme icin filtre (giden UDP 443, IPv4 + IPv6).
        public string BuildQuicFilter()
        {
            return "outbound and udp and udp.DstPort == 443";
        }

        // Bilinen ISP'ler icin hazir profiller. Turkiye'deki saglayicilarda
        // genelde ayni teknikler ise yarar; farklar varsayilan bolme stratejisinde.
        public static EngineOptions ForProfile(string name)
        {
            var o = new EngineOptions { ProfileName = name };
            switch ((name ?? "").Trim().ToLowerInvariant())
            {
                case "turkcell":
                case "superonline":
                    o.Mode = SplitMode.Both;
                    o.FixedSplitPositions = new List<int> { 1, 2 };
                    break;

                case "turk telekom":
                case "türk telekom":
                case "ttnet":
                    o.Mode = SplitMode.Both;
                    o.FixedSplitPositions = new List<int> { 1 };
                    break;

                case "vodafone":
                    // GoodbyeDPI varsayilan modu (-9) esdegeri: TTL'siz sahte paket
                    // (hatali SEQ + hatali saglama), ters sirali bolme, pozisyon 2.
                    o.Mode = SplitMode.Both;
                    o.FixedSplitPositions = new List<int> { 2 };
                    o.FakeMethods = FakeMethod.BadSeq | FakeMethod.BadChecksum;
                    o.ReverseFrag = true;
                    break;

                case "turknet":
                case "türknet":
                    o.Mode = SplitMode.SniBased;
                    o.FixedSplitPositions = new List<int> { 1 };
                    break;

                default: // Genel / bilinmeyen
                    o.Mode = SplitMode.Both;
                    o.FixedSplitPositions = new List<int> { 1 };
                    break;
            }
            return o;
        }

        public static string[] KnownProfiles =
        {
            "Genel", "Turkcell", "Türk Telekom", "Vodafone", "Turknet"
        };

        // FakeMethod <-> config.ini metni ("ttl", "seq", "chksum"; virgulle birlesir).
        public static string FakeMethodsToString(FakeMethod m)
        {
            var parts = new List<string>();
            if ((m & FakeMethod.Ttl) != 0) parts.Add("ttl");
            if ((m & FakeMethod.BadSeq) != 0) parts.Add("seq");
            if ((m & FakeMethod.BadChecksum) != 0) parts.Add("chksum");
            if ((m & FakeMethod.Md5Sig) != 0) parts.Add("md5");
            if ((m & FakeMethod.NoAck) != 0) parts.Add("noack");
            return string.Join(",", parts.ToArray());
        }

        // Taninmayan/bos metinde null doner (cagiran profil varsayilanini kullanir).
        public static FakeMethod? ParseFakeMethods(string s)
        {
            FakeMethod m = FakeMethod.None;
            foreach (var part in (s ?? "").Split(','))
            {
                switch (part.Trim().ToLowerInvariant())
                {
                    case "ttl": m |= FakeMethod.Ttl; break;
                    case "seq": m |= FakeMethod.BadSeq; break;
                    case "chksum": m |= FakeMethod.BadChecksum; break;
                    case "md5": m |= FakeMethod.Md5Sig; break;
                    case "noack": m |= FakeMethod.NoAck; break;
                }
            }
            if (m == FakeMethod.None) return null;
            return m;
        }

        // SplitMode <-> config.ini metni.
        public static string SplitModeToString(SplitMode m)
        {
            switch (m)
            {
                case SplitMode.FixedPositions: return "fixed";
                case SplitMode.SniBased: return "sni";
                case SplitMode.SniMid: return "snimid";
                default: return "both";
            }
        }

        // Taninmayan/bos metinde null doner (cagiran profil varsayilanini kullanir).
        public static SplitMode? ParseSplitMode(string s)
        {
            switch ((s ?? "").Trim().ToLowerInvariant())
            {
                case "fixed": return SplitMode.FixedPositions;
                case "sni": return SplitMode.SniBased;
                case "snimid": return SplitMode.SniMid;
                case "both": return SplitMode.Both;
                default: return null;
            }
        }

        // Stratejinin tek satirlik ozeti (log / tarama raporu icin).
        public string Describe()
        {
            string fm = FakeDesync ? FakeMethodsToString(FakeMethods) : "";
            if (fm.Length == 0) fm = "yok";
            if (FakeDesync && (FakeMethods & FakeMethod.Ttl) != 0) fm += AutoTtl ? " (TTL=oto, yedek " + FakeTtl + ")" : " (TTL=" + FakeTtl + ")";
            return "bolme=" + SplitModeToString(Mode)
                + " [" + string.Join(",", FixedSplitPositions) + "]"
                + (ReverseFrag ? " ters" : "")
                + "  sahte=" + fm
                + (HandleIPv6 ? "  ipv6" : "")
                + (MultiSegment ? "  coklu-segment" : "")
                + (HttpHostSplit ? "  http-host" : "")
                + (DropInjected ? "  rst-suz" : "");
        }
    }
}
