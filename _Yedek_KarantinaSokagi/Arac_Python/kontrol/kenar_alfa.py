import sys
import numpy as np
from PIL import Image
a = np.asarray(Image.open(sys.argv[1]).convert('RGBA')).astype(np.float32)[..., 3] / 255
kenar = np.concatenate([a[0], a[-1], a[:, 0], a[:, -1]])
print('kenar alfa: min %.4f max %.4f ort %.4f' % (kenar.min(), kenar.max(), kenar.mean()))
for d in (2, 8, 16, 32):
    halka = np.concatenate([a[d], a[-1 - d], a[:, d], a[:, -1 - d]])
    print('  %2d px iceride: max %.4f ort %.4f' % (d, halka.max(), halka.mean()))
print('sifir olmayan oran %.3f, 1/255 alti oran %.3f' % ((a > 0).mean(), (a < 1 / 255).mean()))
