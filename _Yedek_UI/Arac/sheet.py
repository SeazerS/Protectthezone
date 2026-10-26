"""python sheet.py <cikti.png> <genislik> <dosya1> [dosya2 ...]  - PNG'leri alt alta (veya 2 sutun) ekler."""
import sys
from PIL import Image

out, w = sys.argv[1], int(sys.argv[2])
files = sys.argv[3:]
cols = 2 if len(files) > 1 and w <= 800 else 1
ims = []
for f in files:
    im = Image.open(f).convert("RGB")
    h = int(im.height * w / im.width)
    ims.append(im.resize((w, h), Image.LANCZOS))
rows = (len(ims) + cols - 1) // cols
H = max(i.height for i in ims)
sheet = Image.new("RGB", (w * cols + 4 * (cols - 1), H * rows + 4 * (rows - 1)), (255, 0, 255))
for k, im in enumerate(ims):
    sheet.paste(im, ((k % cols) * (w + 4), (k // cols) * (H + 4)))
sheet.save(out)
print(out, sheet.size)
