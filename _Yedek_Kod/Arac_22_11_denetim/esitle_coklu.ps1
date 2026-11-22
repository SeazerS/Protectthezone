# 22.11 denetim: gercek projeyi verilen kopyaya esitler (Assets / ProjectSettings / Packages aynalanir), kopyada ses kapanir ve urun adi
# verilen ada cekilir (her kopyanin editor PlayerPrefs'i AYRI anahtara gider: paralel testler birbirinin kaydini ezmesin).
# .\esitle_coklu.ps1 -Gercek <proje kok> -Kopya E:\ptz_kopya2 -Urun "Protect The Zone Kopya2"
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Urun = "Protect The Zone Kopya")
$ErrorActionPreference = "Stop"
foreach ($k in @("Assets", "ProjectSettings", "Packages")) {
    robocopy (Join-Path $Gercek $k) (Join-Path $Kopya $k) /MIR /NFL /NDL /NJH /NJS /R:1 /W:1 | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy $k hata $LASTEXITCODE" }
}
$utf8 = New-Object System.Text.UTF8Encoding $false
$am = Join-Path $Kopya "ProjectSettings\AudioManager.asset"
$t = [System.IO.File]::ReadAllText($am)
if ($t.Contains("m_DisableAudio: 0")) { [System.IO.File]::WriteAllText($am, $t.Replace("m_DisableAudio: 0", "m_DisableAudio: 1"), $utf8) }
$ps = Join-Path $Kopya "ProjectSettings\ProjectSettings.asset"
$t = [System.IO.File]::ReadAllText($ps)
$yeni = [regex]::Replace($t, "productName: [^\r\n]*", "productName: $Urun")
if ($yeni -ne $t) { [System.IO.File]::WriteAllText($ps, $yeni, $utf8) }
