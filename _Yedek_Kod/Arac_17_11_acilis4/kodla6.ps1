# 18.11 acilis girisi 6. surum "UYANIS": kareler (f_0000.jpg..) + acilis_ses.wav -> mp4 (oyundaki dosya + masaustu kopyasi)
# .\kodla6.ps1 -Kareler E:\ptz_out\uyanis -Ses <acilis_ses.wav> [-Cikti <proje>\Assets\StreamingAssets\Acilis\acilis.mp4] [-Masaustu]
param([string]$Kareler = "E:\ptz_out\uyanis", [string]$Ses, [string]$Cikti = "", [switch]$Masaustu)
$ErrorActionPreference = "Stop"
$ff = "C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
if (-not (Test-Path $ff)) { $ff = (Get-Command ffmpeg -ErrorAction Stop).Source }
if ($Cikti -eq "") { $Cikti = Join-Path (Resolve-Path (Join-Path $PSScriptRoot "..\..")).Path "Assets\StreamingAssets\Acilis\acilis.mp4" }
New-Item -ItemType Directory -Force (Split-Path $Cikti) | Out-Null
& $ff -y -hide_banner -loglevel error -framerate 30 -i (Join-Path $Kareler "f_%04d.jpg") -i $Ses `
    -vf "scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p" -c:v libx264 -profile:v high -level 4.1 -preset slow -crf 19 -g 30 `
    -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv -c:a aac -b:a 160k -movflags +faststart -shortest $Cikti
"yazildi: $Cikti " + ((Get-Item $Cikti).Length / 1MB).ToString("F1") + " MB"
if ($Masaustu) { $d = Join-Path ([Environment]::GetFolderPath('Desktop')) "protectsplash6.mp4"; Copy-Item $Cikti $d -Force; "masaustu: $d" }
