import os, sys
import numpy as np
from PIL import Image
kok = sys.argv[1]
for r, _, fs in os.walk(os.path.join(kok, 'Dokular')):
    for f in fs:
        if '_ms' in f and f.endswith('.png'):
            yol = os.path.join(r, f)
            a = np.asarray(Image.open(yol).convert('RGBA')).copy()
            if a[..., 1].mean() < 30:
                a[..., 1] = 255   # AO yok -> kapanma yok
                Image.fromarray(a, 'RGBA').save(yol, optimize=True)
                print('AO duzeltildi:', f)
