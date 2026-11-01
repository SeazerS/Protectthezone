import sys
import numpy as np
from PIL import Image
im = np.asarray(Image.open(sys.argv[1]).convert('RGBA')).astype(np.float32) / 255
a = im[..., 3]
print('boyut', im.shape, 'alfa max %.2f ort %.3f  >0.5 orani %.3f  merkez %.2f' % (a.max(), a.mean(), (a > 0.5).mean(), a[a.shape[0] // 2, a.shape[1] // 2]))
print('rgb ort %.2f %.2f %.2f' % tuple(im[..., :3][a > 0.1].mean(axis=0)))
