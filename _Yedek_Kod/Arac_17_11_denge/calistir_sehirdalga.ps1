# 17.11 Sehir 5. + 6. dalga gercek oyun kodunda (KOPYADA, sessiz): .\calistir_sehirdalga.ps1 -Gercek (Get-Location).Path [-Seviye 1] [-Esitleme] [-Cikti E:\ptz_out\sehirdalga]
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\sehirdalga", [int]$Seviye = 1, [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya }
Copy-Item (Join-Path $PSScriptRoot "SehirDalgaTest.cs") (Join-Path $Kopya "Assets\Editor\SehirDalgaTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "SehirDalgaTest.Run", "-sdOut", $Cikti, "-sdSeviye", "$Seviye", "-logFile", (Join-Path $Cikti "log.txt"))
$proc = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $proc.WaitForExit(1500000)
if (-not $proc.HasExited) { $proc.Kill(); "ZAMAN ASIMI (unity kapatildi)" }
"unity cikis kodu: " + $proc.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 -Tail 60 }
else { "sonuc.txt yok; log sonu:"; Get-Content (Join-Path $Cikti "log.txt") -Tail 40 }
