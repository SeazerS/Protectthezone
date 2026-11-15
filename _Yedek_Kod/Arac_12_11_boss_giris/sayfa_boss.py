# boss sinematigi kayitlarindan her dogma noktasi icin ornek kare sayfasi: python sayfa_boss.py <kayit klasoru> <cikti oneki> [ofset,..]
import os, sys
from PIL import Image, ImageDraw, ImageFont

kok, onek = sys.argv[1], sys.argv[2]
ofset = [int(v) for v in sys.argv[3].split(",")] if len(sys.argv) > 3 else [4, 10, 18, 26, 34, 48, 66, 84, 94, 104, 118, 134, 150, 166, 182, 196, 206, 214, 222, 236]
seg = []
for satir in open(os.path.join(kok, "olaylar.txt"), encoding="utf-8"):
    p = satir.strip().split("|")
    if len(p) >= 3 and p[1] == "seg" and p[2].startswith(os.environ.get("SEG", "boss")):
        seg.append((p[2], int(p[0])))
f = ImageFont.truetype(r"C:\Windows\Fonts\arial.ttf", 13)
for ad, bas in seg:
    kareler = [(o, os.path.join(kok, "f_%05d.jpg" % (bas + o))) for o in ofset]
    kareler = [(o, y) for o, y in kareler if os.path.exists(y)]
    cols = 5; tw, th = 384, 232
    rows = (len(kareler) + cols - 1) // cols
    sh = Image.new("RGB", (tw * cols, th * rows), (20, 20, 20))
    d = ImageDraw.Draw(sh)
    for i, (o, y) in enumerate(kareler):
        im = Image.open(y).convert("RGB"); im.thumbnail((tw, th - 16))
        x0, y0 = (i % cols) * tw, (i // cols) * th
        sh.paste(im, (x0 + (tw - im.width) // 2, y0))
        d.text((x0 + 3, y0 + th - 15), "%s +%d (%.2f sn)" % (ad, o, o / 30), fill=(255, 220, 120), font=f)
    yol = "%s_%s.jpg" % (onek, ad)
    sh.save(yol, quality=80)
    print(yol)
