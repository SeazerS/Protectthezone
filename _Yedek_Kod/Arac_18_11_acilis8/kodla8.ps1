# 18.11 acilis girisi 8: masaustu videosu. calistir_test8.ps1 -Mod video kareleri (f_0000.jpg.. + zaman.txt) + video_ses8.py miksi -> mp4
# .\kodla8.ps1 [-Kareler E:\ptz_out\acilis8\video] [-Cikti <masaustu>\protectsplash8.mp4]
param([string]$Kareler = "E:\ptz_out\acilis8\video", [string]$Cikti = "")
$ErrorActionPreference = "Stop"
$ff = "C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
if (-not (Test-Path $ff)) { $ff = (Get-Command ffmpeg -ErrorAction Stop).Source }
if ($Cikti -eq "") { $Cikti = Join-Path ([Environment]::GetFolderPath('Desktop')) "protectsplash8.mp4" }
$ses = Join-Path $Kareler "video_ses.wav"
python (Join-Path $PSScriptRoot "video_ses8.py") $Kareler $ses
& $ff -y -hide_banner -loglevel error -framerate 30 -i (Join-Path $Kareler "f_%04d.jpg") -i $ses `
    -vf "scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p" -c:v libx264 -profile:v high -level 4.1 -preset slow -crf 19 -g 30 `
    -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv -c:a aac -b:a 192k -movflags +faststart -shortest $Cikti
"yazildi: $Cikti " + ((Get-Item $Cikti).Length / 1MB).ToString("F1") + " MB"
