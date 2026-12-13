// NewWRLDPI - sc.exe cikis kodlarinin yorumu (U5)
//
// sc.exe basarisiz oldugunda cikis kodu olarak Win32 hata kodunu dondurur
// (orn. 1073 = servis zaten var). ServiceControl bu kodlara bakarak kurulumun
// gercekten basarili olup olmadigina karar verir; burada yalnizca saf, test
// edilebilir kararlar ve kullaniciya gosterilen ipuclari vardir.
using System;

namespace NewWRLDPI
{
    internal static class ScPolicy
    {
        public const int ERROR_ACCESS_DENIED = 5;
        public const int ERROR_SERVICE_REQUEST_TIMEOUT = 1053;
        public const int ERROR_SERVICE_ALREADY_RUNNING = 1056;
        public const int ERROR_SERVICE_DISABLED = 1058;
        public const int ERROR_SERVICE_DOES_NOT_EXIST = 1060;
        public const int ERROR_SERVICE_MARKED_FOR_DELETE = 1072;
        public const int ERROR_SERVICE_EXISTS = 1073;

        // RunSc'nin "sure doldu / surec baslatilamadi" icin kullandigi kod.
        public const int SC_NOT_RUN = -1;

        // Cokme sonrasi yeniden baslatma: 5 sn, 10 sn, 60 sn sonra (son eylem
        // sonraki cokmelerde tekrarlanir); sayac 1 gun (86400 sn) sonra sifirlanir.
        // failureflag ayarlanmaz: OnStart hatasi (orn. motor zaten calisiyor)
        // cokme sayilmaz, servis surekli yeniden baslatilmaz.
        public const string FAILURE_ACTIONS = "reset= 86400 actions= restart/5000/restart/10000/restart/60000";

        public static bool CreateOk(int code)
        {
            return code == 0;
        }

        // Servis zaten calisiyorsa baslatma da basarili sayilir.
        public static bool StartOk(int code)
        {
            return code == 0 || code == ERROR_SERVICE_ALREADY_RUNNING;
        }

        // Servis hic yoksa silme basarili sayilir. Silinmek uzere isaretli
        // (1072) servis tum tanitici kapaninca Windows tarafindan silinir.
        public static bool DeleteOk(int code)
        {
            return code == 0 || code == ERROR_SERVICE_DOES_NOT_EXIST || code == ERROR_SERVICE_MARKED_FOR_DELETE;
        }

        public static string FailureArgs(string serviceName)
        {
            return "failure " + serviceName + " " + FAILURE_ACTIONS;
        }

        // Bilinen hata kodlari icin kisa Turkce ipucu; bilinmiyorsa bos.
        public static string Hint(int code)
        {
            switch (code)
            {
                case ERROR_ACCESS_DENIED:
                    return "Yönetici hakkı gerekli; programı yönetici olarak çalıştırın.";
                case ERROR_SERVICE_REQUEST_TIMEOUT:
                    return "Servis zamanında yanıt vermedi; Olay Görüntüleyicisi > Uygulama günlüğüne (kaynak NewWRLDPI) bakın.";
                case ERROR_SERVICE_DISABLED:
                    return "Servis devre dışı bırakılmış; services.msc'den başlangıç türünü Otomatik yapın.";
                case ERROR_SERVICE_DOES_NOT_EXIST:
                    return "Servis kurulu değil.";
                case ERROR_SERVICE_MARKED_FOR_DELETE:
                    return "Eski servis silinmek üzere işaretli; Hizmetler (services.msc) ve Görev Yöneticisi pencerelerini kapatıp birkaç saniye sonra yeniden deneyin (gerekirse bilgisayarı yeniden başlatın).";
                case ERROR_SERVICE_EXISTS:
                    return "Aynı adla bir servis zaten var ve silinemedi; önce \"Servisi kaldır\"ı deneyin.";
                case SC_NOT_RUN:
                    return "sc.exe çalıştırılamadı ya da 15 saniyede bitmedi.";
                default:
                    return "";
            }
        }

        // "sc create basarisiz (kod 1073): <ipucu>\n<sc ciktisi>"
        public static string Describe(string step, int code, string output)
        {
            string s = step + " başarısız (kod " + code + ")";
            string hint = Hint(code);
            if (hint.Length > 0) s += ": " + hint;
            string o = output == null ? "" : output.Trim();
            if (o.Length > 0) s += "\n" + o;
            return s;
        }
    }
}
