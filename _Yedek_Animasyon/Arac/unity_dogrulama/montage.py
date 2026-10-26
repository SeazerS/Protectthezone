"""python montage.py <frames_dir> <job_prefix> <cikti.png> <t1,t2,...> [crop]  - sol: orijinal, sag: yeni."""
import sys
from PIL import Image, ImageDraw

frames, prefix, outp = sys.argv[1], sys.argv[2], sys.argv[3]
times = [int(round(float(x) * 1000)) for x in sys.argv[4].split(",")]
crop = sys.argv[5] if len(sys.argv) > 5 else None   # "x0,y0,x1,y1" (800x450 uzayinda)
W, H = 800, 450
scale = float(sys.argv[6]) if len(sys.argv) > 6 else 0.62
if crop == "-":
    crop = None
if crop:
    x0, y0, x1, y1 = [int(v) for v in crop.split(",")]
    W, H = x1 - x0, y1 - y0
tw, th = int(W * scale), int(H * scale)
sheet = Image.new("RGB", (tw * 2 + 6, (th + 14) * len(times)), (30, 30, 30))
d = ImageDraw.Draw(sheet)
for r, t in enumerate(times):
    for c, tag in enumerate(("orig", "new")):
        fn = "%s/%s_%s_t%04d.png" % (frames, prefix, tag, t)
        try:
            im = Image.open(fn).convert("RGB")
        except Exception:
            im = Image.new("RGB", (800, 450), (90, 0, 0))
        if crop:
            im = im.crop((x0, y0, x1, y1))
        im = im.resize((tw, th))
        sheet.paste(im, (c * (tw + 6), r * (th + 14) + 14))
        d.text((c * (tw + 6) + 4, r * (th + 14) + 1), "%s  t=%.3f  (%s)" % (prefix, t / 1000.0, "ORIJINAL" if tag == "orig" else "YENI"), fill=(255, 255, 255))
sheet.save(outp)
print(outp, sheet.size)
