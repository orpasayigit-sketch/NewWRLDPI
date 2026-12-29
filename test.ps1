# NewWRLDPI test betigi
# tests\*.cs dosyalarini, test edilen src\ dosyalariyla birlikte ayri bir konsol
# uygulamasi (build\tests\NewWRLDPI.Tests.exe) olarak derler ve calistirir.
# Harici test cercevesi kullanmaz; derleyici build.ps1 ile ayni csc.exe'dir.
# Kullanim:  powershell -ExecutionPolicy Bypass -File test.ps1
# Cikis kodu: 0 = tum testler gecti, 1 = derleme ya da test hatasi.

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out  = Join-Path $root "build\tests"
$src  = Join-Path $root "src"

# --- csc.exe bul ---
$fwDir = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319"
$csc   = Join-Path $fwDir "csc.exe"
if (-not (Test-Path $csc)) {
    $fwDir = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319"
    $csc   = Join-Path $fwDir "csc.exe"
}
if (-not (Test-Path $csc)) { throw "csc.exe bulunamadi. .NET Framework 4.x gerekli." }

New-Item -ItemType Directory -Force $out | Out-Null

# Test edilen kaynaklar (GUI/servis kodu dahil edilmez; Main test calistiricidadir).
$underTest = @("PacketUtils.cs", "EngineOptions.cs", "NativeMethods.cs", "HelloTracker.cs", "DnsMessage.cs", "DnsBackup.cs", "DnsProbe.cs", "AppConfig.cs", "DnsHelper.cs", "DohClient.cs", "SinkholeDetector.cs", "HttpProbe.cs", "ConnTest.cs", "NetDiag.cs", "DohEndpoint.cs", "AppVersion.cs", "AutoTtl.cs", "SniTools.cs", "CertAuthority.cs", "TlsRelay.cs", "HostsFile.cs", "HostRewriter.cs", "RelayRoute.cs", "ProtectedStore.cs", "ScPolicy.cs", "RecentRequests.cs") |
    ForEach-Object { '"' + (Join-Path $src $_) + '"' }
$tests = Get-ChildItem (Join-Path $root "tests\*.cs") | ForEach-Object { '"' + $_.FullName + '"' }

$refs = @("System.dll", "System.Core.dll") | ForEach-Object { "/reference:" + (Join-Path $fwDir $_) }

$exe = Join-Path $out "NewWRLDPI.Tests.exe"
$cscArgs = @(
    "/nologo",
    "/target:exe",
    "/platform:x64",
    "/warn:2",
    "/out:`"$exe`""
) + $refs + $underTest + $tests

Write-Host "Testler derleniyor -> $exe"
& $csc @cscArgs
if ($LASTEXITCODE -ne 0) { Write-Host "Test derlemesi basarisiz (kod $LASTEXITCODE)." -ForegroundColor Red; exit 1 }

# Saglama toplami testleri WinDivert.dll'deki kullanici modu yardimcisini cagirir
# (surucu yuklenmez, yonetici hakki gerekmez).
Copy-Item (Join-Path $root "native\x64\WinDivert.dll") $out -Force

# --no-skip: WinDivert.dll yuklenemezse ilgili testler atlanmaz, basarisiz sayilir.
& $exe --no-skip
$code = $LASTEXITCODE
if ($code -ne 0) { Write-Host "TESTLER BASARISIZ (kod $code)." -ForegroundColor Red; exit 1 }
Write-Host "Tum testler gecti." -ForegroundColor Green
exit 0
