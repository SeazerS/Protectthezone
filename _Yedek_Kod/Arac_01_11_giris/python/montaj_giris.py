import sys, os, glob
from PIL import Image, ImageDraw, ImageFont

# kullanim: montaj_giris.py <cikti.jpg> <sutun> <genislik> <png1> <png2> ...
cikti, sutun, genislik = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
dosyalar = sys.argv[4:]
resimler = []
for d in dosyalar:
    im = Image.open(d).convert('RGB')
    oran = genislik / im.width
    im = im.resize((genislik, int(im.height * oran)), Image.LANCZOS)
    cizim = ImageDraw.Draw(im)
    ad = os.path.splitext(os.path.basename(d))[0]
    cizim.rectangle([0, 0, 8 + 7 * len(ad), 18], fill=(0, 0, 0))
    cizim.text((4, 3), ad, fill=(255, 220, 120))
    resimler.append(im)
satir = (len(resimler) + sutun - 1) // sutun
h = resimler[0].height
sayfa = Image.new('RGB', (sutun * genislik, satir * h), (20, 20, 20))
for i, im in enumerate(resimler):
    sayfa.paste(im, ((i % sutun) * genislik, (i // sutun) * h))
sayfa.save(cikti, quality=88)
print(cikti, sayfa.size)
