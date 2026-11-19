# KampüsBul – tek uygulama yayın paketi (Azure App Service için)
# Ön yüzü derler, API'yi Release modunda yayımlar, ön yüzü API'nin wwwroot klasörüne koyar ve zip üretir.
# Kullanım (depo kökünden):  pwsh ./scripts/azure-paket.ps1
# Çıktı: ./yayin/kampusbul.zip   (az webapp deploy --src-path ./yayin/kampusbul.zip --type zip)

$ErrorActionPreference = 'Stop'
$kok = Split-Path -Parent $PSScriptRoot
$cikti = Join-Path $kok 'yayin'
$yayinKlasoru = Join-Path $cikti 'uygulama'
$zip = Join-Path $cikti 'kampusbul.zip'

if (Test-Path $cikti) { Remove-Item -Recurse -Force $cikti }
New-Item -ItemType Directory -Force $yayinKlasoru | Out-Null

Write-Host '1/4 Ön yüz derleniyor…'
Push-Location (Join-Path $kok 'frontend')
try {
    npm ci --no-audit --no-fund
    if ($LASTEXITCODE -ne 0) { throw 'npm ci başarısız.' }
    $env:VITE_API_ADRESI = ''   # aynı köken: /api
    npm run build
    if ($LASTEXITCODE -ne 0) { throw 'Ön yüz derlemesi başarısız.' }
} finally { Pop-Location }

Write-Host '2/4 Testler çalıştırılıyor…'
dotnet test (Join-Path $kok 'backend/KampusBul.slnx') -c Release --nologo
if ($LASTEXITCODE -ne 0) { throw 'Testler başarısız; paket üretilmedi.' }

Write-Host '3/4 API yayımlanıyor…'
dotnet publish (Join-Path $kok 'backend/src/KampusBul.API/KampusBul.API.csproj') -c Release -r linux-x64 --self-contained false -o $yayinKlasoru --nologo /p:UseAppHost=false
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish başarısız.' }

$wwwroot = Join-Path $yayinKlasoru 'wwwroot'
New-Item -ItemType Directory -Force $wwwroot | Out-Null
Copy-Item -Recurse -Force (Join-Path $kok 'frontend/dist/*') $wwwroot

# Yerel geliştirme ayarları ve çalışma verisi pakete girmesin.
Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $yayinKlasoru 'appsettings.Development.json')
Remove-Item -Recurse -Force -ErrorAction SilentlyContinue (Join-Path $yayinKlasoru 'App_Data')

Write-Host '4/4 Zip oluşturuluyor…'
# .NET ZipFile ileri eğik çizgi (/) kullanır; Linux App Service'te klasör yapısı korunur.
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($yayinKlasoru, $zip)
Write-Host "Hazır: $zip"
