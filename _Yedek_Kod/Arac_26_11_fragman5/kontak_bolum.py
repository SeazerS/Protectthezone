# -*- coding: utf-8 -*-
# render karelerinden (f_%05d.jpg) bolum bolum kontak sayfasi: her kesitten adim aralikli kareler, serit kirpilir, zaman + etiket yazilir
# kullanim: python kontak_bolum.py <kare_klasoru> <cizelge.txt> <cikti_klasoru> [adim_kare=6] [en=640]
import sys, os
from PIL import Image, ImageDraw
kare, cizelge, cikti = sys.argv[1], sys.argv[2], sys.argv[3]
adim = int(sys.argv[4]) if len(sys.argv) > 4 else 6
en = int(sys.argv[5]) if len(sys.argv) > 5 else 640
os.makedirs(cikti, exist_ok=True)
FPS, BAR = 30, 138
satirlar = []
for l in open(cizelge, encoding="utf-8").read().splitlines():
    p = l.split()
    if len(p) >= 4 and p[0].replace(".", "").isdigit() and p[1].replace(".", "").isdigit():
        satirlar.append((float(p[0]), float(p[1]), p[2], p[3]))
# bolumler: ardisik kesitler ~ 16-20 kucuk resim olacak sekilde gruplanir
gruplar, simdi, say = [], [], 0
for t0, sure, tip, ad in satirlar:
    if tip == "siyah":
        continue
    n = max(1, int(round(sure * FPS / adim)))
    if say + n > 20 and simdi:
        gruplar.append(simdi); simdi, say = [], 0
    simdi.append((t0, sure, tip, ad)); say += n
if simdi:
    gruplar.append(simdi)
yuk = int(en * (1080 - 2 * BAR) / 1920)
for gi, g in enumerate(gruplar):
    resimler = []
    for t0, sure, tip, ad in g:
        k0 = int(round(t0 * FPS)); n = int(round(sure * FPS))
        for j in list(range(0, n, adim)) + ([n - 1] if (n - 1) % adim else []):
            yol = os.path.join(kare, "f_%05d.jpg" % (k0 + j))
            if not os.path.exists(yol):
                continue
            im = Image.open(yol).crop((0, BAR, 1920, 1080 - BAR)).resize((en, yuk), Image.LANCZOS)
            d = ImageDraw.Draw(im)
            d.rectangle([0, 0, 250, 16], fill=(0, 0, 0)); d.text((3, 2), "%.2f %s +%d" % ((k0 + j) / FPS, ad, j), fill=(255, 255, 0))
            resimler.append(im)
    c = 4; r = (len(resimler) + c - 1) // c
    L = Image.new("RGB", (en * c, yuk * r), (20, 20, 20))
    for i, im in enumerate(resimler):
        L.paste(im, ((i % c) * en, (i // c) * yuk))
    ad = "k%02d_%s_%s.jpg" % (gi, g[0][3], g[-1][3])
    L.save(os.path.join(cikti, ad), quality=85)
    print(ad, len(resimler), "kare", "%.1f-%.1f" % (g[0][0], g[-1][0] + g[-1][1]))
