// NewWRLDPI - Testler icin elle kurulan ornek paketler
//
// Gercek trafik kaydi yerine, alanlari bilinen kucuk TLS ClientHello ve
// IPv4/IPv6 + TCP paketleri uretir. Boylece beklenen ofsetler testte
// bagimsiz olarak hesaplanabilir.
using System;
using System.Collections.Generic;
using System.Text;

namespace NewWRLDPI.Tests
{
    internal static class TestPackets
    {
        public const int SrcPort = 50000;

        private static void AddU16(List<byte> b, int v)
        {
            b.Add((byte)(v >> 8));
            b.Add((byte)v);
        }

        private static void AddU24(List<byte> b, int v)
        {
            b.Add((byte)(v >> 16));
            b.Add((byte)(v >> 8));
            b.Add((byte)v);
        }

        // TLS 1.3 tarzi kucuk bir ClientHello kaydi (5 bayt kayit basligi dahil).
        // sni == null ise server_name uzantisi eklenmez.
        // greaseFirst: server_name'den once bos bir GREASE uzantisi ekler.
        public static byte[] ClientHello(string sni, int sessionIdLen, bool greaseFirst)
        {
            return ClientHello(sni, sessionIdLen, greaseFirst, 0);
        }

        // padBeforeSni > 0: server_name'den once bu uzunlukta bir key_share benzeri
        // uzanti ekler (Chrome'un ML-KEM'li ~1,2 KB anahtar paylasimi gibi). Boylece
        // ClientHello tek TCP segmentine sigmaz ve SNI sonraki segmente duser (M2).
        public static byte[] ClientHello(string sni, int sessionIdLen, bool greaseFirst, int padBeforeSni)
        {
            var ext = new List<byte>();
            if (greaseFirst)
            {
                AddU16(ext, 0x0A0A);
                AddU16(ext, 0);
            }
            if (padBeforeSni > 0)
            {
                AddU16(ext, 0x0033);              // key_share
                AddU16(ext, padBeforeSni);
                for (int i = 0; i < padBeforeSni; i++) ext.Add((byte)(0x30 + (i % 61)));
            }
            if (sni != null)
            {
                byte[] name = Encoding.ASCII.GetBytes(sni);
                AddU16(ext, 0x0000);              // server_name
                AddU16(ext, name.Length + 5);     // uzanti uzunlugu
                AddU16(ext, name.Length + 3);     // server_name_list uzunlugu
                ext.Add(0x00);                    // name_type = host_name
                AddU16(ext, name.Length);
                ext.AddRange(name);
            }
            AddU16(ext, 0x002B);                  // supported_versions
            AddU16(ext, 3);
            ext.Add(2); ext.Add(0x03); ext.Add(0x04);

            var body = new List<byte>();
            AddU16(body, 0x0303);                 // client_version
            for (int i = 0; i < 32; i++) body.Add((byte)(0x40 + i)); // random
            body.Add((byte)sessionIdLen);
            for (int i = 0; i < sessionIdLen; i++) body.Add((byte)(0x80 + i));
            AddU16(body, 4);                      // cipher suites
            AddU16(body, 0x1301);
            AddU16(body, 0x1302);
            body.Add(1); body.Add(0);             // compression: null
            AddU16(body, ext.Count);
            body.AddRange(ext);

            var hs = new List<byte>();
            hs.Add(0x01);                         // ClientHello
            AddU24(hs, body.Count);
            hs.AddRange(body);

            var rec = new List<byte>();
            rec.Add(0x16); AddU16(rec, 0x0301);   // Handshake, TLS 1.0 kayit surumu
            AddU16(rec, hs.Count);
            rec.AddRange(hs);
            return rec.ToArray();
        }

        public static byte[] Ascii(string s)
        {
            return Encoding.ASCII.GetBytes(s);
        }

        // IPv4 + TCP paketi. ipOptWords: IP secenek sozcugu (4 bayt) sayisi,
        // tcpOptBytes: TCP secenek baytlari (4'un kati, NOP ile doldurulur).
        public static byte[] IPv4Tcp(byte[] payload, int dstPort, uint seq, int ipOptWords, int tcpOptBytes)
        {
            int ipHdr = 20 + ipOptWords * 4;
            int tcpHdr = 20 + tcpOptBytes;
            int total = ipHdr + tcpHdr + payload.Length;
            var p = new byte[total];

            p[0] = (byte)(0x40 | (ipHdr / 4));
            p[1] = 0;
            p[2] = (byte)(total >> 8); p[3] = (byte)total;
            p[4] = 0x12; p[5] = 0x34;             // kimlik
            p[6] = 0x40; p[7] = 0;                // DF
            p[8] = 64;                            // TTL
            p[9] = 6;                             // TCP
            p[12] = 192; p[13] = 168; p[14] = 1; p[15] = 10;
            p[16] = 162; p[17] = 159; p[18] = 128; p[19] = 233;
            for (int i = 20; i < ipHdr; i++) p[i] = 0x01; // IP NOP secenekleri

            WriteTcp(p, ipHdr, tcpHdr, dstPort, seq);
            Array.Copy(payload, 0, p, ipHdr + tcpHdr, payload.Length);
            return p;
        }

        // IPv6 + TCP paketi (uzanti basligi yok).
        public static byte[] IPv6Tcp(byte[] payload, int dstPort, uint seq)
        {
            int tcpHdr = 20;
            int total = 40 + tcpHdr + payload.Length;
            var p = new byte[total];
            p[0] = 0x60;
            int plen = tcpHdr + payload.Length;
            p[4] = (byte)(plen >> 8); p[5] = (byte)plen;
            p[6] = 6;                             // Next Header = TCP
            p[7] = 64;                            // Hop Limit
            p[8] = 0x20; p[9] = 0x01; p[10] = 0x0d; p[11] = 0xb8; p[23] = 0x01; // 2001:db8::1
            p[24] = 0x26; p[25] = 0x06; p[26] = 0x47; p[27] = 0x00; p[39] = 0x02; // 2606:4700::2
            WriteTcp(p, 40, tcpHdr, dstPort, seq);
            Array.Copy(payload, 0, p, 40 + tcpHdr, payload.Length);
            return p;
        }

        private static void WriteTcp(byte[] p, int o, int tcpHdr, int dstPort, uint seq)
        {
            int sport = SrcPort;
            p[o] = (byte)(sport >> 8); p[o + 1] = (byte)sport;
            p[o + 2] = (byte)(dstPort >> 8); p[o + 3] = (byte)dstPort;
            p[o + 4] = (byte)(seq >> 24); p[o + 5] = (byte)(seq >> 16);
            p[o + 6] = (byte)(seq >> 8); p[o + 7] = (byte)seq;
            p[o + 11] = 1;                        // ack = 1
            p[o + 12] = (byte)((tcpHdr / 4) << 4);
            p[o + 13] = 0x18;                     // PSH+ACK
            p[o + 14] = 0xFF; p[o + 15] = 0xFF;   // pencere
            for (int i = o + 20; i < o + tcpHdr; i++) p[i] = 0x01; // TCP NOP secenekleri
        }

        // WinDivert adres tamponu (80 bayt); yalnizca giden + IPv6 bitleri ayarlanir.
        public static byte[] Addr(bool ipv6)
        {
            var a = new byte[NativeMethods.WINDIVERT_ADDRESS_SIZE];
            uint flags = 1u << 17;                // Outbound
            if (ipv6) flags |= 1u << 20;
            a[8] = (byte)flags; a[9] = (byte)(flags >> 8);
            a[10] = (byte)(flags >> 16); a[11] = (byte)(flags >> 24);
            return a;
        }

        // Yuk icinde bir bayt dizisinin ilk gecisi; yoksa -1.
        public static int IndexOf(byte[] hay, byte[] needle, int from)
        {
            for (int i = from; i + needle.Length <= hay.Length; i++)
            {
                bool ok = true;
                for (int j = 0; j < needle.Length; j++)
                {
                    if (hay[i + j] != needle[j]) { ok = false; break; }
                }
                if (ok) return i;
            }
            return -1;
        }

        private static ushort U16(byte[] b, int o)
        {
            return (ushort)((b[o] << 8) | b[o + 1]);
        }

        private static long SumWords(byte[] b, int off, int len)
        {
            long sum = 0;
            for (int i = 0; i + 1 < len; i += 2) sum += U16(b, off + i);
            if ((len & 1) != 0) sum += b[off + len - 1] << 8;
            return sum;
        }

        private static int Fold(long sum)
        {
            while ((sum >> 16) != 0) sum = (sum & 0xFFFF) + (sum >> 16);
            return (int)sum;
        }

        // IPv4 baslik saglama toplami dogru mu (toplam 0xFFFF olmali).
        public static bool IPv4HeaderChecksumOk(byte[] p)
        {
            int ipHdr = (p[0] & 0x0F) * 4;
            return Fold(SumWords(p, 0, ipHdr)) == 0xFFFF;
        }

        // TCP saglama toplami (sahte baslik dahil) dogru mu.
        public static bool TcpChecksumOk(byte[] p, int len, bool ipv6)
        {
            long sum;
            int tcpOff;
            int tcpLen;
            if (!ipv6)
            {
                tcpOff = (p[0] & 0x0F) * 4;
                tcpLen = U16(p, 2) - tcpOff;
                sum = SumWords(p, 12, 8) + 6 + tcpLen;
            }
            else
            {
                tcpOff = 40;
                tcpLen = U16(p, 4);
                sum = SumWords(p, 8, 32) + 6 + tcpLen;
            }
            if (tcpOff + tcpLen > len) return false;
            sum += SumWords(p, tcpOff, tcpLen);
            return Fold(sum) == 0xFFFF;
        }
    }
}
