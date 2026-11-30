# rütbe rozeti taslağı: C# RutbeRozeti ile aynı geometri (işaretli uzaklık, y yukarı), tabaka görüntüsü
import sys, math
import numpy as np
from PIL import Image

W, H = 128, 148
ys, xs = np.mgrid[0:H, 0:W]
QX, QY = xs + 0.5, ys + 0.5

def C(r, g, b, a=255): return (r / 255, g / 255, b / 255, a / 255)
def lerp(a, b, t): return tuple(a[i] + (b[i] - a[i]) * t for i in range(3)) + (a[3] if len(a) > 3 else 1,)

class Cizim:
    def __init__(s):
        s.rgb = np.zeros((H, W, 3)); s.a = np.zeros((H, W))
    def koy(s, renk, alfa):
        a = alfa * renk[3]
        oa = a + s.a * (1 - a)
        rgb = (np.array(renk[:3])[None, None, :] * a[..., None] + s.rgb * (s.a * (1 - a))[..., None]) / np.maximum(oa, 1e-6)[..., None]
        s.rgb = np.where(oa[..., None] > 1e-6, rgb, 0); s.a = oa
    @staticmethod
    def uzaklik(p):
        d = np.full((H, W), 1e9); ic = np.zeros((H, W), bool)
        n = len(p)
        for i in range(n):
            ax, ay = p[i - 1]; bx, by = p[i]
            ex, ey = bx - ax, by - ay
            wx, wy = QX - ax, QY - ay
            t = np.clip((wx * ex + wy * ey) / max(ex * ex + ey * ey, 1e-9), 0, 1)
            dx, dy = wx - ex * t, wy - ey * t
            d = np.minimum(d, dx * dx + dy * dy)
            kes = ((ay > QY) != (by > QY)) & (QX < (bx - ax) * (QY - ay) / np.where(by - ay == 0, 1e-9, by - ay) + ax)
            ic ^= kes
        d = np.sqrt(d)
        return np.where(ic, -d, d)
    def cokgen(s, p, renk, ic_pay=0.0, halka=0.0):
        d = s.uzaklik(p) + ic_pay
        al = np.clip(halka * 0.5 + 0.5 - np.abs(d), 0, 1) if halka > 0 else np.clip(0.5 - d, 0, 1)
        s.koy(renk, al)
    def resim(s):
        rgba = np.concatenate([s.rgb, s.a[..., None]], -1)[::-1]
        return Image.fromarray((np.clip(rgba, 0, 1) * 255).astype(np.uint8), "RGBA")

def bez(p0, k, p1, n):
    out = []
    for i in range(1, n + 1):
        t = i / n
        out.append(((1 - t) ** 2 * p0[0] + 2 * (1 - t) * t * k[0] + t * t * p1[0], (1 - t) ** 2 * p0[1] + 2 * (1 - t) * t * k[1] + t * t * p1[1]))
    return out

def kalkan(cx, cy, gen, yuk):
    L, R, T, B = cx - gen / 2, cx + gen / 2, cy + yuk / 2, cy - yuk / 2
    pah = gen * 0.10; omuz = T - yuk * 0.40
    p = [(L + pah, T), (R - pah, T), (R, T - pah), (R, omuz)]
    p += bez((R, omuz), (R, B + yuk * 0.20), (cx, B), 12)
    p += bez((cx, B), (L, B + yuk * 0.20), (L, omuz), 12)
    p += [(L, T - pah)]
    return p

def sevron(cx, tepe, gen, yuk, kalin):
    return [(cx, tepe), (cx + gen / 2, tepe - yuk), (cx + gen / 2, tepe - yuk - kalin), (cx, tepe - kalin), (cx - gen / 2, tepe - yuk - kalin), (cx - gen / 2, tepe - yuk)]

def yildiz(cx, cy, r, ic=0.42):
    return [(cx + math.cos(math.radians(90 + i * 36)) * (r if i % 2 == 0 else r * ic), cy + math.sin(math.radians(90 + i * 36)) * (r if i % 2 == 0 else r * ic)) for i in range(10)]

def elips(cx, cy, rx, ry, aci, n=16):
    c, s = math.cos(math.radians(aci)), math.sin(math.radians(aci))
    return [(cx + math.cos(2 * math.pi * i / n) * rx * c - math.sin(2 * math.pi * i / n) * ry * s,
             cy + math.cos(2 * math.pi * i / n) * rx * s + math.sin(2 * math.pi * i / n) * ry * c) for i in range(n)]

def dortgen(cx, cy, w, h, aci=0):
    c, s = math.cos(math.radians(aci)), math.sin(math.radians(aci))
    return [(cx + x * c - y * s, cy + x * s + y * c) for x, y in ((-w / 2, -h / 2), (w / 2, -h / 2), (w / 2, h / 2), (-w / 2, h / 2))]

def yay(ox, oy, r, kalin, a0, a1, n=20):
    dis = [(ox + math.cos(math.radians(a0 + (a1 - a0) * i / n)) * (r + kalin / 2), oy + math.sin(math.radians(a0 + (a1 - a0) * i / n)) * (r + kalin / 2)) for i in range(n + 1)]
    ic = [(ox + math.cos(math.radians(a0 + (a1 - a0) * i / n)) * (r - kalin / 2), oy + math.sin(math.radians(a0 + (a1 - a0) * i / n)) * (r - kalin / 2)) for i in range(n + 1)]
    return dis + ic[::-1]

KONTUR = C(9, 10, 12, 235)
METAL = [C(186, 118, 66), C(186, 118, 66), C(184, 192, 200), C(184, 192, 200), C(224, 176, 78), C(224, 176, 78), C(206, 64, 54), C(236, 228, 208)]
ALTIN = C(224, 176, 78)

def defne(c, ox, oy, r, a0, a1, yaprak, renk, boy=15.0, en=6.4):
    # dal: a0'dan (alt) a1'e (yukarı) yay; yapraklar dala teğet, uca doğru eğik ve küçülür, iki yana dönüşümlü
    yon = 1 if a1 > a0 else -1
    sap = yay(ox, oy, r, 2.6, a0, a1)
    c.cokgen(sap, KONTUR, ic_pay=-1.5)
    yapr = []
    for i in range(yaprak):
        t = (i + 0.6) / yaprak
        a = math.radians(a0 + (a1 - a0) * t)
        teg = math.degrees(a) + 90 * yon
        k = 1.0 - 0.3 * t
        yan = -1 if i % 2 == 0 else 1
        rr = r + yan * en * 0.75 * k
        px, py = ox + math.cos(a) * rr, oy + math.sin(a) * rr
        yapr.append(elips(px, py, boy * 0.5 * k, en * 0.5 * k, teg - yan * 32 * yon, 16))
    for e in yapr: c.cokgen(e, KONTUR, ic_pay=-1.4)
    c.cokgen(sap, renk)
    for e in yapr: c.cokgen(e, renk)

def balta(c, x0, y0, x1, y1, sag):
    # sap (x0,y0) alt -> (x1,y1) üst; ağız üst uçta dışa bakar
    dx, dy = x1 - x0, y1 - y0; L = math.hypot(dx, dy); aci = math.degrees(math.atan2(dy, dx))
    ux, uy = dx / L, dy / L
    nx, ny = (uy, -ux) if sag else (-uy, ux)
    sap = dortgen((x0 + x1) / 2, (y0 + y1) / 2, L, 5.5, aci)
    hx, hy = x1 - ux * 12, y1 - uy * 12
    boyun = [(hx - ux * 8 - nx * 3, hy - uy * 8 - ny * 3), (hx + ux * 8 - nx * 3, hy + uy * 8 - ny * 3),
             (hx + ux * 6 + nx * 9, hy + uy * 6 + ny * 9), (hx - ux * 6 + nx * 9, hy - uy * 6 + ny * 9)]
    u1 = (hx + ux * 15 + nx * 21, hy + uy * 15 + ny * 21)
    u0 = (hx - ux * 15 + nx * 21, hy - uy * 15 + ny * 21)
    kont = (hx + nx * 29, hy + ny * 29)
    agiz = [(hx + ux * 6 + nx * 8, hy + uy * 6 + ny * 8), u1] + bez(u1, kont, u0, 12) + [(hx - ux * 6 + nx * 8, hy - uy * 6 + ny * 8)]
    for p in (sap, boyun, agiz): c.cokgen(p, KONTUR, ic_pay=-1.8)
    c.cokgen(sap, C(96, 70, 46))
    c.cokgen(boyun, C(150, 156, 164))
    c.cokgen(agiz, C(178, 184, 192))
    # bilenmiş kenar: ağzın dış kavsi açık
    c.cokgen(agiz, C(236, 238, 240, 210), ic_pay=1.6, halka=1.4)

def rozet(b):
    c = Cizim()
    metal = METAL[b]
    z = lerp(metal, (0.05, 0.055, 0.06), 0.84)
    zemin = (z[0], z[1], z[2], 1.0)
    ust = b >= 4
    if not ust: cx, cy, gen, yuk = 64, 75, 106, 130
    else: cx, cy, gen, yuk = 64, 70, 80, 98
    if b in (4, 5):
        dal = lerp(metal, (0, 0, 0), 0.1)
        defne(c, 64, 68, 50, 266, 156, 4, dal)
        defne(c, 64, 68, 50, 274, 384, 4, dal)
    if b == 6:
        balta(c, 100, 12, 22, 116, False)
        balta(c, 28, 12, 106, 116, True)
    if b == 7:
        defne(c, 64, 68, 52, 266, 118, 6, ALTIN, 16, 6.8)
        defne(c, 64, 68, 52, 274, 422, 6, ALTIN, 16, 6.8)
    sh = kalkan(cx, cy, gen, yuk)
    c.cokgen(sh, KONTUR, ic_pay=-2.4)
    c.cokgen(sh, metal)
    rim = gen * 0.075
    c.cokgen(sh, C(255, 255, 255, 70), ic_pay=1.2, halka=1.1)
    c.cokgen(sh, zemin, ic_pay=rim)
    cift = b in (2, 3) or b == 7
    c.cokgen(sh, (metal[0], metal[1], metal[2], 1.0 if cift else 0.45), ic_pay=rim + 3.4, halka=2.0 if cift else 1.3)
    em = ALTIN if b == 7 else metal
    if b == 0:
        c.cokgen(dortgen(cx, cy + yuk * 0.06, gen * 0.46, gen * 0.11), em)
    else:
        n = min(3, b)
        w, h, t, st = (gen * 0.64, gen * 0.2, gen * 0.11, gen * 0.175) if not ust else (gen * 0.64, gen * 0.2, gen * 0.12, gen * 0.19)
        top = h + t + (n - 1) * st
        tepe = cy + top / 2 + yuk * (0.05 if not ust else 0.08)
        for i in range(n): c.cokgen(sevron(cx, tepe - i * st, w, h, t), em)
    # yıldızlar kalkanın üstünde (subay nişanı gibi): GAZİ 1, KOMUTAN 2, CELLAT AVCISI 3, EFSANE tek büyük altın
    if ust:
        ns = {4: 1, 5: 2, 6: 3, 7: 1}[b]
        r = 12.5 if b == 7 else (10 if ns == 1 else 9)
        yr = ALTIN if b == 7 else lerp(metal, (1, 1, 1), 0.15)
        yr = (yr[0], yr[1], yr[2], 1.0)
        for i in range(ns):
            x = cx + (i - (ns - 1) / 2) * 22
            ys = yildiz(x, 133.5 if b != 7 else 133, r)
            c.cokgen(ys, KONTUR, ic_pay=-2.0)
            c.cokgen(ys, yr)
    return c.resim()

def tabaka(cikti):
    adlar = ["CAYLAK", "BEKCI", "NOBETCI", "AVCI", "GAZI", "KOMUTAN", "CELLAT AVCISI", "EFSANE"]
    rs = [rozet(b) for b in range(8)]
    boylar = [148, 76, 56, 40, 28]
    sat = 2 + len(boylar)
    T = Image.new("RGBA", (8 * 150 + 20, 150 + sum(b + 20 for b in boylar) + 200), (20, 23, 27, 255))
    for i, r in enumerate(rs):
        x = 10 + i * 150
        T.alpha_composite(r, (x + 11, 10))
        y = 170
        for bb in boylar[1:]:
            rr = r.resize((round(bb * 0.865), bb), Image.LANCZOS)
            T.alpha_composite(rr, (x + 75 - rr.width // 2, y)); y += bb + 20
        # kilitli
        k = rs[i].resize((round(56 * 0.865), 56), Image.LANCZOS)
        a = np.array(k).astype(float)
        a[..., :3] = a[..., :3] * 0 + np.array([77, 79, 84]); a[..., 3] *= 0.55
        T.alpha_composite(Image.fromarray(a.astype(np.uint8), "RGBA"), (x + 75 - k.width // 2, y + 10))
    T.save(cikti)
    for b, r in enumerate(rs): r.save(cikti.replace(".png", f"_{b}.png"))

if __name__ == "__main__":
    tabaka(sys.argv[1] if len(sys.argv) > 1 else "rozet_tabaka.png")
