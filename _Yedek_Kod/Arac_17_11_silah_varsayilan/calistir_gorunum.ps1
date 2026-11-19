# 17.11 silah gorunumu (KOPYADA, sessiz): .\calistir_gorunum.ps1 [-Kopya E:\ptz_kopya] [-Cikti E:\ptz_out\silahgorunum]
# Kopyanin SU ANKI durumunu cizer (esitleme yapmaz: gecis kopyada uygulanmis olmali). Dort silah: oyuncu gozu / yan / ust / capraz, ates 1-3, sarjor 1-3.
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\silahgorunum")
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
Copy-Item (Join-Path $PSScriptRoot "..\Arac_04_11_silah\SilahGorunum.cs") (Join-Path $Kopya "Assets\Editor\SilahGorunum.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
Get-ChildItem $Cikti -Filter *.png -ErrorAction SilentlyContinue | Remove-Item -Force
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "SilahGorunum.Run", "-sgOut", $Cikti, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1500000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "gorunum.txt")) { Get-Content (Join-Path $Cikti "gorunum.txt") -Encoding UTF8 | Select-Object -Last 30 } else { Get-Content (Join-Path $Cikti "log.txt") -Tail 30 }
