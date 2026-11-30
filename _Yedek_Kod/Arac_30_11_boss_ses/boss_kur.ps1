# 30.11 boss sozu kurulumu: secilen islenmis sozu (boss_soz.wav + boss_soz_zarf.txt) oyuna koyar (eskisi eski\ altina), ekrandaki sozu prefaba yazar,
# E:\ptz_snap'i esitler ve boss8 cekimini (kopyada, sessiz) baslatir.
# .\boss_kur.ps1 -Kaynak E:\ptz_tts\son8\boss_soz.wav -Metin "IŞIKLARI BEN SÖNDÜRDÜM... SIRA SENDE." [-Cekim]
param([string]$Kaynak, [string]$Metin, [switch]$Cekim)
$ErrorActionPreference = "Stop"
$R = "c:\Users\saban\YenıOyun\Protectthezone\Protectthezone"
$A = $PSScriptRoot
$H = Join-Path $R "Assets\Resources\BossGirisi"
New-Item -ItemType Directory -Force (Join-Path $A "eski") | Out-Null
foreach ($f in "boss_soz.wav", "boss_soz_zarf.txt") {
    if (-not (Test-Path (Join-Path $A "eski\$f"))) { Copy-Item (Join-Path $H $f) (Join-Path $A "eski\$f") }
}
Copy-Item $Kaynak (Join-Path $H "boss_soz.wav") -Force
Copy-Item ([IO.Path]::ChangeExtension($Kaynak, $null).TrimEnd('.') + "_zarf.txt") (Join-Path $H "boss_soz_zarf.txt") -Force
python (Join-Path $A "boss_soz_yaz.py") $Metin
"kuruldu: " + (Get-Item (Join-Path $H "boss_soz.wav")).Length + " bayt"
foreach ($k in "Assets", "ProjectSettings", "Packages", "_Yedek_Kod") { robocopy (Join-Path $R $k) "E:\ptz_snap\$k" /MIR /NFL /NDL /NJH /NJS /R:1 /W:1 | Out-Null }
"snap esitlendi"
if ($Cekim) {
    $c = Join-Path $R "_Yedek_Kod\Arac_30_11_fragman7\cek8.ps1"
    $p = Start-Process -FilePath powershell.exe -ArgumentList "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -Command `"& '$c' -Gercek E:\ptz_snap -Mod boss8 -Kopya E:\ptz_kopya4 -Esitleme *> 'E:\ptz_out\fragman8\cek_boss8.log'`"" -WindowStyle Hidden -PassThru
    "boss8 cekimi pid " + $p.Id
}
