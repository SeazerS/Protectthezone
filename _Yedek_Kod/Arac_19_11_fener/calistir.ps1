# 19.11 el feneri testi (KOPYADA, sessiz): .\calistir.ps1 -Gercek <proje kok> [-Esitleme]  -> E:\ptz_out\fener\test\sonuc.txt + kareler
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\fener\test", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
Copy-Item (Join-Path $PSScriptRoot "FenerTest.cs") (Join-Path $Kopya "Assets\Editor\FenerTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
Get-ChildItem $Cikti | Remove-Item -Force -Recurse -ErrorAction SilentlyContinue
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "FenerTest.Run", "-feOut", $Cikti, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1500000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 20 }
