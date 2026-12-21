# 18.12 yayin derlemesi (kopyada): kaynak -> kopya birebir esitlenir (gercek ProjectSettings: ses acik, gercek urun adi), Unity gizli
# batchmode'da YayinDerleme.Komut calisir; cikti -Kok altinda ProtectTheZone_v<surum>_<tarih>\ (oyun, zip, SHA1SUMS, rapor).
# & yayin_derle.ps1 -Kaynak <proje kok> -Kopya E:\ptz_kopya4 -Kok <cikti kok> [-Dakika 60]
param([string]$Kaynak, [string]$Kopya = "E:\ptz_kopya4", [string]$Kok, [int]$Dakika = 60)
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
New-Item -ItemType Directory -Force $Kok | Out-Null
$durum = Join-Path $Kok "durum.txt"
"BASLADI $(Get-Date -Format s) kaynak=$Kaynak" | Set-Content $durum
foreach ($k in @("Assets", "ProjectSettings", "Packages")) {
    robocopy (Join-Path $Kaynak $k) (Join-Path $Kopya $k) /MIR /NFL /NDL /NJH /NJS /R:1 /W:1 | Out-Null
    if ($LASTEXITCODE -ge 8) { "ESITLEME HATASI $k" | Add-Content $durum; exit 1 }
}
$argv = @("-batchmode", "-projectPath", $Kopya, "-buildTarget", "Win64", "-executeMethod", "YayinDerleme.Komut", "-ydKok", $Kok, "-logFile", (Join-Path $Kok "unity_log.txt"))
$bas = Get-Date
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$bitti = $p.WaitForExit($Dakika * 60000)
if (-not $bitti) { try { $p.Kill() } catch {}; "ZAMAN_ASIMI" | Add-Content $durum }
"BITTI cikis=$(if ($bitti) { $p.ExitCode } else { -1 }) sure=$([int]((Get-Date) - $bas).TotalSeconds)sn" | Add-Content $durum
