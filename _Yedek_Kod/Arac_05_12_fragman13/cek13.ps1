# 05.12 fragman 13 cekimleri (KOPYADA, sessiz, oyun Ingilizce -dil en). Bir kopyada is listesini sirayla calistirir.
# .\cek13.ps1 -Kopya E:\ptz_kopya2 -Isler "sinema8b=tc:sinema8","yanki8=tc:yanki8" [-Esitleme]
#   ad=tc:<mod> [ek arguman...]   TanitimCek13 (TanitimCek9 + Ingilizce duyurular)
#   ad=sm                         son mermi videosu (Arac_18_11_sonmermi\SonMermiTest.cs, Ak47 kafa)
#   ad=mk                         WinterAp marka videosu (Arac_18_11_marka\MarkaTest.cs)
# Cikti E:\ptz_out\fragman13\<ad>; ozet E:\ptz_out\fragman13\_ozet.txt
param([string]$Kopya = "E:\ptz_kopya2", [string[]]$Isler = @(), [switch]$Esitleme, [string]$Kok = "E:\ptz_out\fragman13")
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
$Y = Split-Path $PSScriptRoot
$urun = "Protect The Zone Kopya" + ((Split-Path $Kopya -Leaf) -replace '^ptz_kopya', '')
New-Item -ItemType Directory -Force $Kok | Out-Null
$ozet = Join-Path $Kok "_ozet.txt"
if ($Esitleme) { & "E:\ptz_snap\_Yedek_Kod\Arac_22_11_denetim\esitle_coklu.ps1" -Gercek "E:\ptz_snap" -Kopya $Kopya -Urun $urun | Out-Null }
$ed = Join-Path $Kopya "Assets\Editor"
foreach ($is in $Isler) {
    $ad, $tanim = $is.Split("=", 2)
    $parca = $tanim.Split(" ", [StringSplitOptions]::RemoveEmptyEntries)
    $cikti = Join-Path $Kok $ad
    if (Test-Path $cikti) { Remove-Item $cikti -Recurse -Force }
    New-Item -ItemType Directory -Force $cikti | Out-Null
    # onceki cekim / test betikleri (ayri static siniflar) derleme suresi icin kaldirilir
    # !! degisken adi $y OLMAZ: PowerShell buyuk / kucuk harf ayirmaz, $Y'yi (yedek kod yolu) ezer (05.12 sm / mk "class could not be found")
    foreach ($eski in "TanitimCek8.cs", "TanitimCek9.cs", "TanitimCek13.cs", "KelesTest.cs", "SonMermiTest.cs", "MarkaTest.cs") {
        $sil = Join-Path $ed $eski; if (Test-Path $sil) { Remove-Item $sil -Force; if (Test-Path ($sil + ".meta")) { Remove-Item ($sil + ".meta") -Force } } }
    if ($parca[0].StartsWith("tc:")) {
        Copy-Item (Join-Path $PSScriptRoot "TanitimCek13.cs") (Join-Path $ed "TanitimCek13.cs") -Force
        $argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "TanitimCek13.Run", "-tcOut", $cikti, "-tcMod", $parca[0].Substring(3)) + $parca[1..($parca.Length)]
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
    Add-Content $ozet ("{0} | {1} | cikis {2} | {3} sn | kare {4} | derleme hatasi {5} | {6}" -f $ad, $Kopya, $p.ExitCode, [int]((Get-Date) - $bas).TotalSeconds, $kare, $hata, $not)
}
Add-Content $ozet "BITTI $Kopya"
