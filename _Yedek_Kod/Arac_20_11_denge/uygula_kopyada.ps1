# 20.11: DengeKurulum'daki dalga tablolarini KOPYADA uygular (sahneye dokunmaz), sonra gercek projeyle farkli cikan Data dosyalarini listeler.
# .\uygula_kopyada.ps1 -Gercek <proje kok> [-Al]   (-Al: farkli Sehir_* / Stage_* / Denge_Tablosu dosyalarini gercek projeye kopyalar)
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\denge_20_11", [switch]$Al)
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
& (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null
New-Item -ItemType Directory -Force $Cikti | Out-Null
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "DengeKurulum.UygulaBatch", "-dengeSadeceAsamalar", "-dengeOut", $Cikti, "-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1200000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
$farkli = @()
foreach ($f in Get-ChildItem (Join-Path $Kopya "Assets\Data") -File | Where-Object { $_.Name -match '^(Sehir_|Stage_)\d\.asset$|^Denge_Tablosu\.txt$' }) {
    $g = Join-Path $Gercek ("Assets\Data\" + $f.Name)
    if (-not (Test-Path $g) -or (Get-FileHash $f.FullName).Hash -ne (Get-FileHash $g).Hash) { $farkli += $f }
}
"farkli: " + (($farkli | ForEach-Object { $_.Name }) -join ", ")
if ($Al) { foreach ($f in $farkli) { Copy-Item $f.FullName (Join-Path $Gercek ("Assets\Data\" + $f.Name)) -Force }; "gercek projeye alindi" }
