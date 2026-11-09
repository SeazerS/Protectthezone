param([string]$Kopya, [string]$Gercek, [string]$Yedek, [switch]$Uygula)
# 09.11 bitirme turu aktarimi: once gercek projedeki eski hallerini yedekle, sonra kopyadan al. Test araclari aktarilmaz.
$dosyalar = @(
 'Assets\Script\Yanki\YankiProtokolu.cs','Assets\Script\Yanki\Yanki.cs','Assets\Script\Yanki\YankiAnlatimi.cs','Assets\Script\Yanki\YankiMenuSayfasi.cs',
 'Assets\Script\GeriBildirimHUD.cs','Assets\Script\GameManager.cs','Assets\Script\BitisPaneli.cs','Assets\Script\AnaMenu.cs','Assets\Script\MenuBasligi.cs',
 'Assets\Script\MenuDugmeSesi.cs','Assets\Script\SavunmaBariRenk.cs','Assets\Script\Zorluk.cs','Assets\Script\Dusman.cs','Assets\Script\DusmanYuzeyi.cs',
 'Assets\Script\VurusTepkisi.cs','Assets\Script\ZeminOturtma.cs','Assets\Script\Granate.cs','Assets\Script\BossZombi.cs','Assets\Script\CiglikliKosucu.cs',
 'Assets\Script\BombaAtici.cs','Assets\Script\PickupYonlendirici.cs','Assets\Script\Etkilesim\PatlayanVaril.cs','Assets\Script\Etkilesim\AtesAlani.cs',
 'Assets\Script\Silahlar\SilahTemel.cs','Assets\Script\Silahlar\NamluEfekti.cs','Assets\Script\Silahlar\KanEfekti.cs','Assets\Script\Silahlar\Sniper.cs',
 'Assets\Script\Ses\SesKutuphanesi.cs','Assets\Resources\SesKutuphanesi.asset',
 'Assets\Script\Parcalanma.cs','Assets\Script\Parcalanma.cs.meta','Assets\Script\HasarSayilari.cs','Assets\Script\HasarSayilari.cs.meta',
 'Assets\Script\EkranGoruntusu.cs','Assets\Script\EkranGoruntusu.cs.meta',
 'Assets\Editor\ParcalanmaKurulum.cs','Assets\Editor\ParcalanmaKurulum.cs.meta','Assets\Editor\OyunDerle.cs','Assets\Editor\OyunDerle.cs.meta',
 'Assets\Resources\Efektler\Malzeme\Kan_Et.mat','Assets\Resources\Efektler\Malzeme\Kan_Et.mat.meta','Assets\Resources\Efektler\Malzeme\Kemik.mat','Assets\Resources\Efektler\Malzeme\Kemik.mat.meta'
)
foreach ($ad in 'yanki_dogus','yanki_rezonans','yanki_sonme','yanki_oldurme','uzuv_kopma_1','uzuv_kopma_2','kafa_patlama','et_dusme_1','et_dusme_2') {
  $dosyalar += "Assets\Audio\Uretilen\$ad.wav"; $dosyalar += "Assets\Audio\Uretilen\$ad.wav.meta"
}
# pompali: adinda Turkce harf var, joker ile bul
$pom = Get-ChildItem (Join-Path $Kopya 'Assets\Script\Silahlar') -Filter 'Pompal*.cs' | Select-Object -First 1
$dosyalar += ('Assets\Script\Silahlar\' + $pom.Name)

$eksik = 0
foreach ($d in $dosyalar) {
  $k = Join-Path $Kopya $d; $g = Join-Path $Gercek $d
  if (-not (Test-Path -LiteralPath $k)) { Write-Output "KOPYADA YOK: $d"; $eksik++; continue }
  $durum = if (Test-Path -LiteralPath $g) { 'var ' } else { 'yeni' }
  if ($Uygula) {
    if (Test-Path -LiteralPath $g) { $y = Join-Path $Yedek $d; New-Item -ItemType Directory -Force (Split-Path $y) | Out-Null; Copy-Item -LiteralPath $g $y -Force }
    New-Item -ItemType Directory -Force (Split-Path $g) | Out-Null
    Copy-Item -LiteralPath $k $g -Force
  }
  Write-Output "$durum  $d"
}
Write-Output "toplam $($dosyalar.Count), eksik $eksik, uygula $Uygula"
