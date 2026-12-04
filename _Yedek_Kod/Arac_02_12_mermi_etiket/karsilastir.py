# -*- coding: utf-8 -*-
# once / sonra kareleri yan yana (sol eski, sag yeni). python karsilastir.py <cikti.jpg> <once1> <sonra1> [<once2> <sonra2> ...]
import sys
from PIL import Image, ImageDraw

cikti, yollar = sys.argv[1], sys.argv[2:]
G = 800
satirlar = []
for i in range(0, len(yollar), 2):
    a = Image.open(yollar[i]).convert("RGB")
    b = Image.open(yollar[i + 1]).convert("RGB")
    h = int(a.size[1] * G / a.size[0])
    satirlar.append((a.resize((G, h), Image.LANCZOS), b.resize((G, h), Image.LANCZOS)))
H = sum(s[0].size[1] + 8 for s in satirlar) + 32
sayfa = Image.new("RGB", (2 * G + 8, H), (12, 14, 16))
d = ImageDraw.Draw(sayfa)
d.text((10, 8), "ESKI", fill=(222, 72, 56))
d.text((G + 18, 8), "YENI", fill=(236, 228, 208))
y = 28
for a, b in satirlar:
    sayfa.paste(a, (0, y))
    sayfa.paste(b, (G + 8, y))
    y += a.size[1] + 8
sayfa.save(cikti, quality=90)
print(cikti, sayfa.size)
