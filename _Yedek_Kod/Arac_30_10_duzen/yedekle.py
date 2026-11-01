"""Gercek projede degisecek dosyalarin ESKI halini _Yedek_Kod/once_dosya_duzeni altina kopyalar + MD5 listesi.
Kullanim: python yedekle.py <proje_koku>"""
import hashlib, os, shutil, sys

kok = sys.argv[1]
hedef = os.path.join(kok, "_Yedek_Kod", "once_dosya_duzeni")
os.makedirs(hedef, exist_ok=True)

DOSYALAR = [
    "Assets/Script/StageData.cs", "Assets/Script/GameManager.cs", "Assets/Script/BossZombi.cs", "Assets/Script/Health.cs",
    "Assets/Script/GranatePoint.cs", "Assets/Script/MermiPoint.cs", "Assets/Script/SavunmaIsaretleri.cs",
    "Assets/Editor/DengeKurulum.cs", "Assets/Editor/EnesBabaKurulum.cs", "Assets/Editor/OyunMenuKurulumu.cs",
    "Assets/Editor/OyunBakimKurulumu.cs", "Assets/Editor/KaydiriciOnarim.cs",
    "Assets/KarantinaSokagi/Editor/KarantinaKurulum.cs", "Assets/KarantinaSokagi/Editor/KarantinaSahne.cs",
    "Assets/KarantinaSokagi/Editor/SehirSahne.cs", "Assets/KarantinaSokagi/Editor/KarantinaCephe.cs",
    "Assets/KarantinaSokagi/Editor/KarantinaAtmosfer.cs", "Assets/KarantinaSokagi/Editor/KarantinaIceAktarma.cs",
    "Assets/KarantinaSokagi/Editor/KarantinaSes.cs", "Assets/KarantinaSokagi/Editor/kurulum.json",
    "Assets/Data/Stage_1.asset", "Assets/Data/Stage_2.asset", "Assets/Data/Stage_3.asset", "Assets/Data/Stage_4.asset",
    "Assets/Data/Stage_5.asset", "Assets/Data/Denge_Tablosu.txt",
    "Assets/Scenes/SampleScene.unity", "Assets/Scenes/AnaMenu.unity", "Assets/KarantinaSokagi/KarantinaSokagi.unity",
    "ProjectSettings/EditorBuildSettings.asset",
    "Assets/Houses_Pack/Textures/House_1.psd.meta", "Assets/Houses_Pack/Textures/House_3.psd.meta", "Assets/Houses_Pack/Textures/House_4.psd.meta",
]
for ad in ("UI_Circle_Faded", "UI_Circle_Bevel_Base", "UI_Icon_Jump", "UI_Icon_Look", "UI_Icon_Move", "UI_Icon_Sprint"):
    DOSYALAR.append("Assets/StarterAssets/Mobile/UI/%s.png.meta" % ad)
# DengeKurulum zombi / silah prefablarina da yazar (ayni degerler; yine de eskisi saklansin)
for klasor in ("Assets/Prefab/Zombies", "Assets/Prefab/Weapons"):
    for f in sorted(os.listdir(os.path.join(kok, klasor))):
        if f.endswith(".prefab"):
            DOSYALAR.append(klasor + "/" + f)

satirlar = []
for rel in DOSYALAR:
    kaynak = os.path.join(kok, rel.replace("/", os.sep))
    if not os.path.exists(kaynak):
        print("YOK:", rel)
        continue
    yol = os.path.join(hedef, rel.replace("/", os.sep))
    os.makedirs(os.path.dirname(yol), exist_ok=True)
    shutil.copy2(kaynak, yol)
    satirlar.append("%s  %s" % (hashlib.md5(open(kaynak, "rb").read()).hexdigest(), rel))
open(os.path.join(hedef, "MD5_liste.txt"), "w", encoding="utf-8").write("\n".join(satirlar) + "\n")
print("yedeklenen dosya:", len(satirlar), " ->", hedef)
