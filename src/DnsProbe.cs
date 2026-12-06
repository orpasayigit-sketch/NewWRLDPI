// NewWRLDPI - Ag sondalari (duz DNS, STUN, 53 portu sahibi, TTL izi)
//
// Hepsi acik zaman asimli ve IPv4 odakli. Tani raporu ve DNS guvenlik kapisi
// bunlari kullanir. Stun sinifi saf (test edilir); DnsProbe ag kullanir.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace NewWRLDPI
{
    internal sealed class ProbeResult
    {
        public bool Reachable;          // herhangi bir yanit geldi
        public int Rcode = -1;
        public List<IPAddress> Ips = new List<IPAddress>();
        public int RttMs = -1;
        public string Error = "";
        public DnsResponse Response;

        public string IpsText()
        {
            var parts = new List<string>();
            foreach (var ip in Ips) parts.Add(ip.ToString());
            return parts.Count == 0 ? "-" : string.Join(",", parts.ToArray());
        }
    }

    // RFC 5389 Binding istegi/yaniti (yalnizca XOR-MAPPED-ADDRESS). Saf.
    internal static class Stun
    {
        private static readonly byte[] Cookie = { 0x21, 0x12, 0xA4, 0x42 };

        public static byte[] BuildBinding(byte[] tx12)
        {
            var r = new byte[20];
            r[0] = 0x00; r[1] = 0x01;           // Binding Request
            r[2] = 0; r[3] = 0;                 // uzunluk
            Array.Copy(Cookie, 0, r, 4, 4);
            Array.Copy(tx12, 0, r, 8, 12);
            return r;
        }

        public static IPEndPoint ParseMapped(byte[] resp, byte[] tx12)
        {
            if (resp == null || resp.Length < 20) return null;
            if (resp[0] != 0x01 || resp[1] != 0x01) return null;   // Binding Success
            for (int i = 0; i < 4; i++) if (resp[4 + i] != Cookie[i]) return null;
            for (int i = 0; i < 12; i++) if (resp[8 + i] != tx12[i]) return null;
            int len = (resp[2] << 8) | resp[3];
            int end = Math.Min(resp.Length, 20 + len);
            int pos = 20;
            while (pos + 4 <= end)
            {
                int type = (resp[pos] << 8) | resp[pos + 1];
                int alen = (resp[pos + 2] << 8) | resp[pos + 3];
                int val = pos + 4;
                if (val + alen > end) return null;
                if (type == 0x0020 && alen >= 8)
                {
                    int family = resp[val + 1];
                    int port = (((resp[val + 2] << 8) | resp[val + 3]) ^ 0x2112) & 0xFFFF;
                    if (family == 1 && alen >= 8)
                    {
                        var a = new byte[4];
                        for (int i = 0; i < 4; i++) a[i] = (byte)(resp[val + 4 + i] ^ Cookie[i]);
                        return new IPEndPoint(new IPAddress(a), port);
                    }
                    if (family == 2 && alen >= 20)
                    {
                        var a = new byte[16];
                        for (int i = 0; i < 16; i++)
                        {
                            byte x = i < 4 ? Cookie[i] : tx12[i - 4];
                            a[i] = (byte)(resp[val + 4 + i] ^ x);
                        }
                        return new IPEndPoint(new IPAddress(a), port);
                    }
                    return null;
                }
                pos = val + ((alen + 3) & ~3);
            }
            return null;
        }
    }

    internal static class DnsProbe
    {
        private static readonly Random Rng = new Random();

        public static ushort RandomId()
        {
            lock (Rng) return (ushort)Rng.Next(1, 65535);
        }

        // Tek UDP sorgu; yanit yoksa bir kez daha dener. Yanit baytlari ya da null.
        public static byte[] UdpQuery(IPAddress server, int port, byte[] wire, int timeoutMs, out int rttMs)
        {
            rttMs = -1;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                var sw = Stopwatch.StartNew();
                try
                {
                    using (var u = new UdpClient(server.AddressFamily))
                    {
                        u.Client.ReceiveTimeout = timeoutMs;
                        u.Client.SendTimeout = timeoutMs;
                        u.Connect(server, port);
                        u.Send(wire, wire.Length);
                        IPEndPoint ep = null;
                        byte[] resp = u.Receive(ref ep);
                        rttMs = (int)sw.ElapsedMilliseconds;
                        return resp;
                    }
                }
                catch (SocketException) { }
                catch (ObjectDisposedException) { }
            }
            return null;
        }

        // TCP DNS (2 bayt uzunluk oneki).
        public static byte[] TcpQuery(IPAddress server, int port, byte[] wire, int timeoutMs)
        {
            try
            {
                using (var t = new TcpClient(server.AddressFamily))
                {
                    IAsyncResult ar = t.BeginConnect(server, port, null, null);
                    if (!ar.AsyncWaitHandle.WaitOne(timeoutMs)) return null;
                    t.EndConnect(ar);
                    var ns = t.GetStream();
                    ns.ReadTimeout = timeoutMs;
                    ns.WriteTimeout = timeoutMs;
                    var len = new byte[] { (byte)(wire.Length >> 8), (byte)wire.Length };
                    ns.Write(len, 0, 2);
                    ns.Write(wire, 0, wire.Length);
                    if (!ReadFull(ns, len, 2)) return null;
                    int n = (len[0] << 8) | len[1];
                    if (n < 12 || n > 65535) return null;
                    var resp = new byte[n];
                    return ReadFull(ns, resp, n) ? resp : null;
                }
            }
            catch { return null; }
        }

        private static bool ReadFull(System.IO.Stream s, byte[] buf, int n)
        {
            int got = 0;
            while (got < n)
            {
                int r = s.Read(buf, got, n - got);
                if (r <= 0) return false;
                got += r;
            }
            return true;
        }

        // Duz (port 53) cozumleme sondasi.
        public static ProbeResult PlainResolve(IPAddress server, string name, ushort qtype, int timeoutMs)
        {
            var pr = new ProbeResult();
            ushort id = RandomId();
            byte[] q = DnsMessage.BuildQuery(name, qtype, id, false);
            int rtt;
            byte[] resp = UdpQuery(server, 53, q, timeoutMs, out rtt);
            if (resp == null)
            {
                pr.Error = "ZAMAN ASIMI (" + timeoutMs + " ms x2)";
                return pr;
            }
            pr.Reachable = true;
            pr.RttMs = rtt;
            var r = DnsMessage.Parse(resp);
            if (r == null) { pr.Error = "bozuk yanit"; return pr; }
            if (r.Id != id) { pr.Error = "kimlik uyusmuyor"; return pr; }
            pr.Response = r;
            pr.Rcode = r.Rcode;
            pr.Ips = r.Addresses();
            return pr;
        }

        public static IPEndPoint StunBinding(IPAddress server, int port, int timeoutMs)
        {
            var tx = new byte[12];
            lock (Rng) Rng.NextBytes(tx);
            byte[] req = Stun.BuildBinding(tx);
            try
            {
                using (var u = new UdpClient(server.AddressFamily))
                {
                    u.Client.ReceiveTimeout = timeoutMs;
                    u.Connect(server, port);
                    u.Send(req, req.Length);
                    IPEndPoint ep = null;
                    byte[] resp = u.Receive(ref ep);
                    return Stun.ParseMapped(resp, tx);
                }
            }
            catch { return null; }
        }

        // 53/UDP'yi verilen adreste (ya da 0.0.0.0 / ::) kim dinliyor? Yoksa null.
        public static string Port53Holder(IPAddress addr)
        {
            try
            {
                bool bound = false;
                foreach (var ep in IPGlobalProperties.GetIPGlobalProperties().GetActiveUdpListeners())
                {
                    if (ep.Port != 53) continue;
                    if (ep.Address.Equals(addr) || ep.Address.Equals(IPAddress.Any) || ep.Address.Equals(IPAddress.IPv6Any))
                    {
                        bound = true;
                        break;
                    }
                }
                if (!bound) return null;
                string owner = NetstatOwner(":53 ");
                return owner ?? "bilinmeyen surec";
            }
            catch { return null; }
        }

        // netstat -ano ciktisinda UDP :53 satirinin PID'sini surec adina cevirir.
        private static string NetstatOwner(string portMarker)
        {
            try
            {
                var psi = new ProcessStartInfo("netstat", "-ano -p UDP")
                {
                    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true
                };
                using (var p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(5000);
                    foreach (string line in o.Split('\n'))
                    {
                        if (line.IndexOf(portMarker, StringComparison.Ordinal) < 0) continue;
                        string[] parts = line.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length < 3) continue;
                        int pid;
                        if (!int.TryParse(parts[parts.Length - 1], out pid)) continue;
                        if (pid == Process.GetCurrentProcess().Id) return "NewWRLDPI (bu surec)";
                        try { return Process.GetProcessById(pid).ProcessName + ".exe (PID " + pid + ")"; }
                        catch { return "PID " + pid; }
                    }
                }
            }
            catch { }
            return null;
        }

        // Kisa TTL izi: her atlamada yaniti veren adres (yoksa "*").
        public static List<string> TtlTrace(IPAddress target, int maxHops, int timeoutMs)
        {
            var hops = new List<string>();
            var payload = new byte[32];
            using (var ping = new Ping())
            {
                for (int ttl = 1; ttl <= maxHops; ttl++)
                {
                    try
                    {
                        var sw = Stopwatch.StartNew();
                        PingReply rep = ping.Send(target, timeoutMs, payload, new PingOptions(ttl, true));
                        long ms = sw.ElapsedMilliseconds;
                        if (rep.Status == IPStatus.TtlExpired || rep.Status == IPStatus.Success)
                        {
                            hops.Add(rep.Address + " " + ms + " ms");
                            if (rep.Status == IPStatus.Success) break;
                        }
                        else hops.Add("*");
                    }
                    catch { hops.Add("*"); }
                }
            }
            return hops;
        }
    }
}
