"""Kutu noktalari haritasi: NavMesh uzerinde mermi / saglik kiti / bomba noktalari, zombi kapilari, savunma ve baslangic.
Kullanim: python harita_ciz.py <dokum.txt> <cikti_klasoru> <on_ek>   (navmesh json'lari dokum ile ayni klasorde)"""
import json, os, re, sys
from PIL import Image, ImageDraw, ImageFont

dokum, cikti, on_ek = sys.argv[1], sys.argv[2], sys.argv[3]
metin = open(dokum, encoding="utf-8-sig").read()
NUM = r"(-?\d+(?:[.,]\d+)?)"
VEC = re.compile(r"\(" + NUM + r", " + NUM + r", " + NUM + r"\)")

def sayi(s):
    return float(s.replace(",", "."))

bolumler = re.split(r"^==== ", metin, flags=re.M)[1:]
renkler = {"MermiPoint": (255, 150, 30), "HealBoxPoint": (60, 220, 90), "GranateBoxPoint": (240, 60, 60)}
adlar = {"MermiPoint": "Mermi", "HealBoxPoint": "Saglik kiti", "GranateBoxPoint": "Bomba"}
font = ImageFont.load_default()

for b in bolumler:
    sahne = b.split("\n", 1)[0].strip()
    ad = os.path.splitext(os.path.basename(sahne))[0]
    veri = {}
    mevcut = None
    for satir in b.split("\n")[1:]:
        m = re.match(r"-- (\w+) \(", satir)
        if m:
            mevcut = m.group(1)
            veri[mevcut] = []
            continue
        v = VEC.search(satir)
        if v and mevcut and (satir.startswith("   ")):
            veri[mevcut].append((sayi(v.group(1)), sayi(v.group(3))))
        if satir.startswith("Oyuncu:"):
            v = VEC.search(satir)
            veri["Oyuncu"] = [(sayi(v.group(1)), sayi(v.group(3)))]
    nm_yol = os.path.join(os.path.dirname(dokum), os.path.splitext(os.path.basename(dokum))[0] + "_" + ad + "_navmesh.json")
    nm = json.load(open(nm_yol))
    v = nm["v"]
    noktalar = [(v[i], v[i + 1]) for i in range(0, len(v), 2)]
    idx = nm["i"]
    xs = [p[0] for p in noktalar]; zs = [p[1] for p in noktalar]
    xmin, xmax, zmin, zmax = min(xs) - 8, max(xs) + 8, min(zs) - 8, max(zs) + 8
    olcek = min(1000 / (xmax - xmin), 1100 / (zmax - zmin))
    W, H = int((xmax - xmin) * olcek), int((zmax - zmin) * olcek)
    im = Image.new("RGB", (W, H + 70), (24, 26, 30))
    d = ImageDraw.Draw(im)

    def P(x, z):
        return ((x - xmin) * olcek, (zmax - z) * olcek)   # kuzey (+z) yukari

    for i in range(0, len(idx), 3):
        t = [P(*noktalar[idx[i + k]]) for k in range(3)]
        d.polygon(t, fill=(70, 76, 84), outline=(84, 90, 98))
    # 25 m izgara
    for gx in range(int(xmin // 25) * 25, int(xmax) + 1, 25):
        d.line([P(gx, zmin), P(gx, zmax)], fill=(40, 44, 50))
    for gz in range(int(zmin // 25) * 25, int(zmax) + 1, 25):
        d.line([P(xmin, gz), P(xmax, gz)], fill=(40, 44, 50))
    for anahtar in ("MermiPoint", "HealBoxPoint", "GranateBoxPoint"):
        r = {"MermiPoint": 5, "HealBoxPoint": 6, "GranateBoxPoint": 5}[anahtar]
        for (x, z) in veri.get(anahtar, []):
            cx, cy = P(x, z)
            if anahtar == "MermiPoint":
                d.rectangle([cx - r, cy - r, cx + r, cy + r], fill=renkler[anahtar], outline=(0, 0, 0))
            elif anahtar == "HealBoxPoint":
                d.rectangle([cx - 2, cy - r - 2, cx + 2, cy + r + 2], fill=renkler[anahtar], outline=(0, 0, 0))
                d.rectangle([cx - r - 2, cy - 2, cx + r + 2, cy + 2], fill=renkler[anahtar], outline=(0, 0, 0))
            else:
                d.ellipse([cx - r - 1, cy - r - 1, cx + r + 1, cy + r + 1], fill=renkler[anahtar], outline=(0, 0, 0))
    for (x, z) in veri.get("EnemySpawnPoint", []):
        cx, cy = P(x, z)
        d.polygon([(cx, cy - 8), (cx - 7, cy + 6), (cx + 7, cy + 6)], fill=(170, 80, 230), outline=(255, 255, 255))
    for (x, z) in veri.get("EnemyAttackPoint", []):
        cx, cy = P(x, z)
        d.ellipse([cx - 8, cy - 8, cx + 8, cy + 8], outline=(80, 160, 255), width=3)
    for (x, z) in veri.get("Oyuncu", []):
        cx, cy = P(x, z)
        d.ellipse([cx - 5, cy - 5, cx + 5, cy + 5], fill=(255, 255, 255), outline=(0, 0, 0))
    y = H + 8
    d.text((10, y), "%s  (kuzey yukari, izgara 25 m)   %s" % (ad, on_ek), fill=(235, 235, 235), font=font)
    x = 10
    for anahtar in ("MermiPoint", "HealBoxPoint", "GranateBoxPoint"):
        d.rectangle([x, y + 22, x + 12, y + 34], fill=renkler[anahtar])
        d.text((x + 18, y + 24), "%s (%d)" % (adlar[anahtar], len(veri.get(anahtar, []))), fill=(235, 235, 235), font=font)
        x += 130
    d.polygon([(x + 6, y + 21), (x, y + 34), (x + 12, y + 34)], fill=(170, 80, 230))
    d.text((x + 18, y + 24), "Zombi kapisi", fill=(235, 235, 235), font=font)
    x += 110
    d.ellipse([x, y + 22, x + 13, y + 35], outline=(80, 160, 255), width=3)
    d.text((x + 18, y + 24), "Savunma", fill=(235, 235, 235), font=font)
    x += 80
    d.ellipse([x, y + 22, x + 12, y + 34], fill=(255, 255, 255))
    d.text((x + 18, y + 24), "Baslangic", fill=(235, 235, 235), font=font)
    os.makedirs(cikti, exist_ok=True)
    im.save(os.path.join(cikti, "kutu_noktalari_%s_%s.png" % (ad, on_ek)))
    print("yazildi", ad, W, H)
