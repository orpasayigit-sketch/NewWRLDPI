// NewWRLDPI - NetDiag testleri (tani raporu: ozet hukumleri ve bicim) — ag yok, uydurma veri
using System;
using System.Collections.Generic;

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
