# 26.11 fragman 4. surum yeni cekimleri (KOPYADA, sessiz): .\cek6.ps1 -Gercek <proje kok> -Mod yeni_k|gece|sersem|arayuz [-Esitleme] [-Kopya E:\ptz_kopya4]
# TanitimCek6 = TanitimCek5 + yeni modlar; varsayilan kopya E:\ptz_kopya4 (test kuyrugu 1-3'u kullanir; ayni kopyada iki Unity acilmaz)
param([string]$Gercek, [string]$Mod = "yeni_k", [string]$Kopya = "E:\ptz_kopya4", [string]$Cikti = "", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Cikti -eq "") { $Cikti = "E:\ptz_out\fragman6\$Mod" }
if ($Esitleme) { & "E:\ptz_snap\_Yedek_Kod\Arac_22_11_denetim\esitle_coklu.ps1" -Gercek $Gercek -Kopya $Kopya -Urun "Protect The Zone Kopya4" | Out-Null }
New-Item -ItemType Directory -Force (Join-Path $Kopya "Assets\Editor") | Out-Null
Copy-Item (Join-Path $PSScriptRoot "TanitimCek6.cs") (Join-Path $Kopya "Assets\Editor\TanitimCek6.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
Get-ChildItem $Cikti -Filter *.jpg | Remove-Item -Force
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "TanitimCek6.Run", "-tcOut", $Cikti, "-tcMod", $Mod, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(2400000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 40 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 15 }
"kare: " + (Get-ChildItem $Cikti -Filter f_*.jpg).Count
