import glob, os, sys
from PIL import Image, ImageDraw
d, cikti = sys.argv[1], sys.argv[2]
fs = sorted(glob.glob(os.path.join(d, '*.png')))
gruplar = {}
for f in fs: gruplar.setdefault(os.path.basename(f).split('_')[0], []).append(f)
w, h = 400, 225
c = max(len(v) for v in gruplar.values())
t = Image.new('RGB', (w * c, h * len(gruplar))); dr = ImageDraw.Draw(t)
for r, (k, v) in enumerate(sorted(gruplar.items())):
    for i, f in enumerate(v):
        t.paste(Image.open(f).resize((w, h)), (i * w, r * h)); dr.text((i * w + 4, r * h + 4), os.path.basename(f)[:-4], fill=(255, 200, 40))
t.save(cikti); print(t.size)
