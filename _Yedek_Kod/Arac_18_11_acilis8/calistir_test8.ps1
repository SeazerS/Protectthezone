# 18.11 acilis girisi 8 testi (KOPYADA, sessiz): .\calistir_test8.ps1 -Gercek (Get-Location).Path -Mod tam|atla|batch|video [-Esitleme] [-Boyut 1920x1080] [-Cikti E:\ptz_out\acilis8\tam]
param([string]$Gercek, [string]$Mod = "tam", [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "", [string]$Boyut = "1920x1080", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Cikti -eq "") { $Cikti = "E:\ptz_out\acilis8\$Mod" }
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
Get-ChildItem (Join-Path $Kopya "Assets\Editor") -Filter "AcilisTest*.cs" | Where-Object { $_.Name -ne "AcilisTest8.cs" } | Remove-Item -Force
Copy-Item (Join-Path $PSScriptRoot "AcilisTest8.cs") (Join-Path $Kopya "Assets\Editor\AcilisTest8.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "AcilisTest8.Run", "-atOut", $Cikti, "-atMod", $Mod, "-atBoyut", $Boyut, "-logFile", (Join-Path $Cikti "log.txt"))
if ($Mod -ne "batch") { $argv += "-acilisGoster" }
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1500000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 60 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 10 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 20 }
