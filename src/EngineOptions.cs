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
