// NewWRLDPI - AppConfig testleri (config.ini satirlari <-> ayarlar)
using System;
using System.Collections.Generic;

namespace NewWRLDPI.Tests
{
    internal static class AppConfigTests
    {
        public static void Register()
        {
            TestRunner.Add("AppConfig.FromLines: bos -> dns_mode auto", Default);
            TestRunner.Add("AppConfig.FromLines: eski set_dns=0 -> system", LegacyOff);
            TestRunner.Add("AppConfig.FromLines: eski set_dns=1 -> auto", LegacyOn);
            TestRunner.Add("AppConfig.FromLines: dns_mode acik yazilmissa set_dns'i ezer", ExplicitWins);
            TestRunner.Add("AppConfig.FromLines: stub anahtarlari", StubKeys);
            TestRunner.Add("AppConfig.ToLines: dns_mode yazilir, set_dns yazilmaz", ToLines);
            TestRunner.Add("AppConfig: http_host_split varsayilan kapali, okunur ve motora gecer (M6)", HttpHostSplit);
            TestRunner.Add("AppConfig: drop_injected varsayilan kapali, okunur ve motora gecer (M7)", DropInjected);
            TestRunner.Add("AppConfig: gidis-donus", RoundTrip);
            TestRunner.Add("AppConfig: ipv6 / multi_segment okunur, yazilir, motora gecer (M1/M2 geri gelmesin)", Ipv6MultiSegmentRoundTrip);
            TestRunner.Add("AppConfig: roblox_relay okunur/yazilir, varsayilan kapali", RobloxRelayFlag);
        }

        private static void RobloxRelayFlag()
        {
            var d = AppConfig.FromLines(new string[0]);
            Assert.False(d.RobloxRelay, "varsayilan kapali");
            var c = AppConfig.FromLines(new[] { "roblox_relay=1" });
            Assert.True(c.RobloxRelay, "roblox_relay=1 okunur");
            string all = string.Join("\n", c.ToLines().ToArray());
            Assert.True(all.IndexOf("roblox_relay=1") >= 0, "yazilir: " + all);
            var e = AppConfig.FromLines(c.ToLines());
            Assert.True(e.RobloxRelay, "gidis-donus");
        }

        private static void Ipv6MultiSegmentRoundTrip()
        {
            var c = AppConfig.FromLines(new[] { "ipv6=1", "multi_segment=1" });
            Assert.True(c.HandleIPv6, "ipv6=1 okunur");
            Assert.True(c.MultiSegment, "multi_segment=1 okunur");
            var o = c.ToEngineOptions();
            Assert.True(o.HandleIPv6, "motora ipv6 gecer");
            Assert.True(o.MultiSegment, "motora multi_segment gecer");
            string all = string.Join("\n", c.ToLines().ToArray());
            Assert.True(all.IndexOf("ipv6=1") >= 0, "ipv6 yazilir: " + all);
            Assert.True(all.IndexOf("multi_segment=1") >= 0, "multi_segment yazilir: " + all);
            var d = AppConfig.FromLines(new string[0]);
            Assert.False(d.HandleIPv6, "varsayilan ipv6 kapali");
            Assert.False(d.MultiSegment, "varsayilan multi_segment kapali");
        }

        private static void Default()
        {
            var c = AppConfig.FromLines(new string[0]);
            Assert.Equal((int)DnsMode.Auto, (int)c.DnsMode, "varsayilan auto");
            Assert.True(c.StubFallback, "stub_fallback varsayilan acik");
            Assert.True(c.StubLocalToUpstream, "stub_local_to_upstream varsayilan acik");
            Assert.Equal("", c.DohEndpoints, "doh_endpoints bos");
        }

        private static void LegacyOff()
        {
            var c = AppConfig.FromLines(new[] { "set_dns=0" });
            Assert.Equal((int)DnsMode.System, (int)c.DnsMode, "set_dns=0 -> system");
        }

        private static void LegacyOn()
        {
            var c = AppConfig.FromLines(new[] { "set_dns=1", "dns1=8.8.8.8" });
            Assert.Equal((int)DnsMode.Auto, (int)c.DnsMode, "set_dns=1 -> auto");
            Assert.Equal("8.8.8.8", c.DnsPrimary, "dns1 okunur");
        }

        private static void ExplicitWins()
        {
            var c = AppConfig.FromLines(new[] { "set_dns=0", "dns_mode=local_stub" });
            Assert.Equal((int)DnsMode.LocalStub, (int)c.DnsMode, "dns_mode kazanir");
            c = AppConfig.FromLines(new[] { "dns_mode=doh_windows", "set_dns=0" });
            Assert.Equal((int)DnsMode.DohWindows, (int)c.DnsMode, "sira onemsiz");
        }

        private static void StubKeys()
        {
            var c = AppConfig.FromLines(new[] { "stub_fallback=0", "stub_local_to_upstream=false", "doh_endpoints=dns.google@8.8.8.8" });
            Assert.False(c.StubFallback, "stub_fallback=0");
            Assert.False(c.StubLocalToUpstream, "stub_local_to_upstream=false");
            Assert.Equal("dns.google@8.8.8.8", c.DohEndpoints, "doh_endpoints");
        }

        private static void ToLines()
        {
            var c = new AppConfig();
            c.DnsMode = DnsMode.LocalStub;
            string all = string.Join("\n", c.ToLines().ToArray());
            Assert.True(all.IndexOf("dns_mode=local_stub") >= 0, "dns_mode satiri");
            Assert.True(all.IndexOf("set_dns=") < 0, "eski set_dns yazilmaz");
            Assert.True(all.IndexOf("stub_fallback=1") >= 0, "stub_fallback satiri");
        }

        private static void HttpHostSplit()
        {
            var c = new AppConfig();
            Assert.False(c.HttpHostSplit, "varsayilan kapali");
            Assert.False(c.ToEngineOptions().HttpHostSplit, "motor varsayilani kapali");
            string all = string.Join("\n", c.ToLines().ToArray());
            Assert.True(all.IndexOf("http_host_split=0") >= 0, "satir yazilir");
            var d = AppConfig.FromLines(new string[] { "http_host_split=1" });
            Assert.True(d.HttpHostSplit, "okunur");
            var o = d.ToEngineOptions();
            Assert.True(o.HttpHostSplit, "motora gecer");
            Assert.True(o.Describe().IndexOf("http-host") >= 0, "Describe notu: " + o.Describe());
            Assert.True(AppConfig.FromLines(d.ToLines()).HttpHostSplit, "gidis-donus");
        }

        private static void DropInjected()
        {
            var c = new AppConfig();
            Assert.False(c.DropInjected, "varsayilan kapali");
            Assert.False(c.ToEngineOptions().DropInjected, "motor varsayilani kapali");
            string all = string.Join("\n", c.ToLines().ToArray());
            Assert.True(all.IndexOf("drop_injected=0") >= 0, "satir yazilir");
            var d = AppConfig.FromLines(new string[] { "drop_injected=1" });
            Assert.True(d.DropInjected, "okunur");
            var o = d.ToEngineOptions();
            Assert.True(o.DropInjected, "motora gecer");
            Assert.True(o.Describe().IndexOf("rst-suz") >= 0, "Describe notu: " + o.Describe());
            Assert.True(AppConfig.FromLines(d.ToLines()).DropInjected, "gidis-donus");
        }

        private static void RoundTrip()
        {
            var c = new AppConfig();
            c.Profile = "Vodafone";
            c.DnsMode = DnsMode.DohWindows;
            c.DnsPrimary = "9.9.9.9";
            c.StubFallback = false;
            c.DohEndpoints = "a@1.2.3.4;b/x@5.6.7.8";
            var d = AppConfig.FromLines(c.ToLines());
            Assert.Equal("Vodafone", d.Profile, "profil");
            Assert.Equal((int)DnsMode.DohWindows, (int)d.DnsMode, "mod");
            Assert.Equal("9.9.9.9", d.DnsPrimary, "dns1");
            Assert.False(d.StubFallback, "stub_fallback");
            Assert.Equal(c.DohEndpoints, d.DohEndpoints, "doh_endpoints");
        }
    }
}
