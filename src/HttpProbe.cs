// NewWRLDPI - HTTP (80) sondasi: engel sayfasi var mi, kimin imzasi?
//
// Engelli bir hedefe duz HTTP GET atilir; yonlendirme/Server/govde basina
// gore guvenlik duvari uretici imzasi cikarilir. Parse/Fingerprint saf.
using System;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace NewWRLDPI
{
    internal sealed class HttpProbeResult
    {
        public string StatusLine = "";
        public int Status;
        public string Location = "";
        public string Server = "";
        public string BodyStart = "";   // ilk 300 karakter
    }

    internal static class HttpProbe
    {
        private const int BodyMax = 300;

        public static byte[] BuildGet(string host)
        {
            return Encoding.ASCII.GetBytes(
                "GET / HTTP/1.1\r\nHost: " + host + "\r\nUser-Agent: Mozilla/5.0\r\nAccept: text/html\r\nConnection: close\r\n\r\n");
        }

        public static HttpProbeResult Parse(byte[] raw)
        {
            if (raw == null || raw.Length < 5) return null;
            string s = Encoding.UTF8.GetString(raw);
            if (!s.StartsWith("HTTP/", StringComparison.Ordinal)) return null;
            var r = new HttpProbeResult();
            int hdrEnd = s.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            string head = hdrEnd >= 0 ? s.Substring(0, hdrEnd) : s;
            string body = hdrEnd >= 0 ? s.Substring(hdrEnd + 4) : "";
            string[] lines = head.Split(new[] { "\r\n" }, StringSplitOptions.None);
            r.StatusLine = lines[0].Trim();
            string[] st = r.StatusLine.Split(' ');
            if (st.Length >= 2) int.TryParse(st[1], out r.Status);
            for (int i = 1; i < lines.Length; i++)
            {
                int c = lines[i].IndexOf(':');
                if (c <= 0) continue;
                string k = lines[i].Substring(0, c).Trim().ToLowerInvariant();
                string v = lines[i].Substring(c + 1).Trim();
                if (k == "location") r.Location = v;
                else if (k == "server") r.Server = v;
            }
            r.BodyStart = body.Length > BodyMax ? body.Substring(0, BodyMax) : body;
            return r;
        }

        // Bilinen engel sayfasi imzalari; yoksa null.
        public static string Fingerprint(HttpProbeResult r)
        {
            if (r == null) return null;
            string all = (r.StatusLine + "\n" + r.Location + "\n" + r.Server + "\n" + r.BodyStart).ToLowerInvariant();
            if (Has(all, "fortiguard") || Has(all, "fgtauth") || Has(all, "web page blocked") || Has(all, "fortinet")) return "FortiGate";
            if (Has(all, "sophos")) return "Sophos";
            if (Has(all, "palo alto")) return "Palo Alto";
            if (Has(all, "usercheck")) return "Check Point";
            if (Has(all, "block.opendns.com") || Has(all, "umbrella")) return "Cisco Umbrella";
            if (Has(all, "195.175.254") || Has(all, "erişim engellendi") || Has(all, "erisim engellendi") || Has(all, "btk.gov.tr")) return "TİB/BTK";
            return null;
        }

        private static bool Has(string s, string needle)
        {
            return s.IndexOf(needle, StringComparison.Ordinal) >= 0;
        }

        // Ag: verilen IP'ye Host basligiyla GET; yanit yoksa null ve error dolu.
        public static HttpProbeResult Get80(IPAddress ip, string host, int timeoutMs, out string error)
        {
            error = "";
            var tcp = new TcpClient(ip.AddressFamily);
            try
            {
                IAsyncResult ar = tcp.BeginConnect(ip, 80, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) { error = "TCP bağlanamadı (zaman aşımı)"; return null; }
                tcp.EndConnect(ar);
                var ns = tcp.GetStream();
                ns.ReadTimeout = timeoutMs;
                ns.WriteTimeout = timeoutMs;
                byte[] req = BuildGet(host);
                ns.Write(req, 0, req.Length);
                var buf = new byte[4096];
                int len = 0;
                try
                {
                    while (len < buf.Length)
                    {
                        int n = ns.Read(buf, len, buf.Length - len);
                        if (n <= 0) break;
                        len += n;
                        // Baslik + govde basi yeterli.
                        if (len > 1500) break;
                    }
                }
                catch (System.IO.IOException) { /* zaman asimi: eldekiyle devam */ }
                if (len == 0) { error = "yanıt yok"; return null; }
                var trimmed = new byte[len];
                Array.Copy(buf, trimmed, len);
                var r = Parse(trimmed);
                if (r == null) error = "HTTP olmayan yanıt";
                return r;
            }
            catch (SocketException ex) { error = "soket: " + ex.SocketErrorCode; return null; }
            catch (Exception ex) { error = ex.Message; return null; }
            finally { try { tcp.Close(); } catch { } }
        }
    }
}
