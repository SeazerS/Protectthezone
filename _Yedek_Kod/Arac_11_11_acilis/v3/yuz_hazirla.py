"""karanlikta ani yuz (kamera_3): menu arka planindaki kadin zombinin yuzune cok sikı kirp, yerel kontrastla goz / agiz bosluklarini ac,
asiri yakinlastirilmis gece kamerasi gibi isle. kullanim: python yuz_hazirla.py <menu_arkaplan.png> <cikti.png>"""
import sys
import numpy as np
from PIL import Image, ImageFilter

src = Image.open(sys.argv[1]).convert("RGB")
KUTU = (1843, 588, 1987, 669)          # yuz + boyun, 16:9
im = src.crop(KUTU).resize((320, 180), Image.LANCZOS).resize((1280, 720), Image.BICUBIC)
a = np.asarray(im).astype(np.float32) / 255.0
y = 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]
# yerel kontrast: buyuk bulanik ortalamaya gore ayir (golgedeki yuzu ac)
yb = np.asarray(Image.fromarray((y * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(60))).astype(np.float32) / 255.0
yl = np.clip(0.5 + (y - yb) * 3.2, 0, 1)
y = np.clip(0.55 * yl + 0.45 * (y / max(1e-4, np.percentile(y, 99.5))) ** 0.6, 0, 1)
lo, hi = np.percentile(y, 2), np.percentile(y, 99.7)
y = np.clip((y - lo) / max(1e-4, hi - lo), 0, 1)
hh, ww = y.shape
yy, xx = np.mgrid[0:hh, 0:ww]
r = np.sqrt(((xx - ww / 2) / (ww / 2)) ** 2 + ((yy - hh / 2) / (hh / 2)) ** 2)
y = y * (1.0 - 0.7 * np.clip((r - 0.45) / 0.9, 0, 1) ** 1.4)
y = np.clip(y + np.random.default_rng(404).normal(0, 0.035, y.shape), 0, 1)
rgb = np.stack([y * 0.80, y * 1.0, y * 0.86], axis=-1)
Image.fromarray((rgb * 255).astype(np.uint8), "RGB").save(sys.argv[2], optimize=True)
print("yazildi", sys.argv[2])
