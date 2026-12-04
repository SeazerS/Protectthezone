# 02.12 keles hissi testi (KOPYADA, sessiz): .\kelestest.ps1 -Gercek <proje / anlik kopya> -Kopya E:\ptz_kopya4 -Cikti E:\ptz_out\keles_02_12\sonra [-Esitleme]
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya4", [string]$Cikti = "E:\ptz_out\keles_02_12\sonra", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
$urun = "Protect The Zone Kopya" + ((Split-Path $Kopya -Leaf) -replace '^ptz_kopya', '')
if ($Esitleme) { & "E:\ptz_snap\_Yedek_Kod\Arac_22_11_denetim\esitle_coklu.ps1" -Gercek $Gercek -Kopya $Kopya -Urun $urun | Out-Null }
New-Item -ItemType Directory -Force (Join-Path $Kopya "Assets\Editor") | Out-Null
Copy-Item (Join-Path $PSScriptRoot "KelesTest.cs") (Join-Path $Kopya "Assets\Editor\KelesTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
Get-ChildItem $Cikti -Filter *.jpg | Remove-Item -Force
"esitleme bitti" | Set-Content (Join-Path $Cikti "_basladi.txt")
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "KelesTest.Run", "-tcOut", $Cikti, "-tcMod", "keles", "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(2400000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 40 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { $_.Line } }
"kare: " + (Get-ChildItem $Cikti -Filter f_*.jpg).Count
