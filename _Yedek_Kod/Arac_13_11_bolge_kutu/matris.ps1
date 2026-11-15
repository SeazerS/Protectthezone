param([string]$Liste, [string]$Ozet)
# her satir: ad;sahne;zorluk;isabet;verim;tepki;tohum;ekler
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
$satirlar = Get-Content $Liste | Where-Object { $_.Trim() -ne "" -and -not $_.StartsWith("#") }
$sonuc = @()
foreach ($s in $satirlar) {
    $p = $s.Split(";")
    $o = "X:\denge\m\" + $p[0]
    New-Item -ItemType Directory -Force $o | Out-Null
    $argv = @("-batchmode","-projectPath","X:\proje_kopya","-executeMethod","DengeBot.Run","-dbOut",$o,"-dbSahne",$p[1],"-dbZorluk",$p[2],"-dbIsabet",$p[3],"-dbVerim",$p[4],"-dbTepki",$p[5],"-dbTohum",$p[6],"-logFile","$o\log.txt")
    if ($p.Length -gt 7 -and $p[7] -ne "") { $argv += $p[7].Split(" ") }
    $proc = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
    $null = $proc.WaitForExit(1800000)
    $dalga = ""
    $son = "YOK"
    if (Test-Path "$o\sonuc.txt") {
        $t = Get-Content "$o\sonuc.txt"
        $son = ($t | Where-Object { $_.StartsWith("SONUC`t") } | Select-Object -First 1)
        $dalga = ($t | Where-Object { $_.StartsWith("OZET`t") -and -not $_.StartsWith("OZET`tdalga") } | ForEach-Object { $q = $_.Split("`t"); "D" + $q[1] + ":kayip" + $q[6] + "/ulasan" + $q[5] + "/min" + $q[7] }) -join " "
    }
    $sonuc += ($p[0] + "`t" + $son + "`t" + $dalga)
    Set-Content -Path $Ozet -Value $sonuc -Encoding UTF8
}
