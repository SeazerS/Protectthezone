# 08.12 fragman 14 cekimleri (KOPYADA, sessiz, oyun Ingilizce -dil en). cek13.ps1 + kaynak secimi (-Kaynak) + betik secimi (-Betik).
# Start-Process ile -Command kullan (-File dizi gecmez):
#   & 'E:\ptz_snap_F14\_Yedek_Kod\Arac_08_12_fragman14\cek14.ps1' -Kopya 'E:\ptz_kopya2' -Isler 'sinema8b=tc:sinema8','yanki8=tc:yanki8' -Esitleme
#   ad=tc:<mod> [arg..] TanitimCek14 | ad=sm son mermi (SonMermiTest, Ak47 kafa) | ad=mk WinterAp marka (MarkaTest)
# Cikti E:\ptz_out\fragman14\<ad>; ozet E:\ptz_out\fragman14\_ozet.txt ("BITTI <kopya>" zincir sonu)
# !! betikte $y adli degisken kullanma: PowerShell buyuk / kucuk harf ayirmaz, $Y'yi ezer
param([string]$Kopya = "E:\ptz_kopya2", [string[]]$Isler = @(), [switch]$Esitleme, [string]$Kaynak = "E:\ptz_snap_F14",
      [string]$Kok = "E:\ptz_out\fragman14", [string]$Betik = "")
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
$Y = Split-Path $PSScriptRoot
if ($Betik -eq "") { $Betik = Join-Path $PSScriptRoot "TanitimCek14.cs" }
$urun = "Protect The Zone Kopya" + ((Split-Path $Kopya -Leaf) -replace '^ptz_kopya', '')
New-Item -ItemType Directory -Force $Kok | Out-Null
$ozet = Join-Path $Kok "_ozet.txt"
if ($Esitleme) {
    & (Join-Path $Y "Arac_22_11_denetim\esitle_coklu.ps1") -Gercek $Kaynak -Kopya $Kopya -Urun $urun | Out-Null
    Add-Content $ozet ("esitleme {0} <- {1} {2}" -f $Kopya, $Kaynak, (Get-Date -Format "HH:mm:ss"))
}
$ed = Join-Path $Kopya "Assets\Editor"
foreach ($is in $Isler) {
    $ad, $tanim = $is.Split("=", 2)
    $parca = $tanim.Split(" ", [StringSplitOptions]::RemoveEmptyEntries)
    $cikti = Join-Path $Kok $ad
    if (Test-Path $cikti) { Remove-Item $cikti -Recurse -Force }
    New-Item -ItemType Directory -Force $cikti | Out-Null
    # onceki cekim / test betikleri (ayri static siniflar) derleme suresi icin kaldirilir
    foreach ($eski in "TanitimCek8.cs", "TanitimCek9.cs", "TanitimCek13.cs", "TanitimCek14.cs", "KelesTest.cs", "SonMermiTest.cs", "MarkaTest.cs") {
        $sil = Join-Path $ed $eski; if (Test-Path $sil) { Remove-Item $sil -Force; if (Test-Path ($sil + ".meta")) { Remove-Item ($sil + ".meta") -Force } } }
    if ($parca[0].StartsWith("tc:")) {
        Copy-Item $Betik (Join-Path $ed "TanitimCek14.cs") -Force
        $argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "TanitimCek14.Run", "-tcOut", $cikti, "-tcMod", $parca[0].Substring(3)) + $parca[1..($parca.Length)]
    } elseif ($parca[0] -eq "sm") {
        Copy-Item (Join-Path $Y "Arac_18_11_sonmermi\SonMermiTest.cs") (Join-Path $ed "SonMermiTest.cs") -Force
        $argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "SonMermiTest.Run", "-smOut", $cikti, "-smMod", "video", "-smSilah", "Ak47", "-smHedef", "kafa",
                  "-smSahne", "KarantinaSokagi", "-smZombi", "copzombie_l_actisdato", "-smNamluOlcu", "0", "-smYuz", "on", "-sonMermiGoster")
    } elseif ($parca[0] -eq "mk") {
        Copy-Item (Join-Path $Y "Arac_18_11_marka\MarkaTest.cs") (Join-Path $ed "MarkaTest.cs") -Force
        $argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "MarkaTest.Run", "-atOut", $cikti, "-atMod", "video", "-markaGoster", "-acilisGoster")
    } else { Add-Content $ozet "$ad bilinmeyen is: $tanim"; continue }
    $argv = @($argv | Where-Object { $_ -ne $null -and $_ -ne "" }) + @("-dil", "en", "-logFile", (Join-Path $cikti "log.txt"))
    $bas = Get-Date
    $p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
    $null = $p.WaitForExit(2700000)
    $not = ""
    if (-not $p.HasExited) { $p.Kill(); $not = "ZAMAN_ASIMI" }
    $hata = (Select-String -Path (Join-Path $cikti "log.txt") -Pattern "error CS" -ErrorAction SilentlyContinue | Measure-Object).Count
    $kare = (Get-ChildItem $cikti -Filter *.jpg | Measure-Object).Count
    Add-Content $ozet ("{0} | {1} | cikis {2} | {3} sn | kare {4} | derleme hatasi {5} | {6} | {7}" -f $ad, $Kopya, $p.ExitCode, [int]((Get-Date) - $bas).TotalSeconds, $kare, $hata, $not, (Get-Date -Format "HH:mm"))
}
Add-Content $ozet "BITTI $Kopya"
