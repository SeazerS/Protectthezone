# -*- coding: utf-8 -*-
# verilen kare numaralarindan sayfa: python sayfa.py <klasor> <cikti.jpg> <sutun> <en> n1 n2 n3 ...  (n: sayi ya da a-b/adim)
import sys, os
from PIL import Image, ImageDraw
kl, cikti, sutun, en = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
nolar = []
for a in sys.argv[5:]:
    if "-" in a:
        ab, _, adim = a.partition("/")
        x, y = ab.split("-")
        nolar += list(range(int(x), int(y) + 1, int(adim or 10)))
    else:
        nolar.append(int(a))
boy = int(en * 9 / 16)
r = (len(nolar) + sutun - 1) // sutun
L = Image.new("RGB", (en * sutun, boy * r), (16, 16, 16))
d = ImageDraw.Draw(L)
for i, n in enumerate(nolar):
    yol = os.path.join(kl, "f_%05d.jpg" % n)
    if not os.path.exists(yol):
        continue
    im = Image.open(yol).resize((en, boy))
    x, y = (i % sutun) * en, (i // sutun) * boy
    L.paste(im, (x, y))
    d.rectangle([x, y, x + 60, y + 14], fill=(0, 0, 0)); d.text((x + 3, y + 2), str(n), fill=(255, 255, 0))
L.save(cikti, quality=86)
print(cikti, len(nolar))
