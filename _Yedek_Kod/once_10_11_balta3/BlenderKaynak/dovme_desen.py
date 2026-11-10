# Kara balta dovmesi (2. bicim): koyu celik uzerine siyah kabile kivrimlari - agiz boyunca akan alev, spiral kivrimlar,
# bilezikte spiral gobek, dikende geri uzanan sivri kivrim. Sistem python'u (numpy + PIL):
#   python BlenderKaynak/dovme_desen.py BlenderKaynak/desen
# Cikti balta_dovme.png: R = dovme (siyah, hafif oyuk), G = desenin hemen cevresi (ince parlak cizgi), B = 0. Bolge BOLGE (Unity z, y metre).
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import balta_cizgi as bc

BOLGE = (-0.170, 0.170, 0.320, 0.660)    # z0, z1, y0, y1 (balta_model ayni sayilari kullaniyor)
PX = 1700
S = 3
OLCEK = (BOLGE[1] - BOLGE[0]) / (PX * S)  # metre / alt piksel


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
        h = w(i / (n - 1)) * 0.5
        sol.append(px((p[0] + nz * h, p[1] + ny * h)))
        sag.append(px((p[0] - nz * h, p[1] - ny * h)))
    c.polygon(sol + sag[::-1], fill=renk)


def sarmal(c, merkez, r0, aci0, yon, tur, kalin, sonum=0.24, renk=255):
    """dis uctan ice kivrilan spiral (kalindan inceye), ortada nokta."""
    pts = []
    n = 140
    for k in range(n + 1):
        th = tur * math.tau * k / n
        r = r0 * math.exp(-sonum * th)
        a = aci0 + yon * th
        pts.append((merkez[0] + r * math.cos(a), merkez[1] + r * math.sin(a)))
    serit(c, pts, lambda t: kalin * (1.0 - 0.55 * t), renk)
    e = pts[-1]
    q = px(e)
    rr = kalin * 0.55 / OLCEK
    c.ellipse([q[0] - rr, q[1] - rr, q[0] + rr, q[1] + rr], fill=renk)
    return pts


def egri(fn, u0, u1, v, n=120):
    return [fn(u0 + (u1 - u0) * i / n, v(u0 + (u1 - u0) * i / n) if callable(v) else v) for i in range(n + 1)]


def ciz():
    im = Image.new("L", (PX * S, PX * S), 0)
    c = ImageDraw.Draw(im)

    # --- on agiz: alt uctan ust uca akan kalin ana alev (bilenmis banda girmez) + ic kenarda ikinci alev
    ana = egri(bc.agiz, 0.05, 0.96, lambda u: 0.50)
    serit(c, ana, lambda t: 0.0260 * (t / 0.2) ** 0.55 if t < 0.2 else 0.0260 * ((1 - t) / 0.8) ** 0.9)
    serit(c, egri(bc.agiz, 0.30, 0.92, lambda u: 0.83), cift(0.0120, 0.6))
    # alevlerin icinde ince yarik: cift cizgi
    serit(c, egri(bc.agiz, 0.18, 0.80, lambda u: 0.50), cift(0.0030, 0.8), renk=0)
    serit(c, egri(bc.agiz, 0.38, 0.80, lambda u: 0.83), cift(0.0018, 0.8), renk=0)
    # alt yarida iri spiral, ic kenarda iki spiral
    for u, v, r0, tur, kal in ((0.10, 0.62, 0.0175, 1.5, 0.0085), (0.30, 0.86, 0.0150, 1.45, 0.0068), (0.56, 0.70, 0.0105, 1.3, 0.0050)):
        p = bc.agiz(u, v)
        q = bc.agiz(u + 0.06, 0.50)
        sarmal(c, p, r0, math.atan2(q[1] - p[1], q[0] - p[0]), -1, tur, kal)
    # bilenmis bant tarafina sivri dikenler
    for u in (0.20, 0.31, 0.42, 0.53, 0.64, 0.75, 0.85):
        a = bc.agiz(u, 0.46)
        b = bc.agiz(u + 0.05, 0.27)
        orta = ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + 0.002)
        serit(c, [a, orta, b], kanca(0.0075 * (1.15 - 0.5 * u), bas=0.05, us_son=1.0))

    # --- bilezik: ortada iri spiral gobek, alt ve ustte kivrilan kollar
    m = (0.0, 0.4365)
    sarmal(c, m, 0.0215, math.pi * 0.5, 1, 1.6, 0.0072)
    serit(c, [(-0.025, 0.463), (-0.012, 0.457), (0.004, 0.4585)], kanca(0.0058, bas=0.05))
    serit(c, [(0.025, 0.410), (0.012, 0.416), (-0.004, 0.4145)], kanca(0.0058, bas=0.05))

    # --- arka diken: kokte iri spiral, uca dogru uzanan kalin sivri kivrim, ikinci kucuk spiral
    serit(c, egri(bc.diken, 0.08, 0.95, lambda u: 0.58), lambda t: 0.0190 * (t / 0.15) ** 0.55 if t < 0.15 else 0.0190 * ((1 - t) / 0.85) ** 1.0)
    serit(c, egri(bc.diken, 0.16, 0.66, lambda u: 0.58), cift(0.0024, 0.8), renk=0)
    sarmal(c, bc.diken(0.13, 0.80), 0.0145, -math.pi * 0.35, 1, 1.45, 0.0070)
    sarmal(c, bc.diken(0.42, 0.84), 0.0085, -math.pi * 0.3, 1, 1.25, 0.0045)
    for u in (0.28, 0.45, 0.62, 0.78):
        a = bc.diken(u, 0.52)
        b = bc.diken(u + 0.08, 0.32)
        serit(c, [a, ((a[0] + b[0]) / 2, (a[1] + b[1]) / 2 + 0.002), b], kanca(0.0066 * (1.1 - 0.5 * u), bas=0.05))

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
    r = int(0.0015 / OLCEK)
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
