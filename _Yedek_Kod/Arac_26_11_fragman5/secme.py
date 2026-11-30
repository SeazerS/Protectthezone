# -*- coding: utf-8 -*-
# cizelgeden etiket + oran (0..1) ile render karesi secer, tek sayfa: python secme.py <kare> <cizelge> <cikti> etiket:oran ...
import sys, os
from PIL import Image, ImageDraw
kare, cizelge, cikti = sys.argv[1:4]
FPS, BAR = 30, 138
sh = {}
for l in open(cizelge, encoding="utf-8-sig").read().splitlines():
    p = l.split()
    if len(p) >= 4 and p[0].replace(".", "").isdigit() and p[1].replace(".", "").isdigit():
        sh[p[3]] = (float(p[0]), float(p[1]))
secim = []
for a in sys.argv[4:]:
    e, o = a.split(":")
    t0, s = sh[e]
    secim.append((e, int(round((t0 + s * float(o)) * FPS))))
en = 640; yuk = int(en * (1080 - 2 * BAR) / 1920)
c = 3; r = (len(secim) + c - 1) // c
L = Image.new("RGB", (en * c, yuk * r), (16, 16, 16))
d = ImageDraw.Draw(L)
for i, (e, k) in enumerate(secim):
    im = Image.open(os.path.join(kare, "f_%05d.jpg" % k)).crop((0, BAR, 1920, 1080 - BAR)).resize((en, yuk), Image.LANCZOS)
    x, y = (i % c) * en, (i // c) * yuk
    L.paste(im, (x, y)); d.rectangle([x, y, x + 200, y + 14], fill=(0, 0, 0)); d.text((x + 3, y + 2), "%s %.2f" % (e, k / FPS), fill=(255, 255, 0))
L.save(cikti, quality=88)
print(cikti, len(secim))
