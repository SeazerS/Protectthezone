"""Kullanilmayan varliklari projenin DISINA tasir (geri alinabilir silme).
kullanim: python -I varlik_tasi.py <proje koku> <liste.txt> <hedef klasor> [--uygula]
liste: Assets/... yollari (satir basina bir). .meta dosyalari da tasinir; bosalan klasorler ve .meta'lari silinir.
"""
import os, shutil, sys

kok, liste, hedef = sys.argv[1], sys.argv[2], sys.argv[3]
uygula = "--uygula" in sys.argv
koru_on = ("Assets/Editor/", "Assets/Script/", "Assets/Resources/", "Assets/Settings/", "Assets/TextMesh Pro/", "Assets/Scenes/", "Assets/Data/")

yollar = [l.strip() for l in open(liste, encoding="utf-8-sig") if l.strip()]
yollar = [y for y in yollar if not y.startswith(koru_on) and "/Resources/" not in y]
tasinan, boyut, eksik = 0, 0, 0
klasorler = set()
for y in yollar:
    src = os.path.join(kok, y)
    if not os.path.exists(src):
        eksik += 1
        continue
    boyut += os.path.getsize(src)
    klasorler.add(os.path.dirname(y))
    for s in (src, src + ".meta"):
        if not os.path.exists(s):
            continue
        d = os.path.join(hedef, os.path.relpath(s, kok))
        if uygula:
            os.makedirs(os.path.dirname(d), exist_ok=True)
            shutil.move(s, d)
    tasinan += 1

# bosalan klasorleri (icinde sadece .meta kalan) derinden yukari sil
silinen_klasor = 0
if uygula:
    adaylar = sorted({k for k in klasorler}, key=lambda s: -s.count("/"))
    degisti = True
    while degisti:
        degisti = False
        for k in sorted(adaylar, key=lambda s: -s.count("/")):
            p = os.path.join(kok, k)
            if not os.path.isdir(p) or k in ("Assets",):
                continue
            kalan = [f for f in os.listdir(p) if not f.endswith(".meta")]
            if kalan:
                continue
            # sadece meta'lar kaldiysa klasor bos: meta'lari ve klasoru hedefe tasi
            for f in os.listdir(p):
                d = os.path.join(hedef, k, f)
                os.makedirs(os.path.dirname(d), exist_ok=True)
                shutil.move(os.path.join(p, f), d)
            os.rmdir(p)
            m = p + ".meta"
            if os.path.exists(m):
                d = os.path.join(hedef, k + ".meta")
                os.makedirs(os.path.dirname(d), exist_ok=True)
                shutil.move(m, d)
            silinen_klasor += 1
            ust = os.path.dirname(k)
            if ust and ust != "Assets" and ust not in adaylar:
                adaylar.append(ust)
            degisti = True
print(f"{'TASINDI' if uygula else 'PROVA'}: {tasinan} dosya, {boyut / 1048576:.0f} MB, eksik {eksik}, silinen bos klasor {silinen_klasor}")
