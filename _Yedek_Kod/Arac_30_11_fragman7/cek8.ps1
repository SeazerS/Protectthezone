# 30.11 fragman 7. surum cekimleri (KOPYADA, sessiz): .\cek7.ps1 -Gercek <proje kok> -Mod sinema8|yanki8|boss8 [-Ek "-tcPay 4 -tcYaw 180"] [-Esitleme] [-Kopya E:\ptz_kopya4]
# TanitimCek8 = TanitimCek6 + yanki7 (Karantina acik sokak); varsayilan kopya E:\ptz_kopya4 (test kuyrugu 1-3'u kullanir; ayni kopyada iki Unity acilmaz)
param([string]$Gercek, [string]$Mod = "yanki7", [string]$Kopya = "E:\ptz_kopya4", [string]$Cikti = "", [string]$Ek = "", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Cikti -eq "") { $Cikti = "E:\ptz_out\fragman8\$Mod" }
# her kopyanin urun adi (editor PlayerPrefs anahtari) ayri: E:\ptz_kopya3 -> "Protect The Zone Kopya3"
$urun = "Protect The Zone Kopya" + ((Split-Path $Kopya -Leaf) -replace '^ptz_kopya', '')
if ($Esitleme) { & "E:\ptz_snap\_Yedek_Kod\Arac_22_11_denetim\esitle_coklu.ps1" -Gercek $Gercek -Kopya $Kopya -Urun $urun | Out-Null }
New-Item -ItemType Directory -Force (Join-Path $Kopya "Assets\Editor") | Out-Null
# -Esitleme aynalama yaptigi icin kopyadaki eski cekim betikleri (TanitimCek6) silinir; yenisi her seferinde konur
Copy-Item (Join-Path $PSScriptRoot "TanitimCek8.cs") (Join-Path $Kopya "Assets\Editor\TanitimCek8.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
Get-ChildItem $Cikti -Filter *.jpg | Remove-Item -Force
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "TanitimCek8.Run", "-tcOut", $Cikti, "-tcMod", $Mod, "-logFile", (Join-Path $Cikti "log.txt"))
if ($Ek -ne "") { $argv += $Ek.Split(" ", [StringSplitOptions]::RemoveEmptyEntries) }
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(2400000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 60 } else { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 15 }
"kare: " + (Get-ChildItem $Cikti -Filter f_*.jpg).Count
