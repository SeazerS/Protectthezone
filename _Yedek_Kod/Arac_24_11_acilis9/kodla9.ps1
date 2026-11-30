# 24.11 acilis girisi 9 cilasi: masaustu onizleme videosu. AcilisTest9 -atMod video kareleri (f_0000.jpg.. + zaman.txt) + 8. surumun ses miksi
# (video_ses8.py: giris sesi + tus sesleri + 16.3'te menu muzigi; ses degismedi) -> mp4
# .\kodla9.ps1 [-Kareler E:\ptz_out\acilis9b\acilis9_video] [-Cikti <masaustu>\protectsplash9.mp4]
param([string]$Kareler = "E:\ptz_out\acilis9b\acilis9_video", [string]$Cikti = "")
$ErrorActionPreference = "Stop"
$ff = "C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
if (-not (Test-Path $ff)) { $ff = (Get-Command ffmpeg -ErrorAction Stop).Source }
if ($Cikti -eq "") { $Cikti = Join-Path ([Environment]::GetFolderPath('Desktop')) "protectsplash9.mp4" }
$ses = Join-Path $Kareler "video_ses.wav"
python -I (Join-Path $PSScriptRoot "..\Arac_18_11_acilis8\video_ses8.py") $Kareler $ses
& $ff -y -hide_banner -loglevel error -framerate 30 -i (Join-Path $Kareler "f_%04d.jpg") -i $ses `
    -vf "scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p" -c:v libx264 -profile:v high -level 4.1 -preset slow -crf 20 -g 30 `
    -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv -c:a aac -b:a 192k -movflags +faststart -shortest $Cikti
"yazildi: $Cikti " + ((Get-Item $Cikti).Length / 1MB).ToString("F1") + " MB"
