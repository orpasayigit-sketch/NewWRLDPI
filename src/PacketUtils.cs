// NewWRLDPI - Paket ayristirma ve TCP segment bolme yardimcilari
//
// Bu dosyanin tek islevi: yakalanan giden bir TCP segmentini, icerigi
// degistirmeden birden fazla gecerli TCP segmentine bolmek. Alici taraf
// bunlari standart TCP yeniden birlestirme ile sorunsuz toplar; tek bir
// pakette tum veriyi (ornegin TLS ClientHello icindeki sunucu adini)
// aramaya dayali basit DPI eslestiricileri ise eslesmeyi kaciirir.
//
// Not: Icerik hicbir sekilde sahtelestirilmez; yalnizca TCP akis sinirlari
// yeniden cizilir. Bu, sansur asma araclarinda (GoodbyeDPI, zapret vb.)
// "fragmentation / segmentation" olarak bilinen standart, zararsiz tekniktir.
using System;
using System.Collections.Generic;

namespace NewWRLDPI
{
    // Yakalanan paketin ayristirilmis gorunumu.
    internal struct ParsedPacket
    {
        public bool IsValid;       // TCP yuku olan, bolunebilir bir paket mi
        public bool IPv6;
        public int IpHeaderLen;    // IP basligi (bayt)
        public int TcpHeaderLen;   // TCP basligi + secenekler (bayt)
        public int PayloadOffset;  // yukun paket icindeki baslangici
        public int PayloadLength;  // TCP yuk uzunlugu
        public uint Seq;           // TCP sira numarasi (host sirasinda)
        public int DstPort;
    }

    internal static class PacketUtils
    {
        private static ushort ReadU16(byte[] b, int o)
        {
            return (ushort)((b[o] << 8) | b[o + 1]);
        }
        private static uint ReadU32(byte[] b, int o)
        {
            return (uint)((b[o] << 24) | (b[o + 1] << 16) | (b[o + 2] << 8) | b[o + 3]);
        }

        private static void WriteU16(byte[] b, int o, ushort v)
        {
            b[o] = (byte)(v >> 8);
            b[o + 1] = (byte)v;
        }
        private static void WriteU32(byte[] b, int o, uint v)
        {
            b[o] = (byte)(v >> 24);
            b[o + 1] = (byte)(v >> 16);
            b[o + 2] = (byte)(v >> 8);
            b[o + 3] = (byte)v;
        }

        // Paketi ayristir. TCP yuku yoksa veya desteklenmeyen bir yapi varsa
        // IsValid=false doner (bu durumda paket oldugu gibi geri gonderilir).
        public static ParsedPacket Parse(byte[] packet, int len, bool ipv6)
        {
            var p = new ParsedPacket { IsValid = false, IPv6 = ipv6 };
            if (len < 20) return p;

            int ipHdr;
            int protocol;
            int totalLen;

            if (!ipv6)
            {
                int version = packet[0] >> 4;
                if (version != 4) return p;
                ipHdr = (packet[0] & 0x0F) * 4;
                if (ipHdr < 20 || ipHdr > len) return p;
                protocol = packet[9];
                totalLen = ReadU16(packet, 2);
            }
            else
            {
                int version = packet[0] >> 4;
                if (version != 6 || len < 40) return p;
                ipHdr = 40;
                protocol = packet[6]; // Next Header; yalnizca dogrudan TCP destekli
                totalLen = 40 + ReadU16(packet, 4);
            }

            if (protocol != 6) return p;                 // yalnizca TCP
            if (totalLen > len) totalLen = len;          // guvenli siniri koru
            if (ipHdr + 20 > totalLen) return p;

            int tcpOff = ipHdr;
            int dataOffset = ((packet[tcpOff + 12] >> 4) & 0x0F) * 4;
            if (dataOffset < 20 || tcpOff + dataOffset > totalLen) return p;

            int payloadOffset = tcpOff + dataOffset;
            int payloadLen = totalLen - payloadOffset;
            if (payloadLen <= 0) return p;

            p.IsValid = true;
            p.IpHeaderLen = ipHdr;
            p.TcpHeaderLen = dataOffset;
            p.PayloadOffset = payloadOffset;
            p.PayloadLength = payloadLen;
            p.Seq = ReadU32(packet, tcpOff + 4);
            p.DstPort = ReadU16(packet, tcpOff + 2);
            return p;
        }

        // Bir baytin TLS ClientHello olup olmadigina dair kaba kontrol:
        // kayit tipi 0x16 (Handshake) + surum 0x03 .. ve el sikisma tipi 0x01.
        public static bool LooksLikeClientHello(byte[] packet, ParsedPacket p)
        {
            int o = p.PayloadOffset;
            if (p.PayloadLength < 6) return false;
            return packet[o] == 0x16 && packet[o + 1] == 0x03 && packet[o + 5] == 0x01;
        }

        // TLS ClientHello icindeki SNI (server_name) uzantisinin yuk-ici ofsetini bul.
        // Bulunamazsa -1 doner. Amac: bolmeyi tam sunucu adinin uzerine denk getirmek.
        public static int FindSniPosition(byte[] packet, ParsedPacket p)
        {
            try
            {
                int baseOff = p.PayloadOffset;
                int end = baseOff + p.PayloadLength;
                int o = baseOff + 5;            // TLS kayit basligini atla
                if (o + 4 > end) return -1;
                o += 4;                          // handshake tipi(1)+uzunluk(3)
                o += 2;                           // client_version
                o += 32;                          // random
                if (o >= end) return -1;
                int sidLen = packet[o]; o += 1 + sidLen;              // session id
                if (o + 2 > end) return -1;
                int csLen = ReadU16(packet, o); o += 2 + csLen;        // cipher suites
                if (o + 1 > end) return -1;
                int cmLen = packet[o]; o += 1 + cmLen;                 // compression
                if (o + 2 > end) return -1;
                int extTotal = ReadU16(packet, o); o += 2;
                int extEnd = Math.Min(end, o + extTotal);
                while (o + 4 <= extEnd)
                {
                    int extType = ReadU16(packet, o);
                    int extLen = ReadU16(packet, o + 2);
                    int extBody = o + 4;
                    if (extType == 0x0000) // server_name
                    {
                        // extBody: list_len(2) + name_type(1) + name_len(2) + name...
                        int namePos = extBody + 5;
                        if (namePos < end) return namePos - baseOff; // yuk-ici ofset
                        return -1;
                    }
                    o = extBody + extLen;
                }
            }
            catch { }
            return -1;
        }

        // Paketi, verilen yuk-ici pozisyonlarda birden fazla gecerli TCP
        // segmentine bol. 'addr' her segment icin kopyalanir ve saglama
        // toplamlari WinDivert yardimcisi ile yeniden hesaplanir.
        //
        // Donen her oge: (paket baytlari, uzunluk, addr baytlari).
        public static List<Tuple<byte[], int, byte[]>> Split(
            byte[] packet, int len, byte[] addr, ParsedPacket p, IList<int> positions)
        {
            var result = new List<Tuple<byte[], int, byte[]>>();

            // Gecerli, artan, benzersiz, 0 < pos < payloadLen pozisyonlari sec.
            var cuts = new List<int>();
            foreach (int pos in positions)
                if (pos > 0 && pos < p.PayloadLength && !cuts.Contains(pos))
                    cuts.Add(pos);
            cuts.Sort();

            if (cuts.Count == 0) return null; // bolme yok -> cagiran orijinali gonderir

            int headerLen = p.PayloadOffset;      // IP + TCP basligi
            int start = 0;                         // yuk-ici baslangic
            var boundaries = new List<int>(cuts) { p.PayloadLength };

            foreach (int boundary in boundaries)
            {
                int segPayload = boundary - start;
                int segLen = headerLen + segPayload;
                var seg = new byte[segLen];

                // Baslik (IP+TCP) kopyala, sonra ilgili yuk dilimini ekle.
                Array.Copy(packet, 0, seg, 0, headerLen);
                Array.Copy(packet, p.PayloadOffset + start, seg, headerLen, segPayload);

                // IP toplam uzunlugu / IPv6 payload length guncelle.
                if (!p.IPv6)
                    WriteU16(seg, 2, (ushort)segLen);
                else
                    WriteU16(seg, 4, (ushort)(segLen - 40));

                // TCP sira numarasini kaydir.
                uint seq = p.Seq + (uint)start;
                WriteU32(seg, p.IpHeaderLen + 4, seq);

                // Saglama toplamlarini sifirla (yardimci yeniden hesaplar).
                var segAddr = (byte[])addr.Clone();
                NativeMethods.WinDivertHelperCalcChecksums(seg, (uint)segLen, segAddr, 0);

                result.Add(Tuple.Create(seg, segLen, segAddr));
                start = boundary;
            }

            return result;
        }

        // Sahte (decoy) ClientHello uret: gercek paketin kopyasi, ama SNI alan adi
        // zararsiz dolgu ile degistirilmis ve IP TTL (IPv6 hop limit) dusuk.
        // Dusuk TTL yuzunden sunucuya ulasmaz; yalnizca yoldaki DPI gorur ve akisi
        // yanlis SNI ile isaretler. Saglama toplamlari gecerli hesaplanir (DPI kabul etsin).
        // SNI bulunamazsa null doner (desync uygulanmaz).
        //
        // 'method' TEK bir yontem olmalidir; sahte paketin sunucuda etkisiz kalmasini
        // o saglar:
        //   Ttl         -> dusuk TTL, yolda olur (ttl parametresi kullanilir)
        //   BadSeq      -> SEQ 10000, ACK 66000 geriye cekilir; sunucu pencere disi atar
        //   BadChecksum -> TCP saglama toplami bilerek 1 eksik; sunucu atar
        // BadSeq/BadChecksum'da TTL'e dokunulmaz (mesafeden bagimsiz, daha guvenli).
        public static Tuple<byte[], int, byte[]> BuildFakeClientHello(
            byte[] packet, int len, byte[] addr, ParsedPacket p, int ttl)
        {
            // Eski imza: yalnizca dusuk TTL yontemi.
            return BuildFakeClientHello(packet, len, addr, p, ttl, FakeMethod.Ttl);
        }

        public static Tuple<byte[], int, byte[]> BuildFakeClientHello(
            byte[] packet, int len, byte[] addr, ParsedPacket p, int ttl, FakeMethod method)
        {
            int sniRel = FindSniPosition(packet, p);
            if (sniRel <= 0) return null;

            int total = p.PayloadOffset + p.PayloadLength;
            if (total > len) total = len;
            var fake = new byte[total];
            Array.Copy(packet, 0, fake, 0, total);

            int namePos = p.PayloadOffset + sniRel;       // alan adi baytlarinin baslangici
            int nameLen = ReadU16(packet, namePos - 2);    // name_len (namePos'tan hemen once)
            for (int i = 0; i < nameLen && namePos + i < total; i++)
                fake[namePos + i] = (byte)'a';             // SNI -> "aaaa..." (engelli degil)

            int tcpOff = p.IpHeaderLen;

            if (method == FakeMethod.Ttl)
            {
                if (ttl < 1) ttl = 1;
                if (ttl > 64) ttl = 64;
                if (!p.IPv6) fake[8] = (byte)ttl;          // IPv4 TTL
                else fake[7] = (byte)ttl;                   // IPv6 Hop Limit
            }
            else if (method == FakeMethod.BadSeq)
            {
                // GoodbyeDPI --wrong-seq degerleri: SEQ -10000, ACK -66000.
                WriteU32(fake, tcpOff + 4, unchecked(ReadU32(fake, tcpOff + 4) - 10000u));
                WriteU32(fake, tcpOff + 8, unchecked(ReadU32(fake, tcpOff + 8) - 66000u));
            }

            var faddr = (byte[])addr.Clone();
            NativeMethods.WinDivertHelperCalcChecksums(fake, (uint)total, faddr, 0);

            if (method == FakeMethod.BadChecksum)
            {
                // Once dogru hesapla, sonra bilerek boz (GoodbyeDPI --wrong-chksum).
                WriteU16(fake, tcpOff + 16, unchecked((ushort)(ReadU16(fake, tcpOff + 16) - 1)));
            }

            return Tuple.Create(fake, total, faddr);
        }
    }
}
