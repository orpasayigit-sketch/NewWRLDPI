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

        // HTTP/1.x istek satiri yontemleri (sonlarinda bosluk). M6: port 80'de yalnizca
        // istegin ilk segmenti (istek satiri + Host basligi) "istek" sayilir; govde,
        // devam segmentleri ve yukleme verisi degil.
        private static readonly string[] HttpMethods =
        {
            "GET ", "POST ", "HEAD ", "PUT ", "DELETE ", "OPTIONS ", "PATCH ", "CONNECT ", "TRACE "
        };

        // Yuk bir HTTP istek satiriyla mi basliyor (buyuk harf yontem + bosluk)?
        public static bool LooksLikeHttpRequest(byte[] packet, ParsedPacket p)
        {
            if (packet == null || !p.IsValid) return false;
            int o = p.PayloadOffset;
            int avail = Math.Min(p.PayloadLength, packet.Length - o);
            if (o < 0 || avail < 4) return false;
            foreach (string m in HttpMethods)
            {
                if (avail < m.Length) continue;
                bool ok = true;
                for (int i = 0; i < m.Length; i++)
                {
                    if (packet[o + i] != (byte)m[i]) { ok = false; break; }
                }
                if (ok) return true;
            }
            return false;
        }

        // M7: DPI'in enjekte ettigi paketlerde IPv4 kimlik alani genelde 0..15 olur
        // (GoodbyeDPI'in "pasif DPI" sezgisi). Gercek sunucularin cogu rastgele ya da
        // artan kimlik kullanir.
        public const int MaxInjectedIpId = 15;

        // Gelen IPv4 paketi DPI'in enjekte ettigi sahte bir RST ya da HTTP 30x
        // yonlendirmesi gibi mi gorunuyor? Kosullarin HEPSI gerekir: IPv4 + TCP, IP
        // kimligi 0..MaxInjectedIpId, kaynak port 80/443, kaynak adres yerel/ozel degil,
        // ve RST bayragi ya da (yalnizca port 80'de) "HTTP/1.x 30" ile baslayan yuk.
        // Ayristirilamayan / kisa / IPv6 pakette false (paket degistirilmeden gecer).
        public static bool LooksLikeInjectedBlock(byte[] packet, int len)
        {
            if (packet == null) return false;
            if (len > packet.Length) len = packet.Length;
            if (len < 40) return false;
            if ((packet[0] >> 4) != 4) return false;
            int ipHdr = (packet[0] & 0x0F) * 4;
            if (ipHdr < 20) return false;
            if (packet[9] != 6) return false;                     // yalnizca TCP
            int totalLen = ReadU16(packet, 2);
            if (totalLen > len) totalLen = len;
            if (ipHdr + 20 > totalLen) return false;
            if (ReadU16(packet, 4) > MaxInjectedIpId) return false;
            if (IsLocalIPv4(packet[12], packet[13])) return false;

            int t = ipHdr;
            int srcPort = ReadU16(packet, t);
            if (srcPort != 80 && srcPort != 443) return false;
            if ((packet[t + 13] & 0x04) != 0) return true;       // RST
            if (srcPort != 80) return false;

            int dataOffset = ((packet[t + 12] >> 4) & 0x0F) * 4;
            if (dataOffset < 20) return false;
            int o = t + dataOffset;
            if (o + 11 > totalLen) return false;
            // "HTTP/1." + surum basamagi + bosluk + "30"
            return packet[o] == (byte)'H' && packet[o + 1] == (byte)'T' && packet[o + 2] == (byte)'T'
                && packet[o + 3] == (byte)'P' && packet[o + 4] == (byte)'/' && packet[o + 5] == (byte)'1'
                && packet[o + 6] == (byte)'.' && packet[o + 8] == (byte)' '
                && packet[o + 9] == (byte)'3' && packet[o + 10] == (byte)'0';
        }

        // Yerel / ozel IPv4 kaynagi (ilk iki bayta gore): 0/8, 10/8, 127/8, 169.254/16,
        // 172.16/12, 192.168/16. DPI sunucu adresini taklit eder; bunlardan gelen RST
        // (modem arayuzu, yerel relay vb.) gercektir ve dusurulmez.
        public static bool IsLocalIPv4(byte a, byte b)
        {
            if (a == 0 || a == 10 || a == 127) return true;
            if (a == 169 && b == 254) return true;
            if (a == 172 && b >= 16 && b <= 31) return true;
            if (a == 192 && b == 168) return true;
            return false;
        }

        // HTTP isteginin basliklar bolumunde "Host:" degerinin yuk-ici ofsetini bul
        // (degerin ilk bayti; bosluk/sekme atlanir). Bulunamazsa -1. nameLen: degerin
        // bu paketteki bayt sayisi (CR/LF ya da paket sonunda biter). Basliklar
        // bitince ("\r\n\r\n") arama durur; govde icindeki "Host:" sayilmaz.
        public static int FindHttpHost(byte[] packet, ParsedPacket p, out int nameLen)
        {
            nameLen = 0;
            if (packet == null || !p.IsValid) return -1;
            int baseOff = p.PayloadOffset;
            if (baseOff < 0 || baseOff >= packet.Length) return -1;
            int end = baseOff + p.PayloadLength;
            if (end > packet.Length) end = packet.Length;

            // Satir basi: yukun basi degil (istek satiri), her "\n" sonrasi.
            for (int i = baseOff; i < end; i++)
            {
                if (packet[i] != (byte)'\n') continue;
                int line = i + 1;
                // Bos satir (\r\n ya da \n): basliklar bitti.
                if (line < end && packet[line] == (byte)'\r') return -1;
                if (line < end && packet[line] == (byte)'\n') return -1;
                if (line + 5 > end) return -1;
                if ((packet[line] | 0x20) == (byte)'h' &&
                    (packet[line + 1] | 0x20) == (byte)'o' &&
                    (packet[line + 2] | 0x20) == (byte)'s' &&
                    (packet[line + 3] | 0x20) == (byte)'t' &&
                    packet[line + 4] == (byte)':')
                {
                    int v = line + 5;
                    while (v < end && (packet[v] == (byte)' ' || packet[v] == (byte)'\t')) v++;
                    if (v >= end) return -1;
                    int e = v;
                    while (e < end && packet[e] != (byte)'\r' && packet[e] != (byte)'\n') e++;
                    if (e == v) return -1;
                    nameLen = e - v;
                    return v - baseOff;
                }
            }
            return -1;
        }

        // TLS ClientHello icindeki SNI (server_name) uzantisinin yuk-ici ofsetini bul.
        // Bulunamazsa -1 doner. Amac: bolmeyi tam sunucu adinin uzerine denk getirmek.
        public static int FindSniPosition(byte[] packet, ParsedPacket p)
        {
            int nameLen;
            return FindSni(packet, p, out nameLen);
        }

        // FindSniPosition ile ayni; ek olarak alan adinin bu paketteki bayt
        // sayisini verir (ad paket sonunda kesiliyorsa kirpilmis uzunluk).
        public static int FindSni(byte[] packet, ParsedPacket p, out int nameLen)
        {
            return FindSniIn(packet, p.PayloadOffset, p.PayloadLength, out nameLen);
        }

        // Bir tampondaki TLS kaydi (buf[baseOff..baseOff+length)) icinde SNI alan
        // adinin baseOff'a gore ofsetini bul; yoksa -1. Cok segmentli ClientHello'da
        // (M2) birlestirilmis yuk uzerinde de kullanilir. nameLen tampon sonunda
        // kirpilir.
        public static int FindSniIn(byte[] packet, int baseOff, int length, out int nameLen)
        {
            nameLen = 0;
            try
            {
                if (packet == null || baseOff < 0 || length <= 0) return -1;
                int end = baseOff + length;
                if (end > packet.Length) end = packet.Length;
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
                        if (namePos >= end) return -1;
                        nameLen = ReadU16(packet, extBody + 3);
                        if (namePos + nameLen > end) nameLen = end - namePos;
                        return namePos - baseOff; // yuk-ici ofset
                    }
                    o = extBody + extLen;
                }
            }
            catch { }
            nameLen = 0;
            return -1;
        }

        // Paketteki TLS kaydinin (5 bayt baslik dahil) toplam uzunlugu; ClientHello
        // gibi gorunmuyorsa 0. Bu deger yuk uzunlugundan buyukse ClientHello sonraki
        // TCP segment(ler)ine tasiyor demektir.
        public static int TlsRecordLength(byte[] packet, ParsedPacket p)
        {
            if (!p.IsValid || !LooksLikeClientHello(packet, p)) return 0;
            return 5 + ReadU16(packet, p.PayloadOffset + 3);
        }

        // Parcalari sirayla 'send' ile gonderir; ilk basarisiz gonderimde durur (M9).
        // Donus: basariyla gonderilen parca sayisi (0 .. items.Count). Cagiran 0 ise
        // orijinali yollayabilir; 0 < n < Count ise parcalarin bir kismi zaten kabloya
        // cikmistir: orijinal YENIDEN GONDERILMEZ, eksik kismi istemcinin TCP'si yeniden
        // iletir (yeniden iletilen paket motordan yine gecer ve yeniden bolunur).
        public static int SendUntilFailure<T>(IList<T> items, Func<T, bool> send)
        {
            if (items == null || send == null) return 0;
            int n = 0;
            for (int i = 0; i < items.Count; i++)
            {
                if (!send(items[i])) break;
                n++;
            }
            return n;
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

            // SYN (veri tasiyan TFO) ya da RST bayrakli paket bolunmez (M15): her
            // parcaya kopyalanan SYN/RST baglantiyi bozar. Cagiran orijinali gonderir.
            int flagsOff = p.IpHeaderLen + 13;
            if (flagsOff >= len || flagsOff >= packet.Length) return null;
            byte origFlags = packet[flagsOff];
            if (!CanSplitFlags(origFlags)) return null;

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

                // FIN ve PSH yalnizca en yuksek sira numarali (son) parcada kalir (M15);
                // aksi halde alici FIN'i ilk parcanin sonunda gorur, kalan veri kaybolur.
                // Ters sirali gonderimde (ReverseFrag) de bayrak parcanin kendisinde kalir.
                seg[flagsOff] = SegmentFlags(origFlags, boundary == p.PayloadLength);

                // Saglama toplamlarini sifirla (yardimci yeniden hesaplar).
                var segAddr = (byte[])addr.Clone();
                NativeMethods.WinDivertHelperCalcChecksums(seg, (uint)segLen, segAddr, 0);

                result.Add(Tuple.Create(seg, segLen, segAddr));
                start = boundary;
            }

            return result;
        }

        private const byte TcpFin = 0x01;
        private const byte TcpSyn = 0x02;
        private const byte TcpRst = 0x04;
        private const byte TcpPsh = 0x08;

        // Bu bayraklarla paket bolunebilir mi: SYN ya da RST varsa hayir (M15).
        internal static bool CanSplitFlags(byte flags)
        {
            return (flags & (TcpSyn | TcpRst)) == 0;
        }

        // Bolunmus bir parcanin TCP bayraklari: son parca orijinal bayraklari
        // aynen tasir; onceki parcalarda FIN ve PSH temizlenir (M15).
        internal static byte SegmentFlags(byte flags, bool isLast)
        {
            if (isLast) return flags;
            return (byte)(flags & ~(TcpFin | TcpPsh));
        }

        // Sahte (decoy) ClientHello uret: gercek paketin kopyasi, ama SNI alan adi
        // ayni uzunlukta, engelli olmayan, gecerli gorunumlu bir adla degistirilmis.
        // Yoldaki DPI bunu gorur ve akisi yanlis SNI ile isaretler; sunucu ise secilen
        // yontem sayesinde paketi hic gormez ya da atar. SNI bulunamazsa null doner.
        //
        // 'method' TEK bir yontem olmalidir:
        //   Ttl         -> dusuk TTL, yolda olur (ttl parametresi kullanilir)
        //   BadSeq      -> SEQ 10000, ACK 66000 geriye cekilir; sunucu pencere disi atar
        //   BadChecksum -> TCP saglama toplami bilerek 1 eksik; sunucu atar
        //   Md5Sig      -> TCP MD5 imza secenegi eklenir; anahtar tanimli olmayan sunucu atar
        //   NoAck       -> ACK bayragi silinir; kurulu baglantida sunucu atar
        // Ttl disindakilerde TTL'e dokunulmaz (mesafeden bagimsiz).
        public static Tuple<byte[], int, byte[]> BuildFakeClientHello(
            byte[] packet, int len, byte[] addr, ParsedPacket p, int ttl)
        {
            // Eski imza: yalnizca dusuk TTL yontemi.
            return BuildFakeClientHello(packet, len, addr, p, ttl, FakeMethod.Ttl);
        }

        public static Tuple<byte[], int, byte[]> BuildFakeClientHello(
            byte[] packet, int len, byte[] addr, ParsedPacket p, int ttl, FakeMethod method)
        {
            int nameLen;
            int sniRel = FindSni(packet, p, out nameLen);
            if (sniRel <= 0) return null;
            return BuildFakeSegment(packet, len, addr, p, ttl, method, sniRel, nameLen);
        }

        // BuildFakeClientHello'nun cekirdegi: alan adinin bu segmentteki yeri
        // (sniRel, yuk-ici) ve uzunlugu disaridan verilir. Cok segmentli
        // ClientHello'nun devam segmenti icin de kullanilir (M2); orada ad
        // segmentin en basinda (sniRel = 0) olabilir. Gecersiz konumda null.
        public static Tuple<byte[], int, byte[]> BuildFakeSegment(
            byte[] packet, int len, byte[] addr, ParsedPacket p, int ttl, FakeMethod method,
            int sniRel, int nameLen)
        {
            if (!p.IsValid || sniRel < 0 || nameLen <= 0) return null;
            if (sniRel >= p.PayloadLength) return null;
            if (sniRel + nameLen > p.PayloadLength) nameLen = p.PayloadLength - sniRel;

            int total = p.PayloadOffset + p.PayloadLength;
            if (total > len) total = len;

            // MD5 secenegi TCP basligini 20 bayt buyutur.
            int extra = 0;
            if (method == FakeMethod.Md5Sig)
            {
                extra = Md5OptionLength;
                if (p.TcpHeaderLen + extra > 60) return null;   // TCP basligi en fazla 60 bayt
                if (total + extra > 1500) return null;          // MTU'yu asma
            }

            var fake = new byte[total + extra];
            Array.Copy(packet, 0, fake, 0, p.PayloadOffset);
            Array.Copy(packet, p.PayloadOffset, fake, p.PayloadOffset + extra, total - p.PayloadOffset);
            total += extra;

            int tcpOff = p.IpHeaderLen;
            int namePos = p.PayloadOffset + extra + sniRel;   // alan adi baytlarinin baslangici
            WriteFakeName(fake, namePos, Math.Min(nameLen, total - namePos));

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
            else if (method == FakeMethod.NoAck)
            {
                fake[tcpOff + 13] = (byte)(fake[tcpOff + 13] & ~0x10);   // ACK bayragini sil
            }
            else if (method == FakeMethod.Md5Sig)
            {
                // Secenek: NOP, NOP, tur=19 (MD5 imza), uzunluk=18, 16 bayt ozet.
                int o = p.PayloadOffset;
                fake[o] = 1; fake[o + 1] = 1; fake[o + 2] = 19; fake[o + 3] = 18;
                for (int i = 0; i < 16; i++) fake[o + 4 + i] = (byte)(0x5A + i * 7);

                // TCP veri ofseti (4 bit, 32-bit kelime) ve IP uzunlugu.
                int words = (p.TcpHeaderLen + extra) / 4;
                fake[tcpOff + 12] = (byte)((words << 4) | (fake[tcpOff + 12] & 0x0F));
                if (!p.IPv6) WriteU16(fake, 2, (ushort)total);
                else WriteU16(fake, 4, (ushort)(total - 40));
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

        // NOP + NOP + MD5 imza secenegi (2 + 18 bayt).
        private const int Md5OptionLength = 20;

        // Alan adini, ayni uzunlukta ve gecerli gorunumlu bir adla degistir
        // (orn. 11 bayt -> "www.nma.com"). Bazi DPI'lar noktasiz/bozuk bir SNI'yi
        // "taninmadi" sayip incelemeye devam eder; gercek bir ada benzeyen SNI ise
        // akisi "izinli" olarak isaretletir.
        private static void WriteFakeName(byte[] buf, int pos, int n)
        {
            if (n <= 0) return;
            const string letters = "dixonmapleriverstone";
            for (int i = 0; i < n; i++)
                buf[pos + i] = (byte)letters[i % letters.Length];
            if (n >= 5)
            {
                buf[pos + n - 4] = (byte)'.';
                buf[pos + n - 3] = (byte)'c';
                buf[pos + n - 2] = (byte)'o';
                buf[pos + n - 1] = (byte)'m';
            }
            if (n >= 9)
            {
                buf[pos] = (byte)'w'; buf[pos + 1] = (byte)'w'; buf[pos + 2] = (byte)'w';
                buf[pos + 3] = (byte)'.';
            }
        }
    }
}
