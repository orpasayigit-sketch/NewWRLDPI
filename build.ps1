# NewWRLDDPI derleme betigi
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

$exe = Join-Path $out "NewWRLDDPI.exe"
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
Copy-Item (Join-Path $root "native\x64\WinDivert.dll")   $out -Force
Copy-Item (Join-Path $root "native\x64\WinDivert64.sys") $out -Force

Write-Host ""
Write-Host "TAMAM. Cikti: $out" -ForegroundColor Green
Get-ChildItem $out | Select-Object Name, Length | Format-Table -AutoSize
Write-Host "Calistirmak icin (Yonetici): `"$exe`""
