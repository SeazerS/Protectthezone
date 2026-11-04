# Kopyadaki (X:\proje_kopya) silah modeli turunu gercek projeye aktarir; once yedek alir.
param([string]$Gercek = "C:\Users\saban\YenıOyun\Protectthezone\Protectthezone", [string]$Kopya = "X:\proje_kopya")
$ErrorActionPreference = "Stop"
$yedek = Join-Path $Gercek "_Yedek_Kod\once_04_11_silah_model"
New-Item -ItemType Directory -Force $yedek | Out-Null

# 1) degisen mevcut dosyalar -> yedek, sonra kopyadan al
$degisen = @(
    "Assets\Script\Silahlar\SilahTemel.cs",
    "Assets\Script\BombaAtici.cs",
    "Assets\Prefab\Weapons\FPS-AK47.prefab",
    "Assets\Prefab\Weapons\Magnum.prefab",
    "Assets\Prefab\Weapons\Sniper.prefab",
    "Assets\Prefab\Weapons\Pompalı.prefab"
)
foreach ($d in $degisen) {
    $kaynak = Join-Path $Gercek $d
    $hedef = Join-Path $yedek $d
    New-Item -ItemType Directory -Force (Split-Path $hedef) | Out-Null
    Copy-Item $kaynak $hedef -Force
    Copy-Item (Join-Path $Kopya $d) $kaynak -Force
    "guncellendi: $d"
}

# 2) yeni dosyalar (+ .meta) kopyadan
$yeni = @(
    "Assets\Editor\SilahModelKurulum.cs",
    "Assets\Editor\NamluAleviVaryant.cs",
    "Assets\Script\Silahlar\SilahMekanik.cs",
    "Assets\Script\Silahlar\SilahSalinim.cs",
    "Assets\Images\Efekt\namlu_alev_yan.png",
    "Assets\Images\Efekt\namlu_halka.png",
    "Assets\Images\Efekt\namlu_duman.png",
    "Assets\Images\Efekt\namlu_kivilcim.png",
    "Assets\Resources\Efektler\NamluAlevi_Keles.prefab",
    "Assets\Resources\Efektler\NamluAlevi_Magnum.prefab",
    "Assets\Resources\Efektler\NamluAlevi_Sniper.prefab",
    "Assets\Resources\Efektler\NamluAlevi_Pompali.prefab",
    "Assets\Resources\Efektler\Malzeme\namlu_alev_yan_Ek.mat",
    "Assets\Resources\Efektler\Malzeme\namlu_halka_Ek.mat",
    "Assets\Resources\Efektler\Malzeme\namlu_duman_Saydam.mat",
    "Assets\Resources\Efektler\Malzeme\NamluDortgen.asset"
)
$liste = @()
foreach ($y in $yeni) {
    $kaynak = Join-Path $Kopya $y
    if (-not (Test-Path $kaynak)) { throw "kopyada yok: $y" }
    $hedef = Join-Path $Gercek $y
    New-Item -ItemType Directory -Force (Split-Path $hedef) | Out-Null
    Copy-Item $kaynak $hedef -Force
    if (Test-Path "$kaynak.meta") { Copy-Item "$kaynak.meta" "$hedef.meta" -Force }
    $liste += $y
    "yeni: $y"
}
# 3) model klasoru (ag, doku, malzeme + meta) tamamen
$modelK = "Assets\Model\Silahlar"
robocopy (Join-Path $Kopya $modelK) (Join-Path $Gercek $modelK) /MIR /NFL /NDL /NJH /NJS | Out-Null
if (Test-Path (Join-Path $Kopya "$modelK.meta")) { Copy-Item (Join-Path $Kopya "$modelK.meta") (Join-Path $Gercek "$modelK.meta") -Force }
if (Test-Path (Join-Path $Kopya "Assets\Model.meta")) { if (-not (Test-Path (Join-Path $Gercek "Assets\Model.meta"))) { Copy-Item (Join-Path $Kopya "Assets\Model.meta") (Join-Path $Gercek "Assets\Model.meta") -Force } }
$liste += "$modelK\ (klasor)"
"model klasoru aktarildi"
$liste -join "`r`n" | Out-File (Join-Path $yedek "yeni_eklenen_dosyalar.txt") -Encoding utf8
"bitti"
