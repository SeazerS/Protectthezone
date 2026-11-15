import sys
from PIL import Image
d, out = sys.argv[1], sys.argv[2]
idx = [int(x) for x in sys.argv[3].split(",")]
ims = [Image.open(f"{d}/f_{i:05d}.jpg").resize((480, 270)) for i in idx]
cols = 4
rows = (len(ims) + cols - 1) // cols
S = Image.new("RGB", (480 * cols, 270 * rows))
for k, im in enumerate(ims):
    S.paste(im, ((k % cols) * 480, (k // cols) * 270))
S.save(out)
