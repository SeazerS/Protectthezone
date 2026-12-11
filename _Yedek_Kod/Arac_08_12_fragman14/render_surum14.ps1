# Fragman 14. surum (09.12, tamamen Ingilizce, Fable plani): kareler n islemde (gizli pencere, dusuk oncelik: Paket 2 kuyrugu yavaslamasin),
# sonra ses + birlestirme, sonra kucuk kopya (crf 24). Once: python surum14_yap.py. .\render_surum14.ps1 [-Cikti <mp4>] [-Parca 3] [-Incele magnum,sniper]
param([string]$Cikti = "E:\ptz_out\fragman14\Fragman14_EN_aday.mp4", [int]$Parca = 3, [string]$Incele = "magnum,sniper")
$ErrorActionPreference = 'Stop'
$burasi = $PSScriptRoot
$out = 'E:\ptz_out\fragman14'
$kare = "$out\fragman_kare14"
$FF = 'E:\ptz_tts\ffmpeg\ffmpeg.exe'
New-Item -ItemType Directory -Force $kare | Out-Null
Get-ChildItem $kare -Filter *.jpg | Remove-Item -Force
$bas = Get-Date
$islemler = @()
for ($i = 0; $i -lt $Parca; $i++) {
    $p = Start-Process -FilePath python -ArgumentList @("`"$burasi\fragman_surum14.py`"", 'x.mp4', '-incele', $Incele, '-parca', "$i/$Parca") -WorkingDirectory $burasi `
        -RedirectStandardOutput "$out\parca14_$i.log" -RedirectStandardError "$out\parca14_$i.err" -WindowStyle Hidden -PassThru
    try { $p.PriorityClass = 'BelowNormal' } catch {}
    $islemler += $p
}
$islemler | Wait-Process
$kotu = $islemler | Where-Object { $_.ExitCode -ne 0 }
$sayi = (Get-ChildItem $kare -Filter *.jpg).Count
"kareler: $sayi, sure $([int]((Get-Date) - $bas).TotalSeconds) sn, hatali islem: $($kotu.Count)"
if ($kotu.Count -gt 0) { Get-Content "$out\parca14_*.err" | Select-Object -Last 20; exit 1 }
python "$burasi\fragman_surum14.py" $Cikti -incele $Incele -sadeceSes
if ($LASTEXITCODE -ne 0) { exit 1 }
$kucuk = [IO.Path]::Combine([IO.Path]::GetDirectoryName($Cikti), [IO.Path]::GetFileNameWithoutExtension($Cikti) + '_kucuk.mp4')
& $FF -hide_banner -loglevel error -y -i $Cikti -c:v libx264 -profile:v high -level 4.1 -preset slow -crf 24 -g 30 -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv -c:a aac -b:a 160k -movflags +faststart $kucuk
"bitti: $Cikti + $kucuk, toplam $([int]((Get-Date) - $bas).TotalSeconds) sn"
