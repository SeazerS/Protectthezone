# 18.11 son mermi kamerasi testi (KOPYADA, sessiz): .\calistir_sonmermi.ps1 -Gercek (Get-Location).Path -Mod tam|video -Silah Ak47|Magnum|Sniper|Pompali -Hedef kafa|govde|bacak|kol [-Yuz on|geri] [-Sahne KarantinaSokagi|SampleScene] [-Esitleme] [-Cikti ...]
param([string]$Gercek, [string]$Mod = "tam", [string]$Silah = "Ak47", [string]$Hedef = "kafa", [string]$Sahne = "KarantinaSokagi", [string]$Zombi = "copzombie_l_actisdato", [string]$NamluOlcu = "0", [string]$Yuz = "on", [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Cikti -eq "") { $Cikti = "E:\ptz_out\sonmermi\$Mod" + "_" + $Silah + "_" + $Hedef }
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
Copy-Item (Join-Path $PSScriptRoot "SonMermiTest.cs") (Join-Path $Kopya "Assets\Editor\SonMermiTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "SonMermiTest.Run", "-smOut", $Cikti, "-smMod", $Mod, "-smSilah", $Silah, "-smHedef", $Hedef, "-smSahne", $Sahne, "-smZombi", "`"$Zombi`"", "-smNamluOlcu", $NamluOlcu, "-smYuz", $Yuz,"-sonMermiGoster", "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1500000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 60 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 20 }
