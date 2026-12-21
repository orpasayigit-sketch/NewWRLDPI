// NewWRLDPI - NetshDoh testleri (D12: "netsh dns show encryption" ciktisinin dogrulanmasi)
using System;

namespace NewWRLDPI.Tests
{
    internal static class NetshDohTests
    {
        private const string Tpl = "https://cloudflare-dns.com/dns-query";

        public static void Register()
        {
            TestRunner.Add("NetshDoh: Ingilizce cikti, autoupgrade yes -> Verified", EnglishYes);
            TestRunner.Add("NetshDoh: Ingilizce cikti, autoupgrade no -> AutoUpgradeOff", EnglishNo);
            TestRunner.Add("NetshDoh: kayit yok / bos / baska sablon -> NotRegistered", NotRegistered);
            TestRunner.Add("NetshDoh: Turkce etiket (Otomatik yukseltme : Evet) -> Verified", TurkishLabel);
            TestRunner.Add("NetshDoh: bilinmeyen etiket, sablondan sonraki satir konumla okunur", Positional);
            TestRunner.Add("NetshDoh: deger taninmiyorsa Unknown, Usable kabul eder", UnknownValue);
            TestRunner.Add("NetshDoh.ParseYesNo: evet/hayir/yes/no/bilinmeyen", YesNo);
            TestRunner.Add("NetshDoh.ParseRegistration (D11): Windows 11 hazir girdisi okunur", RegEnglish);
            TestRunner.Add("NetshDoh.ParseRegistration (D11): kayit yok / bos -> Registered=false", RegNone);
            TestRunner.Add("NetshDoh.ParseRegistration (D11): bilinmeyen etiketler konumla okunur", RegPositional);
            TestRunner.Add("NetshDoh.ParseRegistration (D11): guvensiz sablon -> null", RegUnsafe);
        }

        private static string Show(string tplLine, string autoLine, string udpLine)
        {
            return "\r\nEncryption settings for 1.1.1.1\r\n" +
                   "----------------------------------------------------------------------\r\n" +
                   tplLine + "\r\n" + autoLine + "\r\n" + udpLine + "\r\n";
        }

        private static void EnglishYes()
        {
            string o = Show("DNS-over-HTTPS template          : " + Tpl,
                            "Auto-upgrade                     : yes",
                            "UDP-fallback                     : no");
            Assert.True(NetshDoh.ParseShowEncryption(o, Tpl) == DohRegState.Verified, "Verified bekleniyordu");
            Assert.True(NetshDoh.Usable(DohRegState.Verified), "Verified kullanilabilir");
        }

        private static void EnglishNo()
        {
            // Windows 11'in onceden kayitli girdisi: sablon var, otomatik yukseltme kapali.
            string o = Show("DNS-over-HTTPS template          : " + Tpl,
                            "Auto-upgrade                     : no",
                            "UDP-fallback                     : no");
            DohRegState st = NetshDoh.ParseShowEncryption(o, Tpl);
            Assert.True(st == DohRegState.AutoUpgradeOff, "AutoUpgradeOff bekleniyordu: " + st);
            Assert.False(NetshDoh.Usable(st), "kapali otomatik yukseltme kullanilamaz");
        }

        private static void NotRegistered()
        {
            Assert.True(NetshDoh.ParseShowEncryption("", Tpl) == DohRegState.NotRegistered, "bos");
            Assert.True(NetshDoh.ParseShowEncryption(null, Tpl) == DohRegState.NotRegistered, "null");
            Assert.True(NetshDoh.ParseShowEncryption("There are no encryption settings for 1.1.1.1.", Tpl) == DohRegState.NotRegistered, "kayit yok");
            string other = Show("DNS-over-HTTPS template          : https://dns.google/dns-query",
                                "Auto-upgrade                     : yes",
                                "UDP-fallback                     : no");
            Assert.True(NetshDoh.ParseShowEncryption(other, Tpl) == DohRegState.NotRegistered, "baska sablon");
            Assert.False(NetshDoh.Usable(DohRegState.NotRegistered), "kayitsiz kullanilamaz");
        }

        private static void TurkishLabel()
        {
            string o = Show("HTTPS üzerinden DNS şablonu : " + Tpl,
                            "Otomatik yükseltme : Evet",
                            "UDP geri dönüşü : Hayır");
            Assert.True(NetshDoh.ParseShowEncryption(o, Tpl) == DohRegState.Verified, "Verified bekleniyordu");
            string off = Show("HTTPS üzerinden DNS şablonu : " + Tpl,
                              "Otomatik yükseltme : Hayır",
                              "UDP geri dönüşü : Hayır");
            Assert.True(NetshDoh.ParseShowEncryption(off, Tpl) == DohRegState.AutoUpgradeOff, "AutoUpgradeOff bekleniyordu");
        }

        private static void Positional()
        {
            // Etiket hic tanınmasa da netsh sirasi: sablon, otomatik yukseltme, UDP geri donusu.
            string on = Show("Sablon xyz : " + Tpl, "Etiket1 : yes", "Etiket2 : no");
            Assert.True(NetshDoh.ParseShowEncryption(on, Tpl) == DohRegState.Verified, "konum: yes");
            string off = Show("Sablon xyz : " + Tpl, "Etiket1 : no", "Etiket2 : yes");
            Assert.True(NetshDoh.ParseShowEncryption(off, Tpl) == DohRegState.AutoUpgradeOff, "konum: no");
            // Sablon son satir, ardinda satir yok -> Unknown
            Assert.True(NetshDoh.ParseShowEncryption("Sablon : " + Tpl, Tpl) == DohRegState.Unknown, "devam satiri yok");
        }

        private static void UnknownValue()
        {
            string o = Show("DNS-over-HTTPS template : " + Tpl, "Auto-upgrade : ja", "UDP-fallback : nein");
            DohRegState st = NetshDoh.ParseShowEncryption(o, Tpl);
            Assert.True(st == DohRegState.Unknown, "Unknown bekleniyordu: " + st);
            Assert.True(NetshDoh.Usable(st), "Unknown (sablon kayitli) kullanilabilir");
        }

        private static void YesNo()
        {
            Assert.Equal(1, NetshDoh.ParseYesNo("yes"), "yes");
            Assert.Equal(1, NetshDoh.ParseYesNo(" Evet "), "Evet");
            Assert.Equal(0, NetshDoh.ParseYesNo("no"), "no");
            Assert.Equal(0, NetshDoh.ParseYesNo("Hayır"), "Hayir");
            Assert.Equal(0, NetshDoh.ParseYesNo("HAYIR".ToLowerInvariant()), "hayir kucuk");
            Assert.Equal(-1, NetshDoh.ParseYesNo("belki"), "bilinmeyen");
            Assert.Equal(-1, NetshDoh.ParseYesNo(null), "null");
        }

        private static void RegEnglish()
        {
            string o = Show("DNS-over-HTTPS template          : " + Tpl,
                            "Auto-upgrade                     : no",
                            "UDP-fallback                     : yes");
            DohRegBackup r = NetshDoh.ParseRegistration("1.1.1.1", o);
            Assert.NotNull(r, "kayit okunmali");
            Assert.True(r.Registered, "kayitli");
            Assert.Equal(Tpl, r.Template, "sablon");
            Assert.False(r.AutoUpgrade, "otomatik yukseltme kapali");
            Assert.True(r.UdpFallback, "udp geri dusme acik");
            Assert.Equal("1.1.1.1", r.Server, "sunucu");
        }

        private static void RegNone()
        {
            DohRegBackup r = NetshDoh.ParseRegistration("8.8.8.8", "There are no encryption settings for 8.8.8.8.");
            Assert.NotNull(r, "bilgi var");
            Assert.False(r.Registered, "kayit yok");
            r = NetshDoh.ParseRegistration("8.8.8.8", "");
            Assert.NotNull(r, "bos cikti");
            Assert.False(r.Registered, "bos cikti kayit yok");
        }

        private static void RegPositional()
        {
            string o = Show("Sablon                           : " + Tpl,
                            "Etiket1                          : Evet",
                            "Etiket2                          : Hayir");
            DohRegBackup r = NetshDoh.ParseRegistration("1.1.1.1", o);
            Assert.NotNull(r, "okunmali");
            Assert.True(r.AutoUpgrade, "1. satir otomatik yukseltme");
            Assert.False(r.UdpFallback, "2. satir udp");
            string bad = Show("Sablon                           : " + Tpl,
                              "Etiket1                          : ???",
                              "Etiket2                          : ???");
            r = NetshDoh.ParseRegistration("1.1.1.1", bad);
            Assert.False(r.AutoUpgrade, "okunamayan -> no");
            Assert.False(r.UdpFallback, "okunamayan -> no");
        }

        private static void RegUnsafe()
        {
            string o = Show("DNS-over-HTTPS template          : https://x\"y/dns-query",
                            "Auto-upgrade                     : no",
                            "UDP-fallback                     : no");
            Assert.Null(NetshDoh.ParseRegistration("1.1.1.1", o), "tirnakli sablon reddedilir");
        }
    }
}
