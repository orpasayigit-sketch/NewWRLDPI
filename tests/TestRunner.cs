// NewWRLDPI - Basit test calistirici (harici test cercevesi yok)
//
// test.ps1 bu dosyayi tests/*.cs ve test edilen src/ dosyalariyla birlikte
// csc.exe ile ayri bir konsol uygulamasi olarak derler ve calistirir.
// Cikis kodu: 0 = tum testler gecti, 1 = en az bir test basarisiz.
//
// WinDivert.dll gerektiren testler (saglama toplami hesaplayan Split /
// BuildFakeClientHello) DLL yuklenemezse "ATLANDI" sayilir; --no-skip
// verilirse atlanan test de basarisiz sayilir (Windows CI boyle calisir).
using System;
using System.Collections.Generic;

namespace NewWRLDPI.Tests
{
    internal sealed class TestFailure : Exception
    {
        public TestFailure(string msg) : base(msg) { }
    }

    internal static class Assert
    {
        public static void True(bool cond, string msg)
        {
            if (!cond) throw new TestFailure(msg);
        }

        public static void False(bool cond, string msg)
        {
            if (cond) throw new TestFailure(msg);
        }

        public static void Equal(long expected, long actual, string msg)
        {
            if (expected != actual)
                throw new TestFailure(msg + " (beklenen " + expected + ", bulunan " + actual + ")");
        }

        public static void Equal(string expected, string actual, string msg)
        {
            if (!string.Equals(expected, actual, StringComparison.Ordinal))
                throw new TestFailure(msg + " (beklenen \"" + expected + "\", bulunan \"" + actual + "\")");
        }

        public static void Null(object o, string msg)
        {
            if (o != null) throw new TestFailure(msg + " (null bekleniyordu)");
        }

        public static void NotNull(object o, string msg)
        {
            if (o == null) throw new TestFailure(msg + " (null olmamaliydi)");
        }

        public static void BytesEqual(byte[] expected, int eOff, byte[] actual, int aOff, int count, string msg)
        {
            if (eOff < 0 || aOff < 0 || eOff + count > expected.Length || aOff + count > actual.Length)
                throw new TestFailure(msg + " (karsilastirma araligi dizi disinda)");
            for (int i = 0; i < count; i++)
            {
                if (expected[eOff + i] != actual[aOff + i])
                    throw new TestFailure(msg + " (" + i + ". bayt farkli: beklenen " +
                        expected[eOff + i] + ", bulunan " + actual[aOff + i] + ")");
            }
        }
    }

    internal static class TestRunner
    {
        private static readonly List<KeyValuePair<string, Action>> _tests =
            new List<KeyValuePair<string, Action>>();

        public static void Add(string name, Action test)
        {
            _tests.Add(new KeyValuePair<string, Action>(name, test));
        }

        private static int Main(string[] args)
        {
            bool noSkip = false;
            foreach (string a in args)
                if (string.Equals(a, "--no-skip", StringComparison.OrdinalIgnoreCase)) noSkip = true;

            PacketUtilsTests.Register();
            InjectedBlockTests.Register();
            RecentRequestsTests.Register();
            EngineOptionsTests.Register();
            HelloTrackerTests.Register();
            DnsMessageTests.Register();
            DnsBackupTests.Register();
            DnsProbeTests.Register();
            DnsPolicyTests.Register();
            AppConfigTests.Register();
            DohHttpTests.Register();
            SinkholeDetectorTests.Register();
            HttpProbeTests.Register();
            NetDiagTests.Register();
            SniToolsTests.Register();
            CertAuthorityTests.Register();
            TlsRelayTests.Register();
            HostsFileTests.Register();
            HostRewriterTests.Register();
            RelayRouteTests.Register();
            AutoTtlTests.Register();
            ProtectedStoreTests.Register();
            ScPolicyTests.Register();
            NetshDohTests.Register();
            DnsLockTests.Register();

            int passed = 0, failed = 0, skipped = 0;
            foreach (var t in _tests)
            {
                try
                {
                    t.Value();
                    passed++;
                    Console.WriteLine("GECTI    " + t.Key);
                }
                catch (DllNotFoundException ex)
                {
                    HandleSkip(t.Key, ex, noSkip, ref skipped, ref failed);
                }
                catch (EntryPointNotFoundException ex)
                {
                    HandleSkip(t.Key, ex, noSkip, ref skipped, ref failed);
                }
                catch (TestFailure ex)
                {
                    failed++;
                    Console.WriteLine("BASARISIZ " + t.Key + ": " + ex.Message);
                }
                catch (Exception ex)
                {
                    failed++;
                    Console.WriteLine("BASARISIZ " + t.Key + ": beklenmeyen " +
                        ex.GetType().Name + ": " + ex.Message);
                }
            }

            Console.WriteLine();
            Console.WriteLine("Toplam: " + _tests.Count + "  gecti: " + passed +
                "  basarisiz: " + failed + "  atlandi: " + skipped);
            return failed == 0 ? 0 : 1;
        }

        private static void HandleSkip(string name, Exception ex, bool noSkip, ref int skipped, ref int failed)
        {
            if (noSkip)
            {
                failed++;
                Console.WriteLine("BASARISIZ " + name + ": WinDivert.dll yuklenemedi (" + ex.Message + ")");
            }
            else
            {
                skipped++;
                Console.WriteLine("ATLANDI  " + name + ": WinDivert.dll yok");
            }
        }
    }
}
