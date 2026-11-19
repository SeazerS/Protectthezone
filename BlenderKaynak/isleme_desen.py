# Altin isleme (kakma) desenleri: kivrik dal + sarmal filizler + yapraklar + cerceve. Sistem python'u (numpy + PIL) ile:
#   python BlenderKaynak/isleme_desen.py BlenderKaynak/desen
# Cikti: <ad>.png  R = desen (altin), G = kesik kenari (koyu oyuk), B = 0. Blender malzemesi (mal_isleme) yan izdusumle okur.
import math
import os
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

S = 3  # ust ornekleme
# 17.11: SADE = True desenleri sadelestirir (kucuk sarmal / ikinci yaprak / boncuk dizisi / kose suslemesi / kurdele yok, yaprak araligi genis);
# False eski 04.11 yogun desenleri uretir
SADE = os.environ.get("SILAH_DESEN", "sade") != "yogun"


def egri_ciz(c, noktalar, kalin_bas, kalin_son):
    n = len(noktalar)
    for i in range(n - 1):
        t = i / max(1, n - 2)
        w = kalin_bas + (kalin_son - kalin_bas) * t
        c.line([noktalar[i], noktalar[i + 1]], fill=255, width=max(1, int(round(w))))
        r = w / 2
        x, y = noktalar[i + 1]
        c.ellipse([x - r, y - r, x + r, y + r], fill=255)


def yaprak(c, x, y, aci, boy, en):
    pts = []
    for k in range(25):
        t = k / 24
        # sivri uclu yaprak: genislik sin(pi t), uca dogru hafif kivrik
        w = en * math.sin(math.pi * t) ** 0.8
        pts.append((t * boy, w / 2 + 0.08 * boy * math.sin(math.pi * t) * t))
    for k in range(24, -1, -1):
        t = k / 24
        w = en * math.sin(math.pi * t) ** 0.8
        pts.append((t * boy, -w / 2 + 0.08 * boy * math.sin(math.pi * t) * t))
    ca, sa = math.cos(aci), math.sin(aci)
    c.polygon([(x + px * ca - py * sa, y + px * sa + py * ca) for px, py in pts], fill=255)
    # orta damar (oyuk): yapragin icine ince siyah cizgi
    c.line([(x, y), (x + boy * 0.8 * ca, y + boy * 0.8 * sa)], fill=0, width=max(1, int(en * 0.12)))


def sarmal(c, cx, cy, r0, aci0, yon, tur, kalin, sonum=0.22):
    pts = []
    adim = 120
    for k in range(adim + 1):
        th = tur * math.tau * k / adim
        r = r0 * math.exp(-sonum * th)
        a = aci0 + yon * th
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    egri_ciz(c, pts, kalin, kalin * 0.4)
    ex, ey = pts[-1]
    rr = kalin * 0.85
    c.ellipse([ex - rr, ey - rr, ex + rr, ey + rr], fill=255)
    return pts


def filiz(c, dal_y, bas_x, merkez, yon, tur, kalin, sonum=0.22):
    """daldan (bas_x noktasindan) cikip merkez etrafinda kivrilan sarmal: dala bagli."""
    px, py = bas_x, dal_y(bas_x)
    cx, cy = merkez
    r0 = math.hypot(px - cx, py - cy)
    a0 = math.atan2(py - cy, px - cx)
    return sarmal(c, cx, cy, r0, a0, yon, tur, kalin, sonum)


def panel(W, H, tohum=3):
    rng = np.random.default_rng(tohum)
    w, h = W * S, H * S
    im = Image.new("L", (w, h), 0)
    c = ImageDraw.Draw(im)
    # cerceve: kalin dis cizgi + ince ic cizgi, koseler yuvarlak
    m = 0.07 * h
    c.rounded_rectangle([m, m, w - m, h - m], radius=0.18 * h, outline=255, width=int(0.045 * h))
    m2 = 0.17 * h
    c.rounded_rectangle([m2, m2, w - m2, h - m2], radius=0.1 * h, outline=255, width=max(1, int(0.016 * h)))
    # ic alan: ortadan dalgali dal; her tepe / cukurda bos tarafa buyuk sarmal, dal tarafina kucuk sarmal, aralarda yaprak
    x0, x1 = 0.34 * h, w - 0.34 * h
    cy = h / 2
    a = 0.15 * h
    L = 1.55 * h                       # dal dalga boyu
    kalin = 0.03 * h
    dal_y = lambda x: cy + a * math.sin(math.tau * (x - x0) / L)
    egim = lambda x: math.atan(a * math.tau / L * math.cos(math.tau * (x - x0) / L))
    n = int((x1 - x0) / 2)
    egri_ciz(c, [(x0 + (x1 - x0) * k / n, dal_y(x0 + (x1 - x0) * k / n)) for k in range(n + 1)], kalin, kalin)
    yarim = L / 2
    k = 0
    xc = x0 + L / 4
    while xc < x1 - 0.25 * h:
        s = 1 if k % 2 == 0 else -1      # +1: dal asagida (resimde y buyuk), bos taraf yukari
        f = -s
        # buyuk sarmal: tepenin biraz gerisinden kalkar, bos tarafta kivrilir
        filiz(c, dal_y, xc - 0.05 * h, (xc + 0.12 * h, cy + f * 0.07 * h), s, 1.55, kalin * 0.9)
        # kucuk sarmal: tepeden sonra dal tarafina
        if xc + 0.42 * h < x1 and not SADE:
            filiz(c, dal_y, xc + 0.2 * h, (xc + 0.3 * h, cy + s * 0.165 * h), -s, 1.35, kalin * 0.6)
        # yaprak cifti: tepeden once, bos tarafa ve dal tarafina (sadede tek yaprak)
        xl = xc - 0.24 * h
        if xl > x0 + 0.05 * h:
            e = egim(xl)
            yaprak(c, xl, dal_y(xl), e + math.pi + f * 0.75 + rng.uniform(-0.08, 0.08), 0.2 * h, 0.075 * h)
            if not SADE:
                yaprak(c, xl, dal_y(xl), e + math.pi - f * 0.85 + rng.uniform(-0.08, 0.08), 0.14 * h, 0.055 * h)
        xc += yarim
        k += 1
    # uclarda bitis sarmallari (dalin ucundan)
    if not SADE:
        filiz(c, dal_y, x0, (x0 + 0.1 * h, dal_y(x0) - 0.09 * h), 1, 1.4, kalin * 0.75)
        filiz(c, dal_y, x1, (x1 - 0.1 * h, dal_y(x1) + 0.09 * h * (1 if dal_y(x1) < cy else -1)), 1, 1.4, kalin * 0.75)
    return bitir(im, W, H, h)


def bitir(im, W, H, o):
    """ust ornekli cizimden R (desen) + G (kesik kenari: desenin hemen cevresi) kucuk goruntu."""
    # genisletme: buyuk cekirdekli MaxFilter cok yavas (dikey madalyonda dakikalar) -> kutu bulaniklik + esik ayni isi gorur
    r = max(1, int(0.012 * o))
    genis = im.filter(ImageFilter.BoxBlur(r)).point(lambda v: 255 if v > 6 else 0)
    ana = np.array(im, dtype=np.float32) / 255.0
    kenar = np.clip(np.array(genis, dtype=np.float32) / 255.0 - ana, 0, 1)
    kucuk = lambda arr: np.array(Image.fromarray((arr * 255).astype(np.uint8)).resize((W, H), Image.LANCZOS), dtype=np.uint8)
    R = kucuk(ana)
    G = kucuk(kenar)
    B = np.zeros_like(R)
    return Image.fromarray(np.dstack([R, G, B]), "RGB")


# ---------------------------------------------------------------- 2. aile: defne (magnum) ve gul (pompali)
def pahli_cerceve(c, x0, y0, x1, y1, pah, kalin):
    """koseleri pahli (kesik) dikdortgen cerceve: kelesteki yuvarlak koseden farkli dursun."""
    p = [(x0 + pah, y0), (x1 - pah, y0), (x1, y0 + pah), (x1, y1 - pah), (x1 - pah, y1), (x0 + pah, y1), (x0, y1 - pah), (x0, y0 + pah), (x0 + pah, y0)]
    c.line(p, fill=255, width=max(1, int(kalin)), joint="curve")


def oyma_cerceve(c, x0, y0, x1, y1, r, kalin):
    """koseleri ice dogru oyulmus (ceyrek daire) cerceve: gul panelinin klasik siniri."""
    adim = 12
    ts = [math.pi / 2 * k / adim for k in range(adim + 1)]
    yollar = [(x0 + r, y0), (x1 - r, y0)]
    yollar += [(x1 - r * math.cos(t), y0 + r * math.sin(t)) for t in ts]          # sag ust: merkez kosede -> ice oyuk
    yollar += [(x1, y1 - r)]
    yollar += [(x1 - r * math.sin(t), y1 - r * math.cos(t)) for t in ts]          # sag alt
    yollar += [(x0 + r, y1)]
    yollar += [(x0 + r * math.cos(t), y1 - r * math.sin(t)) for t in ts]          # sol alt
    yollar += [(x0, y0 + r)]
    yollar += [(x0 + r * math.sin(t), y0 + r * math.cos(t)) for t in ts]          # sol ust
    yollar += [(x0 + r, y0)]
    c.line(yollar, fill=255, width=max(1, int(kalin)), joint="curve")


def inci_dizisi(c, noktalar, r, aralik):
    """yol boyunca esit aralikli kucuk noktalar (boncuk dizisi)."""
    toplam = 0.0
    sonraki = 0.0
    for (ax, ay), (bx, by) in zip(noktalar[:-1], noktalar[1:]):
        L = math.hypot(bx - ax, by - ay)
        while sonraki <= toplam + L:
            t = (sonraki - toplam) / max(L, 1e-9)
            x, y = ax + (bx - ax) * t, ay + (by - ay) * t
            c.ellipse([x - r, y - r, x + r, y + r], fill=255)
            sonraki += aralik
        toplam += L


def elips_cizgi(c, cx, cy, rx, ry, aci, kalin, dolu=False):
    ca, sa = math.cos(aci), math.sin(aci)
    pts = []
    for k in range(49):
        t = math.tau * k / 48
        px, py = rx * math.cos(t), ry * math.sin(t)
        pts.append((cx + px * ca - py * sa, cy + px * sa + py * ca))
    if dolu:
        c.polygon(pts, fill=255)
    else:
        c.line(pts, fill=255, width=max(1, int(kalin)), joint="curve")


def defne_dali(c, yol, kalin, yaprak_boy, yaprak_en, aralik, aci=0.62, meyve=True):
    """defne dali: sap boyunca cift yapraklar (buyumeye dogru bakar, uca dogru kuculur), aralarda meyve."""
    egri_ciz(c, yol, kalin, kalin * 0.55)
    uzunluk = [0.0]
    for (ax, ay), (bx, by) in zip(yol[:-1], yol[1:]):
        uzunluk.append(uzunluk[-1] + math.hypot(bx - ax, by - ay))
    toplam = uzunluk[-1]

    def nokta(s):
        for i in range(len(yol) - 1):
            if uzunluk[i + 1] >= s:
                t = (s - uzunluk[i]) / max(1e-9, uzunluk[i + 1] - uzunluk[i])
                (ax, ay), (bx, by) = yol[i], yol[i + 1]
                return ax + (bx - ax) * t, ay + (by - ay) * t, math.atan2(by - ay, bx - ax)
        (ax, ay), (bx, by) = yol[-2], yol[-1]
        return bx, by, math.atan2(by - ay, bx - ax)

    s = aralik * 0.6
    k = 0
    while s < toplam - aralik * 0.25:
        x, y, e = nokta(s)
        olc = 1.0 - 0.45 * (s / toplam)
        for taraf in (1, -1):
            yaprak(c, x, y, e + taraf * aci, yaprak_boy * olc, yaprak_en * olc)
        if meyve and k % 3 == 1:
            r = yaprak_en * 0.28 * olc
            mx, my = x + math.cos(e + 1.57) * yaprak_en * 0.55, y + math.sin(e + 1.57) * yaprak_en * 0.55
            c.ellipse([mx - r, my - r, mx + r, my + r], fill=255)
        s += aralik
        k += 1
    x, y, e = nokta(toplam)
    yaprak(c, x, y, e, yaprak_boy * 0.6, yaprak_en * 0.6)


def defne_serit(W, H, tohum=1):
    """uzun ince bant: pahli cerceve + boncuk dizisi + dalgali tek defne dali, uclarda kurdele."""
    w, h = W * S, H * S
    o = h
    im = Image.new("L", (w, h), 0)
    c = ImageDraw.Draw(im)
    m = 0.07 * o
    pahli_cerceve(c, m, m, w - m, h - m, 0.2 * o, 0.05 * o)
    m2 = 0.2 * o
    yb = (m + m2) / 2 * 0.98
    if not SADE:
        pahli_cerceve(c, m2, m2, w - m2, h - m2, 0.1 * o, 0.017 * o)
        inci_dizisi(c, [(m + 0.25 * o, yb + 0.004 * o), (w - m - 0.25 * o, yb + 0.004 * o)], 0.022 * o, 0.09 * o)
        inci_dizisi(c, [(m + 0.25 * o, h - yb), (w - m - 0.25 * o, h - yb)], 0.022 * o, 0.09 * o)
    x0, x1 = (0.36 if not SADE else 0.3) * o, w - 0.3 * o
    cy = h / 2
    n = 80
    yol = [(x0 + (x1 - x0) * k / n, cy + 0.06 * o * math.sin(math.tau * k / n * (x1 - x0) / (2.4 * o))) for k in range(n + 1)]
    # sadede yapraklar seyrek ve meyvesiz
    defne_dali(c, yol, 0.028 * o, 0.3 * o, 0.11 * o, 0.19 * o if not SADE else 0.27 * o, meyve=not SADE)
    # sol uc: kurdele dugumu (iki ilmek)
    if not SADE:
        for taraf in (1, -1):
            elips_cizgi(c, x0 - 0.06 * o, cy + taraf * 0.09 * o, 0.08 * o, 0.05 * o, taraf * 0.5, 0.022 * o)
    return bitir(im, W, H, o)


def defne_madalyon(W, H, tohum=2):
    """dikey madalyon: pahli cerceve, oval kartus, iki defne dalindan celenk, ortada gul pencere (rozet), altta kurdele."""
    w, h = W * S, H * S
    o = min(w, h)
    im = Image.new("L", (w, h), 0)
    c = ImageDraw.Draw(im)
    m = 0.05 * o
    pahli_cerceve(c, m, m, w - m, h - m, 0.18 * o, 0.045 * o)
    cx, cy = w / 2, h / 2
    rx, ry = w * 0.4, h * 0.41
    elips_cizgi(c, cx, cy, rx, ry, 0.0, 0.026 * o)
    if not SADE:
        elips_cizgi(c, cx, cy, rx * 0.93, ry * 0.95, 0.0, 0.01 * o)
    # celenk: oval icinde iki dal, alttan yukari (sadede yapraklar seyrek)
    rx2, ry2 = rx * 0.7, ry * 0.74
    sol = [(cx + rx2 * math.cos(math.radians(a)), cy + ry2 * math.sin(math.radians(a))) for a in range(100, 262, 4)]
    sag = [(cx + rx2 * math.cos(math.radians(a)), cy + ry2 * math.sin(math.radians(a))) for a in range(80, -82, -4)]
    for yol in (sol, sag):
        if SADE:
            defne_dali(c, yol, 0.03 * o, 0.2 * o, 0.082 * o, 0.19 * o, aci=0.7, meyve=False)
        else:
            defne_dali(c, yol, 0.028 * o, 0.2 * o, 0.078 * o, 0.13 * o, aci=0.7)
    # gul pencere: sadede 8 yaprak + tek halka + orta nokta
    yaprak_sayisi = 8 if SADE else 10
    for k in range(yaprak_sayisi):
        a = math.tau * k / yaprak_sayisi
        elips_cizgi(c, cx + math.cos(a) * 0.1 * o, cy + math.sin(a) * 0.1 * o, 0.075 * o, 0.032 * o, a, 0.0, dolu=True)
    for r, kal in ((0.06 * o, 0.0), (0.035 * o, 0.0)):
        c.ellipse([cx - r, cy - r, cx + r, cy + r], fill=255 if r < 0.05 * o else 0)
    c.ellipse([cx - 0.022 * o, cy - 0.022 * o, cx + 0.022 * o, cy + 0.022 * o], fill=255)
    if not SADE:
        # kurdele: alt ortada iki ilmek + iki kuyruk
        by = cy + ry2 + 0.02 * o
        for taraf in (1, -1):
            elips_cizgi(c, cx + taraf * 0.08 * o, by, 0.075 * o, 0.04 * o, taraf * 0.35, 0.02 * o)
            egri_ciz(c, [(cx, by), (cx + taraf * 0.05 * o, by + 0.08 * o), (cx + taraf * 0.09 * o, by + 0.13 * o)], 0.022 * o, 0.012 * o)
        c.ellipse([cx - 0.025 * o, by - 0.025 * o, cx + 0.025 * o, by + 0.025 * o], fill=255)
        # dis koseler: kucuk uclu yildizlar (dort kose)
        for (px, py) in ((m + 0.2 * o, m + 0.2 * o), (w - m - 0.2 * o, m + 0.2 * o), (m + 0.2 * o, h - m - 0.2 * o), (w - m - 0.2 * o, h - m - 0.2 * o)):
            for k in range(4):
                a = math.tau * k / 4 + math.pi / 4
                yaprak(c, px, py, a, 0.08 * o, 0.035 * o)
    return bitir(im, W, H, o)


def gul(c, cx, cy, R, kalin):
    """ustten gul: ortada sarmal tomurcuk, iki halka tac yaprak (cizgi), en distaki dolu."""
    # dis halka dolu (kakma levha), ic halka cizgi, orta sarmal: kabarcik kumesi gibi durmasin
    for k in range(7):
        a = math.tau * k / 7
        elips_cizgi(c, cx + math.cos(a) * R * 0.8, cy + math.sin(a) * R * 0.8, R * 0.3, R * 0.2, a + 1.57, 0.0, dolu=True)
    c.ellipse([cx - R * 0.66, cy - R * 0.66, cx + R * 0.66, cy + R * 0.66], fill=0)
    for k in range(5):
        a = math.tau * k / 5 + 0.3
        elips_cizgi(c, cx + math.cos(a) * R * 0.38, cy + math.sin(a) * R * 0.38, R * 0.3, R * 0.2, a + 1.57, kalin)
    c.ellipse([cx - R * 0.22, cy - R * 0.22, cx + R * 0.22, cy + R * 0.22], fill=0)
    sarmal(c, cx, cy, R * 0.2, 0.0, 1, 1.5, kalin * 0.9, 0.32)


def gul_panel(W, H, tohum=4):
    """yan plaka: oyma koseli cerceve + boncuk dizisi, ortada gul, iki yana yaprakli C kivrimlar, koselerde kucuk cicekler."""
    rng = np.random.default_rng(tohum)
    w, h = W * S, H * S
    o = min(w, h)
    im = Image.new("L", (w, h), 0)
    c = ImageDraw.Draw(im)
    m = 0.06 * o
    oyma_cerceve(c, m, m, w - m, h - m, 0.16 * o, 0.04 * o)
    m2 = 0.15 * o
    oyma_cerceve(c, m2, m2, w - m2, h - m2, 0.1 * o, 0.014 * o)
    cx, cy = w / 2, h / 2
    R = 0.24 * o
    kal = 0.02 * o
    gul(c, cx, cy, R, kal)
    for taraf in (1, -1):
        # gulun yanindan cikan buyuk C kivrim ve ucunda sarmal
        bx = cx + taraf * R * 1.05
        yol = []
        for k in range(41):
            t = k / 40
            x = bx + taraf * (t * 0.72 * (w / 2 - m2 - R * 1.1))
            y = cy - 0.16 * o * math.sin(math.pi * t) * (1 if taraf > 0 else -1)
            yol.append((x, y))
        egri_ciz(c, yol, kal * 1.3, kal)
        ex, ey = yol[-1]
        merkez = (ex - taraf * 0.02 * o, ey + 0.12 * o * (1 if taraf > 0 else -1))
        filiz(c, lambda x, ey=ey: ey, ex, merkez, taraf if taraf > 0 else 1, 1.3, kal * 1.1)
        # kivrim boyunca yapraklar (sadede ortada tek yaprak)
        for t in ((0.25, 0.5, 0.75) if not SADE else (0.5,)):
            i = int(t * 40)
            x, y = yol[i]
            (ax, ay), (bxx, byy) = yol[i - 1], yol[i + 1]
            e = math.atan2(byy - ay, bxx - ax)
            yaprak(c, x, y, e + 0.9 * taraf + rng.uniform(-0.1, 0.1), 0.2 * o, 0.075 * o)
            if not SADE:
                yaprak(c, x, y, e - 0.9 * taraf + rng.uniform(-0.1, 0.1), 0.15 * o, 0.06 * o)
    # gulun ust / alt capraz yapraklari
    for a in (0.75, 2.39, 3.89, 5.53):
        yaprak(c, cx + math.cos(a) * R * 1.0, cy + math.sin(a) * R * 1.0, a, 0.17 * o, 0.07 * o)
    if not SADE:
        # koselerde bes yaprakli kucuk cicekler
        for (px, py) in ((m2 + 0.17 * o, m2 + 0.17 * o), (w - m2 - 0.17 * o, m2 + 0.17 * o), (m2 + 0.17 * o, h - m2 - 0.17 * o), (w - m2 - 0.17 * o, h - m2 - 0.17 * o)):
            for k in range(5):
                a = math.tau * k / 5
                elips_cizgi(c, px + math.cos(a) * 0.045 * o, py + math.sin(a) * 0.045 * o, 0.04 * o, 0.022 * o, a, 0.0, dolu=True)
            c.ellipse([px - 0.018 * o, py - 0.018 * o, px + 0.018 * o, py + 0.018 * o], fill=0)
        # ic cerceve boyunca boncuk dizisi
        b = (m + m2) / 2
        inci_dizisi(c, [(b + 0.2 * o, b), (w - b - 0.2 * o, b)], 0.016 * o, 0.06 * o)
        inci_dizisi(c, [(b + 0.2 * o, h - b), (w - b - 0.2 * o, h - b)], 0.016 * o, 0.06 * o)
    return bitir(im, W, H, o)


# panel adi -> (genislik, yukseklik metre, uretici): goruntu orani buradan
PANELLER = {
    "keles_alici": (0.157, 0.029, panel),
    "keles_kapak": (0.143, 0.024, panel),
    "sniper_alici": (0.125, 0.023, panel),
    "magnum_madalyon": (0.052, 0.085, defne_madalyon),
    "magnum_serit_alt": (0.087, 0.024, defne_serit),
    "magnum_serit_namlu": (0.15, 0.021, defne_serit),
    "pompali_yan": (0.094, 0.035, gul_panel),
}

if __name__ == "__main__":
    cikti = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "desen")
    os.makedirs(cikti, exist_ok=True)
    secim = sys.argv[2].split(",") if len(sys.argv) > 2 else list(PANELLER)
    for i, (ad, (gw, gh, uretici)) in enumerate(PANELLER.items()):
        if ad not in secim:
            continue
        if gw >= gh:
            W = 2048
            H = max(64, int(round(W * gh / gw)))
        else:
            H = 2048
            W = max(64, int(round(H * gw / gh)))
        uretici(W, H, tohum=3 + i).save(os.path.join(cikti, ad + ".png"))
        print("yazildi", ad, W, H)
