# 17.11 SampleScene nesne bilgisi (KOPYADA): .\calistir_bilgi.ps1 -Gercek (Get-Location).Path -Ad "Bus_2;House_1" [-Cikti E:\ptz_out\icice_bilgi]
param([string]$Gercek, [string]$Ad, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\icice_bilgi", [string]$Sahne = "Assets/Scenes/SampleScene.unity")
$ErrorActionPreference = "Stop"
& (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "IcIceTarama.Bilgi", "-icSahne", $Sahne, "-icOut", $Cikti, "-icAd", $Ad, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(900000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "bilgi.txt")) { Get-Content (Join-Path $Cikti "bilgi.txt") -Encoding UTF8 }
