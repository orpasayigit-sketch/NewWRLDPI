# NewWRLDPI - Dagitim paketi olustur
# Derler ve tek bir temiz klasor (dist\NewWRLDPI) + zip uretir.
# Kullanim:  powershell -ExecutionPolicy Bypass -File paketle.ps1 [-Version 1.0.0]
param([string]$Version = "1.0.0")

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

# 1) Derle
Write-Host "Derleniyor..." -ForegroundColor Cyan
& powershell -ExecutionPolicy Bypass -File (Join-Path $root "build.ps1")
if ($LASTEXITCODE -ne 0) { throw "Derleme basarisiz." }

# 2) Temiz dagitim klasoru
$dist = Join-Path $root "dist"
$pkg  = Join-Path $dist "NewWRLDPI"
if (Test-Path $pkg) { Remove-Item $pkg -Recurse -Force }
New-Item -ItemType Directory -Force $pkg | Out-Null

# 3) Gerekli dosyalari kopyala (tek klasor)
Copy-Item (Join-Path $root "build\NewWRLDPI.exe")   $pkg -Force
Copy-Item (Join-Path $root "native\x64\WinDivert.dll")   $pkg -Force
Copy-Item (Join-Path $root "native\x64\WinDivert64.sys") $pkg -Force
Copy-Item (Join-Path $root "dns-doh.ps1")            $pkg -Force
Copy-Item (Join-Path $root "native\LICENSE-WinDivert.txt") $pkg -Force
Copy-Item (Join-Path $root "LICENSE")                (Join-Path $pkg "LICENSE.txt") -Force

# 4) Kullanim notu
@"
NewWRLDPI $Version - DPI/DNS Engel Asma Araci (Windows x64)
============================================================

KURULUM/CALISTIRMA
  1) NewWRLDPI.exe dosyasina SAG TIK -> "Yonetici olarak calistir".
  2) Internet saglayicinizi secin (Turk Telekom, Turkcell, Vodafone, Turknet).
  3) Asagidaki seceneklerden birini kullanin:
       - "Baslat"            : simdi koruma baslat (pencere acikken).
       - "Arka planda calistir": penceresiz, kapatana kadar.
       - "Servis olarak kur"  : her acilista otomatik baslar (ONERILEN).

  NOT: "DNS:" listesi "Otomatik" kalsin - Turkiye'de engelin buyuk kismi DNS
       kacirmasidir; program once sifreli DNS'in (DoH) calistigini sinar, calisiyorsa
       acar, calismiyorsa DNS'e DOKUNMAZ (internet kesilmez). Eski ayar
       %ProgramData%\NewWRLDPI\dns-yedek.ini dosyasina yedeklenir; "DNS'i geri al" onu
       geri yukler. Durdururken DoH motor kapaliyken bir daha sinanir; gecmezse geri alinir.

YURT / OKUL / IS AGINDA (VPN ve dis DNS engelli)
  1) "Tani (rapor)" dugmesine basin (motor kapaliyken, ~30 sn). Exe yaninda
     tani-raporu.txt olusur; sonundaki OZET bolumune bakin.
  2) ozet.engel_turu "SNI" ise: "Otomatik bul" -> "Servis olarak kur".
     "DNS sinkhole" ise: DNS listesi "Otomatik" kalsin (Windows 11).
     "IP" ise: tani-raporu.txt dosyasini gelistiriciye iletin.
  3) Program acilinca internet kesildiyse: programi yeniden acin (bozuk DNS'i
     kendisi geri alir) ya da "DNS'i geri al" deyin.
  Rapor LAN/yurt IP adreslerini icerir; paylasmadan once goz atin.

TARAYICIDA ACILIYOR AMA UYGULAMA (Discord/Roblox) ACILMIYORSA
  (ya da "Baglantiyi test et" BASARISIZ diyorsa)
  1) Servis kuruluysa once "Servisi kaldir" (ayni anda tek motor calisabilir).
  2) "Otomatik bul"a basin ve bekleyin (1-3 dk). Program 20 yontemi sirayla dener;
     gunlukte her biri icin GECTI / KALDI yazar.
  3) "CALISAN YONTEM BULUNDU" yazarsa ayarlar kendiliginden yapilmistir:
     "Servis olarak kur" deyin.
  4) Hicbiri gecmezse bu klasorde olusan tarama-sonucu.txt dosyasini gelistiriciye
     iletin (https://github.com/orpasayigit-sketch/NewWRLDPI/issues).

DNS'I PROGRAMI ACMADAN AYARLAMAK ISTERSENIZ (opsiyonel, yalnizca Windows 11)
  Cogu kullanici icin gerekmez: arayuzde "DNS: Otomatik" ayni isi yapar.
  dns-doh.ps1 dosyasina sag tik -> "PowerShell ile calistir" (yonetici ister).
  Betik NewWRLDPI.exe --set-dns komutunu cagirir: once DoH sinanir, gecmezse
  DNS DEGISTIRILMEZ; eski ayar yedeklenir.
  Geri almak:  powershell -ExecutionPolicy Bypass -File dns-doh.ps1 -Reset

GEREKSINIM
  - Windows 10/11 x64, Yonetici haklari.
  - NewWRLDPI.exe, WinDivert.dll ve WinDivert64.sys ayni klasorde olmali.

Lisans: NewWRLDPI MIT (LICENSE.txt). WinDivert LGPL/GPL (LICENSE-WinDivert.txt).
Kaynak: https://github.com/orpasayigit-sketch/NewWRLDPI
"@ | Set-Content -Path (Join-Path $pkg "OKU.txt") -Encoding UTF8

# 5) Zip
$zip = Join-Path $dist ("NewWRLDPI-v$Version-win-x64.zip")
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path $pkg -DestinationPath $zip -Force

Write-Host ""
Write-Host "TAMAM." -ForegroundColor Green
Write-Host "Klasor: $pkg"
Write-Host "Zip   : $zip"
Get-ChildItem $pkg | Select-Object Name, Length | Format-Table -AutoSize
