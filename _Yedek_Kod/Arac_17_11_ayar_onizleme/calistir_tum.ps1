# 17.11 Ayar paneli + menu onizleme turu (KOPYADA, sessiz). Sirayla: esitle + sahnelere isle, duzenleme modu onizleme kareleri (6 panel, 2 boyut),
# ayar paneli duzenleme modu kareleri (3 sahne), Play modu ayar testi (7 boyut, tasma + hiyerarsi dokumu).
# .\calistir_tum.ps1 -Gercek (Get-Location).Path [-Kok E:\ptz_out\tur17]
param([string]$Gercek, [string]$Kok = "E:\ptz_out\tur17")
$ErrorActionPreference = "Stop"
$d = $PSScriptRoot
"=== ISLE"; & "$d\calistir_isle.ps1" -Gercek $Gercek -Cikti "$Kok\isle" 2>&1 | Select-Object -Last 8
"=== ONIZLEME"; & "$d\calistir_edit.ps1" -Gercek $Gercek -Sahne "Assets/Scenes/AnaMenu.unity" -Onizleme -PanelAdi "Ana,Harita,Sicil,Ayarlar,Nasil,Yukleme" -Etiket onz -Cikti "$Kok\onizleme" -Boyutlar "1920x1080,1280x1024" 2>&1 | Select-Object -Last 40
"=== AYAR MENU (duzenleme modu)"; & "$d\calistir_edit.ps1" -Gercek $Gercek -Sahne "Assets/Scenes/AnaMenu.unity" -Panel ayar -Etiket menu_ayar -Cikti "$Kok\ayar_menu" -Boyutlar "1920x1080,1280x720,1024x768" 2>&1 | Select-Object -Last 6
"=== AYAR KARANTINA (duzenleme modu)"; & "$d\calistir_edit.ps1" -Gercek $Gercek -Sahne "Assets/Scenes/KarantinaSokagi.unity" -Panel ayar -Etiket karantina_ayar -Cikti "$Kok\ayar_karantina" -Boyutlar "1920x1080" 2>&1 | Select-Object -Last 6
"=== AYAR SEHIR (duzenleme modu)"; & "$d\calistir_edit.ps1" -Gercek $Gercek -Sahne "Assets/Scenes/SampleScene.unity" -Panel ayar -Etiket sehir_ayar -Cikti "$Kok\ayar_sehir" -Boyutlar "1920x1080" 2>&1 | Select-Object -Last 6
"=== PLAY MODU AYAR"; & "$d\calistir_ayar.ps1" -Gercek $Gercek -Cikti "$Kok\ayar_play" 2>&1 | Select-Object -Last 30
