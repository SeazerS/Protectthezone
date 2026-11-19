# 17.11 denge uygulama + dogrulama (KOPYADA, sessiz): .\calistir_denge.ps1 -Gercek (Get-Location).Path [-Kok E:\ptz_out\denge17]
# 1) esitle  2) dalga dokumu (eski)  3) DengeKurulum.UygulaBatch -dengeSadeceAsamalar (sadece Stage_* / Sehir_* + Denge_Tablosu.txt)  4) dalga dokumu (yeni)
# Sonra degisen dosyalar gercek projeye elle alinir (Unity KAPALIYKEN): Assets\Data\Sehir_*.asset, Stage_*.asset (degismediyse ayni), Denge_Tablosu.txt
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Kok = "E:\ptz_out\denge17")
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
& (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya
Copy-Item (Join-Path $PSScriptRoot "DalgaDokumu.cs") (Join-Path $Kopya "Assets\Editor\DalgaDokumu.cs") -Force
function Calistir($yontem, $ek, $cikti) {
    New-Item -ItemType Directory -Force $cikti | Out-Null
    $argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", $yontem) + $ek + @("-logFile", (Join-Path $cikti "log.txt"))
    $p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
    $null = $p.WaitForExit(1200000)
    if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI: $yontem" }
    "$yontem cikis kodu: $($p.ExitCode)"
}
Calistir "DalgaDokumu.Run" @("-ddOut", "$Kok\once") "$Kok\once"
Calistir "DengeKurulum.UygulaBatch" @("-dengeOut", "$Kok\uygula", "-dengeSadeceAsamalar") "$Kok\uygula"
Calistir "DalgaDokumu.Run" @("-ddOut", "$Kok\sonra") "$Kok\sonra"
foreach ($d in "once", "sonra") { "=== $d (Sehir)"; Get-Content "$Kok\$d\Sehir.txt" -Encoding UTF8 }
if (Test-Path "$Kok\uygula\hata.txt") { "--- HATA"; Get-Content "$Kok\uygula\hata.txt" | Select-Object -First 20 }
"--- degisen dosyalar (kopya, esitlemeden sonra)"
Get-ChildItem "$Kopya\Assets\Data" -Include "Sehir_*.asset","Stage_*.asset","Denge_Tablosu.txt" -Recurse | Where-Object { $_.LastWriteTime -gt (Get-Date).AddMinutes(-30) } | ForEach-Object { "{0}  {1}" -f $_.Name, $_.LastWriteTime }
