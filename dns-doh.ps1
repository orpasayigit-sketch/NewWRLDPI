# NewWRLDPI - Sifreli DNS (DoH) ayarla / geri al
# ----------------------------------------------------------------------------
# Bu betik ince bir sarmalayicidir: isi kendisi yapmaz, yanindaki
# NewWRLDPI.exe'yi cagirir:
#   dns-doh.ps1           ->  NewWRLDPI.exe --set-dns 1.1.1.1
#   dns-doh.ps1 -Reset    ->  NewWRLDPI.exe --reset-dns
#
# Boylece programdaki guvenlik kapisi aynen gecerlidir:
#   - DNS degistirilmeden once DoH sunucusuna gercekten ulasilip ulasilamadigi
#     sinanir; ulasilamiyorsa (yurt/kurum agi) DNS'e DOKUNULMAZ, internet kesilmez.
#   - Eski ayar %ProgramData%\NewWRLDPI\dns-yedek.ini dosyasina yedeklenir;
#     -Reset (ya da arayuzdeki "DNS'i geri al") onu geri yukler.
#   - Windows DoH yalnizca Windows 11'de vardir; Windows 10'da DNS degismez.
#
# Cogu kullanici icin bu betige gerek yoktur: arayuzde "DNS: Otomatik" ayni
# isi yapar. YONETICI gerekir; betik gerekirse kendini yonetici olarak
# yeniden baslatir.
#
# Kullanim:
#   powershell -ExecutionPolicy Bypass -File dns-doh.ps1 [-Server 1.1.1.1|8.8.8.8|9.9.9.9]
#   powershell -ExecutionPolicy Bypass -File dns-doh.ps1 -Reset
param(
    [switch]$Reset,
    [ValidateSet("1.1.1.1", "8.8.8.8", "9.9.9.9")]
    [string]$Server = "1.1.1.1"
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path

# --- NewWRLDPI.exe'yi bul (dagitim klasoru: betikle ayni yer; depo: build\) ---
$exe = $null
foreach ($c in @((Join-Path $root "NewWRLDPI.exe"), (Join-Path $root "build\NewWRLDPI.exe"))) {
    if (Test-Path $c) { $exe = $c; break }
}
if (-not $exe) {
    Write-Host "NewWRLDPI.exe bulunamadi. Bu betik NewWRLDPI.exe ile ayni klasorde olmali." -ForegroundColor Red
    exit 2
}

# --- Yonetici degilse kendini yonetici yap ---
$id = [Security.Principal.WindowsIdentity]::GetCurrent()
if (-not (New-Object Security.Principal.WindowsPrincipal($id)).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "Yonetici hakki isteniyor (UAC -> Evet)..." -ForegroundColor Yellow
    $a = @("-NoProfile","-ExecutionPolicy","Bypass","-NoExit","-File","`"$PSCommandPath`"")
    if ($Reset) { $a += "-Reset" } else { $a += @("-Server", $Server) }
    try { Start-Process powershell -Verb RunAs -ArgumentList $a }
    catch { Write-Host "Yonetici olarak baslatilamadi: $($_.Exception.Message)" -ForegroundColor Red; exit 1 }
    exit 0
}

if ($Reset) {
    $exeArgs = @("--reset-dns")
    Write-Host "DNS yedekten geri aliniyor (NewWRLDPI.exe --reset-dns)..." -ForegroundColor Cyan
} else {
    $exeArgs = @("--set-dns", $Server)
    Write-Host "DoH sinaniyor ve uygun ise DNS ayarlaniyor (NewWRLDPI.exe --set-dns $Server)..." -ForegroundColor Cyan
}

# Exe penceresiz (winexe); iletisini gormek icin standart cikis dosyaya yonlendirilir.
$outFile = [IO.Path]::GetTempFileName()
$code = 1
try {
    $p = Start-Process -FilePath $exe -ArgumentList $exeArgs -Wait -PassThru -NoNewWindow `
        -RedirectStandardOutput $outFile
    $code = $p.ExitCode
    $msg = [IO.File]::ReadAllText($outFile, [Text.Encoding]::UTF8).Trim()
    if ($msg) { Write-Host ("   " + $msg) }
} catch {
    Write-Host "NewWRLDPI.exe calistirilamadi: $($_.Exception.Message)" -ForegroundColor Red
} finally {
    Remove-Item $outFile -Force -ErrorAction SilentlyContinue
}

Write-Host ""
if ($code -eq 0) {
    if ($Reset) {
        Write-Host "Geri alindi." -ForegroundColor Green
    } else {
        Write-Host "TAMAM: DNS artik sifreli (DoH)." -ForegroundColor Green
        Write-Host "Discord ve Roblox uygulamalarini (tepsiden tamamen kapatip) yeniden acin."
        Write-Host "Geri almak icin:  powershell -ExecutionPolicy Bypass -File dns-doh.ps1 -Reset"
    }
} else {
    if ($Reset) {
        Write-Host "Geri alma basarisiz (kod $code)." -ForegroundColor Yellow
    } else {
        Write-Host "DNS DEGISTIRILMEDI (kod $code). Internetiniz oldugu gibi kaldi." -ForegroundColor Yellow
        Write-Host "Yukaridaki nedene bakin; yurt/kurum aginda bu normaldir (bkz. README 'Yurt / kurum aglari')."
    }
}
exit $code
