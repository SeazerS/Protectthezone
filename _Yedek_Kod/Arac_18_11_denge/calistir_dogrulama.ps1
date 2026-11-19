# 18.11 dogrulama zinciri (KOPYADA, sessiz): Sehir dalga testi, balta testi, boss videosu dondurma (Karantina + Sehir), tam akis.
# .\calistir_dogrulama.ps1 -Gercek <proje kok>
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya")
$ErrorActionPreference = "Continue"
$y = Join-Path $Gercek "_Yedek_Kod"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
& (Join-Path $y "Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null
"=== SEHIR DALGA (ORTA)"
& (Join-Path $y "Arac_17_11_denge\calistir_sehirdalga.ps1") -Gercek $Gercek -Cikti "E:\ptz_out\sehirdalga_18_11" | Select-String "BOSS|dalga 6|dalga 5|turler|BITTI|HATA|ISTISNA" | ForEach-Object { $_.Line }
"=== BALTA"
Copy-Item (Join-Path $y "Arac_10_11_balta2\BaltaTest.cs") (Join-Path $Kopya "Assets\Editor\BaltaTest.cs") -Force
$o = "E:\ptz_out\balta_18_11"; New-Item -ItemType Directory -Force $o | Out-Null; Remove-Item "$o\*" -Force -ErrorAction SilentlyContinue
$p = Start-Process -FilePath $u -ArgumentList @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "BaltaTest.Run", "-btOut", $o, "-logFile", "$o\log.txt") -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1500000); "unity cikis kodu: " + $p.ExitCode
if (Test-Path "$o\sonuc.txt") { Get-Content "$o\sonuc.txt" -Encoding UTF8 | Select-String "TAMAM|HATA|BITTI|ISTISNA|ustten:|hasar=" | ForEach-Object { $_.Line } }
"=== BOSS DONMA KARANTINA"
& (Join-Path $y "Arac_18_11_boss_donma\calistir_donma.ps1") -Gercek $Gercek -Sahne "Assets/Scenes/KarantinaSokagi.unity"
"=== BOSS DONMA SEHIR"
& (Join-Path $y "Arac_18_11_boss_donma\calistir_donma.ps1") -Gercek $Gercek
"=== AKIS"
& (Join-Path $y "Arac_17_11_oyun_ici\calistir_akis.ps1") -Gercek $Gercek -Cikti "E:\ptz_out\akis_18_11"
if (Test-Path "E:\ptz_out\akis_18_11\test_akis.txt") { Get-Content "E:\ptz_out\akis_18_11\test_akis.txt" -Encoding UTF8 | Select-String "BITTI|HATA|hata=|Exception|Error" | Select-Object -First 30 | ForEach-Object { $_.Line } }
