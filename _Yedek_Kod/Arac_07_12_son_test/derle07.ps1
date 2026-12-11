# 07.12 son test: kopyada Windows build. -Mod test = esitle_coklu (ses kapali, urun adi "Protect The Zone Test", OtoTest07 oyuna girer);
# -Mod yayin = gercek ProjectSettings AYNEN (ses acik, gercek urun adi), test dosyasi YOK.
# & 'E:\ptz_snap\_Yedek_Kod\Arac_07_12_son_test\derle07.ps1' -Gercek 'E:\ptz_snap' -Kopya 'E:\ptz_kopya4' -Mod test -Cikti 'E:\ptz_out\son_test_07_12\derleme_test'
param([string]$Gercek = "E:\ptz_snap", [string]$Kopya = "E:\ptz_kopya4", [string]$Mod = "test", [string]$Cikti = "", [int]$Dakika = 90)
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
$A = $PSScriptRoot
if ($Cikti -eq "") { $Cikti = "E:\ptz_out\son_test_07_12\derleme_$Mod" }
if (Test-Path $Cikti) { Remove-Item $Cikti -Recurse -Force }
New-Item -ItemType Directory -Force $Cikti | Out-Null
$durum = Join-Path $Cikti "durum.txt"
"BASLADI $(Get-Date -Format s) mod=$Mod" | Set-Content $durum
if ($Mod -eq "test") {
    & (Join-Path $Gercek "_Yedek_Kod\Arac_22_11_denetim\esitle_coklu.ps1") -Gercek $Gercek -Kopya $Kopya -Urun "Protect The Zone Test"
    # test oyunu da SESLI derlenir (yayinla ayni); hoparlore ses gitmez: OtoTest07 AudioListener.volume = 0 + olcer sifirlar
    $am = Join-Path $Kopya "ProjectSettings\AudioManager.asset"
    $t = [System.IO.File]::ReadAllText($am)
    [System.IO.File]::WriteAllText($am, $t.Replace("m_DisableAudio: 1", "m_DisableAudio: 0"), (New-Object System.Text.UTF8Encoding $false))
    New-Item -ItemType Directory -Force (Join-Path $Kopya "Assets\Script\_OtoTest") | Out-Null
    Copy-Item (Join-Path $A "OtoTest07.cs") (Join-Path $Kopya "Assets\Script\_OtoTest\") -Force
    Copy-Item (Join-Path $Gercek "_Yedek_Kod\Arac_10_12_pembe\PembeIzleyici07.cs") (Join-Path $Kopya "Assets\Script\_OtoTest\") -Force
} else {
    foreach ($k in @("Assets", "ProjectSettings", "Packages")) {
        robocopy (Join-Path $Gercek $k) (Join-Path $Kopya $k) /MIR /NFL /NDL /NJH /NJS /R:1 /W:1 | Out-Null
        if ($LASTEXITCODE -ge 8) { "ESITLEME HATASI $k" | Add-Content $durum; exit 1 }
    }
}
Copy-Item (Join-Path $A "DenetimBuild07.cs") (Join-Path $Kopya "Assets\Editor\") -Force
$oyun = Join-Path $Cikti "oyun"
$argv = @("-batchmode", "-projectPath", $Kopya, "-buildTarget", "Win64", "-executeMethod", "DenetimBuild07.Run", "-dbOut", $oyun, "-logFile", (Join-Path $Cikti "build_log.txt"))
if ($Mod -eq "test") { $argv += "-dbSiki" }
$bas = Get-Date
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$bitti = $p.WaitForExit($Dakika * 60000)
if (-not $bitti) { try { $p.Kill() } catch {}; "ZAMAN_ASIMI" | Add-Content $durum }
$sure = [int]((Get-Date) - $bas).TotalSeconds
# test dosyalari kopyada kalmasin (sonraki esitleme de siler)
Remove-Item (Join-Path $Kopya "Assets\Script\_OtoTest") -Recurse -Force -ErrorAction SilentlyContinue
Remove-Item (Join-Path $Kopya "Assets\Script\_OtoTest.meta") -Force -ErrorAction SilentlyContinue
"BITTI cikis=$(if ($bitti) { $p.ExitCode } else { -1 }) sure=${sure}sn" | Add-Content $durum
