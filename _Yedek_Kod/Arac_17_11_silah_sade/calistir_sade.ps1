# 17.11 silahlar ozel tasarima + SADE desen: .\calistir_sade.ps1 -Gercek (Get-Location).Path -Bake <silah_uret.py ciktisi> [-Proje E:\ptz_kopya] [-Kok E:\ptz_out\sade]
# 1) (kopyada) esitle + _Yedek_SilahModelleri 2) SilahModelKurulum.YenileBatch: mesh (UV) + doku yenilenir, prefablara dokunulmaz
# 3) SilahModelGecisi.GecBatch -sgProfil Ozel  4) denetle (hangisi acik)
# Gercek projede: -Proje <gercek yol> (Unity KAPALI olmali). Varsayilan KOPYA.
param([string]$Gercek, [string]$Bake, [string]$Proje = "E:\ptz_kopya", [string]$Kok = "E:\ptz_out\sade",
      [string]$Spec = "_Yedek_Kod\Arac_04_11_silah\olcum3\spec.json")
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Proje -ne $Gercek) {
    & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Proje | Out-Null
    robocopy (Join-Path $Gercek "_Yedek_SilahModelleri") (Join-Path $Proje "_Yedek_SilahModelleri") /MIR /NFL /NDL /NJH /NJS /R:1 /W:1 | Out-Null
}
function Calistir($yontem, $ek, $cikti) {
    New-Item -ItemType Directory -Force $cikti | Out-Null
    $argv = @("-batchmode", "-projectPath", $Proje, "-executeMethod", $yontem) + $ek + @("-logFile", (Join-Path $cikti "log.txt"))
    $p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
    $null = $p.WaitForExit(2400000)
    if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI: $yontem" }
    "$yontem cikis kodu: $($p.ExitCode)"
    if (Test-Path (Join-Path $cikti "model_gecisi.txt")) { Get-Content (Join-Path $cikti "model_gecisi.txt") -Encoding UTF8 }
    if (Test-Path (Join-Path $cikti "hata.txt")) { "--- HATA"; Get-Content (Join-Path $cikti "hata.txt") | Select-Object -First 25 }
}
"=== 1) mesh + doku yenile"; Calistir "SilahModelKurulum.YenileBatch" @("-smKaynak", $Bake, "-smSpec", (Join-Path $Gercek $Spec)) "$Kok\a_yenile"
if (Test-Path (Join-Path $Bake "yenile_hata.txt")) { Get-Content (Join-Path $Bake "yenile_hata.txt") | Select-Object -First 20 }
if (Test-Path (Join-Path $Bake "yenile_rapor.txt")) { (Get-Content (Join-Path $Bake "yenile_rapor.txt") -Encoding UTF8 | Measure-Object -Line).Lines.ToString() + " satir rapor" }
"=== 2) ozel tasarima gec";  Calistir "SilahModelGecisi.GecBatch" @("-sgProfil", "Ozel", "-sgOut", "$Kok\b_ozel") "$Kok\b_ozel"
"=== 3) denetle";            Calistir "SilahModelGecisi.GecBatch" @("-sgSadeceDenetle", "1", "-sgOut", "$Kok\c_denetle") "$Kok\c_denetle"
