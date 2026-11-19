# 18.11 WinterAp marka karti testi (KOPYADA, sessiz): .\calistir_markatest.ps1 -Gercek (Get-Location).Path -Mod tam|atla|batch|video [-Esitleme] [-Cikti E:\ptz_out\marka\tam]
param([string]$Gercek, [string]$Mod = "tam", [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Cikti -eq "") { $Cikti = "E:\ptz_out\marka\$Mod" }
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
Copy-Item (Join-Path $PSScriptRoot "MarkaTest.cs") (Join-Path $Kopya "Assets\Editor\MarkaTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "MarkaTest.Run", "-atOut", $Cikti, "-atMod", $Mod, "-logFile", (Join-Path $Cikti "log.txt"))
if ($Mod -ne "batch") { $argv += "-markaGoster"; $argv += "-acilisGoster" }
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1500000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 60 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 10 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 20 }
