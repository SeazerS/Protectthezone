# 22.11 denetim: test kuyrugu isci. Bir kopyada liste dosyasindaki testleri sirayla calistirir; birden cok isci ayni listeyi paylasir
# (her test "talep" dosyasiyla bir isciye duser, liste her turda yeniden okunur: sonradan eklenen satirlar da kosar).
# Satir: ad|test dosyalari (_Yedek_Kod'a gore, virgulle; - = yok)|Sinif.Metot|cikti argumani (- = yok)|ek argumanlar (bosluklu)|dakika
# .\kuyruk.ps1 -Gercek <proje kok> -Kopya E:\ptz_kopya2 -Urun "Protect The Zone Kopya2" -Liste liste.txt -Kok E:\ptz_out\denetim_22_11 -Isci 2
param([string]$Gercek, [string]$Kopya, [string]$Urun, [string]$Liste, [string]$Kok, [string]$Isci = "1")
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
$Y = Join-Path $Gercek "_Yedek_Kod"
$talep = Join-Path $Kok "_talep"
New-Item -ItemType Directory -Force $talep | Out-Null
$ozet = Join-Path $Kok "ozet.tsv"
$kilit = Join-Path $Kok "_ozet.kilit"

function Ozete-Yaz([string]$satir) {
    for ($i = 0; $i -lt 50; $i++) {
        try {
            $fs = [System.IO.File]::Open($kilit, [System.IO.FileMode]::OpenOrCreate, [System.IO.FileAccess]::ReadWrite, [System.IO.FileShare]::None)
            try { [System.IO.File]::AppendAllText($ozet, $satir + "`r`n", (New-Object System.Text.UTF8Encoding $false)) } finally { $fs.Close() }
            return
        } catch { Start-Sleep -Milliseconds 200 }
    }
}

function Talep-Et([string]$ad) {
    try { $fs = [System.IO.File]::Open((Join-Path $talep $ad), [System.IO.FileMode]::CreateNew); $fs.Close(); return $true } catch { return $false }
}

function Unity-Temizle {
    # bu kopyada kalmis Unity surecleri (zaman asiminda oldurulen testin cocuklari)
    Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" -ErrorAction SilentlyContinue | Where-Object { $_.CommandLine -like "*$Kopya *" -or $_.CommandLine -like "*$Kopya`"*" } | ForEach-Object { try { Stop-Process -Id $_.ProcessId -Force -ErrorAction Stop } catch {} }
}

while ($true) {
    $satirlar = Get-Content $Liste -Encoding UTF8 | Where-Object { $_.Trim() -ne "" -and -not $_.StartsWith("#") }
    $is = $null
    foreach ($s in $satirlar) { $ad = $s.Split("|")[0].Trim(); if (Talep-Et $ad) { $is = $s; break } }
    if ($null -eq $is) { break }
    $p = $is.Split("|")
    $ad = $p[0].Trim(); $dosyalar = $p[1].Trim(); $metot = $p[2].Trim(); $outArg = $p[3].Trim(); $ek = $p[4].Trim(); $dk = [int]$p[5].Trim()
    $c = Join-Path $Kok $ad
    if (Test-Path $c) { Remove-Item "$c\*" -Recurse -Force -ErrorAction SilentlyContinue }
    New-Item -ItemType Directory -Force $c | Out-Null
    $not = ""
    try { & (Join-Path $PSScriptRoot "esitle_coklu.ps1") -Gercek $Gercek -Kopya $Kopya -Urun $Urun } catch { $not += "ESITLEME_HATASI " }
    if ($dosyalar -ne "-") { foreach ($d in $dosyalar.Split(",")) { Copy-Item (Join-Path $Y $d.Trim()) (Join-Path $Kopya "Assets\Editor\") -Force } }
    $argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", $metot)
    if ($outArg -ne "-") { $argv += @($outArg, $c) }
    if ($ek -ne "") { $argv += $ek.Split(" ", [StringSplitOptions]::RemoveEmptyEntries) }
    $argv += @("-logFile", (Join-Path $c "log.txt"))
    $bas = Get-Date
    $proc = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
    $bitti = $proc.WaitForExit($dk * 60000)
    if (-not $bitti) { try { $proc.Kill() } catch {}; $not += "ZAMAN_ASIMI "; Start-Sleep -Seconds 4 }
    Unity-Temizle
    $sure = [int]((Get-Date) - $bas).TotalSeconds
    $kod = if ($bitti) { $proc.ExitCode } else { -1 }
    # cikti argumani almayan testler: kaynaktaki varsayilan klasorden (bu kosuda yazildiysa) topla
    $sonuc = Join-Path $c "sonuc.txt"
    if (-not (Test-Path $sonuc) -and $dosyalar -ne "-") {
        $kaynak = Get-Content (Join-Path $Y $dosyalar.Split(",")[0].Trim()) -Raw -Encoding UTF8
        foreach ($m in [regex]::Matches($kaynak, '"((?:[A-Z]:|E:)[/\\][^"]+)"')) {
            $dd = $m.Groups[1].Value.Replace("/", "\")
            $aday = if ($dd.EndsWith(".txt")) { $dd } else { Join-Path $dd "sonuc.txt" }
            if ((Test-Path $aday) -and (Get-Item $aday).LastWriteTime -gt $bas) { Copy-Item (Split-Path $aday) "$c\varsayilan" -Recurse -Force -ErrorAction SilentlyContinue; Copy-Item $aday $sonuc -Force; $not += "VARSAYILAN_KLASOR "; break }
        }
    }
    # bazi testler sonuc.txt yerine baska adla yaziyor (akis.txt, gecis.txt, magnum.txt...): klasordeki ilk txt sonuc sayilir
    if (-not (Test-Path $sonuc)) {
        $baska = Get-ChildItem $c -Filter *.txt -ErrorAction SilentlyContinue | Where-Object { $_.Name -ne "log.txt" } | Select-Object -First 1
        if ($baska) { $sonuc = $baska.FullName; $not += "DOSYA:" + $baska.Name + " " }
    }
    $tamam = 0; $hata = 0; $bulgu = 0; $bittiSatir = ""; $istisnaSonuc = 0
    if (Test-Path $sonuc) {
        $st = Get-Content $sonuc -Encoding UTF8
        $tamam = @($st | Select-String -CaseSensitive -Pattern "TAMAM").Count
        $hata = @($st | Select-String -CaseSensitive -Pattern "\bHATA\b").Count
        $bulgu = @($st | Select-String -Pattern "BULGU").Count
        $istisnaSonuc = @($st | Select-String -Pattern "ISTISNA|\[Exception\]|\[Error\]|\[Assert\]").Count
        $b = $st | Select-String -Pattern "BITTI" | Select-Object -Last 1
        if ($b) { $bittiSatir = $b.Line.Trim() -replace "`t", " " }
    } else { $not += "SONUC_YOK " }
    $derleme = 0; $istisnaLog = 0
    $log = Join-Path $c "log.txt"
    if (Test-Path $log) {
        $derleme = @(Select-String -Path $log -Pattern "error CS\d+").Count
        $istisnaLog = @(Select-String -Path $log -Pattern "Exception:|Exception\b.*\n?.*at |NullReferenceException|MissingReferenceException|UnassignedReferenceException|IndexOutOfRangeException|ArgumentException").Count
    }
    Ozete-Yaz ("{0}`t{1}`t{2}`t{3}`t{4}`t{5}`t{6}`t{7}`t{8}`t{9}`t{10}`t{11}" -f $ad, $Isci, $kod, $sure, $tamam, $hata, $bulgu, $istisnaSonuc, $derleme, $istisnaLog, $not.Trim(), $bittiSatir)
}
