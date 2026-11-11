"""klasordeki resimlerden etiketli kontak sayfasi: python sayfa.py <cikti.jpg> <klasor> [<klasor>...] [-n azami]"""
import sys, os, glob
from PIL import Image, ImageDraw, ImageFont
args = [a for a in sys.argv[1:]]
azami = 30
if "-n" in args:
    i = args.index("-n"); azami = int(args[i + 1]); del args[i:i + 2]
cikti, klasorler = args[0], args[1:]
dosyalar = []
for k in klasorler:
    for uz in ("*.png", "*.jpg", "*.jpeg"):
        dosyalar += sorted(glob.glob(os.path.join(k, uz)))
dosyalar = dosyalar[:azami]
if not dosyalar:
    print("resim yok"); sys.exit(0)
cols = 5 if len(dosyalar) > 8 else 4
tw, th = 384, 232
rows = (len(dosyalar) + cols - 1) // cols
sh = Image.new("RGB", (tw * cols, th * rows), (20, 20, 20))
f = ImageFont.truetype(r"C:\Windows\Fonts\arial.ttf", 13)
d = ImageDraw.Draw(sh)
for i, yol in enumerate(dosyalar):
    try:
        im = Image.open(yol).convert("RGB")
    except Exception:
        continue
    im.thumbnail((tw, th - 16))
    x, y = (i % cols) * tw, (i // cols) * th
    sh.paste(im, (x + (tw - im.width) // 2, y))
    ad = os.path.relpath(yol, klasorler[0]) if len(klasorler) == 1 else os.path.basename(os.path.dirname(yol)) + "/" + os.path.basename(yol)
    d.text((x + 3, y + th - 15), ad[-60:], fill=(255, 220, 120), font=f)
sh.save(cikti, quality=78)
print(len(dosyalar), "resim ->", cikti)
