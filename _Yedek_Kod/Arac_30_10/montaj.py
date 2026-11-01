# Klasordeki tNNNN.png karelerini etiketli tabloya dizer. Kullanim: montaj.py <klasor> <cikti.png> [sutun] [genislik]
import sys, os, glob
from PIL import Image, ImageDraw

klasor, cikti = sys.argv[1], sys.argv[2]
sutun = int(sys.argv[3]) if len(sys.argv) > 3 else 4
gen = int(sys.argv[4]) if len(sys.argv) > 4 else 640
dosyalar = sorted(glob.glob(os.path.join(klasor, "t*.png")))
ilk = Image.open(dosyalar[0])
yuk = int(ilk.height * gen / ilk.width)
satir = (len(dosyalar) + sutun - 1) // sutun
tablo = Image.new("RGB", (sutun * gen, satir * yuk), (0, 0, 0))
ciz = ImageDraw.Draw(tablo)
for i, d in enumerate(dosyalar):
    x, y = (i % sutun) * gen, (i // sutun) * yuk
    tablo.paste(Image.open(d).convert("RGB").resize((gen, yuk)), (x, y))
    ad = os.path.basename(d)[1:-4]
    ciz.rectangle([x, y, x + 70, y + 22], fill=(0, 0, 0))
    ciz.text((x + 6, y + 5), "t=%s" % ad, fill=(255, 200, 40))
tablo.save(cikti)
print(cikti, tablo.size)
