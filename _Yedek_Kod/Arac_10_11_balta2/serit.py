# kare kare goruntulerden film seridi: python serit.py <klasor> <onek> <cikti.png> [sutun] [adim] [genislik]
import os, sys, glob
from PIL import Image, ImageDraw

klasor, onek, cikti = sys.argv[1], sys.argv[2], sys.argv[3]
sutun = int(sys.argv[4]) if len(sys.argv) > 4 else 4
adim = int(sys.argv[5]) if len(sys.argv) > 5 else 1
gen = int(sys.argv[6]) if len(sys.argv) > 6 else 400
dosyalar = sorted(glob.glob(os.path.join(klasor, onek + "_*.png")))[::adim]
if not dosyalar:
    print("yok", onek); sys.exit(1)
ilk = Image.open(dosyalar[0])
yuk = int(gen * ilk.height / ilk.width)
satir = (len(dosyalar) + sutun - 1) // sutun
out = Image.new("RGB", (sutun * gen, satir * yuk), (20, 20, 20))
for i, d in enumerate(dosyalar):
    im = Image.open(d).convert("RGB").resize((gen, yuk), Image.LANCZOS)
    c = ImageDraw.Draw(im)
    c.text((6, 4), os.path.basename(d)[:-4], fill=(255, 255, 0))
    out.paste(im, ((i % sutun) * gen, (i // sutun) * yuk))
out.save(cikti)
print("serit", cikti, len(dosyalar))
