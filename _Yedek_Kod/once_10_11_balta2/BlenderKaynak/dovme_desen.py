# Kara baltanin yanak dovmesi: keskin uclu kalin kivrimlar (tribal). Sistem python'u (numpy + PIL):
#   python BlenderKaynak/dovme_desen.py BlenderKaynak/desen
# Cikti balta_dovme.png: R = dovme (oyulmus, celik), G = oyugun kesik kenari, B = 0. Bolge BOLGE (Unity z, y metre).
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import balta_cizgi as bc

BOLGE = (-0.060, 0.165, 0.270, 0.495)    # z0, z1, y0, y1 (mal_dovme ayni sayilari kullaniyor)
PX = 1500
S = 3


def px(p):
    z0, z1, y0, y1 = BOLGE
    return ((p[0] - z0) / (z1 - z0) * PX * S, (y1 - p[1]) / (y1 - y0) * PX * S)


def bezier(p0, p1, p2, p3, n=160):
    out = []
    for i in range(n + 1):
        t = i / n
        a, b, c, d = (1 - t) ** 3, 3 * (1 - t) ** 2 * t, 3 * (1 - t) * t * t, t ** 3
        out.append((a * p0[0] + b * p1[0] + c * p2[0] + d * p3[0], a * p0[1] + b * p1[1] + c * p2[1] + d * p3[1]))
    return out


def kanca(W, bas=0.22, us_bas=0.55, us_son=0.85):
    """sivri baslar, hizla kalinlasir, sona dogru sivri uca incelir."""
    def w(t):
        r = min(1.0, t / bas) ** us_bas if bas > 0 else 1.0
        f = ((1 - t) / (1 - bas)) ** us_son if t > bas else 1.0
        return W * r * f
    return w


def cift(W, us=0.7):
    return lambda t: W * math.sin(math.pi * t) ** us


def serit(c, pts, w, renk=255):
    """noktalar boyunca genisligi w(t) olan serit (metre), uclar sivri."""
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


def nokta(egri, t):
    i = int(round(t * (len(egri) - 1)))
    return egri[i]


def teget(egri, t):
    i = int(round(t * (len(egri) - 1)))
    a, b = egri[max(0, i - 2)], egri[min(len(egri) - 1, i + 2)]
    dz, dy = b[0] - a[0], b[1] - a[1]
    L = math.hypot(dz, dy) or 1.0
    return dz / L, dy / L


def ciz():
    im = Image.new("L", (PX * S, PX * S), 0)
    c = ImageDraw.Draw(im)

    # ana alev: sirtin ucundan gozun ustunden gecip sakala iner
    ana = bezier((-0.047, 0.4120), (0.000, 0.4345), (0.072, 0.4330), (0.096, 0.3430))
    serit(c, ana, kanca(0.0135, bas=0.2))
    # ikiz alev: gozun onunden sakalin icine
    ikiz = bezier((0.019, 0.3935), (0.047, 0.3930), (0.084, 0.3720), (0.1035, 0.3250))
    serit(c, ikiz, cift(0.0088, 0.55))
    # ust diken: topuga dogru
    diken = bezier((0.036, 0.4200), (0.060, 0.4400), (0.089, 0.4530), (0.1115, 0.4590))
    serit(c, diken, kanca(0.0085, bas=0.15, us_son=0.9))

    # alevlerden geriye kivrilan penceler (alt taraf +1, ust taraf -1)
    def pence(egri, t, boy, gen, taraf=1, kayma=0.55):
        p = nokta(egri, t)
        tz, ty = teget(egri, t)
        nz, ny = ty * taraf, -tz * taraf
        bas = (p[0] + nz * 0.003, p[1] + ny * 0.003)
        uc = (bas[0] + nz * boy * 0.85 - tz * boy * kayma, bas[1] + ny * boy * 0.85 - ty * boy * kayma)
        orta = (bas[0] + nz * boy * 0.55 + tz * boy * 0.05, bas[1] + ny * boy * 0.55 + ty * boy * 0.05)
        serit(c, bezier(bas, orta, orta, uc, 40), kanca(gen, bas=0.05, us_son=1.0))

    for t, boy, gen in ((0.44, 0.0115, 0.0046), (0.55, 0.0140, 0.0052), (0.66, 0.0125, 0.0048)):
        pence(ana, t, boy, gen)
    for t, boy, gen in ((0.48, 0.0105, 0.0042), (0.66, 0.0095, 0.0040)):
        pence(ikiz, t, boy, gen)
    # gozun ustunde ana alevden yukari iki kucuk kivilcim, sirtta bir tane geriye
    for t, boy, gen in ((0.27, 0.0085, 0.0038), (0.35, 0.0095, 0.0040)):
        pence(ana, t, boy, gen, taraf=-1, kayma=-0.45)
    pence(ana, 0.12, 0.0090, 0.0036, taraf=1, kayma=0.6)

    # ana alevin ortasinda ince yarik: cift cizgi gibi dursun
    yarik = [nokta(ana, 0.18 + 0.56 * i / 80) for i in range(81)]
    serit(c, yarik, cift(0.0020, 0.8), renk=0)

    # gozun ustunde mizrak ucu ve iki nokta
    m = (-0.0035, 0.3930)
    c.polygon([px((m[0] - 0.0070, m[1])), px((m[0], m[1] + 0.0046)), px((m[0] + 0.0105, m[1])), px((m[0], m[1] - 0.0046))], fill=255)
    for dz in (-0.0125, 0.0145):
        q = px((m[0] + dz, m[1]))
        r = 0.0016 / ((BOLGE[1] - BOLGE[0]) / (PX * S))
        c.ellipse([q[0] - r, q[1] - r, q[0] + r, q[1] + r], fill=255)

    # cerceve: alt kenar, bilenmis agzin siniri ve ust kenar boyunca ince cizgi
    u_son = bc.AGIZ_U - 0.018
    cerceve = [bc.yanak(0.06 + (u_son - 0.06) * i / 80, 0.035) for i in range(81)]
    cerceve += [bc.yanak(u_son, 0.035 + 0.93 * i / 120) for i in range(1, 121)]
    cerceve += [bc.yanak(u_son - (u_son - 0.06) * i / 80, 0.965) for i in range(1, 81)]
    serit(c, cerceve, cift(0.0011, 0.12))
    return im


def maske():
    """kafanin yan cevresi, kenardan 2 mm iceride; agiz bandi disarida."""
    im = Image.new("L", (PX * S, PX * S), 0)
    c = ImageDraw.Draw(im)
    yanak, goz, sirt = bc.kafa_cevresi(96)
    c.polygon([px(p) for p in yanak], fill=255)
    c.polygon([px(p) for p in goz], fill=255)
    c.polygon([px(p) for p in sirt], fill=255)
    # agiz bandi (u > AGIZ_U) disarida
    bant = [bc.yanak(bc.AGIZ_U - 0.004, i / 96) for i in range(97)] + [bc.agiz(1 - i / 96) for i in range(97)]
    c.polygon([px(p) for p in bant], fill=0)
    r = int(0.002 / ((BOLGE[1] - BOLGE[0]) / (PX * S)))
    return im.filter(ImageFilter.MinFilter(3)).filter(ImageFilter.BoxBlur(r)).point(lambda v: 255 if v > 250 else 0)


def bitir(desen, mask):
    ana = np.array(desen, dtype=np.float32) / 255.0 * (np.array(mask, dtype=np.float32) / 255.0)
    im = Image.fromarray((ana * 255).astype(np.uint8))
    r = max(1, int(0.0006 / ((BOLGE[1] - BOLGE[0]) / (PX * S))))
    genis = np.array(im.filter(ImageFilter.BoxBlur(r)).point(lambda v: 255 if v > 6 else 0), dtype=np.float32) / 255.0
    kenar = np.clip(genis - ana, 0, 1)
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
