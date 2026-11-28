# NewWRLDDPI guncelle + servisi yeniden kur
# YONETICI olarak calistir:  sag tik -> "PowerShell ile calistir" (yonetici)
# veya:  Start-Process powershell -Verb RunAs -ArgumentList '-ExecutionPolicy Bypass -File guncelle.ps1'

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe  = Join-Path $root "build\NewWRLDDPI.exe"

# --- Yonetici degilse kendini yonetici olarak yeniden baslat ---
$id = [Security.Principal.WindowsIdentity]::GetCurrent()
if (-not (New-Object Security.Principal.WindowsPrincipal($id)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "Yonetici hakki isteniyor (UAC penceresine Evet deyin)..." -ForegroundColor Yellow
    try {
        Start-Process powershell -Verb RunAs -ArgumentList @(
            "-NoProfile","-ExecutionPolicy","Bypass","-NoExit","-File","`"$PSCommandPath`""
        )
    } catch {
        Write-Host "Yonetici olarak baslatilamadi. Lutfen bu dosyaya sag tik -> 'PowerShell ile calistir' deyin." -ForegroundColor Red
    }
    exit
}

Write-Host "1/4  Eski servis ve surecler durduruluyor..." -ForegroundColor Cyan
sc.exe stop NewWRLDDPI   2>$null | Out-Null
Start-Sleep -Milliseconds 600
sc.exe delete NewWRLDDPI 2>$null | Out-Null
Get-Process NewWRLDDPI -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
# Eski GoodbyeDPI de WinDivert'i tutabilir; cakismayi onle
Get-Process goodbyedpi -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 800

Write-Host "2/4  Derleniyor..." -ForegroundColor Cyan
& powershell -ExecutionPolicy Bypass -File (Join-Path $root "build.ps1")
if ($LASTEXITCODE -ne 0) { Write-Host "Derleme basarisiz." -ForegroundColor Red; exit 1 }

Write-Host "3/4  Servis kuruluyor..." -ForegroundColor Cyan
$bin = '\"' + $exe + '\" --service'
sc.exe create NewWRLDDPI binPath= "$bin" start= auto DisplayName= "NewWRLDDPI DPI Engel Asma" | Out-Null
sc.exe description NewWRLDDPI "Giden TLS/HTTP istek paketlerini bolerek DPI engellemesini asar; QUIC'i dusurur." | Out-Null

Write-Host "4/4  Servis baslatiliyor..." -ForegroundColor Cyan
sc.exe start NewWRLDDPI | Out-Null
Start-Sleep -Milliseconds 800
$st = (Get-Service NewWRLDDPI -ErrorAction SilentlyContinue).Status
Write-Host ""
Write-Host "TAMAM. Servis durumu: $st" -ForegroundColor Green
Write-Host "Artik Discord/Roblox uygulamalarini acip deneyebilirsiniz."
Write-Host "(Ayar degistirirseniz: build\config.ini duzenleyin, sonra:  Restart-Service NewWRLDDPI )"
