# 17.11 ayarlar paneli tasma turu (kopyada, sessiz): .\calistir_ayar.ps1 -Gercek (Get-Location).Path [-Cikti E:\ptz_out\ayar2] [-Esitleme]
# esitle.ps1 (gercek -> kopya aynalama) + AyarTest.cs kopyanin Assets\Editor'une + Unity batch AyarTest.Run (menu / Karantina / Sehir ayar panelleri, 7 ekran boyutu)
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\ayar2", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya }
Copy-Item (Join-Path $PSScriptRoot "AyarTest.cs") (Join-Path $Kopya "Assets\Editor\AyarTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "AyarTest.Run", "-atOut", $Cikti, "-logFile", (Join-Path $Cikti "log.txt"))
$proc = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $proc.WaitForExit(1500000)
if (-not $proc.HasExited) { $proc.Kill(); "ZAMAN ASIMI (unity kapatildi)" }
"unity cikis kodu: " + $proc.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Select-String -Path (Join-Path $Cikti "sonuc.txt") -Pattern "TASMA|tasan yazi|BITTI|ISTISNA|\[Error\]|\[Exception\]" | ForEach-Object { $_.Line } }
else { "sonuc.txt yok; log sonu:"; Get-Content (Join-Path $Cikti "log.txt") -Tail 60 }
