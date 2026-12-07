// NewWRLDPI - Akis tabanli bayt desen degistirici (relay Host basligi yeniden yazma)
//
// Bazi Roblox adlari (orn. clientsettingscdn.roblox.com) CDN onunde (Akamai) durur;
// relay'in sahte-SNI teknigi oraya ulasamaz. Ama AYNI icerik Roblox'un kendi edge'inde
// (clientsettings.roblox.com, Host'a gore yonlendiren) vardir. Relay o adi edge'e yonlendirip
// istemci->sunucu yonunde "Host: clientsettingscdn..." -> "Host: clientsettings..." cevirir.
//
// TLS relay'de sonlandirildigi icin bu katmanda HTTP duz metindir. Degistirme AKIS halinde,
// TLS kayit sinirlarina yayilmis eslesmeleri de yakalayacak sekilde yapilir (sinirda kalan
// olasi kismi eslesme bir sonraki parcaya kadar bekletilir).
using System;
using System.Collections.Generic;
using System.Text;

namespace NewWRLDPI
{
    internal sealed class HostRewriter
    {
        private readonly byte[] _find;
        private readonly byte[] _repl;
        private byte[] _pending = new byte[0]; // sinirda kalan olasi kismi eslesme

        public HostRewriter(string find, string repl)
        {
            _find = Encoding.ASCII.GetBytes(find);
            _repl = Encoding.ASCII.GetBytes(repl);
            if (_find.Length == 0) throw new ArgumentException("find bos olamaz");
        }

        // Bir parcayi isle; simdi guvenle gonderilebilecek baytlari dondurur. Sondaki
        // en fazla _find.Length-1 bayt, bir sonraki parcayla eslesmeyi tamamlayabilecegi
        // icin bekletilebilir.
        public byte[] Process(byte[] buf, int len)
        {
            int n = _pending.Length + len;
            byte[] data = new byte[n];
            Array.Copy(_pending, 0, data, 0, _pending.Length);
            Array.Copy(buf, 0, data, _pending.Length, len);

            int flen = _find.Length;

            // Bekletilecek kuyruk: data'nin, _find'in bir ON-EKI olan en uzun son-eki (k < flen).
            int hold = 0;
            int maxK = Math.Min(flen - 1, n);
            for (int k = maxK; k >= 1; k--)
            {
                if (RegionEquals(data, n - k, _find, 0, k)) { hold = k; break; }
            }
            int stop = n - hold;

            var outb = new List<byte>(n);
            int i = 0;
            while (i < stop)
            {
                if (i <= n - flen && RegionEquals(data, i, _find, 0, flen))
                {
                    outb.AddRange(_repl);
                    i += flen;
                }
                else
                {
                    outb.Add(data[i]);
                    i++;
                }
            }

            // Bekletilecek: islenmemis kalan baytlar [i, n). Bir eslesme bekletme sinirini (stop)
            // asmis olabilir; o durumda i > stop olur ve asilmis baytlar zaten eslesmede tuketildigi
            // icin pending'i stop'tan degil gercek i'den baslatmak sart (yoksa cift sayilir).
            _pending = new byte[n - i];
            Array.Copy(data, i, _pending, 0, _pending.Length);
            return outb.ToArray();
        }

        // Akis sonunda bekletilen kuyrugu (eslesmeyen kismi eslesme) oldugu gibi dondur.
        public byte[] Flush()
        {
            byte[] r = _pending;
            _pending = new byte[0];
            return r;
        }

        private static bool RegionEquals(byte[] a, int aOff, byte[] b, int bOff, int count)
        {
            if (aOff < 0 || aOff + count > a.Length) return false;
            for (int i = 0; i < count; i++)
                if (a[aOff + i] != b[bOff + i]) return false;
            return true;
        }
    }
}
