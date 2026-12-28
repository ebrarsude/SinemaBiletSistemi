# SinePerde kurulum dosyasını (SinePerde_Kurulum.exe) oluşturur.
# Kullanım (proje klasöründe):  powershell -ExecutionPolicy Bypass -File kurulum\kurulum-olustur.ps1
# Az internetle (hafif kurulum):   powershell -ExecutionPolicy Bypass -File kurulum\kurulum-olustur.ps1 -Hafif
#   Hafif kurulumda .NET kurulum dosyasına gömülmez; kurulan bilgisayarda .NET 10 Desktop Runtime yüklü olmalıdır.
# Gerekenler: .NET 10 SDK (Visual Studio ile gelir) ve Inno Setup 6 (https://jrsoftware.org/isdl.php)

param([switch]$Hafif)

$ErrorActionPreference = "Stop"
$kok = Split-Path $PSScriptRoot -Parent
Set-Location $kok

$bagimsiz = if ($Hafif) { "false" } else { "true" }
$tur = if ($Hafif) { "hafif: .NET gömülmez" } else { "self-contained" }
Write-Host "1/2  Proje yayımlanıyor (Release, win-x64, $tur)..." -ForegroundColor Cyan
$yayin = Join-Path $PSScriptRoot "yayin"
if (Test-Path $yayin) { Remove-Item $yayin -Recurse -Force }
dotnet publish "SinemaBiletSistemi.UI\SinemaBiletSistemi.UI.csproj" -c Release -r win-x64 --self-contained $bagimsiz -o $yayin
if ($LASTEXITCODE -ne 0) { throw "Yayımlama başarısız oldu." }

Write-Host "2/2  Kurulum dosyası derleniyor (Inno Setup)..." -ForegroundColor Cyan
$adaylar = @(
    "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
)
$iscc = $adaylar | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { throw "Inno Setup 6 bulunamadı. https://jrsoftware.org/isdl.php adresinden kurup tekrar deneyin." }

& $iscc (Join-Path $PSScriptRoot "SinePerde.iss")
if ($LASTEXITCODE -ne 0) { throw "Kurulum dosyası derlenemedi." }

$exe = Join-Path $PSScriptRoot "cikti\SinePerde_Kurulum.exe"
Write-Host ""
Write-Host "Tamam! Kurulum dosyası: $exe" -ForegroundColor Green
