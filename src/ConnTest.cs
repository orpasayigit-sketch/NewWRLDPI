// NewWRLDPI - Baglanti testi
//
// Engellenen servislere gercek bir TLS el sikismasi dener ve sonucu bildirir.
// Windows'un kendi TLS yigini kucuk, tek paketlik bir ClientHello gonderir —
// Discord/Roblox uygulamalarinin davranisina tarayicidan daha yakindir. Boylece
// secili yontemin o hatta ise yarayip yaramadigi uygulamayi acmadan gorulur.
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;

namespace NewWRLDPI
{
    internal enum ConnResult
    {
        Ok = 0,
        DnsFail,         // alan adi cozulemedi
        DnsHijack,       // saglayicinin engel sunucusuna yonlendirildi
        ConnectTimeout,  // TCP baglantisi kurulamadi
        Reset,           // el sikisma sirasinda RST (DPI'in tipik engelleme bicimi)
        Timeout,         // el sikisma yanitsiz kaldi (paketler dusuruluyor)
        TlsError         // sertifika / TLS uyarisi vb.
    }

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
            return TestHostEx(host, timeoutMs, 0, out detail) == ConnResult.Ok;
        }

        // Sonucun kisa etiketi (tarama tablosu icin).
        public static string Short(ConnResult r)
        {
            switch (r)
            {
                case ConnResult.Ok: return "OK";
                case ConnResult.Reset: return "RST";
                case ConnResult.Timeout: return "YANITSIZ";
                case ConnResult.ConnectTimeout: return "BAGLANAMADI";
                case ConnResult.DnsFail: return "DNS-YOK";
                case ConnResult.DnsHijack: return "DNS-KACIRMA";
                default: return "TLS-HATA";
            }
        }

        // 'ipIndex': alan adinin birden fazla IPv4 adresi varsa hangisinin
        // kullanilacagi (mod alinir). Art arda denemelerde farkli sunucu IP'si
        // secmek, DPI'in bir onceki basarisiz denemeden sonra ayni IP ciftine
        // uyguladigi gecici cezanin sonucu bozmasini onler.
        public static ConnResult TestHostEx(string host, int timeoutMs, int ipIndex, out string detail)
        {
            IPAddress ip = null;
            try
            {
                var v4 = new List<IPAddress>();
                foreach (var a in Dns.GetHostAddresses(host))
                {
                    if (a.AddressFamily == AddressFamily.InterNetwork) v4.Add(a);
                }
                if (v4.Count > 0)
                {
                    if (ipIndex < 0) ipIndex = 0;
                    ip = v4[ipIndex % v4.Count];
                }
            }
            catch (Exception ex)
            {
                detail = "DNS cozulemedi: " + ex.Message;
                return ConnResult.DnsFail;
            }
            if (ip == null)
            {
                detail = "IPv4 adresi bulunamadi";
                return ConnResult.DnsFail;
            }

            string ipText = ip.ToString();
            // 195.175.x.x = Turk Telekom engel sunucusu (DNS kacirmasi).
            if (ipText.StartsWith("195.175."))
            {
                detail = ipText + " - DNS KACIRMASI (saglayici engel sunucusu). 'DNS'i sifrele (DoH)' acik mi?";
                return ConnResult.DnsHijack;
            }

            string certInfo;
            return TestIp(ip, host, timeoutMs, out detail, out certInfo);
        }

        // Verilen IP'ye TCP 443 + TLS el sikismasi (SNI = sniHost). 'certInfo':
        // sunucunun sundugu sertifikanin ozeti (dogrulama basarisizsa engel
        // sunucusunun imzasini gosterir; FortiGate SSL denetimi gibi). Dogrulama
        // gevsetilmez.
        public static ConnResult TestIp(IPAddress ip, string sniHost, int timeoutMs, out string detail, out string certInfo)
        {
            string ipText = ip.ToString();
            string seen = "";
            certInfo = "";
            var tcp = new TcpClient(ip.AddressFamily);
            try
            {
                IAsyncResult ar = tcp.BeginConnect(ip, 443, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(timeoutMs))
                {
                    detail = ipText + " - TCP baglantisi zaman asimina ugradi";
                    return ConnResult.ConnectTimeout;
                }
                tcp.EndConnect(ar);

                NetworkStream ns = tcp.GetStream();
                ns.ReadTimeout = timeoutMs;
                ns.WriteTimeout = timeoutMs;
                RemoteCertificateValidationCallback cb = (s, cert, chain, errors) =>
                {
                    try { if (cert != null) seen = cert.Subject + " | veren: " + cert.Issuer; } catch { }
                    return errors == SslPolicyErrors.None;
                };
                using (var ssl = new SslStream(ns, false, cb))
                {
                    ssl.AuthenticateAsClient(sniHost, null, SslProtocols.Tls12, false);
                    certInfo = seen;
                    detail = ipText + " - " + ssl.SslProtocol;
                    return ConnResult.Ok;
                }
            }
            catch (Exception ex)
            {
                certInfo = seen;
                string msg = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                detail = ipText + " - TLS el sikismasi basarisiz: " + msg
                    + (seen.Length > 0 ? " [sertifika: " + seen + "]" : "");
                return Classify(ex);
            }
            finally
            {
                try { tcp.Close(); } catch { }
            }
        }

        // Istisna zincirindeki soket hatasina gore sonucu siniflandir.
        private static ConnResult Classify(Exception ex)
        {
            for (Exception e = ex; e != null; e = e.InnerException)
            {
                var se = e as SocketException;
                if (se == null) continue;
                switch (se.SocketErrorCode)
                {
                    case SocketError.ConnectionReset:
                    case SocketError.ConnectionAborted:
                        return ConnResult.Reset;
                    case SocketError.TimedOut:
                        return ConnResult.Timeout;
                    case SocketError.ConnectionRefused:
                    case SocketError.HostUnreachable:
                    case SocketError.NetworkUnreachable:
                        return ConnResult.ConnectTimeout;
                }
            }
            return ConnResult.TlsError;
        }
    }
}
