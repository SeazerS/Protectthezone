# dovme desenini kafa cevresiyle ust uste koyup kucuk onizleme yapar (gozle kontrol icin)
import os, sys
import numpy as np
from PIL import Image, ImageDraw
KOK = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone\BlenderKaynak"
sys.path.insert(0, KOK)
import balta_cizgi as bc
import dovme_desen as dd

yol = sys.argv[1]
cikti = sys.argv[2]
im = np.array(Image.open(yol).convert("RGB"), dtype=np.float32) / 255.0
R, G = im[..., 0], im[..., 1]
# zemin kara celik, dovme gumus, kesik kenari siyah
taban = np.full(R.shape + (3,), 0.10)
renk = taban * (1 - R[..., None]) + np.array([0.62, 0.63, 0.66]) * R[..., None]
renk = renk * (1 - 0.9 * G[..., None])
out = Image.fromarray((np.clip(renk, 0, 1) * 255).astype(np.uint8))
c = ImageDraw.Draw(out)
z0, z1, y0, y1 = dd.BOLGE
def p(q):
    return ((q[0] - z0) / (z1 - z0) * dd.PX, (y1 - q[1]) / (y1 - y0) * dd.PX)
yanak, goz, sirt = bc.kafa_cevresi(96)
for poly in (yanak, goz, sirt):
    c.line([p(q) for q in poly] + [p(poly[0])], fill=(200, 120, 40), width=2)
bant = [bc.yanak(bc.AGIZ_U, i / 60) for i in range(61)]
c.line([p(q) for q in bant], fill=(80, 160, 220), width=2)
# sap
for y in np.linspace(bc.SAP_ALT, bc.SAP_UST, 40):
    a, b = bc.sap_kesit(y)
    zc = bc.sap_merkez_z(y)
    c.point([p((zc - a, y)), p((zc + a, y))], fill=(120, 200, 120))
out.resize((750, 750), Image.LANCZOS).save(cikti)
print("onizleme", cikti)
