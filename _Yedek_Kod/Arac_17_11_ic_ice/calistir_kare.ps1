# 17.11 SampleScene'den nokta kareleri (KOPYADA, sessiz): .\calistir_kare.ps1 -Gercek (Get-Location).Path -Liste "ad:x:y:z:mesafe;ad2:..." [-Cikti E:\ptz_out\icice_kare] [-Sahne Assets/Scenes/SampleScene.unity]
param([string]$Gercek, [string]$Liste, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\icice_kare", [string]$Sahne = "Assets/Scenes/SampleScene.unity", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya }
Copy-Item (Join-Path $PSScriptRoot "IcIceKare.cs") (Join-Path $Kopya "Assets\Editor\IcIceKare.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "IcIceKare.Batch", "-ikSahne", $Sahne, "-ikOut", $Cikti, "-ikListe", $Liste, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1500000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "hata.txt")) { Get-Content (Join-Path $Cikti "hata.txt") -Encoding UTF8 }
