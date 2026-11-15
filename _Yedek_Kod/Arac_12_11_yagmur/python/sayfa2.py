import sys, glob
from PIL import Image
fs = sys.argv[2:]
ims = [Image.open(f).resize((1016, 524)) for f in fs]
S = Image.new("RGB", (1016 * 2, 524 * ((len(ims) + 1) // 2)))
for k, im in enumerate(ims):
    S.paste(im, ((k % 2) * 1016, (k // 2) * 524))
S.save(sys.argv[1])
