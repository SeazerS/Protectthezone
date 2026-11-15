import sys, os, glob
from PIL import Image, ImageDraw

# kullanim: montaj.py <klasor> <onek> <cikti.jpg> <bas> <son> <adim> [sutun] [genislik]
kl, onek, cikti = sys.argv[1], sys.argv[2], sys.argv[3]
bas, son, adim = int(sys.argv[4]), int(sys.argv[5]), int(sys.argv[6])
sutun = int(sys.argv[7]) if len(sys.argv) > 7 else 4
gen = int(sys.argv[8]) if len(sys.argv) > 8 else 480
kareler = []
for i in range(bas, son + 1, adim):
    p = os.path.join(kl, f"{onek}_{i:05d}.jpg")
    if os.path.exists(p):
        kareler.append((i, p))
if not kareler:
    print("kare yok"); sys.exit(1)
im0 = Image.open(kareler[0][1])
yuk = int(gen * im0.height / im0.width)
satir = (len(kareler) + sutun - 1) // sutun
m = Image.new("RGB", (sutun * gen, satir * yuk), (0, 0, 0))
d = ImageDraw.Draw(m)
for k, (i, p) in enumerate(kareler):
    im = Image.open(p).resize((gen, yuk), Image.LANCZOS)
    x, y = (k % sutun) * gen, (k // sutun) * yuk
    m.paste(im, (x, y))
    d.text((x + 6, y + 4), str(i), fill=(255, 255, 0))
m.save(cikti, quality=90)
print(cikti, len(kareler))
