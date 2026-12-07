// NewWRLDPI - Otomatik TTL (M3)
//
// Sabit TTL'li sahte paket, sunucu FakeTtl atlamadan yakinsa sunucuya ulasip
// el sikismayi bozar; uzaksa DPI'a ulasmayabilir. Burada sunucunun SYN-ACK
// paketindeki TTL'den aradaki atlama sayisi tahmin edilir (baslangic TTL'i
// 64 / 128 / 255 varsayilir) ve sahte paketin TTL'i sunucuya ulasmayacak
// sekilde (atlama - Delta) secilir. Sunucu cok yakinsa TTL'li sahte paket
// hic gonderilmez (0 doner). Saf fonksiyonlar test edilir; DpiEngine ayri bir
// SNIFF (yalnizca kopya, paket bekletilmez) WinDivert isleyicisiyle tabloyu
// doldurur. Varsayilan KAPALI (config.ini: auto_ttl=1).
using System;
using System.Collections.Generic;
using System.Text;

namespace NewWRLDPI
{
    internal static class AutoTtl
    {
        // Sahte paket, tahmini son yonlendiriciden en az bu kadar once olmeli.
        public const int Delta = 2;
        // Bundan kucuk sonuc: sunucu cok yakin, TTL'li sahte paket gonderme.
        public const int MinTtl = 2;
        // Ust sinir: DPI genelde ISS icinde, ilk birkac atlamada.
        public const int MaxTtl = 10;

        // Gozlenen TTL'den sunucuya kadar olan yonlendirici sayisi.
        // Gecersiz degerde -1.
        public static int EstimateHops(int observedTtl)
        {
            if (observedTtl <= 0 || observedTtl > 255) return -1;
            int init = observedTtl <= 64 ? 64 : (observedTtl <= 128 ? 128 : 255);
            return init - observedTtl;
        }

        // Sahte paketin TTL'i. 0 = TTL yontemiyle sahte paket gonderilmemeli
        // (sunucu cok yakin ya da gecersiz deger).
        public static int ComputeFakeTtl(int observedTtl)
        {
            int hops = EstimateHops(observedTtl);
            if (hops < 0) return 0;
            int ttl = hops - Delta;
            if (ttl < MinTtl) return 0;
            if (ttl > MaxTtl) ttl = MaxTtl;
            return ttl;
        }
    }

    // Uzak adres -> gozlenen TTL tablosu. Iki is parcacigi kullanir (sniff
    // dongusu yazar, motor dongusu okur); bu yuzden kilitlidir. Boyut sinirli.
    internal sealed class AutoTtlTable
    {
        private sealed class Entry
        {
            public int Ttl;
            public int Time;
        }

        public const int Capacity = 4096;
        public const int ExpireMs = 10 * 60 * 1000;

        private readonly Dictionary<string, Entry> _map = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private readonly object _lock = new object();

        public int Count { get { lock (_lock) return _map.Count; } }

        // Gelen bir SYN-ACK paketinden kaynak adres + TTL'i kaydeder. Paket
        // gecersizse / SYN-ACK degilse false.
        public bool Observe(byte[] packet, int len, bool ipv6, int now)
        {
            int ttl;
            string key = InboundKey(packet, len, ipv6, out ttl);
            if (key == null) return false;
            lock (_lock)
            {
                if (_map.Count >= Capacity && !_map.ContainsKey(key)) _map.Clear();
                Entry e;
                if (!_map.TryGetValue(key, out e))
                {
                    e = new Entry();
                    _map[key] = e;
                }
                e.Ttl = ttl;
                e.Time = now;
            }
            return true;
        }

        // Giden paketin hedef adresi icin kayitli TTL. Yoksa / suresi dolmussa false.
        public bool TryGet(byte[] packet, int len, bool ipv6, int now, out int observedTtl)
        {
            observedTtl = 0;
            string key = AddrKey(packet, len, ipv6, ipv6 ? 24 : 16);
            if (key == null) return false;
            lock (_lock)
            {
                Entry e;
                if (!_map.TryGetValue(key, out e)) return false;
                // TickCount tasmasina dayanikli fark.
                if (unchecked(now - e.Time) > ExpireMs)
                {
                    _map.Remove(key);
                    return false;
                }
                observedTtl = e.Ttl;
                return true;
            }
        }

        public void Clear()
        {
            lock (_lock) _map.Clear();
        }

        // SYN-ACK dogrulamasi + kaynak adres anahtari + TTL / Hop Limit.
        internal static string InboundKey(byte[] packet, int len, bool ipv6, out int ttl)
        {
            ttl = 0;
            if (packet == null || len > packet.Length || len < 20) return null;
            int ipHdr, proto;
            if (!ipv6)
            {
                if ((packet[0] >> 4) != 4) return null;
                ipHdr = (packet[0] & 0x0F) * 4;
                if (ipHdr < 20) return null;
                proto = packet[9];
                ttl = packet[8];
            }
            else
            {
                if (len < 40 || (packet[0] >> 4) != 6) return null;
                ipHdr = 40;
                proto = packet[6];   // uzanti basligi desteklenmez
                ttl = packet[7];
            }
            if (proto != 6) return null;
            if (ipHdr + 14 > len) return null;          // TCP bayraklari (ofset 13)
            int flags = packet[ipHdr + 13];
            if ((flags & 0x12) != 0x12) return null;    // SYN + ACK
            if (ttl <= 0) return null;
            return AddrKey(packet, len, ipv6, ipv6 ? 8 : 12);
        }

        // Adres baytlarindan anahtar ("4" / "6" + onaltilik).
        internal static string AddrKey(byte[] packet, int len, bool ipv6, int off)
        {
            int n = ipv6 ? 16 : 4;
            if (packet == null || len > packet.Length || off + n > len) return null;
            if ((packet[0] >> 4) != (ipv6 ? 6 : 4)) return null;
            var sb = new StringBuilder(1 + n * 2);
            sb.Append(ipv6 ? '6' : '4');
            for (int i = 0; i < n; i++) sb.Append(packet[off + i].ToString("x2"));
            return sb.ToString();
        }
    }
}
