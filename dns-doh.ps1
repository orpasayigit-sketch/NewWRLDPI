# NewWRLDDPI - DNS-over-HTTPS (DoH) duzeltmesi
# ----------------------------------------------------------------------------
# Turkiye'de Discord/Roblox engeli buyuk olcude DNS KACIRMASI ile yapilir:
# ISP, discord.com/roblox.com gibi alan adlarini sahte bir IP'ye (orn.
# 195.175.254.2) yonlendirir ve duz DNS (port 53) sorgularini da keser.
# Cozum: Windows 11'in yerlesik DoH destegini kullanarak DNS'i sifreli yapmak.
# Boylece ISP DNS cevabini goremez/degistiremez; gercek IP ogrenilir.
#
# YONETICI gerekir; betik gerekirse kendini yonetici olarak yeniden baslatir.
# Geri almak icin:  dns-doh.ps1 -Reset
param([switch]$Reset)

$ErrorActionPreference = "Continue"

# --- Yonetici degilse kendini yonetici yap ---
$id = [Security.Principal.WindowsIdentity]::GetCurrent()
if (-not (New-Object Security.Principal.WindowsPrincipal($id)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "Yonetici hakki isteniyor (UAC -> Evet)..." -ForegroundColor Yellow
    $a = @("-NoProfile","-ExecutionPolicy","Bypass","-NoExit","-File","`"$PSCommandPath`"")
    if ($Reset) { $a += "-Reset" }
    Start-Process powershell -Verb RunAs -ArgumentList $a
    exit
}

# DoH sablonlari (sunucu IP -> HTTPS uc noktasi)
$doh = @{
    "1.1.1.1"               = "https://cloudflare-dns.com/dns-query"
    "1.0.0.1"               = "https://cloudflare-dns.com/dns-query"
    "8.8.8.8"               = "https://dns.google/dns-query"
    "8.8.4.4"               = "https://dns.google/dns-query"
    "2606:4700:4700::1111"  = "https://cloudflare-dns.com/dns-query"
    "2606:4700:4700::1001"  = "https://cloudflare-dns.com/dns-query"
}

# Aktif (bagli, loopback/tunel olmayan) arayuzler
$ifaces = Get-NetAdapter -Physical -ErrorAction SilentlyContinue | Where-Object { $_.Status -eq 'Up' }
if (-not $ifaces) { $ifaces = Get-NetAdapter -ErrorAction SilentlyContinue | Where-Object { $_.Status -eq 'Up' } }

if ($Reset) {
    Write-Host "DNS otomatige (DHCP) donduruluyor ve DoH kayitlari kaldiriliyor..." -ForegroundColor Cyan
    foreach ($if in $ifaces) {
        netsh interface ip set dns    name="$($if.Name)" source=dhcp 2>$null | Out-Null
        netsh interface ipv6 set dns  name="$($if.Name)" source=dhcp 2>$null | Out-Null
    }
    foreach ($srv in $doh.Keys) { netsh dns delete encryption server=$srv 2>$null | Out-Null }
    Clear-DnsClientCache -ErrorAction SilentlyContinue
    Write-Host "Geri alindi." -ForegroundColor Green
    return
}

Write-Host "1/4  DoH sablonlari kaydediliyor..." -ForegroundColor Cyan
foreach ($srv in $doh.Keys) {
    # udpfallback=no: kacirilan duz DNS'e GERI DUSME (onemli)
    netsh dns add encryption server=$srv dohtemplate=$($doh[$srv]) autoupgrade=yes udpfallback=no 2>$null | Out-Null
}

Write-Host "2/4  Arayuzlerin DNS sunuculari ayarlaniyor (sifreli DoH)..." -ForegroundColor Cyan
foreach ($if in $ifaces) {
    $n = $if.Name
    netsh interface ip  set dns name="$n" static 1.1.1.1 primary 2>$null | Out-Null
    netsh interface ip  add dns name="$n" 8.8.8.8 index=2        2>$null | Out-Null
    netsh interface ipv6 set dns name="$n" static 2606:4700:4700::1111 primary 2>$null | Out-Null
    Write-Host "   - $n ayarlandi"
}

Write-Host "3/4  DNS onbellegi temizleniyor..." -ForegroundColor Cyan
Clear-DnsClientCache -ErrorAction SilentlyContinue

Write-Host "4/4  Dogrulaniyor (discord.com gercek IP'ye cozumleniyor mu)..." -ForegroundColor Cyan
Start-Sleep -Seconds 2
$ok = $false
try {
    $ips = (Resolve-DnsName discord.com -Type A -ErrorAction Stop | Where-Object {$_.IPAddress} | ForEach-Object IPAddress)
    $bad = $ips | Where-Object { $_ -eq '195.175.254.2' -or $_ -like '195.175.*' }
    if ($ips -and -not $bad) { $ok = $true }
    Write-Host ("   discord.com -> " + ($ips -join ', '))
} catch { Write-Host "   cozumleme hatasi: $($_.Exception.Message)" -ForegroundColor Yellow }

Write-Host ""
if ($ok) {
    Write-Host "BASARILI! DNS artik sifreli (DoH) ve gercek IP'ler geliyor." -ForegroundColor Green
    Write-Host "Discord ve Roblox uygulamalarini (tepsiden tamamen kapatip) yeniden acin."
} else {
    Write-Host "DNS hala dogru cozumlenmedi. Birkac saniye bekleyip tekrar deneyin veya" -ForegroundColor Yellow
    Write-Host "Windows Ayarlar > Ag > DNS'ten 'Sifreli (DoH)' secenegini kontrol edin."
}
Write-Host "Geri almak icin:  powershell -ExecutionPolicy Bypass -File dns-doh.ps1 -Reset"
