# 17.11 fener kavrami: zombiyi fener isiginda cek (KOPYADA, sessiz): .\calistir_zombi.ps1 -Gercek (Get-Location).Path [-Esitleme] [-Cikti E:\ptz_out\fener_zombi] [-Prefab "Assets/Prefab/Zombies/..."]
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\fener_zombi", [string]$Prefab = "Assets/Prefab/Zombies/Zombiegirl W Kurniawan.prefab", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
Copy-Item (Join-Path $PSScriptRoot "ZombiFenerCek.cs") (Join-Path $Kopya "Assets\Editor\ZombiFenerCek.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "ZombiFenerCek.Run", "-zfOut", $Cikti, "-zfPrefab", ("""" + $Prefab + """"), "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1200000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 40 } else { Get-Content (Join-Path $Cikti "log.txt") -Tail 30 }
