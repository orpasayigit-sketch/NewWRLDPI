# NewWRLDDPI - Dagitim paketi olustur
# Derler ve tek bir temiz klasor (dist\NewWRLDDPI) + zip uretir.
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
$pkg  = Join-Path $dist "NewWRLDDPI"
if (Test-Path $pkg) { Remove-Item $pkg -Recurse -Force }
New-Item -ItemType Directory -Force $pkg | Out-Null

# 3) Gerekli dosyalari kopyala (tek klasor)
Copy-Item (Join-Path $root "build\NewWRLDDPI.exe")   $pkg -Force
Copy-Item (Join-Path $root "native\x64\WinDivert.dll")   $pkg -Force
Copy-Item (Join-Path $root "native\x64\WinDivert64.sys") $pkg -Force
Copy-Item (Join-Path $root "dns-doh.ps1")            $pkg -Force
Copy-Item (Join-Path $root "native\LICENSE-WinDivert.txt") $pkg -Force
Copy-Item (Join-Path $root "LICENSE")                (Join-Path $pkg "LICENSE.txt") -Force

# 4) Kullanim notu
@"
NewWRLDDPI $Version - DPI/DNS Engel Asma Araci (Windows x64)
============================================================

KURULUM/CALISTIRMA
  1) NewWRLDDPI.exe dosyasina SAG TIK -> "Yonetici olarak calistir".
  2) Internet saglayicinizi secin (Turk Telekom, Turkcell, Vodafone, Turknet).
  3) Asagidaki seceneklerden birini kullanin:
       - "Baslat"            : simdi koruma baslat (pencere acikken).
       - "Arka planda calistir": penceresiz, kapatana kadar.
       - "Servis olarak kur"  : her acilista otomatik baslar (ONERILEN).

  NOT: "DNS'i sifrele (DoH)" secenegi acik olmali - Turkiye'de engelin buyuk
       kismi DNS kacirmasidir ve bu secenek onu asar.

DNS'I AYRICA DUZELTMEK ISTERSENIZ (opsiyonel)
  dns-doh.ps1 dosyasina sag tik -> "PowerShell ile calistir".
  Geri almak:  powershell -ExecutionPolicy Bypass -File dns-doh.ps1 -Reset

GEREKSINIM
  - Windows 10/11 x64, Yonetici haklari.
  - NewWRLDDPI.exe, WinDivert.dll ve WinDivert64.sys ayni klasorde olmali.

Lisans: NewWRLDDPI MIT (LICENSE.txt). WinDivert LGPL/GPL (LICENSE-WinDivert.txt).
Kaynak: https://github.com/orpasayigit-sketch/NewWRLDDPI
"@ | Set-Content -Path (Join-Path $pkg "OKU.txt") -Encoding UTF8

# 5) Zip
$zip = Join-Path $dist ("NewWRLDDPI-v$Version-win-x64.zip")
if (Test-Path $zip) { Remove-Item $zip -Force }
Compress-Archive -Path $pkg -DestinationPath $zip -Force

Write-Host ""
Write-Host "TAMAM." -ForegroundColor Green
Write-Host "Klasor: $pkg"
Write-Host "Zip   : $zip"
Get-ChildItem $pkg | Select-Object Name, Length | Format-Table -AutoSize
