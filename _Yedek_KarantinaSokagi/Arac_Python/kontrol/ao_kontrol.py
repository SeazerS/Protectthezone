import os, sys
import numpy as np
from PIL import Image
kok = sys.argv[1]
for d in ('Dokular', 'Zemin'):
    for r, _, fs in os.walk(os.path.join(kok, d)):
        for f in fs:
            if '_ms' in f and f.endswith('.png'):
                a = np.asarray(Image.open(os.path.join(r, f)).convert('RGBA')).astype(np.float32)
                g = a[..., 1].mean(); dusuk = (a[..., 1] < 40).mean()
                isaret = '  <-- AO BOS' if g < 30 else ''
                print('%-60s AO ort=%6.1f  koyu%%=%5.1f  metal ort=%6.1f  duzgun ort=%6.1f%s' % (f, g, dusuk * 100, a[..., 0].mean(), a[..., 3].mean(), isaret))
