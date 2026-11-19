# 17.11 silah varsayilan model analizi (KOPYADA, sessiz): esitle + eski prefablari kopyaya _Eski olarak koy + SilahFarkAnaliz
# .\calistir_analiz.ps1 -Gercek (Get-Location).Path [-Cikti E:\ptz_out\silahfark.txt]
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\silahfark.txt")
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
& (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya
$eski = Join-Path $Gercek "_Yedek_Kod\once_04_11_silah_model\Assets\Prefab\Weapons"
$hedef = Join-Path $Kopya "Assets\Prefab\Weapons\_Eski"
New-Item -ItemType Directory -Force $hedef | Out-Null
foreach ($f in Get-ChildItem $eski -Filter *.prefab) { Copy-Item $f.FullName (Join-Path $hedef $f.Name) -Force }
Copy-Item (Join-Path $PSScriptRoot "SilahFarkAnaliz.cs") (Join-Path $Kopya "Assets\Editor\SilahFarkAnaliz.cs") -Force
New-Item -ItemType Directory -Force (Split-Path $Cikti) | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "SilahFarkAnaliz.Run", "-sfOut", $Cikti, "-logFile", ($Cikti + ".log"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1200000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path $Cikti) { Get-Content $Cikti -Encoding UTF8 | Select-Object -First 400 } else { "cikti yok; log:"; Get-Content ($Cikti + ".log") -Tail 40 }
