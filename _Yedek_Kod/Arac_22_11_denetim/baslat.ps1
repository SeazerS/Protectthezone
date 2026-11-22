# 22.11 denetim: uc kopyada kuyruk iscilerini GIZLI pencereli bagimsiz surec olarak baslatir (Start-Process -WindowStyle Hidden: cagiran
# kabuk kapansa da surer). WMI Win32_Process.Create KULLANMA: gorunur konsol penceresi aciyor (kullanici kapatinca isci oluyor).
# .\baslat.ps1 -Gercek <proje kok> [-Liste liste.txt] [-Kok E:\ptz_out\denetim_22_11] [-Temizle]
param([string]$Gercek, [string]$Liste = "", [string]$Kok = "E:\ptz_out\denetim_22_11", [switch]$Temizle, [string]$Iscler = "1,2,3")
$A = $PSScriptRoot
if ($Liste -eq "") { $Liste = Join-Path $A "liste.txt" }
if ($Temizle -and (Test-Path $Kok)) { Remove-Item $Kok -Recurse -Force }
New-Item -ItemType Directory -Force $Kok | Out-Null
$ozet = Join-Path $Kok "ozet.tsv"
if (-not (Test-Path $ozet)) { "ad`tisci`tcikis`tsure_sn`ttamam`thata`tbulgu`tistisna_sonuc`tderleme`tistisna_log`tnot`tbitti" | Set-Content $ozet -Encoding UTF8 }
foreach ($i in $Iscler.Split(",")) {
    $kopya = if ($i -eq "1") { "E:\ptz_kopya" } else { "E:\ptz_kopya$i" }
    $urun = if ($i -eq "1") { "Protect The Zone Kopya" } else { "Protect The Zone Kopya$i" }
    $arg = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$A\kuyruk.ps1`" -Gercek `"$Gercek`" -Kopya `"$kopya`" -Urun `"$urun`" -Liste `"$Liste`" -Kok `"$Kok`" -Isci $i"
    $p = Start-Process -FilePath "powershell.exe" -ArgumentList $arg -WorkingDirectory $A -WindowStyle Hidden -PassThru
    "isci $i pid $($p.Id)"
    Add-Content (Join-Path $Kok "_isci_pid.txt") "$($p.Id)"
    Start-Sleep -Seconds 15
}
