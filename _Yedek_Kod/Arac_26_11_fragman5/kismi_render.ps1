# Fragman 5. surum kismi render: yalniz verilen etiketlerin kareleri n islemde yeniden yazilir (sureler degismediyse kare numaralari ayni),
# sonra ses + birlestirme + kucuk kopya. .\kismi_render.ps1 -Etiket "y_kayit,y_tele" [-Parca 6] [-Cikti masaustu\Fragman_LinkedIn5.mp4]
param([string]$Etiket, [string]$Betik = "fragman_surum5.py", [string]$Cikti = "$([Environment]::GetFolderPath('Desktop'))\Fragman_LinkedIn5.mp4", [int]$Parca = 6)
$ErrorActionPreference = 'Stop'
$burasi = $PSScriptRoot
$FF = 'C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe'
$bas = Get-Date
$islemler = @()
for ($i = 0; $i -lt $Parca; $i++) {
    $islemler += Start-Process -FilePath python -ArgumentList @("`"$burasi\$Betik`"", 'x.mp4', '-sadece', $Etiket, '-parca', "$i/$Parca") -WorkingDirectory $burasi `
        -RedirectStandardOutput "E:\ptz_out\fragman7\kismi_$i.log" -RedirectStandardError "E:\ptz_out\fragman7\kismi_$i.err" -NoNewWindow -PassThru
}
$islemler | Wait-Process
$kotu = $islemler | Where-Object { $_.ExitCode -ne 0 }
"kismi kareler: $([int]((Get-Date) - $bas).TotalSeconds) sn, hatali islem: $($kotu.Count)"
if ($kotu.Count -gt 0) { Get-Content "E:\ptz_out\fragman7\kismi_*.err" | Select-Object -Last 20; exit 1 }
python "$burasi\$Betik" $Cikti -sadeceSes
if ($LASTEXITCODE -ne 0) { exit 1 }
$kucuk = [IO.Path]::Combine([IO.Path]::GetDirectoryName($Cikti), [IO.Path]::GetFileNameWithoutExtension($Cikti) + '_kucuk.mp4')
& $FF -hide_banner -loglevel error -y -i $Cikti -c:v libx264 -profile:v high -level 4.1 -preset slow -crf 24 -g 30 -colorspace bt709 -color_primaries bt709 -color_trc bt709 -color_range tv -c:a aac -b:a 160k -movflags +faststart $kucuk
"bitti: $Cikti + $kucuk, toplam $([int]((Get-Date) - $bas).TotalSeconds) sn"
