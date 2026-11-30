# -*- coding: utf-8 -*-
# bir kaynak klasorunden verilen kare araligini sayfalar (olaylar.txt gerekmez). python sayfa8.py <klasor> <cikti.jpg> <bas> <son> <adim> [en sutun]
import os, sys
from PIL import Image, ImageDraw
k, cikti, bas, son, adim = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]), int(sys.argv[5])
en = int(sys.argv[6]) if len(sys.argv) > 6 else 320
sutun = int(sys.argv[7]) if len(sys.argv) > 7 else 8
kareler = list(range(bas, son + 1, adim))
boy = int(en * 9 / 16); satir = (len(kareler) + sutun - 1) // sutun
L = Image.new("RGB", (en * sutun, boy * satir), (12, 12, 12))
for n, i in enumerate(kareler):
    p = os.path.join(k, "f_%05d.jpg" % i)
    if not os.path.exists(p): p = os.path.join(k, "f_%04d.jpg" % i)
    if not os.path.exists(p): continue
    im = Image.open(p).resize((en, boy)); d = ImageDraw.Draw(im); d.rectangle([0, 0, 60, 14], fill=(0, 0, 0)); d.text((3, 2), str(i), fill=(255, 255, 0))
    L.paste(im, ((n % sutun) * en, (n // sutun) * boy))
L.save(cikti, quality=85)
print("yazildi", cikti, len(kareler))
