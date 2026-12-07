// NewWRLDPI - Yerel TLS relay (Roblox icin)
//
// Yurt/kurum guvenlik duvari (proxy tipi FortiGate) yalnizca ClientHello'daki SNI'ye
// bakip taninan adlara RST atiyor; sahte SNI'yi geciriyor ve Roblox sunuculari icerigi
// HOST basligina gore veriyor (2026-12-07 sahada dogrulandi). Relay:
//   1. Istemci TLS'ini yerelde karsilar (SNI'ye gore yerel kök CA imzali sertifika sunar),
//   2. Gercek Roblox IP'sine SAHTE SNI ile baglanir (guvenlik duvari gecer),
//   3. Sunucunun GERCEK public sertifikasini dogrular (FortiGate/kendi kökümüz degil),
//   4. Cozulmus HTTP baytlarini iki yonde oldugu gibi aktarir (Host basligi degismez).
// Sertifika dogrulamasi ASLA gevsetilmez; yalnizca istemciye kendi kökümüzü sunariz.
using System;
using System.IO;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Threading;

namespace NewWRLDPI
{
    // Okunup tuketilmis ClientHello baytlarini SslStream'e geri "oynatmak" icin:
    // once on-ek, sonra ic akis.
    internal sealed class PrefixStream : Stream
    {
        private readonly byte[] _prefix;
        private int _pos;
        private readonly Stream _inner;

        public PrefixStream(byte[] prefix, Stream inner)
        {
            _prefix = prefix ?? new byte[0];
            _inner = inner;
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            if (_pos < _prefix.Length)
            {
                int n = Math.Min(count, _prefix.Length - _pos);
                Array.Copy(_prefix, _pos, buffer, offset, n);
                _pos += n;
                return n;
            }
            return _inner.Read(buffer, offset, count);
        }

        public override void Write(byte[] buffer, int offset, int count) { _inner.Write(buffer, offset, count); }
        public override void Flush() { _inner.Flush(); }
        public override bool CanRead { get { return true; } }
        public override bool CanWrite { get { return true; } }
        public override bool CanSeek { get { return false; } }
        public override long Length { get { throw new NotSupportedException(); } }
        public override long Position { get { throw new NotSupportedException(); } set { throw new NotSupportedException(); } }
        public override long Seek(long o, SeekOrigin r) { throw new NotSupportedException(); }
        public override void SetLength(long v) { throw new NotSupportedException(); }
        protected override void Dispose(bool disposing) { if (disposing) { try { _inner.Dispose(); } catch { } } base.Dispose(disposing); }
    }

    // Giden (gercek sunucu) sertifika kabul politikasi (saf, test edilir).
    internal static class RelayPolicy
    {
        public static bool AcceptsServerCert(bool chainValid, string issuer)
        {
            if (!chainValid) return false;
            if (issuer == null) return false;
            string low = issuer.ToLowerInvariant();
            if (low.IndexOf("fortinet", StringComparison.Ordinal) >= 0) return false;
            if (low.IndexOf("fortigate", StringComparison.Ordinal) >= 0) return false;
            if (low.IndexOf("newwrldpi", StringComparison.Ordinal) >= 0) return false;
            return true;
        }
    }

    internal sealed class TlsRelay
    {
        private readonly CertAuthority _ca;
        private readonly Action<string> _log;
        private TcpListener _listener;
        private volatile bool _running;

        public int Port { get; private set; }
        public string LastServerCertIssuer;   // tani/log icin

        public TlsRelay(CertAuthority ca, Action<string> log)
        {
            _ca = ca;
            _log = log ?? delegate { };
        }

        public void Start(int port)
        {
            _ca.EnsureRoot();
            _listener = new TcpListener(IPAddress.Loopback, port);
            _listener.Start();
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            _running = true;
            _log("Roblox relay dinliyor: 127.0.0.1:" + Port);
            var t = new Thread(AcceptLoop);
            t.IsBackground = true;
            t.Start();
        }

        public void Stop()
        {
            _running = false;
            try { if (_listener != null) _listener.Stop(); } catch { }
        }

        private void AcceptLoop()
        {
            while (_running)
            {
                TcpClient c;
                try { c = _listener.AcceptTcpClient(); }
                catch { break; }
                var cc = c;
                ThreadPool.QueueUserWorkItem(_ => Handle(cc));
            }
        }

        // Ilk TLS kaydini (ClientHello) oku; SNI'yi cikar, baytlari sakla.
        private static byte[] ReadClientHello(Stream s)
        {
            byte[] hdr = new byte[5];
            int got = 0;
            while (got < 5) { int n = s.Read(hdr, got, 5 - got); if (n <= 0) return null; got += n; }
            if (hdr[0] != 0x16) return null;
            int bodyLen = (hdr[3] << 8) | hdr[4];
            if (bodyLen <= 0 || bodyLen > 16384) return null;
            byte[] all = new byte[5 + bodyLen];
            Array.Copy(hdr, all, 5);
            got = 0;
            while (got < bodyLen) { int n = s.Read(all, 5 + got, bodyLen - got); if (n <= 0) return null; got += n; }
            return all;
        }

        private void Handle(TcpClient client)
        {
            TcpClient outTcp = null;
            try
            {
                client.NoDelay = true;
                var raw = client.GetStream();
                byte[] hello = ReadClientHello(raw);
                if (hello == null) { client.Close(); return; }
                string sni = SniTools.ParseClientHelloSni(hello, hello.Length);
                if (string.IsNullOrEmpty(sni)) { _log("relay: SNI okunamadı, bağlantı kapatıldı."); client.Close(); return; }

                // CDN onundeki (Akamai/CloudFront) adlar icin: giden baglantiyi Roblox'un kendi
                // edge'ine cevir (sahte-SNI orada calisir) ve istemci->sunucu yonunde Host basligini
                // edge adiyla yeniden yaz; yoksa edge orijinal Host icin 404 doner.
                string outHost;
                bool rewriteHost = RelayRoute.TryAlias(sni, out outHost);

                IPAddress target = ResolveClean(outHost);
                if (target == null) { _log("relay: " + outHost + " çözümlenemedi."); client.Close(); return; }
                if (rewriteHost) _log("relay: " + sni + " -> " + outHost + " (CDN takma ad, Host yeniden yazılıyor).");

                // Istemci tarafi: ClientHello'yu geri oynat, SNI'ye gore yaprak sertifikayla sunucu ol.
                var replay = new PrefixStream(hello, raw);
                var clientTls = new SslStream(replay, false);
                var leaf = _ca.GetLeaf(sni);
                clientTls.AuthenticateAsServer(leaf, false, SslProtocols.Tls12, false);

                // Sunucu tarafi: sahte SNI ile gercek Roblox'a baglan, GERCEK sertifikayi dogrula.
                outTcp = new TcpClient();
                var ar = outTcp.BeginConnect(target, 443, null, null);
                if (!ar.AsyncWaitHandle.WaitOne(6000)) { _log("relay: " + target + " bağlantı zaman aşımı."); Close(client, outTcp); return; }
                outTcp.EndConnect(ar);
                outTcp.NoDelay = true;
                outTcp.ReceiveTimeout = 30000; outTcp.SendTimeout = 30000;

                bool certOk = false;
                var serverTls = new SslStream(outTcp.GetStream(), false, (s, cert, chain, errors) =>
                {
                    string issuer = cert != null ? new X509Certificate2(cert).Issuer : null;
                    LastServerCertIssuer = issuer;
                    // Bilerek SAHTE SNI gonderdigimiz icin ad uyusmazligi BEKLENIR; onu yok say.
                    // Geri kalan her hata (zincir guvenilmez, sertifika yok) reddedilir, boylece
                    // gercek public Roblox sertifikasi gecer ama FortiGate MITM'i gecemez.
                    bool chainTrusted = (errors & ~SslPolicyErrors.RemoteCertificateNameMismatch) == SslPolicyErrors.None;
                    certOk = RelayPolicy.AcceptsServerCert(chainTrusted, issuer);
                    return certOk;
                });
                string fakeSni = SniTools.FakeSni(outHost);
                try { serverTls.AuthenticateAsClient(fakeSni, null, SslProtocols.Tls12, false); }
                catch (Exception ex)
                {
                    string reason;
                    if (certOk) reason = ex.Message;
                    else if (!string.IsNullOrEmpty(LastServerCertIssuer)) reason = "sertifika reddedildi: " + LastServerCertIssuer;
                    else reason = "el sıkışma başarısız (ağ/RST ya da motor karışması): " + ex.Message;
                    _log("relay: " + sni + " için sunucu TLS başarısız (" + reason + ").");
                    Close(client, outTcp); return;
                }

                // Iki yonlu aktarim. Istemci->sunucu yonunde (yalnizca) Host yeniden yazilabilir.
                HostRewriter rw = rewriteHost ? new HostRewriter(sni, outHost) : null;
                var t1 = new Thread(() => Pump(clientTls, serverTls, rw)); t1.IsBackground = true;
                var t2 = new Thread(() => Pump(serverTls, clientTls, null)); t2.IsBackground = true;
                t1.Start(); t2.Start();
                t1.Join(); t2.Join();
            }
            catch (Exception ex) { _log("relay hata: " + ex.Message); }
            finally { Close(client, outTcp); }
        }

        // rw != null ise istemci->sunucu baytlari akis halinde yeniden yazilir (Host basligi).
        private static void Pump(Stream from, Stream to, HostRewriter rw)
        {
            try
            {
                byte[] buf = new byte[32768];
                int n;
                while ((n = from.Read(buf, 0, buf.Length)) > 0)
                {
                    if (rw == null)
                    {
                        to.Write(buf, 0, n);
                    }
                    else
                    {
                        byte[] outb = rw.Process(buf, n);
                        if (outb.Length > 0) to.Write(outb, 0, outb.Length);
                    }
                    to.Flush();
                }
                if (rw != null)
                {
                    byte[] tail = rw.Flush();
                    if (tail.Length > 0) { to.Write(tail, 0, tail.Length); to.Flush(); }
                }
            }
            catch { }
            try { to.Dispose(); } catch { }
        }

        private static void Close(TcpClient a, TcpClient b)
        {
            try { if (a != null) a.Close(); } catch { }
            try { if (b != null) b.Close(); } catch { }
        }

        // Gercek IP cozumleme: hosts dosyasini ATLAMALI. Yonlendirme icin Roblox adlari
        // hosts'ta 127.0.0.1'e esleniyor; sistem cozumleyicisi kullanilsa relay kendine
        // baglanip DONGUYE girer. Bu yuzden once sifreli DoH (cloudflare-dns.com@CDN IP),
        // olmazsa dogrudan 1.1.1.1'e duz UDP sorgusu.
        private static IPAddress ResolveClean(string host)
        {
            IPAddress ip = ResolveDoh(host);
            if (ip != null) return ip;
            try
            {
                var pr = DnsProbe.PlainResolve(IPAddress.Parse("1.1.1.1"), host, DnsMessage.TypeA, 2500);
                if (pr != null && pr.Reachable)
                    foreach (var a in pr.Ips) return a;
            }
            catch { }
            return null;
        }

        private static IPAddress ResolveDoh(string host)
        {
            try
            {
                var client = new DohClient();
                string err;
                byte[] resp = client.Exchange("cloudflare-dns.com", "/dns-query", IPAddress.Parse("104.16.248.249"),
                    DnsMessage.BuildQuery(host, DnsMessage.TypeA, DnsProbe.RandomId(), false), 4000, out err);
                if (resp == null) return null;
                var r = DnsMessage.Parse(resp);
                if (r == null) return null;
                foreach (var a in r.Addresses())
                    if (a.AddressFamily == AddressFamily.InterNetwork) return a;
            }
            catch { }
            return null;
        }
    }
}
