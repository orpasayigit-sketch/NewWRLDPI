// NewWRLDPI - Tek ornek kilidi
//
// Ayni anda yalnizca BIR motor (GUI, arka plan ya da servis) calismalidir;
// iki motor ayni paketleri yakalarsa cift bolme ve cift sahte paket uretir.
// Bunun icin oturumlar arasi (Global\) adli bir mutex kullanilir.
//
// Not: Mutex'in "sahipligi" (WaitOne/ReleaseMutex) is parcacigina baglidir;
// servis OnStart ve OnStop farkli is parcaciklarinda cagrilabildigi icin
// sahiplik yerine nesnenin VARLIGI kilit olarak kullanilir: nesneyi ilk
// olusturan kilidi almis sayilir, tanitici (handle) kapaninca kilit biter.
// Surec cokerse ya da sonlandirilirsa Windows taniticiyi kapatir, kilit
// kendiliginden kalkar.
using System;
using System.Threading;

namespace NewWRLDPI
{
    internal sealed class InstanceLock : IDisposable
    {
        public const string MUTEX_NAME = "Global\\NewWRLDPI-Motor";

        private Mutex _mutex;

        private InstanceLock(Mutex m)
        {
            _mutex = m;
        }

        // Kilidi almayi dener. Baska bir ornek motoru calistiriyorsa null doner.
        public static InstanceLock TryAcquire()
        {
            Mutex m = null;
            bool createdNew = false;
            try
            {
                m = new Mutex(false, MUTEX_NAME, out createdNew);
            }
            catch (UnauthorizedAccessException)
            {
                // Nesne var ama baska bir hesap (orn. SYSTEM olarak calisan
                // servis) olusturmus; acmaya iznimiz yok -> kilit dolu.
                return null;
            }

            if (!createdNew)
            {
                try { m.Dispose(); } catch { }
                return null;
            }
            return new InstanceLock(m);
        }

        public void Dispose()
        {
            Mutex m = _mutex;
            _mutex = null;
            if (m != null)
            {
                try { m.Dispose(); } catch { }
            }
        }

        public const string BUSY_MESSAGE =
            "NewWRLDPI motoru zaten calisiyor (Windows servisi, arka plan sureci " +
            "ya da baska bir pencere). Iki motor ayni anda calisamaz.\n" +
            "Once digerini durdurun: servisi 'Servisi kaldir' ile, arka plan " +
            "surecini Gorev Yoneticisi'nden kapatin.";
    }
}
