# Kopyada MenuTest'i sessiz calistirir: .\calistir.ps1 -Gercek (Get-Location).Path [-Cikti E:\ptz_out\menu]
# Once esitle.ps1 (Assets / ProjectSettings aynalama), sonra MenuTest.cs kopyanin Assets\Editor'une, sonra Unity batch.
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\menu", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "esitle.ps1") -Gercek $Gercek -Kopya $Kopya }
Copy-Item (Join-Path $PSScriptRoot "MenuTest.cs") (Join-Path $Kopya "Assets\Editor\MenuTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "MenuTest.Run", "-mtOut", $Cikti, "-logFile", (Join-Path $Cikti "log.txt"))
$proc = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $proc.WaitForExit(1500000)
if (-not $proc.HasExited) { $proc.Kill(); "ZAMAN ASIMI (unity kapatildi)" }
"unity cikis kodu: " + $proc.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 }
else { "sonuc.txt yok; log sonu:"; Get-Content (Join-Path $Cikti "log.txt") -Tail 60 }
