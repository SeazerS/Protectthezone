# 17.11 silah modeli gecisi dogrulama (KOPYADA, sessiz): .\calistir_gecis.ps1 -Gercek (Get-Location).Path [-Kok E:\ptz_out\gecis]
# 1) esitle + _Yedek_SilahModelleri'ni kopyaya koy + eski prefablari _Eski'ye  2) varsayilana gec  3) denetle  4) eski prefabla karsilastir (SilahFarkAnaliz)
# 5) ozele gec + denetle  6) tekrar varsayilana gec + denetle. Sonuc: kopyadaki Assets\Prefab\Weapons (varsayilan model).
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Kok = "E:\ptz_out\gecis")
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
& (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya
robocopy (Join-Path $Gercek "_Yedek_SilahModelleri") (Join-Path $Kopya "_Yedek_SilahModelleri") /MIR /NFL /NDL /NJH /NJS /R:1 /W:1 | Out-Null
$eski = Join-Path $Gercek "_Yedek_Kod\once_04_11_silah_model\Assets\Prefab\Weapons"
$hedef = Join-Path $Kopya "Assets\Prefab\Weapons\_Eski"
New-Item -ItemType Directory -Force $hedef | Out-Null
foreach ($f in Get-ChildItem $eski -Filter *.prefab) { Copy-Item $f.FullName (Join-Path $hedef $f.Name) -Force }
Copy-Item (Join-Path $PSScriptRoot "SilahFarkAnaliz.cs") (Join-Path $Kopya "Assets\Editor\SilahFarkAnaliz.cs") -Force
function Calistir($yontem, $ek, $cikti) {
    New-Item -ItemType Directory -Force $cikti | Out-Null
    $argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", $yontem) + $ek + @("-logFile", (Join-Path $cikti "log.txt"))
    $p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
    $null = $p.WaitForExit(1200000)
    if (-not $p.HasExited) { $p.Kill(); "ZAMAN ASIMI: $yontem" }
    "$yontem cikis kodu: $($p.ExitCode)"
    if (Test-Path (Join-Path $cikti "model_gecisi.txt")) { Get-Content (Join-Path $cikti "model_gecisi.txt") -Encoding UTF8 }
    if (Test-Path (Join-Path $cikti "hata.txt")) { "--- HATA"; Get-Content (Join-Path $cikti "hata.txt") | Select-Object -First 25 }
}
"=== 1) varsayilana gec";            Calistir "SilahModelGecisi.GecBatch" @("-sgProfil", "Varsayilan", "-sgOut", "$Kok\a_varsayilan") "$Kok\a_varsayilan"
"=== 2) denetle";                    Calistir "SilahModelGecisi.GecBatch" @("-sgSadeceDenetle", "1", "-sgOut", "$Kok\b_denetle") "$Kok\b_denetle"
"=== 3) eski prefabla karsilastir"; $ciktiF = "$Kok\c_fark.txt"; $argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "SilahFarkAnaliz.Run", "-sfOut", $ciktiF, "-logFile", "$ciktiF.log")
$p = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden; $null = $p.WaitForExit(1200000); "fark cikis kodu: $($p.ExitCode)"
if (Test-Path $ciktiF) { Get-Content $ciktiF -Encoding UTF8 | Select-Object -First 120 }
"=== 4) ozele gec (gidis-donus)";    Calistir "SilahModelGecisi.GecBatch" @("-sgProfil", "Ozel", "-sgOut", "$Kok\d_ozel") "$Kok\d_ozel"
"=== 5) tekrar varsayilana gec";     Calistir "SilahModelGecisi.GecBatch" @("-sgProfil", "Varsayilan", "-sgOut", "$Kok\e_varsayilan") "$Kok\e_varsayilan"
"=== 6) son denetim";                Calistir "SilahModelGecisi.GecBatch" @("-sgSadeceDenetle", "1", "-sgOut", "$Kok\f_denetle") "$Kok\f_denetle"
