# 10.12 10-12b zinciri: editor kuyrugu (liste_10_12b_kalan) bitince -> TEST build -> YAYIN build -> kapi07 -> calistir07 (varsayilan + parca + kalite0).
# Kaynak (E:\ptz_snap_11) bu zincir bitene kadar DEGISMEMELI: TEST ve YAYIN ayni kaynaktan derlenir (kapi07 dosya farki).
# sessiz_baslat ile: -Komut "& 'E:\ptz_snap_11\_Yedek_Kod\Arac_10_12_pembe\zincir_10_12b.ps1'"
$A = 'E:\ptz_snap_11\_Yedek_Kod\Arac_07_12_son_test'
$cikti = 'E:\ptz_out\p10_12b\son'
New-Item -ItemType Directory -Force $cikti | Out-Null
$log = Join-Path $cikti 'zincir.txt'
function L($s) { "$(Get-Date -Format s) $s" | Add-Content $log }
L 'ZINCIR BASLADI: kuyruk bitmesi bekleniyor'
while (@(Get-CimInstance Win32_Process | Where-Object { $_.Name -match 'powershell' -and $_.CommandLine -match 'kuyruk\.ps1' }).Count -gt 0) { Start-Sleep -Seconds 20 }
L 'kuyruk bitti'
& (Join-Path $A 'derle07.ps1') -Gercek 'E:\ptz_snap_11' -Kopya 'E:\ptz_kopya4' -Mod test -Cikti (Join-Path $cikti 'derleme_test')
L ('TEST build: ' + ((Get-Content (Join-Path $cikti 'derleme_test\durum.txt')) -join ' | '))
& (Join-Path $A 'derle07.ps1') -Gercek 'E:\ptz_snap_11' -Kopya 'E:\ptz_kopya4' -Mod yayin -Cikti (Join-Path $cikti 'derleme_yayin')
L ('YAYIN build: ' + ((Get-Content (Join-Path $cikti 'derleme_yayin\durum.txt')) -join ' | '))
python (Join-Path $A 'kapi07.py') (Join-Path $cikti 'derleme_test') (Join-Path $cikti 'derleme_yayin') 'E:\ptz_snap_11' | Out-File (Join-Path $cikti 'kapi07.txt') -Encoding utf8
L ('kapi07: ' + ((Get-Content (Join-Path $cikti 'kapi07.txt') | Select-Object -Last 2) -join ' | '))
& (Join-Path $A 'calistir07.ps1') -Oyun (Join-Path $cikti 'derleme_test\oyun') -Cikti (Join-Path $cikti 'kosu') -Kosular 'ilk_tr,ikinci_tr,ilk_en,ilk_en_1610,ilk_tr_54,ilk_en_219,kalite1,kalite0,zafer_en,parca,parca_low,perf_varsayilan'
L 'calistir07 bitti'
L 'ZINCIR BITTI'
