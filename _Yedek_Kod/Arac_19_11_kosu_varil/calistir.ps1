# 19.11 kosu yorgunlugu + sarjor kilidi + Sehir varilleri + balta asinmasi (KOPYADA, sessiz)
# .\calistir.ps1 -Gercek (Get-Location).Path -Adim varil|dokum|balta|test [-Esitleme]
#   dokum : SampleScene'deki varil / tuplerin yerlerini listeler (sahneye dokunmaz)
#   varil : SehirVarilYerlesim.Batch -> uzaktakileri orta seride tasir, kopyadaki SampleScene.unity kaydedilir (gercege elle kopyalanir)
#   balta : DengeKurulum -dengeSadeceBalta -> kopyada Balta.prefab + Denge_Tablosu.txt (gercege elle kopyalanir)
#   test  : KosuVarilTest.Run -> E:\ptz_out\kosu_varil\test\sonuc.txt + kareler
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Adim = "test", [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
$kok = "E:\ptz_out\kosu_varil"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya | Out-Null }
$Cikti = Join-Path $kok $Adim
New-Item -ItemType Directory -Force $Cikti | Out-Null
Get-ChildItem $Cikti | Remove-Item -Force -Recurse -ErrorAction SilentlyContinue
switch ($Adim) {
    "dokum" { $argv = @("-executeMethod", "SehirVarilYerlesim.Batch", "-svOut", $Cikti, "-svSadeceDokum") }
    "varil" { $argv = @("-executeMethod", "SehirVarilYerlesim.Batch", "-svOut", $Cikti) }
    "balta" { $argv = @("-executeMethod", "DengeKurulum.UygulaBatch", "-dengeSadeceBalta", "-dengeOut", $Cikti) }
    "test"  { Copy-Item (Join-Path $PSScriptRoot "KosuVarilTest.cs") (Join-Path $Kopya "Assets\Editor\KosuVarilTest.cs") -Force
              $argv = @("-executeMethod", "KosuVarilTest.Run", "-kvOut", $Cikti) }
    default { throw "Adim: dokum | varil | balta | test" }
}
$argv = @("-batchmode", "-projectPath", $Kopya) + $argv + @("-logFile", (Join-Path $Cikti "log.txt"))
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $p.WaitForExit(1500000)
if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI" }
"unity cikis kodu: " + $p.ExitCode
foreach ($f in @("sonuc.txt", "denge_log.txt", "hata.txt")) { $y = Join-Path $Cikti $f; if (Test-Path $y) { "--- $f"; Get-Content $y -Encoding UTF8 } }
if (-not (Test-Path (Join-Path $Cikti "sonuc.txt")) -and -not (Test-Path (Join-Path $Cikti "denge_log.txt"))) { Select-String -Path (Join-Path $Cikti "log.txt") -Pattern "error CS" | Select-Object -First 15 | ForEach-Object { $_.Line }; Get-Content (Join-Path $Cikti "log.txt") -Tail 20 }
