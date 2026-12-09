// NewWRLDPI - ProtectedStore testleri (U9: korumali klasor / dosya guven denetimi)
using System;
using System.Collections.Generic;

namespace NewWRLDPI.Tests
{
    internal static class ProtectedStoreTests
    {
        private const string UserSid = "S-1-5-21-1111111111-2222222222-3333333333-1001";
        private const string UsersSid = "S-1-5-32-545";
        private const string CreatorOwnerSid = "S-1-3-0";

        public static void Register()
        {
            TestRunner.Add("ProtectedStore.CheckAcl: yonetici sahibi + yalnizca yonetici yazar -> guvenilir", TrustedAdminOwned);
            TestRunner.Add("ProtectedStore.CheckAcl: SYSTEM / TrustedInstaller sahibi guvenilir", TrustedSystemOwned);
            TestRunner.Add("ProtectedStore.CheckAcl: sahibi standart kullanici -> guvenilmez", UntrustedOwner);
            TestRunner.Add("ProtectedStore.CheckAcl: Users'a yazma izni -> guvenilmez", UsersCanWrite);
            TestRunner.Add("ProtectedStore.CheckAcl: Users okuma, Deny ve InheritOnly kurallari sorun degil", ReadDenyInheritOnly);
            TestRunner.Add("ProtectedStore.CheckAcl: GENERIC_WRITE / WRITE_DAC / AppendData yazma sayilir", WriteBits);
            TestRunner.Add("ProtectedStore.CheckAcl: sahip bilinmiyor / ACL yok -> guvenilmez", NullInputs);
        }

        private static AceInfo Ace(string sid, int rights, bool allow, bool inheritOnly)
        {
            var a = new AceInfo();
            a.Sid = sid; a.Rights = rights; a.Allow = allow; a.InheritOnly = inheritOnly;
            return a;
        }

        private const int FullControl = 0x1F01FF;
        private const int ReadAndExecute = 0x1200A9;

        private static List<AceInfo> AdminOnly()
        {
            var l = new List<AceInfo>();
            l.Add(Ace(ProtectedStore.AdminsSid, FullControl, true, false));
            l.Add(Ace(ProtectedStore.SystemSid, FullControl, true, false));
            return l;
        }

        private static void TrustedAdminOwned()
        {
            Assert.Null(ProtectedStore.CheckAcl(ProtectedStore.AdminsSid, AdminOnly()), "admin sahibi");
        }

        private static void TrustedSystemOwned()
        {
            Assert.Null(ProtectedStore.CheckAcl(ProtectedStore.SystemSid, AdminOnly()), "SYSTEM sahibi");
            Assert.Null(ProtectedStore.CheckAcl(ProtectedStore.TrustedInstallerSid, AdminOnly()), "TrustedInstaller sahibi");
            Assert.Null(ProtectedStore.CheckAcl("s-1-5-32-544", AdminOnly()), "harf duyarsiz");
        }

        private static void UntrustedOwner()
        {
            string r = ProtectedStore.CheckAcl(UserSid, AdminOnly());
            Assert.NotNull(r, "kullanici sahibi reddedilir");
            Assert.True(r.IndexOf(UserSid) >= 0, "neden SID'i icerir");
        }

        private static void UsersCanWrite()
        {
            var l = AdminOnly();
            l.Add(Ace(UsersSid, 0x2 | 0x4, true, false));   // ProgramData varsayilani: dosya/klasor olustur
            Assert.NotNull(ProtectedStore.CheckAcl(ProtectedStore.AdminsSid, l), "Users yazabilir -> reddedilir");
            var l2 = AdminOnly();
            l2.Add(Ace(UserSid, FullControl, true, false)); // CREATOR OWNER'dan gelen tam denetim
            Assert.NotNull(ProtectedStore.CheckAcl(ProtectedStore.AdminsSid, l2), "kullaniciya tam denetim -> reddedilir");
        }

        private static void ReadDenyInheritOnly()
        {
            var l = AdminOnly();
            l.Add(Ace(UsersSid, ReadAndExecute, true, false));
            l.Add(Ace(UserSid, FullControl, false, false));          // Deny: yazma vermez
            l.Add(Ace(CreatorOwnerSid, FullControl, true, true));    // yalnizca alt nesnelere
            Assert.Null(ProtectedStore.CheckAcl(ProtectedStore.AdminsSid, l), "okuma/deny/inherit-only kabul");
        }

        private static void WriteBits()
        {
            int[] bits = { 0x2, 0x4, 0x40, 0x40000, 0x80000, 0x10000000, 0x40000000 };
            foreach (int b in bits)
            {
                var l = AdminOnly();
                l.Add(Ace(UsersSid, b, true, false));
                Assert.NotNull(ProtectedStore.CheckAcl(ProtectedStore.AdminsSid, l), "bit 0x" + b.ToString("X") + " yazma sayilir");
            }
        }

        private static void NullInputs()
        {
            Assert.NotNull(ProtectedStore.CheckAcl(null, AdminOnly()), "sahip null");
            Assert.NotNull(ProtectedStore.CheckAcl("", AdminOnly()), "sahip bos");
            Assert.NotNull(ProtectedStore.CheckAcl(ProtectedStore.AdminsSid, null), "ACL null");
            Assert.False(ProtectedStore.IsTrustedSid(UsersSid), "Users guvenilir degil");
        }
    }
}
