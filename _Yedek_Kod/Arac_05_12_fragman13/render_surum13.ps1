# Fragman 13. surum (05.12, tamamen Ingilizce): kareler n islemde (gizli pencere), sonra ses + birlestirme, sonra kucuk kopya (crf 24).
# Once: python surum13_yap.py (fragman_surum13.py taze). .\render_surum13.ps1 [-Cikti <mp4>] [-Parca 8]
param([string]$Cikti = "$([Environment]::GetFolderPath('Desktop'))\Fragman13_EN.mp4", [int]$Parca = 8)
$ErrorActionPreference = 'Stop'
$burasi = $PSScriptRoot
$out = 'E:\ptz_out\fragman13'
$kare = "$out\fragman_kare13"
$FF = 'E:\ptz_tts\ffmpeg\ffmpeg.exe'
New-Item -ItemType Directory -Force $kare | Out-Null
Get-ChildItem $kare -Filter *.jpg | Remove-Item -Force
$bas = Get-Date
$islemler = @()
for ($i = 0; $i -lt $Parca; $i++) {
    $islemler += Start-Process -FilePath python -ArgumentList @("`"$burasi\fragman_surum13.py`"", 'x.mp4', '-parca', "$i/$Parca") -WorkingDirectory $burasi `
        -RedirectStandardOutput "$out\parca13_$i.log" -RedirectStandardError "$out\parca13_$i.err" -WindowStyle Hidden -PassThru
}
$islemler | Wait-Process
$kotu = $islemler | Where-Object { $_.ExitCode -ne 0 }
$sayi = (Get-ChildItem $kare -Filter *.jpg).Count
"kareler: $sayi, sure $([int]((Get-Date) - $bas).TotalSeconds) sn, hatali islem: $($kotu.Count)"
if ($kotu.Count -gt 0) { Get-Content "$out\parca13_*.err" | Select-Object -Last 20; exit 1 }
python "$burasi\fragman_surum13.py" $Cikti -sadeceSes
if ($LASTEXITCODE -ne 0) { exit 1 }
$kucuk = [IO.Path]::Combine([IO.Path]::GetDirectoryName($Cikti), [IO.Path]::GetFileNameWithoutExtension($Cikti) + '_kucuk.mp4')
& $FF -hide_banner -loglevel error -y -i $Cikti -c:v libx264 -profile:v high -level 4.1 -preset slow -crf 24 -g 30 -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv -c:a aac -b:a 160k -movflags +faststart $kucuk
"bitti: $Cikti + $kucuk, toplam $([int]((Get-Date) - $bas).TotalSeconds) sn"
