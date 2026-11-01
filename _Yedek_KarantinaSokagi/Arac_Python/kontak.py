# Poly Haven kucuk resimlerinden etiketli kontak tabakasi. python kontak.py <cikti.png> <indirme_klasoru> id1 id2 ...
import sys, os, urllib.request
from PIL import Image, ImageDraw, ImageFont

cikti, klasor = sys.argv[1], sys.argv[2]
idler = sys.argv[3:]
os.makedirs(klasor, exist_ok=True)
W = 220
resimler = []
for i in idler:
    yol = os.path.join(klasor, i + '.png')
    if not os.path.exists(yol):
        url = 'https://cdn.polyhaven.com/asset_img/thumbs/%s.png?width=%d&height=%d' % (i, W, W)
        try:
            req = urllib.request.Request(url, headers={'User-Agent': 'Mozilla/5.0'})
            with urllib.request.urlopen(req, timeout=30) as r, open(yol, 'wb') as f:
                f.write(r.read())
        except Exception as e:
            print('HATA', i, e)
            continue
    try:
        im = Image.open(yol).convert('RGB').resize((W, W))
    except Exception as e:
        print('ACILAMADI', i, e); continue
    resimler.append((i, im))
sutun = 5
satir = (len(resimler) + sutun - 1) // sutun
tabaka = Image.new('RGB', (sutun * W, satir * (W + 18)), (30, 30, 30))
d = ImageDraw.Draw(tabaka)
for k, (i, im) in enumerate(resimler):
    x, y = (k % sutun) * W, (k // sutun) * (W + 18)
    tabaka.paste(im, (x, y + 18))
    d.text((x + 4, y + 3), i[:34], fill=(255, 230, 120))
tabaka.save(cikti)
print('yazildi', cikti, len(resimler))
