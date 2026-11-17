# 17.11 tam akis (kopyada, sessiz): .\calistir_akis.ps1 -Gercek (Get-Location).Path [-Esitleme] [-Cikti E:\ptz_out\akis]
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\akis", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya }
Copy-Item (Join-Path $PSScriptRoot "AkisTest.cs") (Join-Path $Kopya "Assets\Editor\AkisTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "AkisTest.Run", "-akOut", $Cikti, "-logFile", (Join-Path $Cikti "log.txt"))
$proc = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $proc.WaitForExit(2700000)
if (-not $proc.HasExited) { $proc.Kill(); "ZAMAN ASIMI (unity kapatildi)" }
"unity cikis kodu: " + $proc.ExitCode
if (Test-Path (Join-Path $Cikti "akis.txt")) { Get-Content (Join-Path $Cikti "akis.txt") -Encoding UTF8 -Tail 120 }
else { "akis.txt yok; log sonu:"; Get-Content (Join-Path $Cikti "log.txt") -Tail 60 }
