# Kara balta dovmesi (3. bicim): mavi-gri celik uzerine siyah kabile kivrimlari - bilezikte yogun spiraller, agiz kokunde alev ve
# spiraller (uca dogru seyrek), hancer dikende kok spirali. Sistem python'u (numpy + PIL):
#   python BlenderKaynak/dovme_desen.py BlenderKaynak/desen
# Cikti balta_dovme.png: R = dovme (siyah, hafif oyuk), G = desenin hemen cevresi (ince parlak cizgi), B = 0. Bolge BOLGE (Unity z, y metre).
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import balta_cizgi as bc

BOLGE = bc.DESEN_BOLGE                  # z0, z1, y0, y1 (balta_model ayni bolgeyi kullaniyor)
PX = 1700
S = 3
OLCEK = (BOLGE[1] - BOLGE[0]) / (PX * S)  # metre / alt piksel
O = bc.BILEZIK_BOY / 0.095               # cizgi kalinliklari 9.5 cm bilezige gore yazildi, kafa kuculunce birlikte kuculur


def px(p):
    z0, z1, y0, y1 = BOLGE
    return ((p[0] - z0) / (z1 - z0) * PX * S, (y1 - p[1]) / (y1 - y0) * PX * S)


def kanca(W, bas=0.18, us_bas=0.55, us_son=0.9):
    def w(t):
        r = min(1.0, t / bas) ** us_bas if bas > 0 else 1.0
        f = ((1 - t) / (1 - bas)) ** us_son if t > bas else 1.0
        return W * r * f
    return w


def cift(W, us=0.7):
    return lambda t: W * math.sin(math.pi * min(1.0, max(0.0, t))) ** us


def serit(c, pts, w, renk=255):
    n = len(pts)
    sol, sag = [], []
    for i, p in enumerate(pts):
        a = pts[max(0, i - 1)]
        b = pts[min(n - 1, i + 1)]
        dz, dy = b[0] - a[0], b[1] - a[1]
        L = math.hypot(dz, dy) or 1.0
        nz, ny = -dy / L, dz / L
        h = w(i / (n - 1)) * 0.5 * O
        sol.append(px((p[0] + nz * h, p[1] + ny * h)))
        sag.append(px((p[0] - nz * h, p[1] - ny * h)))
    c.polygon(sol + sag[::-1], fill=renk)


def sarmal(c, merkez, r0, aci0, yon, tur, kalin, sonum=0.24, renk=255, nokta=False):
    """dis uctan ice kivrilan spiral (kalindan inceye); ortadaki nokta goz gibi okunuyordu, istege bagli."""
    pts = []
    n = 140
    for k in range(n + 1):
        th = tur * math.tau * k / n
        r = r0 * O * math.exp(-sonum * th)
        a = aci0 + yon * th
        pts.append((merkez[0] + r * math.cos(a), merkez[1] + r * math.sin(a)))
    serit(c, pts, lambda t: kalin * (1.0 - 0.7 * t), renk)
    if nokta:
        e = pts[-1]
        q = px(e)
        rr = kalin * O * 0.55 / OLCEK
        c.ellipse([q[0] - rr, q[1] - rr, q[0] + rr, q[1] + rr], fill=renk)
    return pts


def egri(fn, u0, u1, v, n=120):
    return [fn(u0 + (u1 - u0) * i / n, v(u0 + (u1 - u0) * i / n) if callable(v) else v) for i in range(n + 1)]


def ciz():
    im = Image.new("L", (PX * S, PX * S), 0)
    c = ImageDraw.Draw(im)

    # --- on agiz (referans: kivrimlar kokte, ucun yarisi sade celik; uzun tuy gibi alev yaprak izlenimi veriyordu): kokte kisa kalin
    # kivrim, uc kenarda iki spiral, bir kucuk spiral ortada, kok tarafinda bir iki kanca
    ana = egri(bc.agiz, 0.06, 0.46, lambda u: 0.58)
    serit(c, ana, lambda t: 0.0230 * (t / 0.25) ** 0.6 if t < 0.25 else 0.0230 * ((1 - t) / 0.75) ** 1.2)
    serit(c, egri(bc.agiz, 0.14, 0.40, lambda u: 0.58), cift(0.0024, 0.8), renk=0)
    for u, v, r0, tur, kal in ((0.12, 0.80, 0.0125, 1.5, 0.0085), (0.30, 0.84, 0.0115, 1.45, 0.0078), (0.46, 0.62, 0.0080, 1.3, 0.0056)):
        p = bc.agiz(u, v)
        q = bc.agiz(u + 0.06, 0.55)
        sarmal(c, p, r0, math.atan2(q[1] - p[1], q[0] - p[0]), -1, tur, kal)
    for u in (0.18, 0.30, 0.42):
        a = bc.agiz(u, 0.52)
        b = bc.agiz(u + 0.05, 0.34)
        orta = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + 0.002)
        serit(c, [a, orta, b], kanca(0.0080 * (1.15 - 0.6 * u), bas=0.05, us_son=1.0))

    # --- bilezik (referansta en yogun dovme burada): ortada iri spiral gobek, kose spiralleri, alt ve ustte kivrilan kollar
    yc = bc.BILEZIK_ORTA
    # orta: iki kollu kivrim (S), koselerde kucuk kivrimlar
    sarmal(c, (0.0, yc), 0.0300, math.pi * 0.5, 1, 1.25, 0.0100)
    sarmal(c, (0.0, yc), 0.0300, math.pi * 1.5, 1, 1.25, 0.0100)
    sarmal(c, (-0.0175 * O, yc + 0.032 * O), 0.0110, math.pi * 0.2, -1, 1.1, 0.0062)
    sarmal(c, (0.0175 * O, yc - 0.032 * O), 0.0110, math.pi * 1.2, -1, 1.1, 0.0062)
    serit(c, [(-0.028 * O, yc + 0.0405 * O), (-0.014 * O, yc + 0.035 * O), (0.006 * O, yc + 0.037 * O)], kanca(0.0070, bas=0.05))
    serit(c, [(0.028 * O, yc - 0.0405 * O), (0.014 * O, yc - 0.035 * O), (-0.006 * O, yc - 0.037 * O)], kanca(0.0070, bas=0.05))

    # --- arka diken (hancer): kokte spiral, uca dogru incelen kivrim; ucun yarisi sade celik
    serit(c, egri(bc.diken, 0.10, 0.72, lambda u: 0.66), lambda t: 0.0150 * (t / 0.15) ** 0.55 if t < 0.15 else 0.0150 * ((1 - t) / 0.85) ** 1.0)
    serit(c, egri(bc.diken, 0.18, 0.56, lambda u: 0.66), cift(0.0020, 0.8), renk=0)
    sarmal(c, bc.diken(0.16, 0.80), 0.0085, -math.pi * 0.35, 1, 1.4, 0.0050)
    for u in (0.22, 0.36, 0.50):
        a = bc.diken(u, 0.58)
        b = bc.diken(u + 0.08, 0.40)
        serit(c, [a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + 0.002), b], kanca(0.0050 * (1.1 - 0.5 * u), bas=0.05))

    # bilenmis bantlarin sinirinda ince cizgi
    serit(c, egri(bc.agiz, 0.03, 0.97, lambda u: bc.AGIZ_BILEY + 0.04), cift(0.0012, 0.15))
    serit(c, egri(bc.diken, 0.03, 0.97, lambda u: bc.DIKEN_BILEY + 0.05), cift(0.0012, 0.15))
    return im


def maske():
    """kafanin yan cevresi 1.5 mm iceride; bilenmis bantlar disarida."""
    im = Image.new("L", (PX * S, PX * S), 0)
    c = ImageDraw.Draw(im)
    agiz_c, diken_c, bilezik = bc.kafa_cevresi(96)
    for poly in (agiz_c, diken_c, bilezik):
        c.polygon([px(p) for p in poly], fill=255)
    bant = egri(bc.agiz, 0.0, 1.0, lambda u: bc.AGIZ_BILEY - 0.02, 96) + [bc.agiz_dis(1 - i / 96) for i in range(97)]
    c.polygon([px(p) for p in bant], fill=0)
    bant = egri(bc.diken, 0.0, 1.0, lambda u: bc.DIKEN_BILEY - 0.02, 96) + [bc.diken_ust(1 - i / 96) for i in range(97)]
    c.polygon([px(p) for p in bant], fill=0)
    r = max(1, int(0.0015 * O / OLCEK))
    return im.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.BoxBlur(r)).point(lambda v: 255 if v > 250 else 0)


def bitir(desen, mask):
    ana = np.array(desen, dtype=np.float32) / 255.0 * (np.array(mask, dtype=np.float32) / 255.0)
    im = Image.fromarray((ana * 255).astype(np.uint8))
    r = max(1, int(0.0005 / OLCEK))
    genis = np.array(im.filter(ImageFilter.BoxBlur(r)).point(lambda v: 255 if v > 6 else 0), dtype=np.float32) / 255.0
    kenar = np.clip(genis - ana, 0, 1) * (np.array(mask, dtype=np.float32) / 255.0)
    kucuk = lambda arr: np.array(Image.fromarray((arr * 255).astype(np.uint8)).resize((PX, PX), Image.LANCZOS), dtype=np.uint8)
    R, G = kucuk(ana), kucuk(kenar)
    return Image.fromarray(np.dstack([R, G, np.zeros_like(R)]), "RGB")


if __name__ == "__main__":
    klasor = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "desen")
    os.makedirs(klasor, exist_ok=True)
    sonuc = bitir(ciz(), maske())
    yol = os.path.join(klasor, "balta_dovme.png")
    sonuc.save(yol)
    print("dovme:", yol, sonuc.size)
