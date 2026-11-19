# 17.11 Sehir (SampleScene) ic ice nesne duzeltmesi: .\calistir_duzelt.ps1 -Gercek (Get-Location).Path [-Proje E:\ptz_kopya] [-Cikti E:\ptz_out\icice_duzelt] [-Kaydet 1]
# Varsayilan KOPYADA calisir (once esitler); gercek projede: -Proje <gercek yol> (Unity KAPALI olmali, Temp\UnityLockfile yok)
param([string]$Gercek, [string]$Proje = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\icice_duzelt", [string]$Kaydet = "1")
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Proje -ne $Gercek) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Proje | Out-Null }
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Proje, "-executeMethod", "SehirIcIce.Batch", "-icOut", $Cikti, "-icKaydet", $Kaydet, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(2400000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "hata.txt")) { Get-Content (Join-Path $Cikti "hata.txt") -Encoding UTF8 }
if (Test-Path (Join-Path $Cikti "ic_ice_duzeltme.txt")) { Get-Content (Join-Path $Cikti "ic_ice_duzeltme.txt") -Encoding UTF8 }
