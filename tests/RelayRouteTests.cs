// NewWRLDPI - RelayRoute testleri (CDN takma adlari)
namespace NewWRLDPI.Tests
{
    internal static class RelayRouteTests
    {
        public static void Register()
        {
            TestRunner.Add("RelayRoute: clientsettingscdn -> clientsettings (edge)", Alias);
            TestRunner.Add("RelayRoute: siradan ad takma degil", NonAlias);
            TestRunner.Add("RelayRoute: buyuk/kucuk harf ve null", EdgeCases);
        }

        private static void Alias()
        {
            string outHost;
            bool ok = RelayRoute.TryAlias("clientsettingscdn.roblox.com", out outHost);
            Assert.True(ok, "takma ad taninmali");
            Assert.Equal("clientsettings.roblox.com", outHost, "edge adi");
        }

        private static void NonAlias()
        {
            string outHost;
            bool ok = RelayRoute.TryAlias("www.roblox.com", out outHost);
            Assert.True(!ok, "siradan ad takma degil");
            Assert.Equal("www.roblox.com", outHost, "ayni ad geri");
        }

        private static void EdgeCases()
        {
            string outHost;
            Assert.True(RelayRoute.TryAlias("ClientSettingsCDN.Roblox.Com", out outHost), "buyuk/kucuk harf duyarsiz");
            Assert.Equal("clientsettings.roblox.com", outHost, "edge adi (harf duyarsiz)");
            Assert.True(!RelayRoute.TryAlias(null, out outHost), "null -> false");
            Assert.True(!RelayRoute.TryAlias("", out outHost), "bos -> false");
        }
    }
}
