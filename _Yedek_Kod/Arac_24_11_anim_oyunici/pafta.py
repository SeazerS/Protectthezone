# kareleri paftaya diz (goz kontrolu icin): python pafta.py <kare klasoru> <onek> <cikti.jpg> [sutun] [genislik]
import sys, os, glob
from PIL import Image, ImageDraw
klasor, onek, cikti = sys.argv[1], sys.argv[2], sys.argv[3]
sutun = int(sys.argv[4]) if len(sys.argv) > 4 else 3
gen = int(sys.argv[5]) if len(sys.argv) > 5 else 640
dosyalar = sorted(glob.glob(os.path.join(klasor, onek + "*.jpg")))
if not dosyalar: raise SystemExit("kare yok: " + onek)
yuk = gen * 9 // 16
satir = (len(dosyalar) + sutun - 1) // sutun
p = Image.new("RGB", (sutun * gen, satir * (yuk + 22)), (12, 12, 14))
d = ImageDraw.Draw(p)
for i, f in enumerate(dosyalar):
    im = Image.open(f).convert("RGB").resize((gen, yuk))
    x, y = (i % sutun) * gen, (i // sutun) * (yuk + 22)
    p.paste(im, (x, y + 22))
    d.text((x + 6, y + 4), os.path.basename(f)[:-4], fill=(255, 190, 60))
p.save(cikti, quality=86)
print(cikti, len(dosyalar))
