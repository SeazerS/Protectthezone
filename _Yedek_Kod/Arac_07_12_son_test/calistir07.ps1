# 07.12 son test: derlenmis TEST oyununu (OtoTest07 kancali) basliksiz kosar. Ses hoparlore gitmez (kanca AudioListener.volume = 0).
# Kosular: ilk_tr (bos kayit, sistem dili, acilis + marka) -> ikinci_tr (ayni kayit: kalici mi) -> ilk_en (bos kayit, -dil en)
#          -> ilk_en_1610 (bos kayit, -dil en, kareler 1280x800: G2 gorev karti / yildiz paneli, G1 destek cipi / iki satirli ipucu)
#          -> kalite1 (bos kayit, -kaliteZorla 1 = Low, -dil en, tam akis) -> perf_varsayilan (-perfTest, 6 kalite duzeyi).
#          perf_igpu (UHD 770'e zorlama) istenirse -Kosular ile eklenir; bu makinede Unity Intel'i secmiyor (07.12, Fable F3: dustu).
# Ozet: kanca sonucu + player.log'daki "not found" (eksik varyant) ve "Exception" sayilari (kapanis satirlari kancadan sonra gelir).
# Sonunda test kayit anahtari + GPU tercihi silinir.
# & 'E:\ptz_snap\_Yedek_Kod\Arac_07_12_son_test\calistir07.ps1' -Oyun 'E:\ptz_out\son_test_07_12\derleme_test\oyun' -Cikti 'E:\ptz_out\son_test_07_12\kosu'
param([string]$Oyun, [string]$Cikti, [string]$Kosular = "ilk_tr,ikinci_tr,ilk_en,ilk_en_1610,ilk_tr_54,ilk_en_219,kalite1,zafer_en,parca,parca_low,perf_varsayilan", [int]$Dakika = 12)
$exe = Get-ChildItem $Oyun -Filter *.exe | Where-Object { $_.Name -notlike "UnityCrashHandler*" } | Select-Object -First 1
if ($null -eq $exe) { "EXE YOK $Oyun"; exit 1 }
$kayit = "HKCU:\Software\WinterAp\Protect The Zone Test"
$gpuAnahtar = "HKCU:\Software\Microsoft\DirectX\UserGpuPreferences"
New-Item -ItemType Directory -Force $Cikti | Out-Null
$ozet = Join-Path $Cikti "ozet.txt"
"exe $($exe.FullName)" | Set-Content $ozet
function Kayit-Sil { if (Test-Path $kayit) { Remove-Item $kayit -Recurse -Force } }
function Gpu-Sil { if (Test-Path $gpuAnahtar) { Remove-ItemProperty -Path $gpuAnahtar -Name $exe.FullName -ErrorAction SilentlyContinue } }
foreach ($ad in $Kosular.Split(",")) {
    $d = Join-Path $Cikti $ad
    if (Test-Path $d) { Remove-Item $d -Recurse -Force }
    New-Item -ItemType Directory -Force $d | Out-Null
    $ek = @()
    switch ($ad) {
        "ilk_tr" { Kayit-Sil; $ek = @("-acilisGoster", "-markaGoster") }
        "ikinci_tr" { }
        "ilk_en" { Kayit-Sil; $ek = @("-dil", "en", "-acilisGoster", "-markaGoster") }
        # Fable G1 / G2: 16:10'da (EN gorev basligi yildiz paneline biniyordu) dalga basi karti + destek cipi / iki satirli ipucu kareleri
        "ilk_en_1610" { Kayit-Sil; $ek = @("-dil", "en", "-kareBoyut", "1280x800", "-screen-width", "1280", "-screen-height", "800") }
        # 07.12 gece (Fable, tuval Expand): 5:4 ve 21:9 player kareleri
        "ilk_tr_54" { Kayit-Sil; $ek = @("-kareBoyut", "1280x1024", "-screen-width", "1280", "-screen-height", "1024") }
        "ilk_en_219" { Kayit-Sil; $ek = @("-dil", "en", "-kareBoyut", "2560x1080", "-screen-width", "2560", "-screen-height", "1080") }
        "kalite1" { Kayit-Sil; $ek = @("-dil", "en", "-kaliteZorla", "1") }
        "kalite0" { Kayit-Sil; $ek = @("-dil", "en", "-kaliteZorla", "0") }
        "perf_igpu" {
            if (-not (Test-Path $gpuAnahtar)) { New-Item -Path $gpuAnahtar -Force | Out-Null }
            New-ItemProperty -Path $gpuAnahtar -Name $exe.FullName -Value "GpuPreference=1;" -PropertyType String -Force | Out-Null
            $ek = @("-perfTest", "-dil", "en")
        }
        "perf_varsayilan" { Gpu-Sil; $ek = @("-perfTest", "-dil", "en") }
        # 08.12 Fable: EN'de dalga sonu (F4) + zafer sahnesi / paneli player'da
        "zafer_en" { Kayit-Sil; $ek = @("-dil", "en", "-zaferTest") }
        # 10.12: oyuncu surumunde zombi parcalari (her tur oldurulup parcalanir; pembe izleyici + parca malzeme denetimi), normal ve Low kalite
        "parca" { Kayit-Sil; $ek = @("-parcaTest") }
        "parca_low" { Kayit-Sil; $ek = @("-parcaTest", "-kaliteZorla", "1") }
        # 08.12 Fable D4: kare basi / kare sonu ses duzeyi sizintisi (hoparlore ses gitmez: olcer sifirlar, mikser -80 dB)
        "ses_sizinti" { Kayit-Sil; $ek = @("-sesSizinti") }
    }
    $log = Join-Path $d "player.log"
    $argv = @("-batchmode", "-otoTest", $d, "-logFile", $log) + $ek
    $bas = Get-Date
    $p = Start-Process -FilePath $exe.FullName -ArgumentList $argv -PassThru -WindowStyle Hidden
    $bitti = $p.WaitForExit($Dakika * 60000)
    if (-not $bitti) { try { $p.Kill() } catch {} }
    $sure = [int]((Get-Date) - $bas).TotalSeconds
    $son = ""
    $ot = Join-Path $d "oto_test.txt"
    if (Test-Path $ot) { $son = (Get-Content $ot -Encoding UTF8 | Select-String -Pattern "BITTI" | Select-Object -Last 1).Line }
    $nf = 0; $ex = 0
    if (Test-Path $log) {
        $nf = @(Select-String -Path $log -Pattern "not found" -SimpleMatch).Count
        $ex = @(Select-String -Path $log -Pattern "Exception" -SimpleMatch).Count
    }
    $kod = if ($bitti) { $p.ExitCode } else { "ZAMAN_ASIMI" }
    # 10.12: oyuncu surumunde pembe (macenta) izleyici ozeti (perfTest'te yok)
    $pz = ""; $pf = Join-Path $d "pembe_izle.txt"
    if (Test-Path $pf) { $pz = " | " + (Get-Content $pf -Encoding UTF8 -TotalCount 1) }
    "$ad cikis=$kod sure=${sure}sn kendiliginden kapandi=$bitti | player.log not_found=$nf exception=$ex | $son$pz" | Add-Content $ozet
    if ($ad -eq "perf_igpu") { Gpu-Sil }
}
Gpu-Sil
Kayit-Sil
"BITTI" | Add-Content $ozet
