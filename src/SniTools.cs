// NewWRLDPI - SNI araclari (saf, test edilir)
//
// Roblox relay icin: giden baglantida gercek SNI yerine ayni uzunlukta "sahte" bir
// ad gondeririz (FortiGate yalnizca taninan SNI'ye RST atar; sahte adi gecer).
// ClientHello'dan istemcinin gercek SNI'sini okuruz (yaprak sertifikayi ona gore
// uretmek icin). Hedef IP'nin Roblox araliginda olup olmadigina bakariz.
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace NewWRLDPI
{
    internal static class SniTools
    {
        // Varsayilan Roblox IP araligi (128.116.0.0/16). Yapilandirma ile genisletilebilir.
        public static readonly string[] DefaultRanges = { "128.116.0.0/16" };

        // Ayni uzunlukta, taninmayan ad: ikinci-son etiketin karakterlerini 'x' yapar
        // (noktalar ve diger etiketler yerinde kalir). Tek etiketliyse o etiketi degistirir.
        public static string FakeSni(string host)
        {
            if (host == null) return null;
            if (host.Length == 0) return "";
            string[] labels = host.Split('.');
            int target = labels.Length >= 2 ? labels.Length - 2 : 0;
            labels[target] = new string('x', labels[target].Length);
            return string.Join(".", labels);
        }

        public static bool IsRobloxIp(IPAddress ip)
        {
            return IsInRanges(ip, DefaultRanges);
        }

        public static bool IsInRanges(IPAddress ip, IEnumerable<string> cidrs)
        {
            if (ip == null || cidrs == null) return false;
            if (ip.AddressFamily != AddressFamily.InterNetwork) return false;
            uint addr = ToUint(ip);
            foreach (string cidr in cidrs)
            {
                uint net, mask;
                if (!ParseCidr(cidr, out net, out mask)) continue;
                if ((addr & mask) == (net & mask)) return true;
            }
            return false;
        }

        private static uint ToUint(IPAddress ip)
        {
            byte[] b = ip.GetAddressBytes();
            return ((uint)b[0] << 24) | ((uint)b[1] << 16) | ((uint)b[2] << 8) | b[3];
        }

        private static bool ParseCidr(string cidr, out uint net, out uint mask)
        {
            net = 0; mask = 0;
            if (string.IsNullOrEmpty(cidr)) return false;
            int slash = cidr.IndexOf('/');
            if (slash <= 0) return false;
            string ipPart = cidr.Substring(0, slash).Trim();
            string bitsPart = cidr.Substring(slash + 1).Trim();
            IPAddress ip;
            int bits;
            if (!IPAddress.TryParse(ipPart, out ip)) return false;
            if (ip.AddressFamily != AddressFamily.InterNetwork) return false;
            if (!int.TryParse(bitsPart, out bits) || bits < 0 || bits > 32) return false;
            net = ToUint(ip);
            mask = bits == 0 ? 0u : (0xFFFFFFFFu << (32 - bits));
            return true;
        }

        // TLS kaydindan (handshake/ClientHello) ilk host_name SNI'sini okur.
        // Sinir denetimli; bozuk/kirpik/handshake-degil girdide null, asla firlatmaz.
        // data[0..len) gecerli baytlardir.
        public static string ParseClientHelloSni(byte[] data, int len)
        {
            try
            {
                if (data == null || len < 43) return null;
                if (data[0] != 0x16) return null;                  // handshake record
                int recLen = (data[3] << 8) | data[4];
                int recEnd = 5 + recLen;
                if (recEnd > len) recEnd = len;                    // tek kayda sigmayabilir; var olanla calis
                int p = 5;
                if (p + 4 > recEnd) return null;
                if (data[p] != 0x01) return null;                  // ClientHello
                int hsLen = (data[p + 1] << 16) | (data[p + 2] << 8) | data[p + 3];
                int hsEnd = p + 4 + hsLen;
                if (hsEnd > recEnd) hsEnd = recEnd;
                p += 4;
                p += 2;                                            // client_version
                p += 32;                                           // random
                if (p + 1 > hsEnd) return null;
                int sidLen = data[p]; p += 1 + sidLen;             // session_id
                if (p + 2 > hsEnd) return null;
                int csLen = (data[p] << 8) | data[p + 1]; p += 2 + csLen;   // cipher_suites
                if (p + 1 > hsEnd) return null;
                int cmLen = data[p]; p += 1 + cmLen;               // compression_methods
                if (p + 2 > hsEnd) return null;
                int extTotal = (data[p] << 8) | data[p + 1]; p += 2;
                int extEnd = p + extTotal;
                if (extEnd > hsEnd) extEnd = hsEnd;
                while (p + 4 <= extEnd)
                {
                    int etype = (data[p] << 8) | data[p + 1];
                    int elen = (data[p + 2] << 8) | data[p + 3];
                    int edata = p + 4;
                    if (edata + elen > extEnd) return null;
                    if (etype == 0x0000)                           // server_name
                        return ParseServerName(data, edata, elen);
                    p = edata + elen;
                }
                return null;
            }
            catch { return null; }
        }

        private static string ParseServerName(byte[] data, int off, int len)
        {
            int end = off + len;
            if (off + 2 > end) return null;
            int listLen = (data[off] << 8) | data[off + 1];
            int p = off + 2;
            int listEnd = p + listLen;
            if (listEnd > end) listEnd = end;
            while (p + 3 <= listEnd)
            {
                int nameType = data[p];
                int nameLen = (data[p + 1] << 8) | data[p + 2];
                int nameOff = p + 3;
                if (nameOff + nameLen > listEnd) return null;
                if (nameType == 0x00)                              // host_name
                    return Encoding.ASCII.GetString(data, nameOff, nameLen);
                p = nameOff + nameLen;
            }
            return null;
        }
    }
}
