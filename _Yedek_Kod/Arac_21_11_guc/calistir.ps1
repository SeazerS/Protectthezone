# 21.11 nefes karti + kukreme yavaslatmasi + jenerator destegi sarj / silah efekti testi (KOPYADA, sessiz):
# .\calistir.ps1 -Gercek <proje kok> [-Esitleme] [-Cikti E:\ptz_out\guc_21_11]
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\guc_21_11", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
Copy-Item (Join-Path $PSScriptRoot "GucTest.cs") (Join-Path $Kopya "Assets\Editor\GucTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
Remove-Item "$Cikti\*.jpg" -Force -ErrorAction SilentlyContinue
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "GucTest.Run", "-gtOut", $Cikti, "-logFile", (Join-Path $Cikti "log.txt"))
$proc = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $proc.WaitForExit(1500000)
if (-not $proc.HasExited) { $proc.Kill(); "ZAMAN ASIMI (unity kapatildi)" }
"unity cikis kodu: " + $proc.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 }
else { "sonuc.txt yok; log sonu:"; Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS|Exception" | Select-Object -First 15 | ForEach-Object { $_.Line } }
