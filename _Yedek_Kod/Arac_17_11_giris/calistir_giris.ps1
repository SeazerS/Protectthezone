# 17.11 giris sinematigi gorunum testi (kopyada, sessiz):
#   .\calistir_giris.ps1 -Gercek (Get-Location).Path -Cikti E:\ptz_out\giris\k_orta -Sahne KarantinaSokagi -Zorluk 1 -Kural 0 [-Esitleme] [-Zamanlar "1.2,2.8"] [-G 1920 -Y 1080]
# Zorluk: 0 KOLAY 1 ORTA 2 ZOR 3 KABUS; Kural bayraklari: 1 YALNIZ, 2 KITLIK, 4 CEVIK SURU, 8 CAM JENERATOR; Sahne: KarantinaSokagi | SampleScene
param([string]$Gercek, [string]$Kopya = "E:\ptz_kopya", [string]$Cikti = "E:\ptz_out\giris\x", [string]$Sahne = "KarantinaSokagi",
      [int]$Zorluk = 1, [int]$Kural = 0, [string]$Zamanlar = "", [int]$G = 1920, [int]$Y = 1080, [string]$Etiket = "g", [double]$Atla = -1, [switch]$Esitleme)
$ErrorActionPreference = "Stop"
$u = "C:\Program Files\Unity\Hub\Editor\2022.3.59f1\Editor\Unity.exe"
if ($Esitleme) { & (Join-Path $PSScriptRoot "..\Arac_16_11_menu\esitle.ps1") -Gercek $Gercek -Kopya $Kopya }
Copy-Item (Join-Path $PSScriptRoot "GirisGorunumTest.cs") (Join-Path $Kopya "Assets\Editor\GirisGorunumTest.cs") -Force
New-Item -ItemType Directory -Force $Cikti | Out-Null
$yol = if ($Sahne -eq "SampleScene") { "Assets/Scenes/SampleScene.unity" } else { "Assets/Scenes/KarantinaSokagi.unity" }
$argv = @("-batchmode", "-projectPath", $Kopya, "-executeMethod", "GirisGorunumTest.Run", "-ggOut", $Cikti, "-ggSahne", $yol, "-ggZorluk", $Zorluk, "-ggKural", $Kural,
          "-ggG", $G, "-ggY", $Y, "-ggEtiket", $Etiket, "-logFile", (Join-Path $Cikti "log.txt"))
if ($Zamanlar -ne "") { $argv += @("-ggZamanlar", $Zamanlar) }
if ($Atla -ge 0) { $argv += @("-ggAtla", $Atla.ToString([Globalization.CultureInfo]::InvariantCulture)) }
$proc = Start-Process -FilePath $u -ArgumentList $argv -PassThru -WindowStyle Hidden
$null = $proc.WaitForExit(900000)
if (-not $proc.HasExited) { $proc.Kill(); "ZAMAN ASIMI (unity kapatildi)" }
"unity cikis kodu: " + $proc.ExitCode
if (Test-Path (Join-Path $Cikti "sonuc.txt")) { Get-Content (Join-Path $Cikti "sonuc.txt") -Encoding UTF8 | Select-Object -Last 40 }
else { "sonuc.txt yok; log sonu:"; Get-Content (Join-Path $Cikti "log.txt") -Tail 60 }
