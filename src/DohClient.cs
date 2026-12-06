// NewWRLDPI - DNS-over-HTTPS istemcisi (RFC 8484, POST)
//
// .NET Framework'te HttpClient'a ozel baglanti adresi verilemediginden TLS +
// HTTP/1.1 elle yapilir: TCP baglantisi onyukleme IP'sine, TLS SNI ve sertifika
// dogrulamasi alan adina gore. Boylece sistem DNS'i calismasa da DoH calisir.
// Sertifika dogrulamasi ASLA gevsetilmez; yalnizca tani icin kaydedilir.
// DohHttp saf (test edilir); DohClient ag kullanir.
using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace NewWRLDPI
{
    internal static class DohHttp
    {
        public static byte[] BuildRequest(string host, string path, int bodyLen)
        {
            var sb = new StringBuilder();
            sb.Append("POST ").Append(path).Append(" HTTP/1.1\r\n");
            sb.Append("Host: ").Append(host).Append("\r\n");
            sb.Append("Content-Type: application/dns-message\r\n");
            sb.Append("Accept: application/dns-message\r\n");
            sb.Append("Content-Length: ").Append(bodyLen).Append("\r\n");
            sb.Append("Connection: keep-alive\r\n");
            sb.Append("User-Agent: NewWRLDPI\r\n");
            sb.Append("\r\n");
            return Encoding.ASCII.GetBytes(sb.ToString());
        }

        // buf[0..len) icinde tam bir yanit varsa true. consumed = yanitin bayt sayisi.
        public static bool TryParseResponse(byte[] buf, int len, out int status, out byte[] body, out int consumed, out bool close)
        {
            status = 0; body = null; consumed = 0; close = false;
            int hdrEnd = IndexOf(buf, len, "\r\n\r\n", 0);
            if (hdrEnd < 0) return false;
            string headers = Encoding.ASCII.GetString(buf, 0, hdrEnd);
            string[] lines = headers.Split(new[] { "\r\n" }, StringSplitOptions.None);
            if (lines.Length == 0) return false;
            string[] st = lines[0].Split(' ');
            if (st.Length < 2 || !int.TryParse(st[1], out status)) return false;
            int contentLength = -1;
            bool chunked = false;
            for (int i = 1; i < lines.Length; i++)
            {
                int c = lines[i].IndexOf(':');
                if (c <= 0) continue;
                string k = lines[i].Substring(0, c).Trim().ToLowerInvariant();
                string v = lines[i].Substring(c + 1).Trim();
                if (k == "content-length") int.TryParse(v, out contentLength);
                else if (k == "transfer-encoding" && v.ToLowerInvariant().IndexOf("chunked") >= 0) chunked = true;
                else if (k == "connection" && v.ToLowerInvariant() == "close") close = true;
            }
            int pos = hdrEnd + 4;
            if (chunked)
            {
                var ms = new MemoryStream();
                while (true)
                {
                    int lineEnd = IndexOf(buf, len, "\r\n", pos);
                    if (lineEnd < 0) return false;
                    string sizeLine = Encoding.ASCII.GetString(buf, pos, lineEnd - pos);
                    int semi = sizeLine.IndexOf(';');
                    if (semi >= 0) sizeLine = sizeLine.Substring(0, semi);
                    int size;
                    if (!int.TryParse(sizeLine.Trim(), System.Globalization.NumberStyles.HexNumber, null, out size)) return false;
                    pos = lineEnd + 2;
                    if (size == 0)
                    {
                        // Son chunk: bos satir (varsa trailer'lar) ile biter.
                        if (pos + 2 > len) return false;
                        if (buf[pos] == '\r' && buf[pos + 1] == '\n') { pos += 2; break; }
                        int tEnd = IndexOf(buf, len, "\r\n\r\n", pos);
                        if (tEnd < 0) return false;
                        pos = tEnd + 4;
                        break;
                    }
                    if (pos + size + 2 > len) return false;
                    ms.Write(buf, pos, size);
                    pos += size + 2;
                }
                body = ms.ToArray();
                consumed = pos;
                return true;
            }
            if (contentLength < 0)
            {
                // Uzunluk yok: Connection: close ise akis sonuna kadar olan govdedir;
                // burada tamponda ne varsa onu alir (cagiran, close'da akisi tuketir).
                if (!close) return false;
                body = new byte[len - pos];
                Array.Copy(buf, pos, body, 0, body.Length);
                consumed = len;
                return true;
            }
            if (pos + contentLength > len) return false;
            body = new byte[contentLength];
            Array.Copy(buf, pos, body, 0, contentLength);
            consumed = pos + contentLength;
            return true;
        }

        private static int IndexOf(byte[] buf, int len, string pat, int start)
        {
            int n = pat.Length;
            for (int i = start; i + n <= len; i++)
            {
                int j = 0;
                while (j < n && buf[i + j] == pat[j]) j++;
                if (j == n) return i;
            }
            return -1;
        }
    }

    // Tek DoH alisverisi: host = SNI/sertifika adi (null ise IP'ye gore), ip = baglanilacak adres.
    internal interface IDohTransport
    {
        byte[] Exchange(string host, string path, IPAddress ip, byte[] query, int timeoutMs, out string error);
    }

    internal sealed class DohClient : IDohTransport
    {
        // Son el sikismada sunulan sertifika (tani icin). Dogrulamayi degistirmez.
        public volatile string LastCertInfo = "";

        public byte[] Exchange(string host, string path, IPAddress ip, byte[] query, int timeoutMs, out string error)
        {
            error = "";
            string target = string.IsNullOrEmpty(host) ? ip.ToString() : host;
            var tcp = new TcpClient(ip.AddressFamily);
            try
            {
                IAsyncResult ar = tcp.BeginConnect(ip, 443, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) { error = "TCP baglanamadi (zaman asimi)"; return null; }
                tcp.EndConnect(ar);
                var ns = tcp.GetStream();
                ns.ReadTimeout = timeoutMs;
                ns.WriteTimeout = timeoutMs;
                using (var ssl = new SslStream(ns, false, Validate))
                {
                    ssl.AuthenticateAsClient(target, null, SslProtocols.Tls12, false);

                    // RFC 8484 4.1: kimlik 0 gonderilir (onbelleklenebilirlik), sonra geri konur.
                    var body = (byte[])query.Clone();
                    ushort id = DnsMessage.GetId(body);
                    DnsMessage.SetId(body, 0);
                    byte[] head = DohHttp.BuildRequest(target, path, body.Length);
                    ssl.Write(head, 0, head.Length);
                    ssl.Write(body, 0, body.Length);
                    ssl.Flush();

                    var buf = new byte[16384];
                    int len = 0;
                    while (true)
                    {
                        int status, used; byte[] resp; bool close;
                        if (DohHttp.TryParseResponse(buf, len, out status, out resp, out used, out close))
                        {
                            if (status != 200) { error = "HTTP " + status; return null; }
                            if (resp.Length < 12) { error = "bos/bozuk DNS govdesi"; return null; }
                            DnsMessage.SetId(resp, id);
                            return resp;
                        }
                        if (len == buf.Length) { error = "yanit cok buyuk"; return null; }
                        int r = ssl.Read(buf, len, buf.Length - len);
                        if (r <= 0) { error = "baglanti kapandi"; return null; }
                        len += r;
                    }
                }
            }
            catch (AuthenticationException ex)
            {
                error = "TLS dogrulama: " + ex.Message + (LastCertInfo.Length > 0 ? " [" + LastCertInfo + "]" : "");
                return null;
            }
            catch (IOException ex)
            {
                error = "IO: " + Root(ex);
                return null;
            }
            catch (SocketException ex)
            {
                error = "soket: " + ex.SocketErrorCode;
                return null;
            }
            catch (Exception ex)
            {
                error = ex.GetType().Name + ": " + ex.Message;
                return null;
            }
            finally
            {
                try { tcp.Close(); } catch { }
            }
        }

        private static string Root(Exception ex)
        {
            while (ex.InnerException != null) ex = ex.InnerException;
            var se = ex as SocketException;
            return se != null ? se.SocketErrorCode.ToString() : ex.Message;
        }

        private bool Validate(object sender, X509Certificate cert, X509Chain chain, SslPolicyErrors errors)
        {
            try
            {
                if (cert != null)
                    LastCertInfo = "sertifika: " + cert.Subject + " | veren: " + cert.Issuer;
            }
            catch { }
            return errors == SslPolicyErrors.None;   // dogrulama gevsetilmez
        }
    }
}
