# 17.11 acilis 5 (3B sinematik) kare cekimi (KOPYADA, sessiz): .\calistir_sinematik.ps1 -Gercek (Get-Location).Path -Mod deneme|tam [-Esitleme] [-Cikti E:\ptz_out\fener_sinematik]
param([string]$Gercek, [string]$Mod = "deneme", [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\fener_sinematik", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
Copy-Item (Join-Path $PSScriptRoot "FenerSinematik.cs") (Join-Path $Kopya "Assets\Editor\FenerSinematik.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "FenerSinematik.Run", "-fsOut", $Cikti, "-fsMod", $Mod, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(2400000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 30 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 10 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 15 }
