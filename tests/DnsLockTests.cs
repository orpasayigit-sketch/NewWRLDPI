// NewWRLDPI - Surecler arasi DNS kilidi testleri (D14: acik ACL ile adli mutex)
using System;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;

namespace NewWRLDPI.Tests
{
    internal static class DnsLockTests
    {
        public static void Register()
        {
            TestRunner.Add("DnsHelper.BuildCrossProcessSecurity: Administrators + SYSTEM tam denetim", SecurityHasAdminsAndSystem);
            TestRunner.Add("DnsHelper.OpenOrCreateCrossProcess: olusturur, ikinci acis ayni nesneyi bekler", OpenTwice);
        }

        private static bool IsWindows()
        {
            return Environment.OSVersion.Platform == PlatformID.Win32NT;
        }

        private static void SecurityHasAdminsAndSystem()
        {
            if (!IsWindows()) return;   // MutexSecurity yalnizca Windows'ta tam
            MutexSecurity sec = DnsHelper.BuildCrossProcessSecurity();
            AuthorizationRuleCollection rules = sec.GetAccessRules(true, false, typeof(SecurityIdentifier));
            bool admins = false, system = false;
            foreach (MutexAccessRule r in rules)
            {
                if (r.AccessControlType != AccessControlType.Allow) continue;
                if ((r.MutexRights & MutexRights.FullControl) != MutexRights.FullControl) continue;
                string sid = r.IdentityReference.Value;
                if (sid == "S-1-5-32-544") admins = true;
                if (sid == "S-1-5-18") system = true;
            }
            Assert.True(admins, "Administrators (S-1-5-32-544) tam denetim kurali olmali");
            Assert.True(system, "SYSTEM (S-1-5-18) tam denetim kurali olmali");
            Assert.Equal(2, rules.Count, "yalnizca iki kural olmali");
        }

        private static void OpenTwice()
        {
            if (!IsWindows()) return;
            string name = "Local\\NewWRLDPI.Test." + Guid.NewGuid().ToString("N");
            Mutex a = DnsHelper.OpenOrCreateCrossProcess(name);
            try
            {
                Assert.True(a.WaitOne(1000), "ilk tanitici kilidi almali");
                bool otherGot = true;
                var t = new Thread(delegate()
                {
                    Mutex b = DnsHelper.OpenOrCreateCrossProcess(name);
                    try { otherGot = b.WaitOne(200); if (otherGot) b.ReleaseMutex(); }
                    finally { b.Dispose(); }
                });
                t.Start();
                t.Join();
                Assert.False(otherGot, "kilit doluyken ikinci tanitici bekleyip alamamali");
                a.ReleaseMutex();
            }
            finally { a.Dispose(); }
        }
    }
}
