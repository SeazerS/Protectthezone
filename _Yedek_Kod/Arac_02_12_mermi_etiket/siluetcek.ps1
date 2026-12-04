# 02.12 silah siluetleri (KOPYADA): .\siluetcek.ps1 -Gercek E:\ptz_snap -Kopya E:\ptz_kopya2 -Cikti E:\ptz_out\etiket_02_12\siluet [-Esitleme]
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya2", [string]$Cikti = "E:\ptz_out\etiket_02_12\siluet", [int]$En = 2048, [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
$urun = "Protect The Zone Kopya" + ((Split-Path $Kopya -Leaf) -replace '^ptz_kopya', '')
if ($Esitleme) { & "E:\ptz_snap\_Yedek_Kod\Arac_22_11_denetim\esitle_coklu.ps1" -Gercek $Gercek -Kopya $Kopya -Urun $urun | Out-Null }
New-Item -ItemType Directory -Force (Join-Path $Kopya "Assets\Editor"), (Join-Path $Kopya "Assets\_SiluetGecici") | Out-Null
Copy-Item (Join-Path $PSScriptRoot "SiluetCek.cs") (Join-Path $Kopya "Assets\Editor\SiluetCek.cs") -Force
Copy-Item (Join-Path $PSScriptRoot "SiluetNormal.shader") (Join-Path $Kopya "Assets\_SiluetGecici\SiluetNormal.shader") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "SiluetCek.Run", "-scOut", $Cikti, "-scEn", $En, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1200000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "bilgi.txt")) { Get-Content (Join-Path $Cikti "bilgi.txt") -Encoding UTF8 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { $_.Line } }
Get-ChildItem $Cikti -Filter *.png | Select-Object Name, Length | Format-Table -AutoSize | Out-String -Width 200
