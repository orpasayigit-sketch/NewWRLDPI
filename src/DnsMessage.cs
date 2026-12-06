// NewWRLDPI - DNS tel bicimi (RFC 1035) — saf, ag yok
//
// Sorgu kurma, yanit ayristirma (sikistirilmis adlar dahil), kimlik degistirme,
// TC ile kisaltma ve onbellek anahtari. Bozuk girdide null dondurur, firlatmaz.
// Tani raporu, DoH istemcisi ve yerel DNS stub'i bu dosyayi kullanir.
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace NewWRLDPI
{
    internal sealed class DnsAnswer
    {
        public string Name;
        public ushort Type;
        public uint Ttl;
        public IPAddress Address;   // A / AAAA
        public string Target;       // CNAME / PTR
    }

    internal sealed class DnsResponse
    {
        public ushort Id;
        public int Rcode;
        public bool Tc;
        public string QName;
        public ushort QType;
        public List<DnsAnswer> Answers = new List<DnsAnswer>();
        public uint MinTtl;

        public List<IPAddress> Addresses()
        {
            var l = new List<IPAddress>();
            foreach (var a in Answers) if (a.Address != null) l.Add(a.Address);
            return l;
        }
    }

    internal static class DnsMessage
    {
        public const ushort TypeA = 1;
        public const ushort TypeCname = 5;
        public const ushort TypePtr = 12;
        public const ushort TypeAaaa = 28;
        public const ushort TypeOpt = 41;

        public const int RcodeNxdomain = 3;
        public const int RcodeServfail = 2;

        private const int EdnsSize = 4096;
        private const int MaxHops = 64;

        public static byte[] BuildQuery(string name, ushort qtype, ushort id, bool edns)
        {
            var b = new List<byte>(64);
            PutU16(b, id);
            PutU16(b, 0x0100);          // RD
            PutU16(b, 1);               // QDCOUNT
            PutU16(b, 0);
            PutU16(b, 0);
            PutU16(b, (ushort)(edns ? 1 : 0));
            PutName(b, name);
            PutU16(b, qtype);
            PutU16(b, 1);               // IN
            if (edns)
            {
                b.Add(0);                // kok ad
                PutU16(b, TypeOpt);
                PutU16(b, EdnsSize);     // CLASS = UDP yuk boyutu
                PutU16(b, 0); PutU16(b, 0); // TTL
                PutU16(b, 0);            // RDLEN
            }
            return b.ToArray();
        }

        public static ushort GetId(byte[] wire)
        {
            return (ushort)((wire[0] << 8) | wire[1]);
        }

        public static void SetId(byte[] wire, ushort id)
        {
            wire[0] = (byte)(id >> 8);
            wire[1] = (byte)id;
        }

        // Yanit ayristir; bozuksa null.
        public static DnsResponse Parse(byte[] w)
        {
            if (w == null || w.Length < 12) return null;
            var r = new DnsResponse();
            r.Id = GetId(w);
            int flags = (w[2] << 8) | w[3];
            r.Tc = (flags & 0x0200) != 0;
            r.Rcode = flags & 0x000F;
            int qd = (w[4] << 8) | w[5];
            int an = (w[6] << 8) | w[7];
            int pos = 12;
            for (int i = 0; i < qd; i++)
            {
                string name;
                if (!ReadName(w, ref pos, out name)) return null;
                if (pos + 4 > w.Length) return null;
                if (i == 0)
                {
                    r.QName = name;
                    r.QType = (ushort)((w[pos] << 8) | w[pos + 1]);
                }
                pos += 4;
            }
            bool any = false;
            uint min = uint.MaxValue;
            for (int i = 0; i < an; i++)
            {
                var a = new DnsAnswer();
                if (!ReadName(w, ref pos, out a.Name)) return null;
                if (pos + 10 > w.Length) return null;
                a.Type = (ushort)((w[pos] << 8) | w[pos + 1]);
                a.Ttl = (uint)((w[pos + 4] << 24) | (w[pos + 5] << 16) | (w[pos + 6] << 8) | w[pos + 7]);
                int rdlen = (w[pos + 8] << 8) | w[pos + 9];
                pos += 10;
                if (pos + rdlen > w.Length) return null;
                if (a.Type == TypeA && rdlen == 4)
                {
                    a.Address = new IPAddress(new byte[] { w[pos], w[pos + 1], w[pos + 2], w[pos + 3] });
                }
                else if (a.Type == TypeAaaa && rdlen == 16)
                {
                    var v6 = new byte[16];
                    Array.Copy(w, pos, v6, 0, 16);
                    a.Address = new IPAddress(v6);
                }
                else if (a.Type == TypeCname || a.Type == TypePtr)
                {
                    int p = pos;
                    if (!ReadName(w, ref p, out a.Target)) return null;
                }
                pos += rdlen;
                r.Answers.Add(a);
                any = true;
                if (a.Ttl < min) min = a.Ttl;
            }
            r.MinTtl = any ? min : 0;
            return r;
        }

        // Onbellek anahtari: "ad|tip|sinif" (ad kucuk harf). Bozuksa null.
        public static string QuestionKey(byte[] w)
        {
            if (w == null || w.Length < 12) return null;
            int qd = (w[4] << 8) | w[5];
            if (qd < 1) return null;
            int pos = 12;
            string name;
            if (!ReadName(w, ref pos, out name)) return null;
            if (pos + 4 > w.Length) return null;
            int type = (w[pos] << 8) | w[pos + 1];
            int cls = (w[pos + 2] << 8) | w[pos + 3];
            return name.ToLowerInvariant() + "|" + type + "|" + cls;
        }

        // Yanit maxLen'e sigmiyorsa yalnizca baslik + soru(lar) kalir, TC set edilir.
        public static byte[] Truncate(byte[] w, int maxLen)
        {
            if (w == null || w.Length <= maxLen) return w;
            if (w.Length < 12) return w;
            int qd = (w[4] << 8) | w[5];
            int pos = 12;
            for (int i = 0; i < qd; i++)
            {
                string name;
                if (!ReadName(w, ref pos, out name)) return w;
                pos += 4;
                if (pos > w.Length) return w;
            }
            var t = new byte[pos];
            Array.Copy(w, t, pos);
            t[2] |= 0x02;                     // TC
            t[6] = 0; t[7] = 0;               // ANCOUNT
            t[8] = 0; t[9] = 0;               // NSCOUNT
            t[10] = 0; t[11] = 0;             // ARCOUNT
            return t;
        }

        // Istemcinin EDNS0 ile ilan ettigi UDP yuk boyutu; OPT yoksa 512.
        public static int EdnsUdpSize(byte[] w)
        {
            if (w == null || w.Length < 12) return 512;
            int qd = (w[4] << 8) | w[5];
            int an = (w[6] << 8) | w[7];
            int ns = (w[8] << 8) | w[9];
            int ar = (w[10] << 8) | w[11];
            int pos = 12;
            for (int i = 0; i < qd; i++)
            {
                string n;
                if (!ReadName(w, ref pos, out n)) return 512;
                pos += 4;
            }
            for (int i = 0; i < an + ns; i++)
                if (!SkipRecord(w, ref pos)) return 512;
            for (int i = 0; i < ar; i++)
            {
                if (pos >= w.Length) return 512;
                int start = pos;
                string n;
                if (!ReadName(w, ref pos, out n)) return 512;
                if (pos + 10 > w.Length) return 512;
                int type = (w[pos] << 8) | w[pos + 1];
                if (type == TypeOpt && w[start] == 0)
                {
                    int size = (w[pos + 2] << 8) | w[pos + 3];
                    return size < 512 ? 512 : size;
                }
                pos = start;
                if (!SkipRecord(w, ref pos)) return 512;
            }
            return 512;
        }

        // --- ic yardimcilar ---

        private static bool SkipRecord(byte[] w, ref int pos)
        {
            string n;
            if (!ReadName(w, ref pos, out n)) return false;
            if (pos + 10 > w.Length) return false;
            int rdlen = (w[pos + 8] << 8) | w[pos + 9];
            pos += 10 + rdlen;
            return pos <= w.Length;
        }

        private static void PutU16(List<byte> b, int v)
        {
            b.Add((byte)(v >> 8));
            b.Add((byte)v);
        }

        private static void PutName(List<byte> b, string name)
        {
            if (name == null) { b.Add(0); return; }
            name = name.TrimEnd('.');
            if (name.Length > 0)
            {
                foreach (string label in name.Split('.'))
                {
                    byte[] bytes = Encoding.ASCII.GetBytes(label);
                    int n = bytes.Length > 63 ? 63 : bytes.Length;
                    if (n == 0) continue;
                    b.Add((byte)n);
                    for (int i = 0; i < n; i++) b.Add(bytes[i]);
                }
            }
            b.Add(0);
        }

        // Sikistirilmis ad okur; 'pos' adin tel uzerindeki sonuna ilerler
        // (isaretciden sonra 2 bayt). Dongu/tasma durumunda false.
        private static bool ReadName(byte[] w, ref int pos, out string name)
        {
            name = null;
            var sb = new StringBuilder();
            int p = pos;
            int endAfterJump = -1;
            int hops = 0;
            while (true)
            {
                if (p >= w.Length) return false;
                int len = w[p];
                if (len == 0)
                {
                    p++;
                    break;
                }
                if ((len & 0xC0) == 0xC0)
                {
                    if (p + 1 >= w.Length) return false;
                    int ptr = ((len & 0x3F) << 8) | w[p + 1];
                    if (endAfterJump < 0) endAfterJump = p + 2;
                    if (++hops > MaxHops) return false;
                    if (ptr >= w.Length) return false;
                    p = ptr;
                    continue;
                }
                if ((len & 0xC0) != 0) return false;   // ayrilmis etiket tipi
                if (p + 1 + len > w.Length) return false;
                if (sb.Length > 0) sb.Append('.');
                sb.Append(Encoding.ASCII.GetString(w, p + 1, len));
                p += 1 + len;
                if (sb.Length > 255) return false;
            }
            pos = endAfterJump >= 0 ? endAfterJump : p;
            name = sb.ToString();
            return true;
        }
    }
}
