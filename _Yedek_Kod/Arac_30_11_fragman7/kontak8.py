# -*- coding: utf-8 -*-
# cekim klasorunun kontak sayfasi: her <adim> karede bir, kesit (seg) adiyla. python kontak8.py <klasor> <cikti.jpg> [adim=15] [sutun=6] [en=400] [bas son]
import os, sys
from PIL import Image, ImageDraw
k, cikti = sys.argv[1], sys.argv[2]
adim = int(sys.argv[3]) if len(sys.argv) > 3 else 15
sutun = int(sys.argv[4]) if len(sys.argv) > 4 else 6
en = int(sys.argv[5]) if len(sys.argv) > 5 else 400
bas = int(sys.argv[6]) if len(sys.argv) > 6 else 0
son = int(sys.argv[7]) if len(sys.argv) > 7 else 10 ** 9
segler = []
for l in open(os.path.join(k, "olaylar.txt"), encoding="utf-8"):
    p = l.strip().split("|")
    if len(p) >= 3 and p[1] == "seg": segler.append((int(p[0]), p[2]))


def seg_ad(i):
    ad = "-"
    for kf, s in segler:
        if kf <= i: ad = s
    return ad


kareler = sorted(int(f[2:-4]) for f in os.listdir(k) if f.startswith("f_") and f.endswith(".jpg"))
kareler = [i for i in kareler if bas <= i <= son][::adim]
boy = int(en * 9 / 16)
satir = (len(kareler) + sutun - 1) // sutun
L = Image.new("RGB", (en * sutun, boy * satir), (12, 12, 12))
for n, i in enumerate(kareler):
    im = Image.open(os.path.join(k, "f_%05d.jpg" % i)).resize((en, boy))
    d = ImageDraw.Draw(im)
    d.rectangle([0, 0, en * 0.55, 15], fill=(0, 0, 0))
    d.text((3, 2), "%d  %s" % (i, seg_ad(i)), fill=(255, 255, 0))
    L.paste(im, ((n % sutun) * en, (n // sutun) * boy))
L.save(cikti, quality=85)
print("yazildi", cikti, len(kareler), "kare")
