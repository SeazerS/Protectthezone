"""Doku ice aktarma ayarlari (.meta) - bellek / yukleme iyilestirmesi. Yalniz asagidaki dosyalara dokunur:
  1) Assets/Houses_Pack/Textures/House_1/3/4.psd : Standalone ezmesi 'sikistirmasiz' (21 MB / doku) -> CompressedHQ (BC7, ~5 MB)
  2) Assets/StarterAssets/Mobile/UI/*.png        : mobil ekran kontrolu simgeleri (2048 / 1024 sikistirmasiz) -> 256 sikistirilmis
Kullanim: python doku_ayar.py <proje_koku> [--geri]   (--geri: eski degerleri yazar; ilk calistirmada doku_ayar_yedek.json olusur)"""
import json, os, re, sys

kok = sys.argv[1]
geri = "--geri" in sys.argv
A = os.path.join(kok, "Assets")
yedek_yol = os.path.join(kok, "_Yedek_Kod", "doku_ayar_yedek.json") if os.path.isdir(os.path.join(kok, "_Yedek_Kod")) else "doku_ayar_yedek.json"

HEDEFLER = {
    "Houses_Pack/Textures/House_1.psd": dict(platform="Standalone", textureCompression=2, maxTextureSize=2048),
    "Houses_Pack/Textures/House_3.psd": dict(platform="Standalone", textureCompression=2, maxTextureSize=2048),
    "Houses_Pack/Textures/House_4.psd": dict(platform="Standalone", textureCompression=2, maxTextureSize=2048),
}
for ad in ("UI_Circle_Faded", "UI_Circle_Bevel_Base", "UI_Icon_Jump", "UI_Icon_Look", "UI_Icon_Move", "UI_Icon_Sprint"):
    HEDEFLER["StarterAssets/Mobile/UI/%s.png" % ad] = dict(platform="DefaultTexturePlatform", textureCompression=1, maxTextureSize=256)


def platform_blogu(metin, platform):
    """settings: altindaki platformSettings listesinde buildTarget=platform olan blogun (baslangic, bitis) konumu."""
    bul = list(re.finditer(r"^  - serializedVersion: \d+\n    buildTarget: " + platform + r"\n(?:    .*\n)+", metin, re.M))
    return (bul[0].start(), bul[0].end()) if bul else None


yedek = json.load(open(yedek_yol)) if os.path.exists(yedek_yol) else {}
degisen = 0
for rel, ayar in HEDEFLER.items():
    yol = os.path.join(A, rel.replace("/", os.sep)) + ".meta"
    if not os.path.exists(yol):
        print("YOK:", rel)
        continue
    metin = open(yol, encoding="utf-8").read()
    blok = platform_blogu(metin, ayar["platform"])
    if not blok:
        print("platform blogu yok:", rel, ayar["platform"])
        continue
    b = metin[blok[0]:blok[1]]
    eski = {"maxTextureSize": re.search(r"maxTextureSize: (\d+)", b).group(1), "textureCompression": re.search(r"textureCompression: (\d+)", b).group(1),
            "overridden": re.search(r"overridden: (\d)", b).group(1), "textureFormat": re.search(r"textureFormat: (-?\d+)", b).group(1)}
    if not geri:
        yedek.setdefault(rel, eski)
        yeni_b = re.sub(r"maxTextureSize: \d+", "maxTextureSize: %d" % ayar["maxTextureSize"], b)
        yeni_b = re.sub(r"textureCompression: \d+", "textureCompression: %d" % ayar["textureCompression"], yeni_b)
        yeni_b = re.sub(r"textureFormat: -?\d+", "textureFormat: -1", yeni_b)   # otomatik bicim (sikistirma ayari gecerli olsun)
        # Varsayilan platform girdisinde 'overridden' hep 0 kalir; Standalone ezmesinde 1 olmali.
        yeni_b = re.sub(r"overridden: \d", "overridden: %d" % (0 if ayar["platform"] == "DefaultTexturePlatform" else 1), yeni_b)
    else:
        e = yedek[rel]
        yeni_b = re.sub(r"maxTextureSize: \d+", "maxTextureSize: " + e["maxTextureSize"], b)
        yeni_b = re.sub(r"textureCompression: \d+", "textureCompression: " + e["textureCompression"], yeni_b)
        yeni_b = re.sub(r"textureFormat: -?\d+", "textureFormat: " + e["textureFormat"], yeni_b)
        yeni_b = re.sub(r"overridden: \d", "overridden: " + e["overridden"], yeni_b)
    if yeni_b != b:
        open(yol, "w", encoding="utf-8", newline="").write(metin[:blok[0]] + yeni_b + metin[blok[1]:])
        degisen += 1
        print(("geri alindi" if geri else "ayarlandi"), rel, eski if not geri else "")
if not geri:
    json.dump(yedek, open(yedek_yol, "w"), indent=1)
print("degisen meta:", degisen)
