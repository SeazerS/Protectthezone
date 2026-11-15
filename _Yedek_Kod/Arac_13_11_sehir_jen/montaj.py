import sys, glob, os
from PIL import Image
d = sys.argv[1]
fs = sorted(glob.glob(d + "/*.jpg"))
W, H = 640, 360
n = len(fs); c = 3; r = (n + c - 1) // c
m = Image.new("RGB", (W * c, H * r))
for i, f in enumerate(fs):
    m.paste(Image.open(f).resize((W, H)), ((i % c) * W, (i // c) * H))
m.save(d + "/montaj.jpg", quality=86)
print(n, [os.path.basename(f) for f in fs])
