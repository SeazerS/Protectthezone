# -*- coding: utf-8 -*-
# render edilmis karelerden bolum bolum kontak: her kesitten 3 kare (bas+4, orta, son-4), kesit adi ve saniyesiyle.
# python kontak7.py <kare klasoru> <cizelge.txt> <cikti_onek> [bas_sn son_sn]   -> <cikti_onek>.jpg
import os, sys
from PIL import Image, ImageDraw
kare, cizelge, onek = sys.argv[1], sys.argv[2], sys.argv[3]
bas_sn = float(sys.argv[4]) if len(sys.argv) > 4 else 0.0
son_sn = float(sys.argv[5]) if len(sys.argv) > 5 else 1e9
FPS = 30
kesitler = []
for l in open(cizelge, encoding="utf-8"):
    p = l.split()
    if len(p) >= 4 and p[0].replace(".", "").isdigit() and p[1].replace(".", "").isdigit():
        t0, sure, tip, ad = float(p[0]), float(p[1]), p[2], p[3]
        if bas_sn <= t0 < son_sn:
            kesitler.append((t0, sure, tip, ad))
en, sutun = 420, 6
boy = int(en * 9 / 16)
hucreler = []
for t0, sure, tip, ad in kesitler:
    k0, n = int(round(t0 * FPS)), int(round(sure * FPS))
    secim = [k0 + min(4, n - 1), k0 + n // 2, k0 + max(0, n - 5)] if n > 12 else [k0, k0 + n // 2]
    for k in secim:
        hucreler.append((k, "%.1f %s +%d" % (t0, ad, k - k0)))
satir = (len(hucreler) + sutun - 1) // sutun
L = Image.new("RGB", (en * sutun, boy * satir), (12, 12, 12))
for i, (k, etiket) in enumerate(hucreler):
    yol = os.path.join(kare, "f_%05d.jpg" % k)
    if not os.path.exists(yol): continue
    im = Image.open(yol).resize((en, boy))
    d = ImageDraw.Draw(im); d.rectangle([0, 0, en * 0.6, 15], fill=(0, 0, 0)); d.text((3, 2), etiket, fill=(255, 255, 0))
    L.paste(im, ((i % sutun) * en, (i // sutun) * boy))
L.save(onek + ".jpg", quality=85)
print("yazildi", onek + ".jpg", len(hucreler), "kare")
