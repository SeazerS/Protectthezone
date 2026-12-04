# 03.12 fragman 9 cekimleri (KOPYADA, sessiz): .\cek9.ps1 -Gercek E:\ptz_snap -Mod his9 [-Kopya E:\ptz_kopya3] [-Cikti klasor] [-Ek "-tcPay 2 -tcYaw 180"] [-Esitleme]
# TanitimCek9 = KelesTest (TanitimCek8 + keles tetik duzenegi) + his9 (yama9.py uretir)
param([string]$Gercek = "E:\ptz_snap", [string]$Mod = "his9", [string]$Kopya = "E:\ptz_kopya3", [string]$Cikti = "", [string]$Ek = "", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Cikti -eq "") { $Cikti = "E:\ptz_out\fragman9\$Mod" }
$urun = "Protect The Zone Kopya" + ((Split-Path $Kopya -Leaf) -replace '^ptz_kopya', '')
if ($Esitleme) { & "E:\ptz_snap\_Yedek_Kod\Arac_22_11_denetim\esitle_coklu.ps1" -Gercek $Gercek -Kopya $Kopya -Urun $urun | Out-Null }
New-Item -ItemType Directory -Force (Join-Path $Kopya "Assets\Editor") | Out-Null
# eski cekim / test betikleri ayni yardimci adlari tasimaz (hepsi ayri static sinif), ama derleme suresi icin kaldirilir
foreach ($eski in "TanitimCek8.cs", "KelesTest.cs") { $y = Join-Path $Kopya ("Assets\Editor\" + $eski); if (Test-Path $y) { Remove-Item $y -Force; if (Test-Path ($y + ".meta")) { Remove-Item ($y + ".meta") -Force } } }
Copy-Item (Join-Path $PSScriptRoot "TanitimCek9.cs") (Join-Path $Kopya "Assets\Editor\TanitimCek9.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
Get-ChildItem $Cikti -Filter *.jpg | Remove-Item -Force
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "TanitimCek9.Run", "-tcOut", $Cikti, "-tcMod", $Mod, "-logFile", (Join-Path $Cikti "log.txt"))
if ($Ek -ne "") { $argv += $Ek.Split(" ", [StringSplitOptions]::RemoveEmptyEntries) }
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(2400000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 60 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 15 }
"kare: " + (Get-ChildItem $Cikti -Filter f_*.jpg).Count
