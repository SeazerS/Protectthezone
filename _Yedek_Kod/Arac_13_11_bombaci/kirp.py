import sys, os
from PIL import Image, ImageDraw

# kullanim: kirp.py <klasor> <onek> <cikti.jpg> x0 y0 x1 y1 kare1 kare2 ...
kl, onek, cikti = sys.argv[1], sys.argv[2], sys.argv[3]
x0, y0, x1, y1 = map(int, sys.argv[4:8])
kareler = [int(a) for a in sys.argv[8:]]
gen = 480
yuk = int(gen * (y1 - y0) / (x1 - x0))
m = Image.new("RGB", (gen * min(4, len(kareler)), yuk * ((len(kareler) + 3) // 4)))
d = ImageDraw.Draw(m)
for k, i in enumerate(kareler):
    im = Image.open(os.path.join(kl, f"{onek}_{i:05d}.jpg")).crop((x0, y0, x1, y1)).resize((gen, yuk), Image.LANCZOS)
    x, y = (k % 4) * gen, (k // 4) * yuk
    m.paste(im, (x, y))
    d.text((x + 6, y + 4), str(i), fill=(255, 255, 0))
m.save(cikti, quality=92)
print(cikti)
