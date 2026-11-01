# Onizleme PNG'lerinden etiketli izgara (kontrol icin). Kullanim: montaj.py <klasor> <desen> <cikti> [sutun] [genislik]
import sys, glob, os
from PIL import Image, ImageDraw

klasor, desen, cikti = sys.argv[1], sys.argv[2], sys.argv[3]
sutun = int(sys.argv[4]) if len(sys.argv) > 4 else 3
G = int(sys.argv[5]) if len(sys.argv) > 5 else 620
dosyalar = sorted(glob.glob(os.path.join(klasor, desen)))
ilk = Image.open(dosyalar[0])
Y = int(G * ilk.height / ilk.width)
satir = (len(dosyalar) + sutun - 1) // sutun
s = Image.new('RGB', (sutun * G, satir * (Y + 18)), (15, 15, 18))
d = ImageDraw.Draw(s)
for i, p in enumerate(dosyalar):
    im = Image.open(p).convert('RGB').resize((G, Y))
    x, y = (i % sutun) * G, (i // sutun) * (Y + 18)
    s.paste(im, (x, y + 18))
    d.text((x + 4, y + 3), os.path.basename(p), fill=(235, 235, 235))
s.save(cikti)
print(cikti, len(dosyalar))
