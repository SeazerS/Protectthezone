# 17.11 Ayar panelini sahnelere isleme (KOPYADA): .\calistir_isle.ps1 -Gercek (Get-Location).Path [-Cikti E:\ptz_out\isle]
# esitle.ps1 (gercek -> kopya) + Unity batch AyarPaneliIsle.Batch. Sonra kopyadaki 3 sahne dosyasi (AnaMenu, KarantinaSokagi, SampleScene) gercek projeye
# elle alinir (Unity acikken sahne diskte degisir: "Reload" sorar). Gercek projede ayni isi menuden yapar: Oyun > Menu ve Savunma > Ayar panelini sahneye isle.
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\isle")
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
& (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "AyarPaneliIsle.Batch", "-apOut", $Cikti, "-logFile", (Join-Path $Cikti "log.txt"))
$proc = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $proc.WaitForExit(1200000)
if (-not $proc.HasExited) { $proc.Kill(); "ZAMAN ASIMI (unity kapatildi)" }
"unity cikis kodu: " + $proc.ExitCode
if (Test-Path (Join-Path $Cikti "ayar_paneli_log.txt")) { Get-Content (Join-Path $Cikti "ayar_paneli_log.txt") -Encoding UTF8 }
elseif (Test-Path (Join-Path $Cikti "hata.txt")) { Get-Content (Join-Path $Cikti "hata.txt") -Encoding UTF8 | Select-Object -First 30 }
else { "rapor yok; derleme hatalari:"; Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 8 | ForEach-Object { $_.Line } }
