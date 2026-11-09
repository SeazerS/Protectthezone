param([string]$Kopya, [string]$Gercek, [string]$Yedek, [switch]$Uygula)
# 09.11 seslendirme / magnum / fener aktarimi: once gercek projedeki eski halleri yedekle, sonra kopyadan al. Test araclari aktarilmaz.
$dosyalar = @(
 'Assets\Script\GameManager.cs','Assets\Script\GeriBildirimHUD.cs','Assets\Script\BossZombi.cs','Assets\Script\ElFeneri.cs',
 'Assets\Script\Yanki\Yanki.cs','Assets\Script\Ses\SesKutuphanesi.cs','Assets\Script\Ses\Seslendirme.cs','Assets\Script\Ses\Seslendirme.cs.meta',
 'Assets\Script\Silahlar\SilahTemel.cs','Assets\Script\Silahlar\Sniper.cs','Assets\Script\Silahlar\Magnum.cs',
 'Assets\Prefab\Weapons\Magnum.prefab','Assets\Resources\SesKutuphanesi.asset',
 'Assets\Audio\Uretilen\magnum_gumleme.wav','Assets\Audio\Uretilen\magnum_gumleme.wav.meta',
 'Assets\Resources\Seslendirme.meta',
 'Assets\Settings\Ultra_PipelineAsset.asset','Assets\Settings\Very High_PipelineAsset.asset','Assets\Settings\High_PipelineAsset.asset',
 'Assets\Settings\Medium_PipelineAsset.asset','Assets\Settings\Low_PipelineAsset.asset','Assets\Settings\Very Low_PipelineAsset.asset'
)
foreach ($w in Get-ChildItem (Join-Path $Kopya 'Assets\Resources\Seslendirme') -Filter *.wav) {
  $dosyalar += "Assets\Resources\Seslendirme\$($w.Name)"; $dosyalar += "Assets\Resources\Seslendirme\$($w.Name).meta"
}

$eksik = 0; $yeni = 0; $ustune = 0
foreach ($d in $dosyalar) {
  $k = Join-Path $Kopya $d; $g = Join-Path $Gercek $d
  if (-not (Test-Path -LiteralPath $k)) { Write-Output "KOPYADA YOK: $d"; $eksik++; continue }
  $var = Test-Path -LiteralPath $g
  if ($var) { $ustune++ } else { $yeni++ }
  if ($Uygula) {
    if ($var) { $y = Join-Path $Yedek $d; New-Item -ItemType Directory -Force (Split-Path $y) | Out-Null; Copy-Item -LiteralPath $g $y -Force }
    New-Item -ItemType Directory -Force (Split-Path $g) | Out-Null
    Copy-Item -LiteralPath $k $g -Force
  }
  if (-not $d.StartsWith('Assets\Resources\Seslendirme\')) { Write-Output ("{0}  {1}" -f ($(if ($var) { 'var ' } else { 'yeni' })), $d) }
}
Write-Output "toplam $($dosyalar.Count) dosya (ustune $ustune, yeni $yeni), eksik $eksik, uygula $Uygula"
