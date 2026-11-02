import sys, os
from PIL import Image, ImageDraw
# doku_bak.py <cikti.jpg> doku1 doku2 ... : her doku icin siyah ustunde alfa ile + alfa kanali
out = sys.argv[1]
ims = []
for d in sys.argv[2:]:
    try:
        im = Image.open(d)
        mode = im.mode
        im = im.convert("RGBA")
    except Exception as e:
        print("okunamadi", d, e)
        continue
    w, h = im.size
    s = 300 / max(w, h)
    im = im.resize((int(w * s), int(h * s)))
    siyah = Image.new("RGBA", im.size, (0, 0, 0, 255))
    birlesik = Image.alpha_composite(siyah, im).convert("RGB")
    a = im.split()[3].convert("RGB")
    ims.append((os.path.basename(d) + f" {w}x{h} {mode}", birlesik, a))
W = 620
H = 320
m = Image.new("RGB", (W * 2, H * ((len(ims) + 1) // 2)), (40, 40, 40))
dr = ImageDraw.Draw(m)
for i, (ad, b, a) in enumerate(ims):
    x, y = (i % 2) * W, (i // 2) * H
    m.paste(b, (x, y + 16))
    m.paste(a, (x + 305, y + 16))
    dr.text((x + 4, y + 2), ad, fill=(255, 200, 60))
m.save(out, quality=88)
