import sys, glob, os
from PIL import Image, ImageDraw
# montaj.py <cikti.jpg> <sutun> <genislik> dosya1 dosya2 ...   (dosya yerine glob da olur)
out, sut, gen = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
dosyalar = []
for a in sys.argv[4:]:
    dosyalar += sorted(glob.glob(a)) if any(c in a for c in "*?") else [a]
ims = [Image.open(d).convert("RGB") for d in dosyalar]
w = gen; h = int(ims[0].height * gen / ims[0].width)
sat = (len(ims) + sut - 1) // sut
m = Image.new("RGB", (sut * w, sat * (h + 18)), (0, 0, 0))
dr = ImageDraw.Draw(m)
for i, (im, d) in enumerate(zip(ims, dosyalar)):
    x, y = (i % sut) * w, (i // sut) * (h + 18)
    m.paste(im.resize((w, h)), (x, y + 18))
    dr.text((x + 4, y + 3), os.path.splitext(os.path.basename(d))[0], fill=(255, 200, 60))
m.save(out, quality=88)
