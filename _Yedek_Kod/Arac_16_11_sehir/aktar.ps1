# Kopyada (E:\ptz_kopya) yeniden kurulan Sehir sahnesini ve uretilen varliklarini gercek projeye aktarir (16.11).
# Kodlar zaten gercek projede yazildi; buradan sadece sahne + uretilen varliklar gelir. Unity KAPALI olmali.
param([string]$Gercek = "C:\Users\saban\YenıOyun\Protectthezone\Protectthezone", [string]$Kopya = "E:\ptz_kopya")
$ErrorActionPreference = "Stop"
if (Get-Process Unity -ErrorAction SilentlyContinue) { throw "Unity acik, once kapat" }

$dosyalar = @("Assets\Scenes\SampleScene.unity")
foreach ($d in $dosyalar) {
    Copy-Item (Join-Path $Kopya $d) (Join-Path $Gercek $d) -Force
    "dosya: $d"
}
# uretilen varliklar: sahne klasoru (NavMesh, occlusion, atmosfer profilleri, tente mesh'leri), Sehir malzemeleri (polis lambasi),
# siper mesh'leri + kum torbasi
foreach ($k in @("Assets\Scenes\SampleScene", "Assets\Material\Sehir", "Assets\Prefab\Harita\Karantina\Uretilen")) {
    robocopy (Join-Path $Kopya $k) (Join-Path $Gercek $k) /E /NFL /NDL /NJH /NJS /R:1 /W:1 | Out-Null
    "klasor: $k (robocopy $LASTEXITCODE)"
}
"bitti"
