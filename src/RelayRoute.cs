// NewWRLDPI - Relay yonlendirme takma adlari (CDN onundeki Roblox adlari icin)
//
// Bazi Roblox adlari CDN'de (Akamai/CloudFront) durur ve relay'in sahte-SNI teknigi oraya
// ulasamaz (CDN SNI'ye gore yonlendirir, Host'a gore degil). Ama AYNI icerik Roblox'un kendi
// edge'inde (128.116/16, Host'a gore yonlendiren) baska bir adla bulunur. Bu adlar icin relay:
//   1. istemciye yine ORIJINAL ad icin yaprak sertifika sunar (istemci dogrulamasi gecsin),
//   2. giden baglantiyi TAKMA AD'in edge'ine yapar (sahte SNI + Host'a gore yonlendiren edge),
//   3. istemci->sunucu yonunde "Host: <orijinal>" -> "Host: <takma>" olarak yeniden yazar
//      (yoksa Roblox edge'i orijinal Host icin 404 doner; 2026-12-07 sahada dogrulandi).
using System;

namespace NewWRLDPI
{
    internal static class RelayRoute
    {
        // Orijinal SNI bir takma ad ise true + gidilecek host'u dondurur; degilse false + ayni ad.
        // clientsettingscdn.roblox.com (Akamai) -> clientsettings.roblox.com (Roblox edge).
        // Ikisi de /v2/client-version/WindowsPlayer icin BIREBIR ayni JSON'u verir.
        public static bool TryAlias(string sni, out string outboundHost)
        {
            outboundHost = sni;
            if (string.IsNullOrEmpty(sni)) return false;
            string s = sni.ToLowerInvariant();
            if (s == "clientsettingscdn.roblox.com")
            {
                outboundHost = "clientsettings.roblox.com";
                return true;
            }
            return false;
        }
    }
}
