// NewWRLDDPI - Motor ayarlari ve ISP profilleri
using System;
using System.Collections.Generic;

namespace NewWRLDDPI
{
    // Bolme pozisyonunun nasil secilecegi.
    internal enum SplitMode
    {
        FixedPositions = 0, // sabit yuk-ici pozisyonlar (ornegin {1})
        SniBased = 1,       // TLS ClientHello icindeki SNI uzerinden
        Both = 2            // once SNI, bulunamazsa sabit pozisyonlar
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

        // WinDivert isleyici onceligi (daha yuksek = daha once). 0 = varsayilan.
        public short Priority = 0;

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
            return "outbound and ip and tcp and tcp.PayloadLength > 0 and " + portPart;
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
                    o.Mode = SplitMode.Both;
                    o.FixedSplitPositions = new List<int> { 1, 3 };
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
    }
}
