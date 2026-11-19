# 18.11 boss videosunda zombi dondurma testi (KOPYADA, sessiz): .\calistir_donma.ps1 -Gercek (Get-Location).Path [-Esitleme] [-Sahne Assets/Scenes/KarantinaSokagi.unity]
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "", [string]$Sahne = "Assets/Scenes/SampleScene.unity", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Cikti -eq "") { $Cikti = "E:\ptz_out\boss_donma\" + [IO.Path]::GetFileNameWithoutExtension($Sahne) }
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
Copy-Item (Join-Path $PSScriptRoot "BossDonmaTest.cs") (Join-Path $Kopya "Assets\Editor\BossDonmaTest.cs") -Force
if (Test-Path $Cikti) { Remove-Item (Join-Path $Cikti "*") -Force -ErrorAction SilentlyContinue }
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "BossDonmaTest.Run", "-bdOut", $Cikti, "-bdSahne", $Sahne, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1500000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 20 }
