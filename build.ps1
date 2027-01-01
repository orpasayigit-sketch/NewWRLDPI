# NewWRLDPI derleme betigi
# .NET SDK gerektirmez; Windows ile gelen .NET Framework 4.x C# derleyicisini (csc.exe) kullanir.
# Kullanim:  powershell -ExecutionPolicy Bypass -File build.ps1

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$out  = Join-Path $root "build"
$src  = Join-Path $root "src"

# --- csc.exe bul ---
$fwDir = Join-Path $env:WINDIR "Microsoft.NET\Framework64\v4.0.30319"
$csc   = Join-Path $fwDir "csc.exe"
if (-not (Test-Path $csc)) {
    $fwDir = Join-Path $env:WINDIR "Microsoft.NET\Framework\v4.0.30319"
    $csc   = Join-Path $fwDir "csc.exe"
}
if (-not (Test-Path $csc)) { throw "csc.exe bulunamadi. .NET Framework 4.x gerekli." }
Write-Host "Derleyici: $csc"

# --- WinDivert ikililerini dogrula (K3) ---
# Dagitilan dosyalar resmi WinDivert 2.2.2-A arsivindeki (WinDivert-2.2.2-A.zip,
# github.com/basil00/WinDivert/releases) x64 dosyalarla birebir ayni olmali.
# Degismis ya da bozulmus bir surucu/DLL ile derleme ve paketleme yapilmaz.
# WinDivert surumu bilincli olarak yukseltilirse bu degerler de guncellenmeli.
$expectedNative = [ordered]@{
    "native\x64\WinDivert.dll"   = "C1E060EE19444A259B2162F8AF0F3FE8C4428A1C6F694DCE20DE194AC8D7D9A2"
    "native\x64\WinDivert64.sys" = "8DA085332782708D8767BCACE5327A6EC7283C17CFB85E40B03CD2323A90DDC2"
}
foreach ($rel in $expectedNative.Keys) {
    $p = Join-Path $root $rel
    if (-not (Test-Path $p)) { throw "$rel bulunamadi. WinDivert 2.2.2 dosyalari eksik." }
    $h = (Get-FileHash -Algorithm SHA256 -LiteralPath $p).Hash
    if ($h -ne $expectedNative[$rel]) {
        throw "$rel resmi WinDivert 2.2.2 dosyasi degil (SHA256 $h, beklenen $($expectedNative[$rel])). Derleme durduruldu."
    }
}
Write-Host "WinDivert 2.2.2 ikilileri dogrulandi (SHA256)."

# --- cikti klasoru ---
New-Item -ItemType Directory -Force $out | Out-Null

# --- referanslar ---
$refs = @(
    "System.dll",
    "System.Core.dll",
    "System.Drawing.dll",
    "System.Windows.Forms.dll",
    "System.ServiceProcess.dll"
) | ForEach-Object { "/reference:" + (Join-Path $fwDir $_) }

# --- kaynak dosyalar ---
$sources = Get-ChildItem (Join-Path $src "*.cs") | ForEach-Object { '"' + $_.FullName + '"' }

$exe = Join-Path $out "NewWRLDPI.exe"
$manifest = Join-Path $src "app.manifest"

$args = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/warn:2",
    "/out:`"$exe`"",
    "/win32manifest:`"$manifest`""
) + $refs + $sources

Write-Host "Derleniyor -> $exe"
& $csc @args
if ($LASTEXITCODE -ne 0) { throw "Derleme basarisiz (kod $LASTEXITCODE)." }

# --- WinDivert ikili dosyalarini cikti yanina kopyala (x64) ---
# Not: WinDivert64.sys surucu yukluyken kilitli olur. Dosyalar hic degismedigi
# icin, zaten varsa ve kopyalanamiyorsa mevcut kopyayi koru; derlemeyi bozma.
function Copy-Native($srcPath, $destDir) {
    $leaf = Split-Path $srcPath -Leaf
    $dest = Join-Path $destDir $leaf
    if (-not (Test-Path $dest)) {
        Copy-Item $srcPath $dest -Force
        return
    }
    try {
        $sh = (Get-FileHash $srcPath).Hash
        $dh = (Get-FileHash $dest).Hash
        if ($sh -ne $dh) { Copy-Item $srcPath $dest -Force }
    } catch {
        Write-Host "  $leaf zaten kullanimda (surucu yuklu olabilir); mevcut kopya korunuyor." -ForegroundColor DarkYellow
    }
}
Copy-Native (Join-Path $root "native\x64\WinDivert.dll")   $out
Copy-Native (Join-Path $root "native\x64\WinDivert64.sys") $out

Write-Host ""
Write-Host "TAMAM. Cikti: $out" -ForegroundColor Green
Get-ChildItem $out | Select-Object Name, Length | Format-Table -AutoSize
Write-Host "Calistirmak icin (Yonetici): `"$exe`""
