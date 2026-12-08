// NewWRLDPI - Relay Host basligi yeniden yazici (istemci->sunucu, HTTP/1.x)
//
// Bazi Roblox adlari (orn. clientsettingscdn.roblox.com) CDN onunde (Akamai) durur;
// relay'in sahte-SNI teknigi oraya ulasamaz. Ama AYNI icerik Roblox'un kendi edge'inde
// (clientsettings.roblox.com, Host'a gore yonlendiren) vardir. Relay o adi edge'e yonlendirip
// istemci->sunucu yonunde "Host: clientsettingscdn..." -> "Host: clientsettings..." cevirir.
//
// TLS relay'de sonlandirildigi icin bu katmanda HTTP duz metindir. Yalnizca her istegin
// BASLIK blogundaki (\r\n\r\n'e kadar) "Host:" satiri degistirilir; govde oldugu gibi gecer
// (Content-Length bozulmaz, govde sonunda bayt bekletilmez). Ayni baglantidaki ardisik
// istekler (keep-alive) Content-Length ile izlenir; chunked ya da cozulemeyen bir istekten
// sonra baglantinin geri kalani degistirilmeden aktarilir.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace NewWRLDPI
{
    internal sealed class HostRewriter
    {
        private const int MaxHeaderBytes = 65536;

        private readonly string _find;   // kucuk harf
        private readonly string _repl;

        private enum Mode { Header, Body, Passthrough }
        private Mode _mode = Mode.Header;
        private readonly List<byte> _header = new List<byte>();   // tamamlanmamis baslik blogu
        private long _bodyLeft;                                    // Body kipinde kalan govde bayti

        public HostRewriter(string find, string repl)
        {
            if (string.IsNullOrEmpty(find)) throw new ArgumentException("find bos olamaz");
            _find = find.ToLowerInvariant();
            _repl = repl ?? "";
        }

        // Bir parcayi isle; simdi gonderilebilecek baytlari dondurur. Yalnizca henuz bitmemis
        // baslik blogu bekletilir (istemci yaniti beklemeden once basligi zaten tamamlar).
        public byte[] Process(byte[] buf, int len)
        {
            var outb = new List<byte>(len + 16);
            if (buf == null || len <= 0) return outb.ToArray();
            if (len > buf.Length) len = buf.Length;

            int i = 0;
            while (i < len)
            {
                if (_mode == Mode.Passthrough)
                {
                    for (; i < len; i++) outb.Add(buf[i]);
                }
                else if (_mode == Mode.Body)
                {
                    long take = Math.Min(_bodyLeft, (long)(len - i));
                    for (long k = 0; k < take; k++) outb.Add(buf[i++]);
                    _bodyLeft -= take;
                    if (_bodyLeft <= 0) _mode = Mode.Header;
                }
                else
                {
                    _header.Add(buf[i++]);
                    int n = _header.Count;
                    if (n >= 4 && _header[n - 4] == 13 && _header[n - 3] == 10 && _header[n - 2] == 13 && _header[n - 1] == 10)
                    {
                        CompleteHeader(outb);
                    }
                    else if (n > MaxHeaderBytes)
                    {
                        // Asiri uzun / HTTP olmayan veri: dokunmadan gecir.
                        outb.AddRange(_header);
                        _header.Clear();
                        _mode = Mode.Passthrough;
                    }
                }
            }
            return outb.ToArray();
        }

        // Akis sonunda bekletilen (tamamlanmamis) baslik baytlarini oldugu gibi dondur.
        public byte[] Flush()
        {
            byte[] r = _header.ToArray();
            _header.Clear();
            return r;
        }

        private void CompleteHeader(List<byte> outb)
        {
            string text = Encoding.GetEncoding(28591).GetString(_header.ToArray()); // Latin-1: bayt = karakter
            _header.Clear();

            string[] lines = text.Split(new string[] { "\r\n" }, StringSplitOptions.None);
            long contentLength = 0;
            bool unknownBody = false;
            var sb = new StringBuilder(text.Length + 8);
            for (int li = 0; li < lines.Length; li++)
            {
                string line = lines[li];
                int colon = line.IndexOf(':');
                if (li > 0 && colon > 0)
                {
                    string name = line.Substring(0, colon).Trim().ToLowerInvariant();
                    string value = line.Substring(colon + 1).Trim();
                    if (name == "host")
                    {
                        string newValue = RewriteHostValue(value);
                        if (newValue != null) line = line.Substring(0, colon) + ": " + newValue;
                    }
                    else if (name == "content-length")
                    {
                        long cl;
                        if (long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out cl)) contentLength = cl;
                        else unknownBody = true;
                    }
                    else if (name == "transfer-encoding")
                    {
                        unknownBody = true;   // chunked: govde sinirini izlemiyoruz
                    }
                }
                sb.Append(line);
                if (li < lines.Length - 1) sb.Append("\r\n");
            }
            outb.AddRange(Encoding.GetEncoding(28591).GetBytes(sb.ToString()));

            if (unknownBody) _mode = Mode.Passthrough;
            else if (contentLength > 0) { _mode = Mode.Body; _bodyLeft = contentLength; }
            else _mode = Mode.Header;
        }

        // Host degeri hedef adsa (istege bagli :port ile) yeni degeri, degilse null dondurur.
        private string RewriteHostValue(string value)
        {
            string low = value.ToLowerInvariant();
            if (low == _find) return _repl;
            if (low.StartsWith(_find + ":", StringComparison.Ordinal)) return _repl + value.Substring(_find.Length);
            return null;
        }
    }
}
