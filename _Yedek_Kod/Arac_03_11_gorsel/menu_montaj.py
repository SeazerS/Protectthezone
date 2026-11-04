import sys, glob, os
from PIL import Image, ImageDraw

klasor, cikti = sys.argv[1], sys.argv[2]
dosyalar = sorted(glob.glob(os.path.join(klasor, "menu_*.jpg")))
kutu = (100, 40, 1000, 480)
w, h = (kutu[2] - kutu[0]) // 2, (kutu[3] - kutu[1]) // 2
sutun = 2
satir = (len(dosyalar) + sutun - 1) // sutun
m = Image.new("RGB", (w * sutun, h * satir), (0, 0, 0))
d = ImageDraw.Draw(m)
for i, f in enumerate(dosyalar):
    im = Image.open(f).crop(kutu).resize((w, h))
    x, y = (i % sutun) * w, (i // sutun) * h
    m.paste(im, (x, y))
    d.text((x + 6, y + 4), os.path.basename(f)[5:-4], fill=(0, 255, 0))
m.save(cikti, quality=88)
print(cikti)
