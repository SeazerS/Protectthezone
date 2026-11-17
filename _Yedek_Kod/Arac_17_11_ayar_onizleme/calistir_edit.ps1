# 17.11 DUZENLEME MODU gorunum testi (kopyada, sessiz, Play'e girmeden): Game gorunumunde ne gorundugunu verir. Sahneyi kaydetmez.
# .\calistir_edit.ps1 -Gercek (Get-Location).Path -Sahne Assets/Scenes/AnaMenu.unity -Panel ayar|ana|harita|nasil|esc|kok -Cikti E:\ptz_out\edit\x [-Boyutlar "1920x1080,1280x720"] [-Onizleme] [-PanelAdi Ana] [-Esitleme]
param([string]$Gercek, [string]$Sahne = "Assets/Scenes/AnaMenu.unity", [string]$Panel = "ayar", [string]$Cikti = "E:\ptz_out\edit\x", [string]$Boyutlar = "1920x1080",
      [string]$Etiket = "e", [string]$PanelAdi = "Ana", [switch]$Onizleme, [switch]$Esitleme, [string]$Kopya = "E:\ptz_kopya")
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya }
Copy-Item (Join-Path $PSScriptRoot "EditGorunumTest.cs") (Join-Path $Kopya "Assets\Editor\EditGorunumTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
Get-ChildItem $Cikti -Filter *.jpg -ErrorAction SilentlyContinue | Remove-Item -Force
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "EditGorunumTest.Run", "-egOut", $Cikti, "-egSahne", $Sahne, "-egPanel", $Panel, "-egBoyutlar", $Boyutlar, "-egEtiket", $Etiket, "-egPanelAdi", $PanelAdi, "-logFile", (Join-Path $Cikti "log.txt"))
if ($Onizleme) { $argv += @("-egOnizleme", "1") }
$proc = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $proc.WaitForExit(900000)
if (-not $proc.HasExited) { $proc.Kill(); "ZAMAN ASIMI (unity kapatildi)" }
"unity cikis kodu: " + $proc.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 }
else { "sonuc.txt yok; log sonu:"; Get-Content (Join-Path $Cikti "log.txt") -Tail 40 }
