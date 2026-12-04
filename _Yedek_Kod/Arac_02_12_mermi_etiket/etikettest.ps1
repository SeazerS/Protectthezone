# 02.12 mermi kutusu etiketi testi (KOPYADA, sessiz): .\etikettest.ps1 -Gercek E:\ptz_snap -Kopya E:\ptz_kopya4 -Cikti E:\ptz_out\etiket_02_12\once_sehir [-Sahne Assets/Scenes/KarantinaSokagi.unity] [-Esitleme]
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya4", [string]$Cikti = "E:\ptz_out\etiket_02_12\x", [string]$Sahne = "Assets/Scenes/SampleScene.unity", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
$urun = "Protect The Zone Kopya" + ((Split-Path $Kopya -Leaf) -replace '^ptz_kopya', '')
if ($Esitleme) { & "E:\ptz_snap\_Yedek_Kod\Arac_22_11_denetim\esitle_coklu.ps1" -Gercek $Gercek -Kopya $Kopya -Urun $urun | Out-Null }
New-Item -ItemType Directory -Force (Join-Path $Kopya "Assets\Editor") | Out-Null
Copy-Item (Join-Path $PSScriptRoot "EtiketTest.cs") (Join-Path $Kopya "Assets\Editor\EtiketTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
Get-ChildItem $Cikti -Filter *.jpg | Remove-Item -Force
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "EtiketTest.Run", "-etOut", $Cikti, "-etSahne", $Sahne, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1800000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 30 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { $_.Line } }
"kare: " + (Get-ChildItem $Cikti -Filter f_*.jpg).Count
