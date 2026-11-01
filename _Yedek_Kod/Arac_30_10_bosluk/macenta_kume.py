# Tepeden render edilen PNG'de macenta (Plane) pikselleri kumeler ve dunya koordinatinda kutu olarak yazar.
# Kullanim: macenta_kume.py <png> <x0> <z1> <metre_per_px>
import sys
from collections import deque
from PIL import Image
import numpy as np

png, x0, z1, mpp = sys.argv[1], float(sys.argv[2]), float(sys.argv[3]), float(sys.argv[4])
im = np.asarray(Image.open(png).convert('RGB')).astype(int)
r, g, b = im[..., 0], im[..., 1], im[..., 2]
maske = (g < r - 45) & (g < b - 45) & (abs(r - b) < 70)   # sis macentayi pembeye cevirir
print('macenta piksel', int(maske.sum()), 'alan ~%.0f m2' % (maske.sum() * mpp * mpp))
h, w = maske.shape
gor = np.zeros_like(maske)
kume = []
for y in range(h):
    for x in range(w):
        if maske[y, x] and not gor[y, x]:
            q = deque([(y, x)]); gor[y, x] = True; n = 0; ymin = ymax = y; xmin = xmax = x
            while q:
                cy, cx = q.popleft(); n += 1
                ymin = min(ymin, cy); ymax = max(ymax, cy); xmin = min(xmin, cx); xmax = max(xmax, cx)
                for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, -1), (1, -1), (-1, 1)):
                    ny, nx = cy + dy, cx + dx
                    if 0 <= ny < h and 0 <= nx < w and maske[ny, nx] and not gor[ny, nx]:
                        gor[ny, nx] = True; q.append((ny, nx))
            if n * mpp * mpp >= 0.3:
                kume.append((n, xmin, xmax, ymin, ymax))
kume.sort(reverse=True)
print(len(kume), 'kume (>=0.3 m2):')
for n, xmin, xmax, ymin, ymax in kume[:30]:
    print('  %7.1f m2  x [%.1f, %.1f]  z [%.1f, %.1f]' % (n * mpp * mpp, x0 + xmin * mpp, x0 + (xmax + 1) * mpp, z1 - (ymax + 1) * mpp, z1 - ymin * mpp))
