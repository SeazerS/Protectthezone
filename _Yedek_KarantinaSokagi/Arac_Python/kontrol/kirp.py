# Goruntuden bolge kirp + kontrast artir. Kullanim: kirp.py <girdi> <cikti> x0 y0 x1 y1 [kontrast]
import sys
from PIL import Image, ImageOps, ImageEnhance
g, c = sys.argv[1], sys.argv[2]
x0, y0, x1, y1 = map(int, sys.argv[3:7])
k = float(sys.argv[7]) if len(sys.argv) > 7 else 2.5
im = Image.open(g).convert('RGB').crop((x0, y0, x1, y1))
im = ImageOps.autocontrast(im, cutoff=1)
im = ImageEnhance.Contrast(im).enhance(k)
im = im.resize((im.width * 2, im.height * 2))
im.save(c)
