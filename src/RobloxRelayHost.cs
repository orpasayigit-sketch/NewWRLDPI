// NewWRLDPI - Roblox erisimi koordinatoru (M11)
//
// Kök CA + yerel TLS relay (127.0.0.1:443) + hosts yonlendirmeyi tek yerde baglar.
// Mantik test edilmis parcalarda (CertAuthority, TlsRelay, HostsFile); bu sinif ince
// tutkaldir (yonetici + 443 portu + ag gerektirir, birim testi edilmez).
//
// Sira onemli: once kök sertifikanin guvenilen koklere kuruldugunu dogrula (U12), sonra
// relay'i baglat (443), YALNIZCA ikisi de basarili olursa hosts'u uygula.
// Boylece 443 baglanamazsa (yonetici yok / port dolu) hosts yazilmaz ve Roblox adlari
// olu bir 127.0.0.1'e dusmez.
using System;
using System.IO;

namespace NewWRLDPI
{
    internal sealed class RobloxRelayHost
    {
        private readonly Action<string> _log;
        private CertAuthority _ca;
        private TlsRelay _relay;
        private bool _hostsApplied;

        public const int RelayPort = 443;
        public bool Running { get; private set; }

        public RobloxRelayHost(Action<string> log)
        {
            _log = log ?? delegate { };
        }

        public void Start()
        {
            if (Running) return;
            try
            {
                _ca = new CertAuthority();
                _ca.Log = _log;
                _ca.EnsureRoot();
            }
            catch (Exception ex)
            {
                // U12: kök guvenilen koklere kurulamadiysa hosts YAZILMAZ (Roblox oldugu gibi kalir).
                _log("Roblox: yerel kök sertifika hazırlanamadı: " + ex.Message +
                     ". Roblox yönlendirmesi uygulanmadı (Roblox erişimi kapalı).");
                _ca = null;
                return;
            }

            _relay = new TlsRelay(_ca, _log);
            try { _relay.Start(RelayPort); }
            catch (Exception ex)
            {
                _log("Roblox: relay 127.0.0.1:" + RelayPort + " açılamadı: " + ex.Message +
                     " (yönetici gerekli; 443 portu başka programda olmamalı). Yönlendirme uygulanmadı.");
                try { _relay.Stop(); } catch { }
                _relay = null;
                return;
            }

            try
            {
                HostsFile.ApplyDefault();
                _hostsApplied = true;
            }
            catch (Exception ex)
            {
                _log("Roblox: hosts dosyası yazılamadı: " + ex.Message + " (yönetici gerekli). Relay durduruluyor.");
                try { _relay.Stop(); } catch { }
                _relay = null;
                return;
            }

            Running = true;
            _log("Roblox erişimi açık: relay 127.0.0.1:" + RelayPort + ", hosts yönlendirme etkin (" +
                 HostsFile.DefaultHosts.Length + " ad).");
        }

        public void Stop()
        {
            // Önce hosts'u kaldır: relay durduktan sonra adlar olu 127.0.0.1'e dusmesin.
            // hosts kaldirilAMAZsa relay'i AYAKTA birak (yoksa adlar olu bir dinleyiciye duser) ve cik.
            if (_hostsApplied)
            {
                try { HostsFile.RemoveDefault(); _hostsApplied = false; }
                catch (Exception ex)
                {
                    _log("Roblox: hosts kaldırılamadı: " + ex.Message +
                         " (relay açık bırakılıyor; adlar canlı relay'e gitsin, sonra tekrar deneyin).");
                    return;
                }
            }
            try { if (_relay != null) _relay.Stop(); } catch { }
            try { if (_ca != null) _ca.ClearLeaves(); } catch { }
            _relay = null;
            if (Running) _log("Roblox erişimi kapandı: hosts yönlendirme kaldırıldı, relay durdu.");
            Running = false;
        }

        // U14: yalnizca bayat hosts blogunu kaldirir (kök sertifikaya dokunmaz). CAGIRAN tek ornek
        // kilidini (InstanceLock) tutuyor olmali: kilit doluysa servis/arka plan relay'i calisiyor
        // olabilir ve blok canlidir. Arka plan sureci Gorev Yoneticisi'nden kapatilinca (temizlik
        // calismaz) blok kalir; pencere acilisi, tarama, test ve Tani bunu cagirir. Hata yutulur
        // (hosts okunamaz/yazilamazsa eski davranis); blok kaldirildiysa true.
        public static bool RecoverStaleHosts(Action<string> log)
        {
            try
            {
                if (HostsFile.IsAppliedDefault())
                {
                    HostsFile.RemoveDefault();
                    if (log != null) log("Önceki çalışmadan kalan Roblox hosts yönlendirmesi temizlendi.");
                    return true;
                }
            }
            catch (Exception ex)
            {
                if (log != null) log("Roblox: kalan hosts yönlendirmesi temizlenemedi: " + ex.Message);
            }
            return false;
        }

        // Acilista bozuk kalinti temizligi (roblox_relay=0 ile baslarken cagrilir):
        // relay calismiyorken hosts blogu duruyorsa (onceki calismadan kaldi) Roblox adlari
        // olu 127.0.0.1'e duser -> blogu kaldir. U11: ozellik kapaliyken yerel kök sertifika
        // guvenilen koklerde ya da ozel anahtari diskte kalmasin -> kaldir.
        public static void RecoverIfBroken(Action<string> log)
        {
            RecoverStaleHosts(log);
            try
            {
                bool leftover = CertAuthority.IsRootInstalled();
                try { if (File.Exists(CertAuthority.RootPfxPath)) leftover = true; } catch { }
                if (leftover)
                {
                    string msg = CertAuthority.UninstallRoot();
                    if (log != null) log("Roblox erişimi kapalı: " + msg);
                }
            }
            catch { }
        }
    }
}
