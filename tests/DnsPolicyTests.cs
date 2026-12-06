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
