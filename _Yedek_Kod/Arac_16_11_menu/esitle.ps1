# Gercek projeyi kopyaya (E:\ptz_kopya) esitler: Assets / ProjectSettings / Packages aynalanir, kopyada ses kapatilir (testler sessiz)
# ve urun adi "Protect The Zone Kopya" yapilir: kopyanin editor PlayerPrefs'i gercek projeninkinden AYRI kayit anahtarina gider
# (eskiden ortakti; test kullanicinin rekorlarini eziyordu). Gercek projeden sadece okur, Unity acikken de calisir.
# Cagir: .\esitle.ps1 -Gercek (Get-Location).Path
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya")
$ErrorActionPreference = "Stop"
foreach ($k in @("Assets", "ProjectSettings", "Packages")) {
    robocopy (Join-Path $Gercek $k) (Join-Path $Kopya $k) /MIR /NFL /NDL /NJH /NJS /R:1 /W:1 | Out-Null
    "$k robocopy $LASTEXITCODE"
}
$utf8 = New-Object System.Text.UTF8Encoding $false
$am = Join-Path $Kopya "ProjectSettings\AudioManager.asset"
$t = [System.IO.File]::ReadAllText($am)
[System.IO.File]::WriteAllText($am, $t.Replace("m_DisableAudio: 0", "m_DisableAudio: 1"), $utf8)
"kopyada ses kapali: " + (Select-String -Path $am -Pattern "m_DisableAudio").Line.Trim()
$ps = Join-Path $Kopya "ProjectSettings\ProjectSettings.asset"
$t = [System.IO.File]::ReadAllText($ps)
if ($t -notmatch "productName: Protect The Zone Kopya") { $t = $t -replace "productName: Protect The Zone\r?\n", "productName: Protect The Zone Kopya`n" }
[System.IO.File]::WriteAllText($ps, $t, $utf8)
"kopyada urun adi: " + (Select-String -Path $ps -Pattern "productName:").Line.Trim()
