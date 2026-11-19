# WinterAp marka karti videosu: calistir_markatest.ps1 -Mod video kareleri (f_0000.jpg.. + zaman.txt) + marka_ses.wav -> mp4 (masaustu)
# .\kodla_marka.ps1 [-Kareler E:\ptz_out\marka\video] [-Cikti <masaustu>\winterap_acilis.mp4]
param([string]$Kareler = "E:\ptz_out\marka\video", [string]$Cikti = "")
$ErrorActionPreference = "Stop"
$ff = "C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
if (-not (Test-Path $ff)) { $ff = (Get-Command ffmpeg -ErrorAction Stop).Source }
if ($Cikti -eq "") { $Cikti = Join-Path ([Environment]::GetFolderPath('Desktop')) "winterap_acilis.mp4" }
$proje = (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path
$ses = Join-Path $Kareler "video_ses.wav"
python (Join-Path $PSScriptRoot "video_ses_marka.py") $Kareler $ses (Join-Path $proje "Assets\Resources\Marka\marka_ses.wav")
& $ff -y -hide_banner -loglevel error -framerate 30 -i (Join-Path $Kareler "f_%04d.jpg") -i $ses `
    -vf "scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p" -c:v libx264 -profile:v high -level 4.1 -preset slow -crf 18 -g 30 `
    -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv -c:a aac -b:a 192k -movflags +faststart -shortest $Cikti
"yazildi: $Cikti " + ((Get-Item $Cikti).Length / 1MB).ToString("F1") + " MB"
