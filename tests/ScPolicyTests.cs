// NewWRLDPI - ScPolicy testleri (U5: sc.exe cikis kodlarinin yorumu)
using System;

namespace NewWRLDPI.Tests
{
    internal static class ScPolicyTests
    {
        public static void Register()
        {
            TestRunner.Add("ScPolicy.CreateOk: yalnizca 0 basarili", CreateOk);
            TestRunner.Add("ScPolicy.StartOk: 0 ve 1056 (zaten calisiyor) basarili", StartOk);
            TestRunner.Add("ScPolicy.DeleteOk: 0, 1060 (yok), 1072 (silinecek) basarili", DeleteOk);
            TestRunner.Add("ScPolicy.FailureArgs: uc yeniden baslatma, 1 gun sifirlama", FailureArgs);
            TestRunner.Add("ScPolicy.Describe: kod, ipucu ve sc ciktisi", Describe);
            TestRunner.Add("ScPolicy.Describe: bilinmeyen kod ve bos cikti", DescribeUnknown);
        }

        private static void CreateOk()
        {
            Assert.True(ScPolicy.CreateOk(0), "0");
            Assert.False(ScPolicy.CreateOk(ScPolicy.ERROR_SERVICE_EXISTS), "1073");
            Assert.False(ScPolicy.CreateOk(ScPolicy.ERROR_SERVICE_MARKED_FOR_DELETE), "1072");
            Assert.False(ScPolicy.CreateOk(ScPolicy.ERROR_ACCESS_DENIED), "5");
            Assert.False(ScPolicy.CreateOk(ScPolicy.SC_NOT_RUN), "-1");
        }

        private static void StartOk()
        {
            Assert.True(ScPolicy.StartOk(0), "0");
            Assert.True(ScPolicy.StartOk(1056), "1056");
            Assert.False(ScPolicy.StartOk(ScPolicy.ERROR_SERVICE_REQUEST_TIMEOUT), "1053");
            Assert.False(ScPolicy.StartOk(ScPolicy.ERROR_SERVICE_DISABLED), "1058");
            Assert.False(ScPolicy.StartOk(ScPolicy.ERROR_SERVICE_DOES_NOT_EXIST), "1060");
            Assert.False(ScPolicy.StartOk(ScPolicy.SC_NOT_RUN), "-1");
        }

        private static void DeleteOk()
        {
            Assert.True(ScPolicy.DeleteOk(0), "0");
            Assert.True(ScPolicy.DeleteOk(1060), "1060");
            Assert.True(ScPolicy.DeleteOk(1072), "1072");
            Assert.False(ScPolicy.DeleteOk(ScPolicy.ERROR_ACCESS_DENIED), "5");
            Assert.False(ScPolicy.DeleteOk(ScPolicy.SC_NOT_RUN), "-1");
        }

        private static void FailureArgs()
        {
            Assert.Equal("failure NewWRLDPI reset= 86400 actions= restart/5000/restart/10000/restart/60000",
                ScPolicy.FailureArgs("NewWRLDPI"), "sc failure argumanlari");
        }

        private static void Describe()
        {
            string s = ScPolicy.Describe("sc create", 1072, "  [SC] CreateService FAILED 1072:\r\n ");
            Assert.True(s.StartsWith("sc create başarısız (kod 1072): ", StringComparison.Ordinal), "baslik: " + s);
            Assert.True(s.IndexOf("services.msc", StringComparison.Ordinal) > 0, "ipucu services.msc'yi anmali");
            Assert.True(s.EndsWith("\n[SC] CreateService FAILED 1072:", StringComparison.Ordinal), "cikti kirpilmis eklenmeli: " + s);
        }

        private static void DescribeUnknown()
        {
            Assert.Equal("sc start başarısız (kod 1234)", ScPolicy.Describe("sc start", 1234, null), "ipucusuz, ciktisiz");
            Assert.Equal("", ScPolicy.Hint(1234), "bilinmeyen kod ipucu bos");
            Assert.True(ScPolicy.Hint(ScPolicy.ERROR_ACCESS_DENIED).Length > 0, "5 icin ipucu");
        }
    }
}
