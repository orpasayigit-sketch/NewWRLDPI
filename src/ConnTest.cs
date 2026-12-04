// NewWRLDPI - Baglanti testi
//
// Engellenen servislere gercek bir TLS el sikismasi dener ve sonucu bildirir.
// Windows'un kendi TLS yigini kucuk, tek paketlik bir ClientHello gonderir —
// Discord/Roblox uygulamalarinin davranisina tarayicidan daha yakindir. Boylece
// secili yontemin o hatta ise yarayip yaramadigi uygulamayi acmadan gorulur.
using System;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;

namespace NewWRLDPI
{
    internal static class ConnTest
    {
        public static readonly string[] Hosts =
        {
            "discord.com",
            "gateway.discord.gg",
            "updates.discord.com",
            "cdn.discordapp.com",
            "www.roblox.com"
        };

        // true = TLS el sikismasi tamamlandi. 'detail' her durumda insan-okur aciklama.
        public static bool TestHost(string host, int timeoutMs, out string detail)
        {
            IPAddress ip = null;
            try
            {
                foreach (var a in Dns.GetHostAddresses(host))
                {
                    if (a.AddressFamily == AddressFamily.InterNetwork) { ip = a; break; }
                }
            }
            catch (Exception ex)
            {
                detail = "DNS cozulemedi: " + ex.Message;
                return false;
            }
            if (ip == null)
            {
                detail = "IPv4 adresi bulunamadi";
                return false;
            }

            string ipText = ip.ToString();
            // 195.175.x.x = Turk Telekom engel sunucusu (DNS kacirmasi).
            if (ipText.StartsWith("195.175."))
            {
                detail = ipText + " - DNS KACIRMASI (saglayici engel sunucusu). 'DNS'i sifrele (DoH)' acik mi?";
                return false;
            }

            var tcp = new TcpClient();
            try
            {
                IAsyncResult ar = tcp.BeginConnect(ip, 443, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeoutMs))
                {
                    detail = ipText + " - TCP baglantisi zaman asimina ugradi";
                    return false;
                }
                tcp.EndConnect(ar);

                NetworkStream ns = tcp.GetStream();
                ns.ReadTimeout = timeoutMs;
                ns.WriteTimeout = timeoutMs;
                using (var ssl = new SslStream(ns, false))
                {
                    ssl.AuthenticateAsClient(host, null, SslProtocols.Tls12, false);
                    detail = ipText + " - " + ssl.SslProtocol;
                    return true;
                }
            }
            catch (Exception ex)
            {
                string msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                detail = ipText + " - TLS el sikismasi basarisiz: " + msg;
                return false;
            }
            finally
            {
                try { tcp.Close(); } catch { }
            }
        }
    }
}
