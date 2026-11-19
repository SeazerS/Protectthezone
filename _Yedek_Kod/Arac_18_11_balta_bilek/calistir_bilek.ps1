# 18.11 balta bilek olcumu (KOPYADA, sessiz): .\calistir_bilek.ps1 -Gercek (Get-Location).Path [-Esitleme] [-Cikti E:\ptz_out\balta_bilek] [-Kareler 1]
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\balta_bilek", [string]$Kareler = "1", [string]$Sahne = "Assets/Scenes/KarantinaSokagi.unity", [string]$Opt = "0", [string]$Hedef = "30", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
Copy-Item (Join-Path $PSScriptRoot "BaltaBilekTest.cs") (Join-Path $Kopya "Assets\Editor\BaltaBilekTest.cs") -Force
if (Test-Path $Cikti) { Remove-Item (Join-Path $Cikti "*") -Force -ErrorAction SilentlyContinue }
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "BaltaBilekTest.Run", "-bbOut", $Cikti, "-bbKareler", $Kareler, "-bbSahne", $Sahne, "-bbOpt", $Opt, "-bbHedef", $Hedef, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1500000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-String -Pattern "OZET|ANAHTAR|el ileri|dinlenme|BITTI|ISTISNA|Error|Exception" | ForEach-Object { $_.Line } } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 20 }


