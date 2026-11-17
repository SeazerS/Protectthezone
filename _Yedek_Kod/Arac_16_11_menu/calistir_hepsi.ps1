# Esitle + uc testi sirayla kopyada kostur: MenuTest (menu kareleri), KafaAviTest (KABUS kafa avi), AyarTest (ayarlar paneli tasma).
# .\calistir_hepsi.ps1 -Gercek (Get-Location).Path [-Kok E:\ptz_out\tur2]
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Kok = "E:\ptz_out\tur2")
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
& (Join-Path $PSScriptRoot "esitle.ps1") -Gercek $Gercek -Kopya $Kopya
foreach ($t in @("MenuTest.cs", "KafaAviTest.cs", "AyarTest.cs")) { Copy-Item (Join-Path $PSScriptRoot $t) (Join-Path $Kopya "Assets\Editor\$t") -Force }
$testler = @(@("MenuTest.Run", "-mtOut", "menu"), @("KafaAviTest.Run", "-kaOut", "kafa"), @("AyarTest.Run", "-atOut", "ayar"))
foreach ($t in $testler) {
    $c = Join-Path $Kok $t[2]
    New-Item -ItemType Directory -Force $c | Out-Null
    $argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", $t[0], $t[1], $c, "-logFile", (Join-Path $c "log.txt"))
    $p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
    $null = $p.WaitForExit(1500000)
    if (-not $p.HasExited) { $p.Kill(); "$($t[0]): ZAMAN ASIMI" }
    "=== $($t[0]) cikis $($p.ExitCode)"
    if (Test-Path (Join-Path $c "sonuc.txt")) { Get-Content (Join-Path $c "sonuc.txt") -Encoding UTF8 }
    else { "sonuc yok; derleme hatalari:"; Select-String -Path (Join-Path $c "log.txt") -Pattern "error CS" | Select-Object -First 5 | ForEach-Object { $_.Line } }
}
