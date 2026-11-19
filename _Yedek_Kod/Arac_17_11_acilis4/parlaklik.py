import sys
from PIL import Image
import numpy as np
for ad in sys.argv[2:]:
    im = np.asarray(Image.open(f"{sys.argv[1]}/{ad}.jpg").convert("RGB"), dtype=np.float64)
    print(ad, f"{im.mean():.1f}")
