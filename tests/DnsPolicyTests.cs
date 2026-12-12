// NewWRLDPI - DnsPolicy testleri (hangi DNS modu uygulanacak karari)
using System;

namespace NewWRLDPI.Tests
{
    internal static class DnsPolicyTests
    {
        public static void Register()
        {
            TestRunner.Add("DnsPolicy: System istenirse hic degistirme", Sys);
            TestRunner.Add("DnsPolicy: DohWindows Win11 + sonda OK -> DohWindows", DohWin_Ok);
            TestRunner.Add("DnsPolicy: DohWindows Win10 -> degistirme, sebep Win10", DohWin_Win10);
            TestRunner.Add("DnsPolicy: DohWindows sonda basarisiz -> degistirme", DohWin_Fail);
            TestRunner.Add("DnsPolicy: LocalStub DoH ucu varsa -> LocalStub", Stub_Ok);
            TestRunner.Add("DnsPolicy: LocalStub DoH ucu yoksa -> degistirme", Stub_Fail);
            TestRunner.Add("DnsPolicy: Auto Win11 Windows DoH OK -> DohWindows", Auto_DohWin);
            TestRunner.Add("DnsPolicy: Auto Windows DoH yok, stub DoH var -> LocalStub", Auto_Stub);
            TestRunner.Add("DnsPolicy: Auto hicbiri yok -> degistirme", Auto_None);
            TestRunner.Add("DnsPolicy: ParseMode / ModeToString", ParseMode);
            TestRunner.Add("DnsPolicy: LocalStub bu surumde yok -> sebep bunu soyler", Stub_NotShipped);
            TestRunner.Add("DnsPolicy.OnTeardown: Windows DoH motor kapaliyken erisilemiyorsa geri al", Teardown);
            TestRunner.Add("DnsPolicy.ShouldRevertToBackup: sonda duserse ve DNS bizimse eski ayara don", Revert);
            TestRunner.Add("DnsPolicy.ShouldHealWithoutBackup: yedek yok, DNS bizim, sistem cozmuyor, DHCP DNS cozuyor", Heal);
            TestRunner.Add("DnsHelper.SetDns: sablonu olmayan sunucu -> degistirmez, changed=false (D10)", SetDns_UnknownServer);
        }

        // D10: dns-doh.ps1 sarmalayicisi --set-dns cikis koduna bakar. Sablonu
        // olmayan sunucu hicbir sistem cagrisindan once reddedilmeli.
        private static void SetDns_UnknownServer()
        {
            bool changed = true;
            string msg = DnsHelper.SetDns("192.0.2.1", "", out changed);
            Assert.True(!changed, "changed false olmali");
            Assert.True(msg.IndexOf("değiştirilmedi", StringComparison.Ordinal) >= 0, "ileti: " + msg);
            changed = true;
            msg = DnsHelper.SetDns(null, "", out changed);
            Assert.True(!changed, "null sunucu: changed false olmali");
        }

        private static void Stub_NotShipped()
        {
            string why;
            DnsPolicy.Decide(DnsMode.LocalStub, true, true, false, out why);
            Assert.True(why.IndexOf("bu sürümde henüz yok", StringComparison.Ordinal) >= 0, "LocalStub sebebi: " + why);
            DnsPolicy.Decide(DnsMode.Auto, false, false, false, out why);
            Assert.True(why.IndexOf("bu sürümde henüz yok", StringComparison.Ordinal) >= 0, "Auto/Win10 sebebi: " + why);
            Assert.True(why.IndexOf("erişilemedi", StringComparison.Ordinal) < 0, "sinanmayan DoH icin 'erisilemedi' denmez: " + why);
        }

        private static void Teardown()
        {
            Assert.Equal((int)TeardownAction.Reset, (int)DnsPolicy.OnTeardown(DnsMode.LocalStub, true), "stub her zaman geri alinir");
            Assert.Equal((int)TeardownAction.Reset, (int)DnsPolicy.OnTeardown(DnsMode.DohWindows, false), "DoH korumasiz erisilemiyor -> geri al");
            Assert.Equal((int)TeardownAction.Keep, (int)DnsPolicy.OnTeardown(DnsMode.DohWindows, true), "DoH korumasiz da calisiyor -> kalsin (852da41)");
            Assert.Equal((int)TeardownAction.None, (int)DnsPolicy.OnTeardown(DnsMode.System, false), "degistirilmemis -> hicbir sey");
        }

        private static void Revert()
        {
            Assert.True(DnsPolicy.ShouldRevertToBackup(DnsMode.Auto, DnsMode.System, true, true), "auto istendi, sonda dustu, DNS bizim, yedek var");
            Assert.True(DnsPolicy.ShouldRevertToBackup(DnsMode.DohWindows, DnsMode.System, true, true), "doh_windows istendi");
            Assert.False(DnsPolicy.ShouldRevertToBackup(DnsMode.System, DnsMode.System, true, true), "kullanici 'degistirme' dedi -> dokunma");
            Assert.False(DnsPolicy.ShouldRevertToBackup(DnsMode.Auto, DnsMode.DohWindows, true, true), "DoH uygulanacak -> geri alma yok");
            Assert.False(DnsPolicy.ShouldRevertToBackup(DnsMode.Auto, DnsMode.System, false, true), "DNS kullanicinin -> dokunma");
            Assert.False(DnsPolicy.ShouldRevertToBackup(DnsMode.Auto, DnsMode.System, true, false), "yedek yok -> buradan degil (Heal)");
        }

        private static void Heal()
        {
            Assert.True(DnsPolicy.ShouldHealWithoutBackup(true, false, true), "bizim + cozmuyor + DHCP DNS cozuyor");
            Assert.False(DnsPolicy.ShouldHealWithoutBackup(true, true, true), "sistem cozuyor -> dokunma");
            Assert.False(DnsPolicy.ShouldHealWithoutBackup(false, false, true), "DNS bizim degil -> dokunma");
            Assert.False(DnsPolicy.ShouldHealWithoutBackup(true, false, false), "DHCP DNS de cozmuyor -> ag yok, dokunma");
        }

        private static void Sys()
        {
            string why;
            Assert.Equal((int)DnsMode.System, (int)DnsPolicy.Decide(DnsMode.System, true, true, true, out why), "mod");
        }

        private static void DohWin_Ok()
        {
            string why;
            Assert.Equal((int)DnsMode.DohWindows, (int)DnsPolicy.Decide(DnsMode.DohWindows, true, true, false, out why), "mod");
        }

        private static void DohWin_Win10()
        {
            string why;
            Assert.Equal((int)DnsMode.System, (int)DnsPolicy.Decide(DnsMode.DohWindows, false, true, true, out why), "mod");
            Assert.True(why.IndexOf("Windows 10", StringComparison.OrdinalIgnoreCase) >= 0, "sebep Win10'u soyler: " + why);
        }

        private static void DohWin_Fail()
        {
            string why;
            Assert.Equal((int)DnsMode.System, (int)DnsPolicy.Decide(DnsMode.DohWindows, true, false, true, out why), "mod");
            Assert.True(why.Length > 0, "sebep var");
        }

        private static void Stub_Ok()
        {
            string why;
            Assert.Equal((int)DnsMode.LocalStub, (int)DnsPolicy.Decide(DnsMode.LocalStub, false, false, true, out why), "mod");
        }

        private static void Stub_Fail()
        {
            string why;
            Assert.Equal((int)DnsMode.System, (int)DnsPolicy.Decide(DnsMode.LocalStub, true, true, false, out why), "mod");
            Assert.True(why.IndexOf("DoH", StringComparison.Ordinal) >= 0, "sebep DoH'u anar: " + why);
        }

        private static void Auto_DohWin()
        {
            string why;
            Assert.Equal((int)DnsMode.DohWindows, (int)DnsPolicy.Decide(DnsMode.Auto, true, true, true, out why), "mod");
        }

        private static void Auto_Stub()
        {
            string why;
            Assert.Equal((int)DnsMode.LocalStub, (int)DnsPolicy.Decide(DnsMode.Auto, true, false, true, out why), "Win11 ama Windows DoH kapali");
            Assert.Equal((int)DnsMode.LocalStub, (int)DnsPolicy.Decide(DnsMode.Auto, false, true, true, out why), "Win10'da Windows DoH kullanilmaz");
        }

        private static void Auto_None()
        {
            string why;
            Assert.Equal((int)DnsMode.System, (int)DnsPolicy.Decide(DnsMode.Auto, true, false, false, out why), "mod");
            Assert.True(why.Length > 0, "sebep var");
        }

        private static void ParseMode()
        {
            Assert.Equal((int)DnsMode.Auto, (int)DnsPolicy.ParseMode("auto"), "auto");
            Assert.Equal((int)DnsMode.System, (int)DnsPolicy.ParseMode("SYSTEM"), "system buyuk harf");
            Assert.Equal((int)DnsMode.DohWindows, (int)DnsPolicy.ParseMode("doh_windows"), "doh_windows");
            Assert.Equal((int)DnsMode.LocalStub, (int)DnsPolicy.ParseMode("local_stub"), "local_stub");
            Assert.Equal((int)DnsMode.Auto, (int)DnsPolicy.ParseMode("sacma"), "bilinmeyen -> auto");
            Assert.Equal((int)DnsMode.Auto, (int)DnsPolicy.ParseMode(null), "null -> auto");
            Assert.Equal("local_stub", DnsPolicy.ModeToString(DnsMode.LocalStub), "ters cevrim");
            foreach (DnsMode m in Enum.GetValues(typeof(DnsMode)))
                Assert.Equal((int)m, (int)DnsPolicy.ParseMode(DnsPolicy.ModeToString(m)), "gidis-donus " + m);
        }
    }
}
