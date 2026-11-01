# Uretilen dokularin kontak sayfasi (seffaflar dama zemin ustunde).
import sys, glob, os
from PIL import Image, ImageDraw, ImageFont

klasor, cikti = sys.argv[1], sys.argv[2]
dosyalar = sorted(glob.glob(os.path.join(klasor, '*.png')))
H = 200
satirlar, satir, gen = [], [], 0
for p in dosyalar:
    im = Image.open(p).convert('RGBA')
    w = int(im.width * H / im.height)
    w = min(w, 900)
    im = im.resize((w, H))
    dama = Image.new('RGBA', im.size, (150, 150, 150, 255))
    d = ImageDraw.Draw(dama)
    for y in range(0, H, 16):
        for x in range(0, w, 16):
            if (x // 16 + y // 16) % 2: d.rectangle([x, y, x + 15, y + 15], fill=(105, 105, 105, 255))
    im = Image.alpha_composite(dama, im)
    if gen + w > 1800 and satir:
        satirlar.append(satir); satir, gen = [], 0
    satir.append((os.path.basename(p)[:-4], im)); gen += w + 8
if satir: satirlar.append(satir)
sayfa = Image.new('RGB', (1800, len(satirlar) * (H + 22)), (20, 20, 24))
d = ImageDraw.Draw(sayfa)
for i, s in enumerate(satirlar):
    x = 0
    for ad, im in s:
        sayfa.paste(im.convert('RGB'), (x, i * (H + 22) + 20))
        d.text((x + 2, i * (H + 22) + 3), ad, fill=(230, 230, 230))
        x += im.width + 8
sayfa.save(cikti)
print('ok', len(dosyalar))
