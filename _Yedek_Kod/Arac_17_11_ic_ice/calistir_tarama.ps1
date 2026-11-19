# 17.11 SampleScene ic ice nesne taramasi (KOPYADA, sessiz): .\calistir_tarama.ps1 -Gercek (Get-Location).Path [-Esitleme] [-Cikti E:\ptz_out\icice] [-Sahne Assets/Scenes/SampleScene.unity]
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\icice", [string]$Sahne = "Assets/Scenes/SampleScene.unity", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya }
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "IcIceTarama.Batch", "-icSahne", $Sahne, "-icOut", $Cikti, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1500000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "hata.txt")) { Get-Content (Join-Path $Cikti "hata.txt") -Encoding UTF8 }

