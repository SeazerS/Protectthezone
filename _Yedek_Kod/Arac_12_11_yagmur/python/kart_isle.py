# harita karti: kirp + korku renk ayari (vinyet, gren, soguk golge, kirmizi korunur) -> 1016x524
import sys
import numpy as np
from PIL import Image

kaynak, cikti = sys.argv[1], sys.argv[2]
kirp = [int(v) for v in sys.argv[3].split(",")] if len(sys.argv) > 3 and sys.argv[3] != "-" else None
tohum = int(sys.argv[4]) if len(sys.argv) > 4 else 1

im = Image.open(kaynak).convert("RGB")
if kirp:
    im = im.crop(tuple(kirp))
im = im.resize((1016, 524), Image.LANCZOS)
x = np.asarray(im).astype(np.float32) / 255.0
kazanc = float(sys.argv[5]) if len(sys.argv) > 5 else 1.0
x = np.clip(x * kazanc, 0, 1)

# luma
L = x @ np.array([0.2126, 0.7152, 0.0722], np.float32)
# kirmizi baskin pikseller (kan, alarm) rengini korusun, gerisi solgun
kirmizi = np.clip((x[..., 0] - np.maximum(x[..., 1], x[..., 2])) * 4.0, 0, 1)
doy = 0.72 + 0.35 * kirmizi
x = L[..., None] + (x - L[..., None]) * doy[..., None]

# golgeler soguk-yesilimsi, isiklar hafif sicak
golge = np.clip(1 - L / 0.35, 0, 1)[..., None]
x = x + golge * np.array([-0.012, 0.004, 0.018], np.float32)

# kontrast egrisi: siyahlar biraz ezilsin
x = np.clip(x, 0, 1)
x = x ** 1.12
x = x * 1.06 - 0.012

# vinyet
h, w = L.shape
yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
dx = (xx - w / 2) / (w / 2)
dy = (yy - h / 2) / (h / 2)
r = np.sqrt(dx * dx * 0.85 + dy * dy * 1.1)
vin = 1 - 0.4 * np.clip((r - 0.5) / 0.85, 0, 1) ** 1.6
x = x * vin[..., None]

# gren
rng = np.random.default_rng(tohum)
g = rng.normal(0, 1, (h, w)).astype(np.float32)
g = (g + np.roll(g, 1, 0) + np.roll(g, 1, 1)) / 3
x = x + g[..., None] * 0.018 * (0.5 + 0.5 * (1 - L[..., None]))

x = np.clip(x, 0, 1)
Image.fromarray((x * 255 + 0.5).astype(np.uint8)).save(cikti)
print(cikti, "ort parlaklik", round(float(L.mean()), 3))
