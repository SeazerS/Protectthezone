param([string]$Yeni, [string]$Kopya, [string]$Gercek, [string]$Yedek, [switch]$Uygula)
# 09.11 gece seslendirme 2: yeni wav'lar (meta'lar ayni kalir, GUID degismez) + Seslendirme.cs (alt yazilar). Once gercekteki eskiyi yedekler.
$eksik = 0; $n = 0
$wavlar = Get-ChildItem $Yeni -Filter *.wav
if ($wavlar.Count -ne 27) { Write-Output "UYARI: $($wavlar.Count) wav (27 bekleniyordu)" }
foreach ($w in $wavlar) {
  $hedefler = @((Join-Path $Kopya "Assets\Resources\Seslendirme\$($w.Name)"), (Join-Path $Gercek "Assets\Resources\Seslendirme\$($w.Name)"))
  foreach ($h in $hedefler) {
    if (-not (Test-Path -LiteralPath "$h.meta")) { Write-Output "META YOK (yeni ad?): $h"; $eksik++; continue }
  }
  if ($Uygula) {
    $g = $hedefler[1]
    $y = Join-Path $Yedek "Assets\Resources\Seslendirme\$($w.Name)"
    New-Item -ItemType Directory -Force (Split-Path $y) | Out-Null
    if (Test-Path -LiteralPath $g) { Copy-Item -LiteralPath $g $y -Force }
    Copy-Item -LiteralPath $w.FullName $hedefler[0] -Force
    Copy-Item -LiteralPath $w.FullName $hedefler[1] -Force
  }
  $n++
}
$cs = 'Assets\Script\Ses\Seslendirme.cs'
if ($Uygula) {
  $y = Join-Path $Yedek $cs; New-Item -ItemType Directory -Force (Split-Path $y) | Out-Null
  Copy-Item -LiteralPath (Join-Path $Gercek $cs) $y -Force
  Copy-Item -LiteralPath (Join-Path $Kopya $cs) (Join-Path $Gercek $cs) -Force
}
Write-Output "wav $n, eksik meta $eksik, Seslendirme.cs, uygula $Uygula"
