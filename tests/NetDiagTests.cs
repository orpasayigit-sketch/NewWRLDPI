// NewWRLDPI - NetDiag testleri (tani raporu: ozet hukumleri ve bicim) — ag yok, uydurma veri
using System;
using System.Collections.Generic;
using System.Net;

namespace NewWRLDPI.Tests
{
    internal static class NetDiagTests
    {
        public static void Register()
        {
            TestRunner.Add("NetDiag.UdpVerdict: KAPALI / KISMİ / AÇIK", UdpVerdict);
            TestRunner.Add("NetDiag.Render: baslik ve bolum sirasi", RenderOrder);
            TestRunner.Add("NetDiag.Render: hedef satirlari ve engel sayfasi imzasi", RenderTarget);
            TestRunner.Add("NetDiag.Summarize: DNS sinkhole + DoH var -> DNS sifrele onerisi", SumSinkhole);
            TestRunner.Add("NetDiag.Summarize: DNS temiz, TLS RST -> SNI engeli, Otomatik bul", SumSniRst);
            TestRunner.Add("NetDiag.Summarize: TCP baglanamiyor -> IP engeli", SumIpBlock);
            TestRunner.Add("NetDiag.Summarize: hepsi acik -> engel gorunmuyor", SumOpen);
            TestRunner.Add("NetDiag.Summarize: dis UDP53 ve DoH sayilari", SumCounts);
            TestRunner.Add("NetDiag.Summarize: DoH sertifikasinda Fortinet -> FortiGate imzasi", SumFortinetCert);
            TestRunner.Add("NetDiag.Summarize: tcp443 olculmemis hedef SNI engeli sayilmaz", SumUntestedTarget);
            TestRunner.Add("NetDiag.Summarize/Render: dis UDP53 olculmemisse 'olculemedi'", SumUdp53Untested);
            TestRunner.Add("NetDiag.Summarize: oneri var olmayan local_stub modunu onermez", SumNoLocalStubAdvice);
            TestRunner.Add("DiagData.Clone: kopya sonradan yazilan satirlardan etkilenmez", CloneIndependent);
            TestRunner.Add("NetDiag.Guarded: firlatan govde olayi yine isaretler, surec dusmez", Guarded);
            TestRunner.Add("NetDiag.IsRelayRedirect: hosts blogu + listedeki ad + loopback (U10)", RelayRedirect);
            TestRunner.Add("NetDiag.PickTcpIp: relay hedefinde 127.0.0.1 secilmez (U10)", PickTcpIp);
            TestRunner.Add("NetDiag.Summarize/Render: hosts relay sinkhole sayilmaz (U10)", SumHostsRelay);
            TestRunner.Add("NetDiag.IsRelayListening: 127.0.0.1/0.0.0.0:443 dinleyen (U14)", RelayListening);
            TestRunner.Add("NetDiag.Summarize/Render: bayat hosts blogu ayri bildirilir, sinkhole sayilmaz (U14)", SumHostsStale);
        }

        private static void SumUntestedTarget()
        {
            var d = Base();
            var t = T("discord.com", "162.159.128.233", "162.159.128.233", Sinkhole.None, ConnResult.Timeout, null);
            t.Tcp443Tested = false;   // zaman asimi: sonda hic calismadi, varsayilan Timeout kaldi
            d.Targets.Add(t);
            string s = string.Join("\n", NetDiag.Summarize(d).ToArray());
            Assert.True(s.IndexOf("SNI engeli") < 0, "olculmemis hedef RST sayilmaz: " + s);
            Assert.True(s.IndexOf("ozet.discord.tcp443: ölçülemedi") >= 0, "tcp443 olculemedi: " + s);
            Assert.True(s.IndexOf("ozet.engel_turu: ölçülemedi") >= 0, "engel turu olculemedi: " + s);
            Assert.True(s.IndexOf("Otomatik bul") < 0, "olcum yokken Otomatik bul onerilmez: " + s);
        }

        private static void SumUdp53Untested()
        {
            var d = Base();
            d.ExternalUdp53Tested = false; d.ExternalUdp53Blocked = false;
            string s = string.Join("\n", NetDiag.Summarize(d).ToArray());
            Assert.True(s.IndexOf("ozet.dis_udp53: ölçülemedi") >= 0, "ozet olculemedi: " + s);
            Assert.True(s.IndexOf("ozet.dis_udp53: AÇIK") < 0, "AÇIK denmez");
            string r = NetDiag.Render(d);
            Assert.True(r.IndexOf("udp53.dis_erisim: ölçülemedi") >= 0, "render olculemedi");
            d.ExternalUdp53Tested = true;
            Assert.True(string.Join("\n", NetDiag.Summarize(d).ToArray()).IndexOf("ozet.dis_udp53: AÇIK") >= 0, "olculdu -> AÇIK");
        }

        private static void SumNoLocalStubAdvice()
        {
            var d = Base();
            d.Targets.Add(T("discord.com", "10.20.0.99", "162.159.128.233", Sinkhole.PrivateIp, ConnResult.Ok, null));
            string s = string.Join("\n", NetDiag.Summarize(d).ToArray());
            Assert.True(s.IndexOf("local_stub") < 0, "var olmayan mod onerilmez: " + s);
            Assert.True(s.IndexOf("Otomatik") >= 0, "Otomatik (Windows DoH) onerilir: " + s);
        }

        private static void CloneIndependent()
        {
            var d = Base();
            d.SystemRows.Add("a");
            d.Targets.Add(T("discord.com", "1.2.3.4", "1.2.3.4", Sinkhole.None, ConnResult.Ok, null));
            d.Notes.Add("n1");
            var c = d.Clone();
            d.SystemRows.Add("b"); d.PlainRows.Add("p"); d.DohRows.Add("x"); d.UdpRows.Add("u"); d.Hops.Add("h"); d.Notes.Add("n2");
            d.Targets.Add(T("www.roblox.com", "5.6.7.8", "5.6.7.8", Sinkhole.None, ConnResult.Ok, null));
            d.Targets[0].Tcp443 = ConnResult.Reset;
            d.DohWorking.Add("z");
            Assert.Equal(1, c.SystemRows.Count, "SystemRows kopya");
            Assert.Equal(0, c.PlainRows.Count, "PlainRows kopya");
            Assert.Equal(0, c.DohRows.Count, "DohRows kopya");
            Assert.Equal(0, c.UdpRows.Count, "UdpRows kopya");
            Assert.Equal(0, c.Hops.Count, "Hops kopya");
            Assert.Equal(1, c.Notes.Count, "Notes kopya");
            Assert.Equal(1, c.Targets.Count, "Targets kopya");
            Assert.Equal((int)ConnResult.Ok, (int)c.Targets[0].Tcp443, "hedef nesnesi de kopya");
            Assert.Equal(2, c.DohWorking.Count, "DohWorking kopya");
            Assert.Equal("1.3.0", c.Version, "skaler alanlar");
            Assert.Equal("kapalı", c.EngineState, "motor");
        }

        private static List<IPAddress> Ips(params string[] a)
        {
            var l = new List<IPAddress>();
            foreach (string x in a) l.Add(IPAddress.Parse(x));
            return l;
        }

        private static void RelayRedirect()
        {
            string[] list = HostsFile.DefaultHosts;
            Assert.True(NetDiag.IsRelayRedirect("www.roblox.com", Ips("127.0.0.1"), true, list), "uygulanmis + listede + loopback");
            Assert.True(NetDiag.IsRelayRedirect("WWW.Roblox.com.", Ips("127.0.0.1"), true, list), "harf/sondaki nokta farki");
            Assert.False(NetDiag.IsRelayRedirect("www.roblox.com", Ips("127.0.0.1"), false, list), "blok yoksa gercek sinkhole olabilir");
            Assert.False(NetDiag.IsRelayRedirect("discord.com", Ips("127.0.0.1"), true, list), "listede olmayan ad");
            Assert.False(NetDiag.IsRelayRedirect("www.roblox.com", Ips("10.20.0.99"), true, list), "ozel IP loopback degil -> sinkhole hukmu kalir");
            Assert.False(NetDiag.IsRelayRedirect("www.roblox.com", Ips("127.0.0.1", "128.116.5.3"), true, list), "karisik adresler");
            Assert.False(NetDiag.IsRelayRedirect("www.roblox.com", new List<IPAddress>(), true, list), "bos liste");
            Assert.False(NetDiag.IsRelayRedirect("www.roblox.com", null, true, list), "null liste");
            Assert.False(NetDiag.IsRelayRedirect(null, Ips("127.0.0.1"), true, list), "null ad");
            Assert.False(NetDiag.IsRelayRedirect("www.roblox.com", Ips("127.0.0.1"), true, null), "null ad listesi");
        }

        private static void PickTcpIp()
        {
            var r = NetDiag.PickTcpIp(Ips("128.116.5.3"), Ips("127.0.0.1"), true);
            Assert.Equal("128.116.5.3", r == null ? "null" : r.ToString(), "relay: DoH adresi");
            Assert.True(NetDiag.PickTcpIp(null, Ips("127.0.0.1"), true) == null, "relay + DoH yok -> olculmez");
            Assert.True(NetDiag.PickTcpIp(Ips("127.0.0.1"), Ips("127.0.0.1"), true) == null, "relay + DoH da ozel -> olculmez");
            r = NetDiag.PickTcpIp(null, Ips("10.20.0.99"), false);
            Assert.Equal("10.20.0.99", r == null ? "null" : r.ToString(), "relay degil: eski davranis (sistemin ilk adresi)");
            r = NetDiag.PickTcpIp(Ips("10.0.0.1"), Ips("10.20.0.99", "162.159.128.233"), false);
            Assert.Equal("162.159.128.233", r == null ? "null" : r.ToString(), "relay degil: sistemin genel adresi");
            Assert.True(NetDiag.PickTcpIp(null, null, false) == null, "hic adres yok");
        }

        private static void SumHostsRelay()
        {
            var d = Base();
            d.Targets.Add(T("discord.com", "162.159.128.233", "162.159.128.233", Sinkhole.None, ConnResult.Ok, null));
            d.Targets.Add(T("www.roblox.com", "127.0.0.1", "128.116.5.3", Sinkhole.HostsRelay, ConnResult.Ok, null));
            string s = string.Join("\n", NetDiag.Summarize(d).ToArray());
            Assert.True(s.IndexOf("SINKHOLE") < 0, "relay sinkhole sayilmaz: " + s);
            Assert.True(s.IndexOf("DNS sinkhole") < 0, "engel turu DNS sinkhole degil: " + s);
            Assert.True(s.IndexOf("ozet.roblox.dns: hosts → yerel relay") >= 0, "relay satiri: " + s);
            Assert.True(s.IndexOf("ozet.engel_turu: engel görünmüyor") >= 0, "engel yok: " + s);
            Assert.True(s.IndexOf("ozet.relay: www.roblox.com") >= 0, "relay ozet notu: " + s);
            Assert.True(s.IndexOf("DNS'i şifreleyin") < 0, "DNS onerisi verilmez: " + s);
            string r = NetDiag.Render(d);
            Assert.True(r.IndexOf("hedef[www.roblox.com].ip_sistem: 127.0.0.1 → hosts → yerel relay") >= 0, "render etiketi: " + r);
            Assert.True(r.IndexOf("SINKHOLE") < 0, "render'da SINKHOLE yok");

            // Relay + DoH adresi yok: tcp443 olculmedi, SNI engeli denmez.
            var d2 = Base();
            var t = T("www.roblox.com", "127.0.0.1", "-", Sinkhole.HostsRelay, ConnResult.Timeout, null);
            t.Tcp443Tested = false;
            d2.Targets.Add(t);
            string s2 = string.Join("\n", NetDiag.Summarize(d2).ToArray());
            Assert.True(s2.IndexOf("ozet.roblox.tcp443: ölçülemedi") >= 0, "olculemedi: " + s2);
            Assert.True(s2.IndexOf("SNI engeli") < 0 && s2.IndexOf("sinkhole") < 0, "hukum yok: " + s2);
        }

        private static void RelayListening()
        {
            var lo = new IPEndPoint(IPAddress.Loopback, 443);
            var any = new IPEndPoint(IPAddress.Any, 443);
            var lan = new IPEndPoint(IPAddress.Parse("192.168.1.5"), 443);
            var other = new IPEndPoint(IPAddress.Loopback, 8443);
            Assert.True(NetDiag.IsRelayListening(new IPEndPoint[] { other, lo }, 443), "127.0.0.1:443 -> dinleyen var");
            Assert.True(NetDiag.IsRelayListening(new IPEndPoint[] { any }, 443), "0.0.0.0:443 127.0.0.1'i de kabul eder");
            Assert.False(NetDiag.IsRelayListening(new IPEndPoint[] { lan, other }, 443), "yalnizca LAN adresi / baska port");
            Assert.False(NetDiag.IsRelayListening(new IPEndPoint[0], 443), "dinleyen yok");
            Assert.False(NetDiag.IsRelayListening(new IPEndPoint[] { null }, 443), "null eleman");
            Assert.False(NetDiag.IsRelayListening(null, 443), "null dizi");
        }

        private static void SumHostsStale()
        {
            var d = Base();
            d.Targets.Add(T("discord.com", "162.159.128.233", "162.159.128.233", Sinkhole.None, ConnResult.Ok, null));
            d.Targets.Add(T("www.roblox.com", "127.0.0.1", "128.116.5.3", Sinkhole.HostsStale, ConnResult.Ok, null));
            string s = string.Join("\n", NetDiag.Summarize(d).ToArray());
            Assert.True(s.IndexOf("SINKHOLE") < 0 && s.IndexOf("DNS sinkhole") < 0, "bayat blok sinkhole sayilmaz: " + s);
            Assert.True(s.IndexOf("ozet.roblox.dns: bayat hosts bloğu (127.0.0.1, relay çalışmıyor)") >= 0, "dns satiri: " + s);
            Assert.True(s.IndexOf("ozet.hosts_bayat: www.roblox.com") >= 0, "bayat ozet notu: " + s);
            Assert.True(s.IndexOf("ozet.relay:") < 0, "canli relay denmez: " + s);
            Assert.True(s.IndexOf("ozet.oneri: Ağ engeli görünmüyor; Roblox'u bozan") >= 0, "oneri bayat bloga isaret eder: " + s);
            string r = NetDiag.Render(d);
            Assert.True(r.IndexOf("hedef[www.roblox.com].ip_sistem: 127.0.0.1 → bayat hosts bloğu") >= 0, "render etiketi: " + r);
        }

        private static void Guarded()
        {
            var ev = new System.Threading.ManualResetEvent(false);
            string err = null;
            NetDiag.Guarded(() => { throw new InvalidOperationException("patladı"); }, ev, e => err = e);
            Assert.True(ev.WaitOne(0), "olay isaretlendi");
            Assert.NotNull(err, "hata bildirildi");
            Assert.True(err.IndexOf("patladı") >= 0, "hata metni: " + err);
            var ev2 = new System.Threading.ManualResetEvent(false);
            bool ran = false;
            NetDiag.Guarded(() => { ran = true; }, ev2, null);
            Assert.True(ran && ev2.WaitOne(0), "normal govde calisir ve isaretler");
        }

        private static void SumFortinetCert()
        {
            var d = Base();
            d.Targets.Add(T("discord.com", "162.159.128.233", "162.159.128.233", Sinkhole.None, ConnResult.Reset, null));
            d.DohRows.Add("doh[dns.mullvad.net@194.242.2.2].discord.com: BAŞARISIZ TLS dogrulama [sertifika: CN=de-fra-dns-001.mullvad.net | veren: E=support@fortinet.com, CN=FG4H0FT924903548, O=Fortinet]");
            string s = string.Join("\n", NetDiag.Summarize(d).ToArray());
            Assert.True(s.IndexOf("FortiGate") >= 0, "imza FortiGate: " + s);
            Assert.True(s.IndexOf("SSL denetimi") >= 0, "SSL denetimi notu: " + s);
        }

        private static DiagData Base()
        {
            var d = new DiagData();
            d.Version = "1.3.0";
            d.WindowsVersion = "10.0.26300";
            d.Win11 = true;
            d.EngineState = "kapalı";
            d.DohTotal = 8;
            d.DohOkCount = 2;
            d.DohWorking.Add("cloudflare-dns.com@104.16.248.249");
            d.DohWorking.Add("dns.adguard-dns.com@94.140.14.14");
            d.ExternalUdp53Tested = true;
            d.ExternalUdp53Blocked = false;
            d.UdpOk = 2; d.UdpTotal = 2;
            d.ControlTcp443 = "OK";
            return d;
        }

        private static DiagTarget T(string host, string sysIp, string dohIp, Sinkhole s, ConnResult tcp, string fp)
        {
            return new DiagTarget
            {
                Host = host, SystemIps = sysIp, DohIps = dohIp, Sinkhole = s,
                Tcp443 = tcp, Tcp443Tested = true, Tcp443Detail = dohIp + " - detay", Http80Line = "302 Location: http://10.20.0.1/block",
                Fingerprint = fp
            };
        }

        private static void UdpVerdict()
        {
            Assert.Equal("KAPALI", NetDiag.UdpVerdict(0, 3), "0/3");
            Assert.Equal("KISMİ", NetDiag.UdpVerdict(1, 3), "1/3");
            Assert.Equal("AÇIK", NetDiag.UdpVerdict(3, 3), "3/3");
            Assert.Equal("?", NetDiag.UdpVerdict(0, 0), "0/0");
        }

        private static void RenderOrder()
        {
            var d = Base();
            d.Targets.Add(T("discord.com", "162.159.128.233", "162.159.128.233", Sinkhole.None, ConnResult.Ok, null));
            string s = NetDiag.Render(d);
            Assert.True(s.StartsWith("NewWRLDPI Tanı Raporu"), "baslik");
            Assert.True(s.IndexOf("surum: 1.3.0") >= 0, "surum");
            string[] sections = { "## 1. Sistem DNS", "## 2. Düz DNS", "## 3. DoH", "## 4. Discord / Roblox", "## 5. UDP", "## 6. Yol", "## 7. Motor", "## ÖZET" };
            int last = -1;
            foreach (string sec in sections)
            {
                int i = s.IndexOf(sec, StringComparison.Ordinal);
                Assert.True(i > last, sec + " sirada olmali (bulunan " + i + ", onceki " + last + ")");
                last = i;
            }
        }

        private static void RenderTarget()
        {
            var d = Base();
            d.Targets.Add(T("discord.com", "10.20.0.99", "162.159.128.233", Sinkhole.PrivateIp, ConnResult.Reset, "FortiGate"));
            string s = NetDiag.Render(d);
            Assert.True(s.IndexOf("hedef[discord.com].ip_sistem: 10.20.0.99") >= 0, "ip_sistem satiri");
            Assert.True(s.IndexOf("hedef[discord.com].ip_doh: 162.159.128.233") >= 0, "ip_doh satiri");
            Assert.True(s.IndexOf("tcp443[162.159.128.233 SNI=discord.com]: RST") >= 0, "tcp443 satiri: " + s);
            Assert.True(s.IndexOf("http80.engel_sayfasi: FortiGate") >= 0, "imza satiri");
            Assert.True(s.IndexOf("SINKHOLE(özel IP)") >= 0, "sinkhole etiketi");
        }

        private static void SumSinkhole()
        {
            var d = Base();
            d.Targets.Add(T("discord.com", "10.20.0.99", "162.159.128.233", Sinkhole.PrivateIp, ConnResult.Ok, null));
            d.Targets.Add(T("www.roblox.com", "10.20.0.99", "128.116.5.3", Sinkhole.PrivateIp, ConnResult.Ok, null));
            string s = string.Join("\n", NetDiag.Summarize(d).ToArray());
            Assert.True(s.IndexOf("ozet.discord.dns: SINKHOLE") >= 0, "discord dns sinkhole: " + s);
            Assert.True(s.IndexOf("ozet.engel_turu:") >= 0 && s.IndexOf("DNS") >= 0, "engel turu DNS");
            Assert.True(s.IndexOf("ozet.oneri:") >= 0 && s.IndexOf("DNS'i şifreleyin") >= 0, "oneri DNS sifrele: " + s);
        }

        private static void SumSniRst()
        {
            var d = Base();
            d.Targets.Add(T("discord.com", "162.159.128.233", "162.159.128.233", Sinkhole.None, ConnResult.Reset, null));
            d.Targets.Add(T("www.roblox.com", "128.116.5.3", "128.116.5.3", Sinkhole.None, ConnResult.Reset, null));
            string s = string.Join("\n", NetDiag.Summarize(d).ToArray());
            Assert.True(s.IndexOf("ozet.discord.dns: OK") >= 0, "dns ok: " + s);
            Assert.True(s.IndexOf("ozet.discord.tcp443: RST") >= 0, "tcp rst");
            Assert.True(s.IndexOf("SNI") >= 0, "engel turu SNI: " + s);
            Assert.True(s.IndexOf("Otomatik bul") >= 0, "oneri Otomatik bul");
            Assert.True(s.IndexOf("local_stub") < 0, "DNS temizken stub onerilmez");
        }

        private static void SumIpBlock()
        {
            var d = Base();
            d.Targets.Add(T("discord.com", "162.159.128.233", "162.159.128.233", Sinkhole.None, ConnResult.ConnectTimeout, null));
            string s = string.Join("\n", NetDiag.Summarize(d).ToArray());
            Assert.True(s.IndexOf("IP") >= 0, "engel turu IP: " + s);
            Assert.True(s.IndexOf("Aşama 2") >= 0 || s.IndexOf("parçalama işe yaramaz") >= 0, "oneri asama 2: " + s);
        }

        private static void SumOpen()
        {
            var d = Base();
            d.Targets.Add(T("discord.com", "162.159.128.233", "162.159.128.233", Sinkhole.None, ConnResult.Ok, null));
            d.Targets.Add(T("www.roblox.com", "128.116.5.3", "128.116.5.3", Sinkhole.None, ConnResult.Ok, null));
            string s = string.Join("\n", NetDiag.Summarize(d).ToArray());
            Assert.True(s.IndexOf("engel görünmüyor") >= 0, "engel yok: " + s);
        }

        private static void SumCounts()
        {
            var d = Base();
            d.ExternalUdp53Blocked = true;
            d.UdpOk = 0; d.UdpTotal = 3;
            string s = string.Join("\n", NetDiag.Summarize(d).ToArray());
            Assert.True(s.IndexOf("ozet.dis_udp53: ENGELLİ") >= 0, "udp53 engelli: " + s);
            Assert.True(s.IndexOf("ozet.doh: 2/8 çalışıyor (cloudflare-dns.com@104.16.248.249, dns.adguard-dns.com@94.140.14.14)") >= 0, "doh sayisi: " + s);
            Assert.True(s.IndexOf("ozet.udp_cikis: KAPALI") >= 0, "udp cikis: " + s);
            d.ExternalUdp53Blocked = false;
            s = string.Join("\n", NetDiag.Summarize(d).ToArray());
            Assert.True(s.IndexOf("ozet.dis_udp53: AÇIK") >= 0, "udp53 acik");
        }
    }
}
