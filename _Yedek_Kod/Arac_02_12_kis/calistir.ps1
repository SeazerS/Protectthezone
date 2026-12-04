# 02.12 kis: kopyada editor betigi calistirir. .\calistir.ps1 -Betik SahneEnvanter.cs -Yontem SahneEnvanter.Run -Kopya E:\ptz_kopya2 -Cikti E:\ptz_out\kis_02_12\envanter -Ek "-enOut","E:\ptz_out\kis_02_12\envanter" [-Esitleme] [-Dosyalar "a.shader=Assets\_KisGecici\a.shader"]
param([string]$Betik, [string]$Yontem, [string]$Kopya = "E:\ptz_kopya2", [string]$Cikti, [string[]]$Ek = @(), [string[]]$Dosyalar = @(), [switch]$Esitleme, [int]$Dakika = 30)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
$urun = "Protect The Zone Kopya" + ((Split-Path $Kopya -Leaf) -replace '^ptz_kopya', '')
if ($Esitleme) { & "E:\ptz_snap\_Yedek_Kod\Arac_22_11_denetim\esitle_coklu.ps1" -Gercek "E:\ptz_snap" -Kopya $Kopya -Urun $urun | Out-Null }
New-Item -ItemType Directory -Force (Join-Path $Kopya "Assets\Editor") | Out-Null
foreach ($b in $Betik.Split(",")) { Copy-Item (Join-Path $PSScriptRoot $b) (Join-Path $Kopya ("Assets\Editor\" + $b)) -Force }
foreach ($d in $Dosyalar) { $p = $d.Split("="); $h = Join-Path $Kopya $p[1]; New-Item -ItemType Directory -Force (Split-Path $h) | Out-Null; Copy-Item (Join-Path $PSScriptRoot $p[0]) $h -Force }
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", $Yontem, "-logFile", (Join-Path $Cikti "log.txt")) + $Ek
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit($Dakika * 60000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
$e = Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15
if ($e) { $e | ForEach-Object { $_.Line } }
