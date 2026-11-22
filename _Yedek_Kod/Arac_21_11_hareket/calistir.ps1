# 21.11 hareket hissi + zombi yuruyus cesitleri (KOPYADA, sessiz): .\calistir.ps1 -Gercek <proje kok> [-Esitleme] [-Kurulum] [-Cikti E:\ptz_out\hareket_21_11]
#   -Kurulum: once YuruyusCesitKurulum.Batch (kopyadaki Cop/Soldier/Woman/Girl controller'larina karisim agaci) -> gercege elle kopyala
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\hareket_21_11", [switch]$Esitleme, [switch]$Kurulum)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
Copy-Item (Join-Path $PSScriptRoot "HareketHisTest.cs") (Join-Path $Kopya "Assets\Editor\HareketHisTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
if ($Kurulum) {
    $p = Start-Process -FilePath $u -ArgumentList @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "YuruyusCesitKurulum.Batch", "-logFile", (Join-Path $Cikti "log_kurulum.txt")) -PassThru -WindowStyle Hidden
    $null = $p.WaitForExit(900000); "kurulum cikis kodu: " + $p.ExitCode
    Select-String -Path (Join-Path $Cikti "log_kurulum.txt") -Pattern "yuruyus cesitleri|error CS|Exception" | ForEach-Object { $_.Line }
}
Remove-Item "$Cikti\*.jpg" -Force -ErrorAction SilentlyContinue
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "HareketHisTest.Run", "-htOut", $Cikti, "-logFile", (Join-Path $Cikti "log.txt"))
$proc = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $proc.WaitForExit(1500000)
if (-not $proc.HasExited) { $proc.Kill(); "ZAMAN ASIMI (unity kapatildi)" }
"unity cikis kodu: " + $proc.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 }
else { "sonuc.txt yok; log:"; Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS|Exception" | Select-Object -First 15 | ForEach-Object { $_.Line } }
