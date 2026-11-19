# 17.11 acilis girisi 4 (FENER) testi (KOPYADA, sessiz): .\calistir_test.ps1 -Gercek (Get-Location).Path -Mod tam|atla|batch|video [-Esitleme] [-Cikti E:\ptz_out\acilis4\tam]
param([string]$Gercek, [string]$Mod = "tam", [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "", [string]$Boyut = "1920x1080", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Cikti -eq "") { $Cikti = "E:\ptz_out\acilis4\$Mod" }
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
Remove-Item (Join-Path $Kopya "Assets\Editor\AcilisTest.cs") -ErrorAction SilentlyContinue
Copy-Item (Join-Path $PSScriptRoot "AcilisTest4.cs") (Join-Path $Kopya "Assets\Editor\AcilisTest4.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
Get-ChildItem $Cikti -Include *.png,*.jpg -Recurse -ErrorAction SilentlyContinue | Remove-Item -Force
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "AcilisTest4.Run", "-atOut", $Cikti, "-atMod", $Mod, "-atBoyut", $Boyut, "-logFile", (Join-Path $Cikti "log.txt"))
if ($Mod -ne "batch") { $argv += "-acilisGoster" }   # batch modunda giris kendiliginden atlanmali (-acilisGoster verilmez)
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1500000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 70 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 10 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 20 }
