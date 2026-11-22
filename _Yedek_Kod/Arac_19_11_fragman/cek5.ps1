# 19.11 fragman 3. surum cekimleri (KOPYADA, sessiz): .\cek5.ps1 -Gercek <proje kok> -Mod karantina6|sehir5|boss2|yanki6 [-Esitleme] [-Cikti E:\ptz_out\fragman5\<mod>]
# TanitimCek5: nisan kafa / gogus kemigine kilitli, yanki6 = yanki protokolu cekimi, boss2 = sinematiksiz dovus + bossa ates eden yanki
param([string]$Gercek, [string]$Mod = "karantina6", [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Cikti -eq "") { $Cikti = "E:\ptz_out\fragman5\$Mod" }
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
Copy-Item (Join-Path $PSScriptRoot "TanitimCek5.cs") (Join-Path $Kopya "Assets\Editor\TanitimCek5.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
Get-ChildItem $Cikti -Filter *.jpg | Remove-Item -Force
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "TanitimCek5.Run", "-tcOut", $Cikti, "-tcMod", $Mod, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(2400000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 40 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 15 }
"kare: " + (Get-ChildItem $Cikti -Filter f_*.jpg).Count
