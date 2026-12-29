// NewWRLDPI - Son istek tablosu (M7 takibi)
//
// Gelen sahte RST / HTTP 30x suzmesi yalnizca IP kimligine bakarsa gercek
// RST'leri de yakalar: Linux cekirdegi soketi olmayan baglantiya (sunucu
// kapattiktan sonra gelen veri, kapali port) gonderdigi RST'de IP kimligini
// 0 yazar. DPI ise RST'yi / 30x'i ClientHello ya da HTTP istegi gectigi an
// enjekte eder. Bu tablo, motorun bir akista ClientHello / HTTP istegi
// gonderdigi ani tutar; InjectedLoop yalnizca son WindowMs icinde istek
// gonderilmis akisa gelen supheli paketi dusurur, gerisini iletir.
// Iki is parcacigi kullanir (motor dongusu yazar, RST dongusu okur): kilitli,
// boyut sinirli. Yalnizca IPv4 (M7 suzmesi de yalnizca IPv4).
using System;
using System.Collections.Generic;

namespace NewWRLDPI
{
    internal sealed class RecentRequestTable
    {
        public const int Capacity = 4096;
        // Enjeksiyon istegin hemen ardindan gelir; ~3 sn yavas hatlari da kapsar.
        public const int WindowMs = 3000;

        private readonly Dictionary<ulong, int> _map = new Dictionary<ulong, int>();
        private readonly object _lock = new object();

        public int Count { get { lock (_lock) return _map.Count; } }

        // Giden ClientHello / HTTP istegi paketini kaydeder. Gecersizse false.
        public bool Remember(byte[] packet, int len, int now)
        {
            ulong key;
            if (!FlowKey(packet, len, true, out key)) return false;
            lock (_lock)
            {
                if (_map.Count >= Capacity && !_map.ContainsKey(key)) Prune(now);
                if (_map.Count >= Capacity && !_map.ContainsKey(key)) _map.Clear();
                _map[key] = now;
            }
            return true;
        }

        // Gelen paketin akisinda son WindowMs icinde istek gonderildi mi?
        public bool IsRecent(byte[] packet, int len, int now)
        {
            ulong key;
            if (!FlowKey(packet, len, false, out key)) return false;
            lock (_lock)
            {
                int t;
                if (!_map.TryGetValue(key, out t)) return false;
                // TickCount tasmasina dayanikli fark.
                int age = unchecked(now - t);
                if (age < 0 || age > WindowMs)
                {
                    _map.Remove(key);
                    return false;
                }
                return true;
            }
        }

        public void Clear()
        {
            lock (_lock) _map.Clear();
        }

        // Suresi dolan kayitlari sil (kilit altinda cagrilir).
        private void Prune(int now)
        {
            var old = new List<ulong>();
            foreach (var kv in _map)
            {
                int age = unchecked(now - kv.Value);
                if (age < 0 || age > WindowMs) old.Add(kv.Key);
            }
            foreach (ulong k in old) _map.Remove(k);
        }

        // IPv4 + TCP akis anahtari: uzak adres (32) + uzak port (16) + yerel port (16).
        // Yerel adres anahtara girmez (tek makinede port cakismasi ihmal edilir;
        // DPI sunucu adresini ve iki portu birebir taklit eder). outbound=true:
        // kaynak yerel, hedef uzak; false: tersi. Gecersiz / IPv6 / TCP disi: false.
        internal static bool FlowKey(byte[] packet, int len, bool outbound, out ulong key)
        {
            key = 0;
            if (packet == null) return false;
            if (len > packet.Length) len = packet.Length;
            if (len < 40) return false;
            if ((packet[0] >> 4) != 4) return false;
            int ipHdr = (packet[0] & 0x0F) * 4;
            if (ipHdr < 20 || ipHdr + 4 > len) return false;   // iki port
            if (packet[9] != 6) return false;

            int remoteAddrOff = outbound ? 16 : 12;
            int remotePortOff = outbound ? ipHdr + 2 : ipHdr;
            int localPortOff = outbound ? ipHdr : ipHdr + 2;

            ulong addr = ((ulong)packet[remoteAddrOff] << 24) | ((ulong)packet[remoteAddrOff + 1] << 16)
                | ((ulong)packet[remoteAddrOff + 2] << 8) | packet[remoteAddrOff + 3];
            ulong rport = ((ulong)packet[remotePortOff] << 8) | packet[remotePortOff + 1];
            ulong lport = ((ulong)packet[localPortOff] << 8) | packet[localPortOff + 1];
            key = (addr << 32) | (rport << 16) | lport;
            return true;
        }
    }
}
