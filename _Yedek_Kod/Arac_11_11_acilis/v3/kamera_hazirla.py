"""acilis girisindeki guvenlik kamerasi kesitleri: menu_arkaplan.png'den (2560x1440) kirp, dusuk cozunurluklu gece kamerasi gibi isle.
cikti: kamera_1.png (genis: suru + ates), kamera_2.png (kameraya bakan kadin zombi, yari boy), kamera_3.png (cok yakin: tek zombi, karanlikta anlik)
kullanim: python kamera_hazirla.py <menu_arkaplan.png> <cikti klasoru>
"""
import sys, os
import numpy as np
from PIL import Image

kaynak, cikti = sys.argv[1], sys.argv[2]
os.makedirs(cikti, exist_ok=True)
rng = np.random.default_rng(404)
src = Image.open(kaynak).convert("RGB")

# kirpma kutulari (2560x1440 piksel), hepsi 16:9
KUTULAR = {
    "kamera_1": (973, 486, 2304, 1235),
    "kamera_2": (1638, 566, 2176, 868),     # 3. surum: ayni kadin zombi, kameraya bakiyor (yari boy)
    "kamera_3": (1754, 582, 2086, 769),
}
SENSOR = (480, 270)     # dusuk cozunurluk
CIKIS = (1280, 720)


def isle(im, ad):
    im = im.resize(SENSOR, Image.BILINEAR).resize(CIKIS, Image.BILINEAR)
    a = np.asarray(im).astype(np.float32) / 255.0
    y = 0.299 * a[..., 0] + 0.587 * a[..., 1] + 0.114 * a[..., 2]
    # otomatik seviye: karanlik sahne gece kamerasinda gorunur olsun
    lo, hi = np.percentile(y, 1.0), np.percentile(y, 99.6)
    y = np.clip((y - lo) / max(1e-4, hi - lo), 0.0, 1.0) ** 0.8
    # parlak yerler (ates, lambalar) gece kamerasinda patlar
    y = np.where(y > 0.85, 0.85 + (y - 0.85) * 0.4 + 0.1, y)
    # vinyet
    hh, ww = y.shape
    yy, xx = np.mgrid[0:hh, 0:ww]
    r = np.sqrt(((xx - ww / 2) / (ww / 2)) ** 2 + ((yy - hh / 2) / (hh / 2)) ** 2)
    v = 1.0 - 0.6 * np.clip((r - 0.55) / 0.85, 0, 1) ** 1.5
    y = y * v
    # sabit sensor gurultusu (oyunda ustune hareketli gren de geliyor)
    y = np.clip(y + rng.normal(0.0, 0.03, y.shape), 0.0, 1.0)
    # yesilimsi monokrom
    rgb = np.stack([y * 0.80, y * 1.0, y * 0.86], axis=-1)
    out = Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8), "RGB")
    out.save(os.path.join(cikti, ad + ".png"), optimize=True)
    return out


for ad, kutu in KUTULAR.items():
    o = isle(src.crop(kutu), ad)
    print(ad, kutu, "->", o.size)
