# -*- coding: utf-8 -*-
# verilen gorselleri 3 sutunlu bir kontak sayfasina dizer (her biri 640 genislik, ustte dosya adi).
# python montaj.py <cikti.jpg> <gorsel1> <gorsel2> ...
import os, sys
from PIL import Image, ImageDraw

cikti, dosyalar = sys.argv[1], sys.argv[2:]
G = 640
sut = 3
hucre = []
for f in dosyalar:
    try:
        im = Image.open(f).convert("RGB")
    except Exception as e:
        print("acilamadi", f, e); continue
    h = int(im.height * G / im.width)
    hucre.append((os.path.basename(os.path.dirname(f)) + "/" + os.path.basename(f), im.resize((G, h))))
if not hucre:
    sys.exit("gorsel yok")
satir = (len(hucre) + sut - 1) // sut
yuk = max(h.size[1] for _, h in hucre) + 18
sayfa = Image.new("RGB", (sut * G, satir * yuk), (24, 24, 24))
d = ImageDraw.Draw(sayfa)
for i, (ad, im) in enumerate(hucre):
    x, y = (i % sut) * G, (i // sut) * yuk
    d.text((x + 4, y + 3), ad, fill=(255, 220, 80))
    sayfa.paste(im, (x, y + 16))
sayfa.save(cikti, quality=88)
print("yazildi", cikti, sayfa.size, len(hucre))
