# NewWRLDPI guncelle + servisi yeniden kur
# YONETICI olarak calistir:  sag tik -> "PowerShell ile calistir" (yonetici)
# veya:  Start-Process powershell -Verb RunAs -ArgumentList '-ExecutionPolicy Bypass -File guncelle.ps1'

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$exe  = Join-Path $root "build\NewWRLDPI.exe"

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
# Hem yeni (NewWRLDPI) hem eski (NewWRLDDPI) servis adlarini temizle.
foreach ($svcName in 'NewWRLDPI','NewWRLDDPI') {
    sc.exe stop $svcName   2>$null | Out-Null
    Start-Sleep -Milliseconds 400
    sc.exe delete $svcName 2>$null | Out-Null
}
Get-Process NewWRLDPI,NewWRLDDPI -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
# Eski GoodbyeDPI de WinDivert'i tutabilir; cakismayi onle
Get-Process goodbyedpi -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
Start-Sleep -Milliseconds 800

Write-Host "2/4  Derleniyor..." -ForegroundColor Cyan
& powershell -ExecutionPolicy Bypass -File (Join-Path $root "build.ps1")
if ($LASTEXITCODE -ne 0) { Write-Host "Derleme basarisiz." -ForegroundColor Red; exit 1 }

# config.ini'de DNS modu "auto" olsun: servis basinda DoH'a erisilebiliyorsa
# uygular, erisilemiyorsa (yurt/kurum agi) DNS'e dokunmaz. Eski set_dns
# anahtari kaldirilir; kullanici acikca doh_windows/local_stub sectiyse korunur.
$cfgPath = Join-Path $root "build\config.ini"
try {
    $utf8 = New-Object System.Text.UTF8Encoding($false)
    if (Test-Path $cfgPath) {
        $txt = [IO.File]::ReadAllText($cfgPath)
        $txt = [regex]::Replace($txt, '(?m)^\s*set_dns\s*=.*\r?\n?', '')
        if ($txt -match '(?m)^\s*dns_mode\s*=\s*(doh_windows|local_stub)\s*$') {
            # kullanici secimi korunur
        } elseif ($txt -match '(?m)^\s*dns_mode\s*=') {
            $txt = [regex]::Replace($txt, '(?m)^\s*dns_mode\s*=.*$', 'dns_mode=auto')
        } else {
            $txt = $txt.TrimEnd() + "`r`ndns_mode=auto`r`n"
        }
        [IO.File]::WriteAllText($cfgPath, $txt, $utf8)
    } else {
        [IO.File]::WriteAllText($cfgPath, "# NewWRLDPI ayar dosyasi`r`ndns_mode=auto`r`n", $utf8)
    }
    Write-Host "   DNS modu: auto (erisilemiyorsa degistirilmez)."
} catch { Write-Host "   config.ini guncellenemedi: $($_.Exception.Message)" -ForegroundColor DarkYellow }

Write-Host "3/4  Servis kuruluyor (Program Files'a kopyalanir)..." -ForegroundColor Cyan
# Servis SYSTEM olarak calistigi icin kullanici tarafindan yazilabilir build\
# klasorunden degil, %ProgramFiles%\NewWRLDPI icinden calistirilir. Kopyalama
# ve servis kaydini exe'nin kendisi yapar (config.ini de tasinir).
# Exe penceresiz (winexe); iletisini gormek icin standart cikis dosyaya yonlendirilir.
# Cikis kodu 0 = servis kuruldu VE calisiyor (sc ciktisi exe icinde denetlenir).
$outFile = [IO.Path]::GetTempFileName()
$code = 1
try {
    $p = Start-Process -FilePath $exe -ArgumentList '--install-service' -Wait -PassThru -NoNewWindow `
        -RedirectStandardOutput $outFile
    $code = $p.ExitCode
    $msg = [IO.File]::ReadAllText($outFile, [Text.Encoding]::UTF8).Trim()
    if ($msg) { Write-Host ("   " + ($msg -replace "`n", "`n   ")) }
} catch {
    Write-Host "NewWRLDPI.exe calistirilamadi: $($_.Exception.Message)" -ForegroundColor Red
} finally {
    Remove-Item $outFile -Force -ErrorAction SilentlyContinue
}
if ($code -ne 0) {
    Write-Host ""
    Write-Host "Servis kurulumu basarisiz (kod $code). Yukaridaki iletiye bakin." -ForegroundColor Red
    exit 1
}

Write-Host "4/4  Servis durumu kontrol ediliyor..." -ForegroundColor Cyan
Start-Sleep -Milliseconds 800
$st = (Get-Service NewWRLDPI -ErrorAction SilentlyContinue).Status
$installDir = Join-Path $env:ProgramFiles "NewWRLDPI"
Write-Host ""
Write-Host "TAMAM. Servis durumu: $st" -ForegroundColor Green
Write-Host "Servis konumu: $installDir"
Write-Host "Artik Discord/Roblox uygulamalarini acip deneyebilirsiniz."
Write-Host "(Ayar degistirirseniz: build\config.ini duzenleyip bu betigi yeniden calistirin;"
Write-Host " ya da $installDir\config.ini duzenleyip:  Restart-Service NewWRLDPI )"
