// NewWRLDPI - Korumali veri klasoru (%ProgramData%\NewWRLDPI) (U9)
//
// ProgramData'nin varsayilan izinleri standart kullanicinin alt klasor/dosya
// olusturmasina izin verir. Bu klasorde yonetici/SYSTEM'in guvendigi dosyalar durur:
// kök CA'nin ozel anahtari (ca\root.pfx; LocalMachine guvenilen köke kurulur) ve DNS
// yedegi (dns-yedek.ini; geri alma netsh ile uygulanir). Yonetici olmayan bir hesap
// bunlari onceden birakir ya da degistirirse yetki yukseltir. Bu yuzden:
//  - klasor korumali DACL ile hazirlanir (Administrators + SYSTEM tam, Users okuma),
//    sahibi Administrators yapilir;
//  - dosya okunmadan once sahibi ve DACL'i denetlenir; sahibi Administrators/SYSTEM/
//    TrustedInstaller degilse ya da baska bir hesaba yazma izni varsa dosyaya
//    guvenilmez (cagiran yok sayar ve siler).
// CheckAcl saftir (test edilir); Inspect/Harden Windows ACL API'sini kullanir.
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

namespace NewWRLDPI
{
    // Bir erisim kurali (ACE) ozeti: saf denetim icin.
    internal struct AceInfo
    {
        public string Sid;
        public int Rights;
        public bool Allow;
        public bool InheritOnly;
    }

    internal static class ProtectedStore
    {
        public const string AdminsSid = "S-1-5-32-544";
        public const string SystemSid = "S-1-5-18";
        public const string TrustedInstallerSid = "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464";

        // Yazma sayilan haklar: WriteData/CreateFiles (0x2), AppendData/CreateDirectories (0x4),
        // DeleteSubdirectoriesAndFiles (0x40), ChangePermissions (0x40000), TakeOwnership (0x80000),
        // GENERIC_ALL (0x10000000), GENERIC_WRITE (0x40000000).
        public const int WriteMask = 0x2 | 0x4 | 0x40 | 0x40000 | 0x80000 | 0x10000000 | 0x40000000;

        public static bool IsTrustedSid(string sid)
        {
            if (string.IsNullOrEmpty(sid)) return false;
            return string.Equals(sid, AdminsSid, StringComparison.OrdinalIgnoreCase)
                || string.Equals(sid, SystemSid, StringComparison.OrdinalIgnoreCase)
                || string.Equals(sid, TrustedInstallerSid, StringComparison.OrdinalIgnoreCase);
        }

        // Saf: null = guvenilir; degilse Turkce neden. Reddetme (Deny) kurallari ve
        // yalnizca alt nesnelere devredilen (InheritOnly) kurallar bu nesneye yazma vermez.
        public static string CheckAcl(string ownerSid, IList<AceInfo> aces)
        {
            if (!IsTrustedSid(ownerSid))
                return "sahibi yönetici değil (" + (string.IsNullOrEmpty(ownerSid) ? "bilinmiyor" : ownerSid) + ")";
            if (aces == null) return "izinler okunamadı";
            foreach (var a in aces)
            {
                if (!a.Allow || a.InheritOnly) continue;
                if ((a.Rights & WriteMask) == 0) continue;
                if (IsTrustedSid(a.Sid)) continue;
                return "yönetici olmayan hesaba yazma izni var (" + (a.Sid ?? "?") + ")";
            }
            return null;
        }

        // %ProgramData%\NewWRLDPI (ProgramData bulunamazsa exe klasoru).
        public static string DataDir
        {
            get
            {
                string pd = null;
                try { pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData); } catch { }
                if (string.IsNullOrEmpty(pd)) pd = Environment.GetEnvironmentVariable("ProgramData");
                if (string.IsNullOrEmpty(pd)) pd = AppConfig.AppContextDir();
                return Path.Combine(pd, "NewWRLDPI");
            }
        }

        // Dosya/klasorun gercek sahibini ve DACL'ini okuyup CheckAcl'e verir.
        // null = guvenilir; okunamazsa da guvenilmez sayilir.
        public static string Inspect(string path, bool isDir)
        {
            try
            {
                var sections = AccessControlSections.Owner | AccessControlSections.Access;
                FileSystemSecurity sec = isDir
                    ? (FileSystemSecurity)Directory.GetAccessControl(path, sections)
                    : (FileSystemSecurity)File.GetAccessControl(path, sections);
                var owner = sec.GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
                var aces = new List<AceInfo>();
                foreach (FileSystemAccessRule r in sec.GetAccessRules(true, true, typeof(SecurityIdentifier)))
                {
                    var a = new AceInfo();
                    a.Sid = r.IdentityReference == null ? null : r.IdentityReference.Value;
                    a.Rights = (int)r.FileSystemRights;
                    a.Allow = r.AccessControlType == AccessControlType.Allow;
                    a.InheritOnly = (r.PropagationFlags & PropagationFlags.InheritOnly) != 0;
                    aces.Add(a);
                }
                return CheckAcl(owner == null ? null : owner.Value, aces);
            }
            catch (Exception ex)
            {
                return "izinler okunamadı (" + ex.Message + ")";
            }
        }

        // Sahibi Administrators yap, devralmayi kes; Administrators + SYSTEM tam denetim,
        // usersRead ise Users okuma/calistirma. Klasorde kurallar alt nesnelere devredilir.
        // Sahip atanamazsa (yetki yok) yalnizca DACL denenir. false = DACL de yazilamadi.
        public static bool Harden(string path, bool isDir, bool usersRead)
        {
            var admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
            var system = new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null);
            var users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null);
            for (int pass = 0; pass < 2; pass++)
            {
                bool setOwner = pass == 0;
                try
                {
                    if (isDir)
                    {
                        var sec = new DirectorySecurity();
                        if (setOwner) sec.SetOwner(admins);
                        sec.SetAccessRuleProtection(true, false);
                        var inh = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
                        sec.AddAccessRule(new FileSystemAccessRule(admins, FileSystemRights.FullControl, inh, PropagationFlags.None, AccessControlType.Allow));
                        sec.AddAccessRule(new FileSystemAccessRule(system, FileSystemRights.FullControl, inh, PropagationFlags.None, AccessControlType.Allow));
                        if (usersRead)
                            sec.AddAccessRule(new FileSystemAccessRule(users, FileSystemRights.ReadAndExecute, inh, PropagationFlags.None, AccessControlType.Allow));
                        new DirectoryInfo(path).SetAccessControl(sec);
                    }
                    else
                    {
                        var sec = new FileSecurity();
                        if (setOwner) sec.SetOwner(admins);
                        sec.SetAccessRuleProtection(true, false);
                        sec.AddAccessRule(new FileSystemAccessRule(admins, FileSystemRights.FullControl, AccessControlType.Allow));
                        sec.AddAccessRule(new FileSystemAccessRule(system, FileSystemRights.FullControl, AccessControlType.Allow));
                        if (usersRead)
                            sec.AddAccessRule(new FileSystemAccessRule(users, FileSystemRights.ReadAndExecute, AccessControlType.Allow));
                        new FileInfo(path).SetAccessControl(sec);
                    }
                    return true;
                }
                catch { }
            }
            return false;
        }

        // Klasoru (yoksa) olustur, koru ve denetle. true = icindeki dosyalarin
        // yerine yonetici olmayan biri dosya koyamaz. false: reason neden.
        public static bool PrepareDir(string dir, bool usersRead, out string reason)
        {
            reason = null;
            try
            {
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            }
            catch (Exception ex)
            {
                reason = "klasör oluşturulamadı (" + ex.Message + ")";
                return false;
            }
            Harden(dir, true, usersRead);
            reason = Inspect(dir, true);
            return reason == null;
        }

        // Dosya varsa ve guvenilmezse sil ve günlüğe yaz. true = dosya guvenilmezdi
        // (artik kullanilmamali). Dosya yoksa ya da guvenilirse false.
        public static bool DiscardIfUntrusted(string path, string what, Action<string> log)
        {
            try { if (!File.Exists(path)) return false; } catch { return false; }
            string reason = Inspect(path, false);
            if (reason == null) return false;
            bool deleted = false;
            try { File.Delete(path); deleted = true; } catch { }
            if (log != null)
                log("Güvenlik: " + what + " (" + path + ") yok sayıldı: " + reason +
                    (deleted ? "; dosya silindi." : "; dosya silinemedi."));
            return true;
        }
    }
}
