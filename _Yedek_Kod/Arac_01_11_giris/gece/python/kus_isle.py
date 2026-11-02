import sys, re
from PIL import Image, ImageDraw, ImageEnhance
# kus_isle.py <klasor>  -> kus_isli.jpg (lamba sari, isik turuncu, arac mavi kutu, yol camgobegi, hedef kirmizi, 10 m izgara)
d = sys.argv[1]
satirlar = open(d + "/dokum.txt", encoding="utf-8").read().splitlines()
xmin, zmin, xmax, zmax = map(float, satirlar[0].split()[1:5])
im = Image.open(d + "/kus.png").convert("RGB")
im = ImageEnhance.Brightness(im).enhance(1.6)
W, H = im.size
dr = ImageDraw.Draw(im)
def P(x, z):
    return ((x - xmin) / (xmax - xmin) * W, (zmax - z) / (zmax - zmin) * H)
def v3(s):
    a = s.split()
    return float(a[0]), float(a[1]), float(a[2])
# izgara
import math
for x in range(int(math.ceil(xmin / 10) * 10), int(xmax) + 1, 10):
    dr.line([P(x, zmin), P(x, zmax)], fill=(70, 70, 70), width=1)
    dr.text((P(x, zmax)[0] + 2, 2), str(x), fill=(200, 200, 200))
for z in range(int(math.ceil(zmin / 10) * 10), int(zmax) + 1, 10):
    dr.line([P(xmin, z), P(xmax, z)], fill=(70, 70, 70), width=1)
    dr.text((2, P(xmin, z)[1] + 2), str(z), fill=(200, 200, 200))
for s in satirlar:
    if s.startswith("YOL"):
        pts = [v3(p) for p in s[4:].split(" > ")]
        dr.line([P(p[0], p[2]) for p in pts], fill=(0, 255, 255), width=3)
    elif s.startswith("LAMBA"):
        x, y, z = v3(s[6:].split("|")[0])
        c = P(x, z); dr.ellipse([c[0] - 7, c[1] - 7, c[0] + 7, c[1] + 7], outline=(255, 230, 0), width=3)
    elif s.startswith("ISIK") and "lamba=False" in s:
        x, y, z = v3(s[5:].split("|")[0])
        c = P(x, z); dr.ellipse([c[0] - 6, c[1] - 6, c[0] + 6, c[1] + 6], fill=(255, 120, 0))
        dr.text((c[0] + 8, c[1] - 6), s.split("|")[1].split()[0].split("/")[-1], fill=(255, 160, 60))
    elif s.startswith("ARAC"):
        m = re.match(r"ARAC (\S+ \S+ \S+) boy=(\S+ \S+ \S+)", s)
        x, y, z = v3(m.group(1)); bx, by, bz = v3(m.group(2))
        dr.rectangle([P(x - bx / 2, z + bz / 2), P(x + bx / 2, z - bz / 2)], outline=(80, 160, 255), width=3)
    elif s.startswith("HEDEF"):
        x, y, z = v3(s[6:])
        c = P(x, z); dr.rectangle([c[0] - 9, c[1] - 9, c[0] + 9, c[1] + 9], outline=(255, 0, 0), width=4)
im.save(d + "/kus_isli.jpg", quality=88)
print(W, H)
