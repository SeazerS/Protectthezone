"""acilis girisi 4. surum (FENER kavrami) duvar dokulari (numpy + PIL, sistem python'u):
  fener_duvar.png  5120x1440  koridor duvari panoramasi: yirtik karantina ilani, kazinmis gun cetelesi, cocuk resmi, kazinmis "CIKIS YOK",
                             kanli el izleri, kazinmis "SES CIKARMA / DUYUYORLAR", sagda karanlik kapi bosluğu (zombi oyunda buraya bindirilir)
  fener_son.png    2048x1152  son duvar: kazinmis "BOLGEYI" + kanla yazilmis "KORU."
Dokular fenerle TAM AYDINLATILMIS gibi uretilir (sicak ton); karanlik / huzme maskesi oyunda (AcilisGirisi.cs) bindirilir.
kullanim: python duvar_uret.py <cikti klasoru>
"""
import os, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

FONT = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone\Assets\Font\RussoOne-Regular.ttf"
CIKTI = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "doku")
os.makedirs(CIKTI, exist_ok=True)
rng = np.random.default_rng(1711)


def smooth(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def gurultu(w, h, taban=4, oktav=6, kalicilik=0.55, tohum=None):
    """deger gurultusu 0..1 (ust orneklenmis rastgele izgaralar toplami)"""
    r = np.random.default_rng(tohum) if tohum is not None else rng
    out = np.zeros((h, w), np.float32)
    amp, top = 1.0, 0.0
    for o in range(oktav):
        ws = taban * (2 ** o)
        hs = max(2, int(round(ws * h / w)))
        g = Image.fromarray((r.random((hs + 1, ws + 1)) * 255).astype(np.uint8)).resize((w, h), Image.BICUBIC)
        out += np.asarray(g, np.float32) / 255.0 * amp
        top += amp
        amp *= kalicilik
    out /= top
    lo, hi = out.min(), out.max()
    return (out - lo) / max(1e-6, hi - lo)


def beton(w, h, tohum=3):
    """sicak fenerle aydinlanmis kirli beton: lekeler, catlaklar, alt kisimda rutubet, zemin bandi"""
    r = np.random.default_rng(tohum)
    buyuk = gurultu(w, h, 3, 4, 0.6, tohum + 1)
    orta = gurultu(w, h, 24, 4, 0.5, tohum + 2)
    ince = gurultu(w, h, 160, 3, 0.5, tohum + 3)
    v = 0.44 + 0.20 * (buyuk - 0.5) + 0.10 * (orta - 0.5) + 0.06 * (ince - 0.5)
    v += (r.random((h, w)) - 0.5) * 0.045
    yy = np.linspace(0, 1, h)[:, None]
    # alt kisim rutubetli / islak koyu
    v *= 1.0 - 0.42 * smooth((yy - 0.6) / 0.3) * (0.5 + 0.5 * gurultu(w, h, 6, 3, 0.5, tohum + 4))
    # zemin bandi (alt %17): daha koyu, yatay cizgili; supurgelik kenari
    zemin = smooth((yy - 0.83) / 0.012)
    v = v * (1 - zemin) + zemin * (0.22 + 0.06 * gurultu(w, h, 40, 3, 0.5, tohum + 5) + 0.04 * (orta - 0.5))
    v[int(h * 0.828):int(h * 0.836)] *= 0.55
    v[int(h * 0.836):int(h * 0.840)] *= 1.35
    img = np.stack([v * 1.00, v * 0.92, v * 0.80], axis=-1)
    # koyu lekeler ve akmalar
    lek = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(lek)
    for _ in range(int(w / 110)):
        cx, cy = r.uniform(0, w), r.uniform(0, h * 0.85)
        rx, ry = r.uniform(40, 220), r.uniform(30, 160)
        d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=int(r.uniform(90, 200)))
        if r.random() < 0.5:
            for k in range(int(r.uniform(1, 4))):
                x = cx + r.uniform(-rx * 0.6, rx * 0.6)
                d.line([(x, cy), (x + r.uniform(-8, 8), cy + r.uniform(60, 420))], fill=int(r.uniform(80, 160)), width=int(r.uniform(2, 6)))
    lek = lek.filter(ImageFilter.GaussianBlur(18))
    la = np.asarray(lek, np.float32) / 255.0 * (0.4 + 0.6 * gurultu(w, h, 30, 3, 0.5, tohum + 6))
    img *= (1.0 - 0.5 * la)[..., None]
    # catlaklar: ince koyu cizgi + bir piksel kaymis acik kenar
    cat = Image.new("L", (w, h), 0)
    d = ImageDraw.Draw(cat)
    for _ in range(int(w / 260)):
        x, y = r.uniform(0, w), r.uniform(0, h * 0.8)
        a = r.uniform(-1.2, 1.2) + (math.pi / 2 if r.random() < 0.5 else 0)
        pts = [(x, y)]
        for k in range(int(r.uniform(12, 50))):
            a += r.uniform(-0.5, 0.5)
            x += math.cos(a) * r.uniform(6, 22); y += math.sin(a) * r.uniform(6, 22)
            pts.append((x, y))
            if r.random() < 0.08:
                # dal
                bx, by, ba = x, y, a + r.uniform(0.6, 1.4) * (1 if r.random() < 0.5 else -1)
                dal = [(bx, by)]
                for q in range(int(r.uniform(3, 12))):
                    ba += r.uniform(-0.4, 0.4); bx += math.cos(ba) * 10; by += math.sin(ba) * 10; dal.append((bx, by))
                d.line(dal, fill=255, width=1)
        d.line(pts, fill=255, width=int(r.uniform(1, 3)))
    ca = np.asarray(cat, np.float32) / 255.0
    acik = np.roll(ca, (1, 1), axis=(0, 1))
    img *= (1.0 - 0.6 * ca)[..., None]
    img += (0.22 * acik * (1 - ca))[..., None]
    return np.clip(img, 0, 1)


def yazi_maskesi(metin, boy, aci=0.0, pay=40):
    f = ImageFont.truetype(FONT, boy)
    bb = f.getbbox(metin)
    tw, th = bb[2] - bb[0] + pay * 2, bb[3] - bb[1] + pay * 2
    m = Image.new("L", (tw, th), 0)
    ImageDraw.Draw(m).text((pay - bb[0], pay - bb[1]), metin, font=f, fill=255)
    if aci: m = m.rotate(aci, resample=Image.BICUBIC, expand=True)
    return m


def yapistir_maske(hedef, maske, x, y):
    """L maskesini (0..1 float) buyuk duzleme koyar (sol ust x, y)"""
    a = np.asarray(maske, np.float32) / 255.0
    h, w = a.shape
    H, W = hedef.shape[:2]
    x0, y0 = int(x), int(y)
    x1, y1 = min(W, x0 + w), min(H, y0 + h)
    sx, sy = max(0, -x0), max(0, -y0)
    x0, y0 = max(0, x0), max(0, y0)
    if x1 <= x0 or y1 <= y0: return
    hedef[y0:y1, x0:x1] = np.maximum(hedef[y0:y1, x0:x1], a[sy:sy + (y1 - y0), sx:sx + (x1 - x0)])


def kazi(img, metin, x, y, boy, aci=0.0, guc=1.0, tohum=7):
    """betona civiyle kazinmis yazi: koyu oluk, sag-alt kenari isikli, icinde ince parlak cizikler, cevresinde sapmis cizikler"""
    r = np.random.default_rng(tohum)
    H, W = img.shape[:2]
    m = yazi_maskesi(metin, boy, aci)
    mask = np.zeros((H, W), np.float32)
    yapistir_maske(mask, m, x, y)
    mi = Image.fromarray((mask * 255).astype(np.uint8))
    oluk = np.asarray(mi.filter(ImageFilter.MaxFilter(5)).filter(ImageFilter.GaussianBlur(1.2)), np.float32) / 255.0
    kenar_isik = np.clip(np.roll(oluk, (3, 3), axis=(0, 1)) - oluk, 0, 1)
    ic = gurultu(W, H, 200, 2, 0.5, tohum + 11)
    img *= (1.0 - guc * 0.62 * oluk * (0.7 + 0.3 * ic))[..., None]
    img += (guc * 0.30 * kenar_isik)[..., None] * np.array([1.0, 0.95, 0.85], np.float32)
    # ciziklar: maskenin icinde kisa parlak cizgiler
    ciz = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(ciz)
    ys, xs = np.nonzero(mask > 0.5)
    if len(xs):
        n = max(30, len(xs) // 55)
        sec = r.integers(0, len(xs), n)
        for i in sec:
            cx, cy = xs[i], ys[i]
            a = math.radians(r.uniform(55, 125)) if r.random() < 0.7 else r.uniform(0, math.pi)
            L = r.uniform(5, 16)
            d.line([(cx - math.cos(a) * L, cy - math.sin(a) * L), (cx + math.cos(a) * L, cy + math.sin(a) * L)], fill=int(r.uniform(120, 255)), width=1)
        # sapan uzun cizikler
        bx0, bx1, by0, by1 = xs.min(), xs.max(), ys.min(), ys.max()
        for _ in range(int(r.uniform(4, 9))):
            cx, cy = r.uniform(bx0, bx1), r.uniform(by0, by1)
            a = math.radians(r.uniform(60, 120))
            L = r.uniform(30, 140)
            d.line([(cx, cy), (cx + math.cos(a) * L, cy + math.sin(a) * L)], fill=int(r.uniform(90, 170)), width=1)
    ca = np.asarray(ciz, np.float32) / 255.0
    img += (guc * 0.55 * ca)[..., None] * np.array([1.0, 0.97, 0.9], np.float32)
    np.clip(img, 0, 1, out=img)


def kagit(w, h, renk=(0.80, 0.74, 0.60), tohum=5, yirtik=True):
    """eski kagit (RGBA float): sararmis, lekeli, kenarlari yirtik, katlanma izleri"""
    r = np.random.default_rng(tohum)
    g = gurultu(w, h, 6, 4, 0.55, tohum + 1)
    v = np.stack([np.full((h, w), c, np.float32) for c in renk], axis=-1) * (0.85 + 0.3 * g)[..., None]
    # kenar sararmasi
    yy, xx = np.mgrid[0:h, 0:w]
    kenar = np.minimum(np.minimum(xx, w - xx), np.minimum(yy, h - yy)) / min(w, h)
    v *= (0.72 + 0.28 * smooth(kenar / 0.18))[..., None]
    # kahverengi lekeler
    lek = Image.new("L", (w, h), 0); d = ImageDraw.Draw(lek)
    for _ in range(5):
        cx, cy, rr = r.uniform(0, w), r.uniform(0, h), r.uniform(20, 90)
        d.ellipse([cx - rr, cy - rr * 0.7, cx + rr, cy + rr * 0.7], fill=int(r.uniform(60, 140)))
    la = np.asarray(lek.filter(ImageFilter.GaussianBlur(10)), np.float32) / 255.0
    v *= (1 - 0.35 * la)[..., None]; v[..., 2] *= (1 - 0.25 * la)
    # katlanma izleri
    for fx in (w * 0.5,):
        v[:, int(fx) - 1:int(fx) + 1] *= 0.86
    v[int(h * 0.5) - 1:int(h * 0.5) + 1, :] *= 0.9
    a = np.ones((h, w), np.float32)
    if yirtik:
        m = Image.new("L", (w, h), 255); d = ImageDraw.Draw(m)
        # sag alt kose ve alt kenar yirtik
        pts = [(w, h * 0.55)]
        x = w
        while x > w * 0.35:
            x -= r.uniform(8, 26)
            pts.append((x, h - r.uniform(0, 48) - (w - x) * 0.12))
        pts += [(x, h), (w, h)]
        d.polygon(pts, fill=0)
        a = np.asarray(m.filter(ImageFilter.GaussianBlur(0.7)), np.float32) / 255.0
        # delik
        if r.random() < 0.7:
            cx, cy = r.uniform(w * 0.1, w * 0.4), r.uniform(h * 0.6, h * 0.9)
            mm = Image.new("L", (w, h), 255); ImageDraw.Draw(mm).ellipse([cx - 14, cy - 10, cx + 14, cy + 10], fill=0)
            a *= np.asarray(mm, np.float32) / 255.0
    return np.concatenate([v, a[..., None]], axis=-1)


def metin_ciz(rgba, metin, x, y, boy, renk, hiza="sol", kalin=False, aci=0.0):
    im = Image.fromarray((np.clip(rgba[..., :3], 0, 1) * 255).astype(np.uint8))
    f = ImageFont.truetype(FONT, boy)
    d = ImageDraw.Draw(im)
    if hiza == "orta":
        bb = f.getbbox(metin); x = x - (bb[2] - bb[0]) / 2 - bb[0]
    d.text((x, y), metin, font=f, fill=tuple(int(c * 255) for c in renk))
    if kalin: d.text((x + 1, y), metin, font=f, fill=tuple(int(c * 255) for c in renk))
    rgba[..., :3] = np.asarray(im, np.float32) / 255.0


def damga(rgba, metin, cx, cy, boy, aci, tohum=9):
    """kirmizi murekkep damgasi: cerceveli yazi, lekeli / eksik basilmis"""
    r = np.random.default_rng(tohum)
    h, w = rgba.shape[:2]
    f = ImageFont.truetype(FONT, boy)
    bb = f.getbbox(metin)
    tw, th = bb[2] - bb[0] + 60, bb[3] - bb[1] + 44
    m = Image.new("L", (tw, th), 0); d = ImageDraw.Draw(m)
    d.rectangle([4, 4, tw - 5, th - 5], outline=255, width=6)
    d.text((30 - bb[0], 22 - bb[1]), metin, font=f, fill=255)
    m = m.rotate(aci, resample=Image.BICUBIC, expand=True)
    a = np.asarray(m, np.float32) / 255.0
    mh, mw = a.shape
    g = gurultu(mw, mh, 10, 3, 0.5, tohum + 2)
    a *= np.clip((g - 0.25) * 2.2, 0, 1) * r.uniform(0.75, 0.95)
    x0, y0 = int(cx - mw / 2), int(cy - mh / 2)
    x1, y1 = min(w, x0 + mw), min(h, y0 + mh)
    sx, sy = max(0, -x0), max(0, -y0); x0, y0 = max(0, x0), max(0, y0)
    if x1 <= x0 or y1 <= y0: return
    aa = a[sy:sy + (y1 - y0), sx:sx + (x1 - x0)][..., None]
    rgba[y0:y1, x0:x1, :3] = rgba[y0:y1, x0:x1, :3] * (1 - aa * 0.9) + np.array([0.62, 0.06, 0.05], np.float32) * aa * 0.9


def bant(rgba, x, y, w, h, aci, tohum=4):
    """yari saydam sari bant parcasi"""
    r = np.random.default_rng(tohum)
    H, W = rgba.shape[:2]
    m = Image.new("L", (w, h), 0); ImageDraw.Draw(m).rectangle([0, 0, w, h], fill=255)
    m = m.rotate(aci, expand=True, resample=Image.BICUBIC)
    a = np.asarray(m, np.float32) / 255.0 * 0.55
    mh, mw = a.shape
    x0, y0 = int(x - mw / 2), int(y - mh / 2)
    x1, y1 = min(W, x0 + mw), min(H, y0 + mh)
    sx, sy = max(0, -x0), max(0, -y0); x0, y0 = max(0, x0), max(0, y0)
    if x1 <= x0 or y1 <= y0: return
    aa = a[sy:sy + (y1 - y0), sx:sx + (x1 - x0)][..., None]
    rgba[y0:y1, x0:x1, :3] = rgba[y0:y1, x0:x1, :3] * (1 - aa) + np.array([0.86, 0.80, 0.55], np.float32) * aa
    rgba[y0:y1, x0:x1, 3:] = np.maximum(rgba[y0:y1, x0:x1, 3:], aa * 1.6)


def bindir(img, rgba, x, y, aci=0.0, golge=True):
    """RGBA float parcayi duvara koyar (sol ust x,y; aci derece), altina yumusak golge"""
    H, W = img.shape[:2]
    pil = Image.fromarray((np.clip(rgba, 0, 1) * 255).astype(np.uint8), "RGBA")
    if aci: pil = pil.rotate(aci, resample=Image.BICUBIC, expand=True)
    a = np.asarray(pil, np.float32) / 255.0
    h, w = a.shape[:2]
    if golge:
        gm = Image.fromarray((a[..., 3] * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(9))
        ga = np.asarray(gm, np.float32) / 255.0 * 0.55
        _karistir(img, ga, np.zeros(3, np.float32), x + 7, y + 10)
    _karistir(img, a[..., 3], a[..., :3], x, y)


def _karistir(img, alfa, renk, x, y):
    H, W = img.shape[:2]
    h, w = alfa.shape
    x0, y0 = int(x), int(y)
    x1, y1 = min(W, x0 + w), min(H, y0 + h)
    sx, sy = max(0, -x0), max(0, -y0); x0, y0 = max(0, x0), max(0, y0)
    if x1 <= x0 or y1 <= y0: return
    aa = alfa[sy:sy + (y1 - y0), sx:sx + (x1 - x0)][..., None]
    rr = renk[sy:sy + (y1 - y0), sx:sx + (x1 - x0)] if renk.ndim == 3 else renk
    img[y0:y1, x0:x1] = img[y0:y1, x0:x1] * (1 - aa) + rr * aa


def el_maskesi(boy=1.0, aci=0.0, tohum=12):
    """acik el izi maskesi (L float, 0..1): avuc + 5 parmak, kenarlari puruzlu"""
    r = np.random.default_rng(tohum)
    w = h = int(330 * boy)
    m = Image.new("L", (w, h), 0); d = ImageDraw.Draw(m)
    cx, cy = w * 0.5, h * 0.60
    px, py = 52 * boy, 64 * boy
    d.ellipse([cx - px, cy - py, cx + px, cy + py], fill=255)
    # parmaklar (serce -> isaret) ve basparmak
    for i, (ang, uz, kal) in enumerate(((-32, 92, 16), (-12, 118, 17), (6, 126, 17), (24, 112, 16))):
        a = math.radians(-90 + ang + r.uniform(-4, 4))
        bx, by = cx + math.cos(a) * px * 0.75, cy + math.sin(a) * py * 0.8
        ex, ey = bx + math.cos(a) * uz * boy, by + math.sin(a) * uz * boy
        d.line([(bx, by), (ex, ey)], fill=255, width=int(kal * 2 * boy))
        d.ellipse([ex - kal * boy, ey - kal * boy, ex + kal * boy, ey + kal * boy], fill=255)
    a = math.radians(-150 + r.uniform(-5, 5))
    bx, by = cx - px * 0.6, cy + py * 0.1
    ex, ey = bx + math.cos(a) * 80 * boy, by + math.sin(a) * 80 * boy
    d.line([(bx, by), (ex, ey)], fill=255, width=int(30 * boy)); d.ellipse([ex - 15 * boy, ey - 15 * boy, ex + 15 * boy, ey + 15 * boy], fill=255)
    if aci: m = m.rotate(aci, resample=Image.BICUBIC, expand=True)
    a = np.asarray(m, np.float32) / 255.0
    hh, ww = a.shape
    g = gurultu(ww, hh, 18, 3, 0.5, tohum + 3)
    a = np.clip(a * (0.55 + 0.7 * g) - 0.08, 0, 1)
    # ic bosluklar (avuc cizgileri)
    g2 = gurultu(ww, hh, 50, 2, 0.5, tohum + 4)
    a *= np.where(g2 > 0.82, 0.25, 1.0)
    return a


def kanli_el(img, x, y, boy=1.0, aci=0.0, surtme=0, tohum=12):
    """kanli el izi; surtme > 0 ise asagi dogru kaydirilarak silinir, ucundan damlalar"""
    r = np.random.default_rng(tohum)
    a = el_maskesi(boy, aci, tohum)
    kan = np.array([0.36, 0.025, 0.02], np.float32)
    H, W = img.shape[:2]
    if surtme > 0:
        adim = 6
        for k in range(0, int(surtme), adim):
            u = k / surtme
            _karistir(img, a * (0.22 * (1 - u) ** 2.2) * r.uniform(0.6, 1.0) * (1.0 - 0.5 * u), kan * (0.8 + 0.2 * u), x + r.uniform(-3, 3) + u * 14, y + k)
    _karistir(img, a * 0.9, kan, x, y)
    # damlalar
    h, w = a.shape
    ys, xs = np.nonzero(a > 0.4)
    if len(xs):
        alt = ys.max()
        for _ in range(int(r.uniform(3, 7))):
            dx = int(r.choice(xs))
            uz = int(r.uniform(30, 260) * boy)
            dm = Image.new("L", (12, uz + 12), 0); ImageDraw.Draw(dm).line([(6, 0), (6, uz)], fill=200, width=int(r.uniform(2, 5)))
            ImageDraw.Draw(dm).ellipse([3, uz - 2, 9, uz + 6], fill=230)
            _karistir(img, np.asarray(dm, np.float32) / 255.0 * 0.85, kan * 0.9, x + dx - 6, y + alt - 6 + surtme)


def cocuk_resmi(tohum=21):
    """cocuk resmi (RGBA): pastel boya; gunes, ev, dort cop adam (biri kirmiziyla karalanmis)"""
    r = np.random.default_rng(tohum)
    w, h = 560, 420
    p = kagit(w, h, (0.86, 0.84, 0.74), tohum, yirtik=False)
    im = Image.fromarray((np.clip(p[..., :3], 0, 1) * 255).astype(np.uint8))
    d = ImageDraw.Draw(im, "RGBA")

    def cizgi(pts, renk, kal=7):
        for k in range(2):
            q = [(x + r.uniform(-2.5, 2.5), y + r.uniform(-2.5, 2.5)) for x, y in pts]
            d.line(q, fill=renk + (170,), width=kal, joint="curve")
    # gunes
    for a in range(0, 360, 30):
        aa = math.radians(a + r.uniform(-6, 6))
        cizgi([(78 + math.cos(aa) * 34, 74 + math.sin(aa) * 34), (78 + math.cos(aa) * 60, 74 + math.sin(aa) * 60)], (235, 200, 40), 5)
    for k in range(3):
        d.ellipse([48 + k, 44 + k, 108 - k, 104 - k], outline=(235, 200, 40, 180), width=6)
    # ev
    cizgi([(380, 200), (380, 330), (520, 330), (520, 200), (380, 200)], (150, 90, 40), 8)
    cizgi([(368, 204), (450, 128), (532, 204)], (200, 50, 40), 8)
    cizgi([(436, 330), (436, 270), (470, 270), (470, 330)], (90, 60, 30), 6)
    # cop adamlar
    adlar = ["ANNE", "BABA", "BEN", "ABİ"]
    renkler = [(60, 90, 190), (40, 40, 40), (40, 160, 70), (120, 60, 150)]
    f = ImageFont.truetype(FONT, 22)
    for i in range(4):
        x = 90 + i * 76
        yb = 200
        boy = 70 if i != 2 else 46
        renk = renkler[i]
        d.ellipse([x - 16, yb - 16, x + 16, yb + 16], outline=renk + (180,), width=5)
        cizgi([(x, yb + 16), (x, yb + 16 + boy)], renk, 6)
        cizgi([(x - 28, yb + 36), (x, yb + 28), (x + 28, yb + 36)], renk, 5)
        cizgi([(x - 22, yb + 16 + boy + 38), (x, yb + 16 + boy), (x + 22, yb + 16 + boy + 38)], renk, 5)
        d.ellipse([x - 5, yb - 6, x - 1, yb - 2], fill=renk + (200,)); d.ellipse([x + 1, yb - 6, x + 5, yb - 2], fill=renk + (200,))
        d.arc([x - 9, yb - 2, x + 9, yb + 10], 10, 170, fill=renk + (200,), width=3)
        d.text((x - f.getbbox(adlar[i])[2] / 2, yb + 16 + boy + 48), adlar[i], font=f, fill=(70, 50, 40, 210))
    # son figur kirmiziyla delice karalanmis
    x = 90 + 3 * 76
    for _ in range(26):
        pts = [(x + r.uniform(-48, 48), 180 + r.uniform(0, 160)) for _ in range(4)]
        d.line(pts, fill=(190, 20, 15, 150), width=int(r.uniform(5, 10)))
    p[..., :3] = np.asarray(im, np.float32) / 255.0
    return p


def kan_yazi(img, metin, x, y, boy, tohum=31):
    """kanla (parmakla) yazilmis yazi: puruzlu kenar, koyu kirmizi, parlak kabarcik, harf altlarindan akmalar"""
    r = np.random.default_rng(tohum)
    H, W = img.shape[:2]
    m = yazi_maskesi(metin, boy, r.uniform(-1.5, 1.5), 90)
    base = np.asarray(m.filter(ImageFilter.GaussianBlur(2.5)), np.float32) / 255.0
    h, w = base.shape
    g = gurultu(w, h, 14, 4, 0.55, tohum + 1)
    a = np.clip((base - 0.35 + (g - 0.5) * 0.5) * 3.0, 0, 1)
    # akmalar
    im = Image.fromarray((a * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    ys, xs = np.nonzero(a > 0.6)
    for _ in range(int(len(metin) * 2.2)):
        i = r.integers(0, len(xs)); cx = xs[i]
        sut = ys[xs == cx]
        if not len(sut): continue
        cy = sut.max()
        uz = int(r.uniform(25, 190))
        d.line([(cx, cy), (cx + r.uniform(-4, 4), cy + uz)], fill=235, width=int(r.uniform(3, 8)))
        d.ellipse([cx - 5, cy + uz - 4, cx + 5, cy + uz + 7], fill=240)
    a = np.asarray(im, np.float32) / 255.0
    # sicramalar
    sp = Image.new("L", (w, h), 0); d = ImageDraw.Draw(sp)
    for _ in range(140):
        i = r.integers(0, len(xs)); cx, cy = xs[i] + r.normal(0, 70), ys[i] + r.normal(0, 50)
        rr = r.uniform(1, 5)
        d.ellipse([cx - rr, cy - rr, cx + rr, cy + rr], fill=int(r.uniform(140, 255)))
    a = np.maximum(a, np.asarray(sp, np.float32) / 255.0 * 0.8)
    koyu = np.array([0.30, 0.015, 0.012], np.float32)
    parlak = np.array([0.55, 0.06, 0.04], np.float32)
    g2 = gurultu(w, h, 40, 2, 0.5, tohum + 5)
    renk = koyu[None, None] * (1 - g2[..., None] * 0.5) + parlak[None, None] * (g2[..., None] * 0.5)
    _karistir(img, a * 0.95, renk, x, y)


def duvar():
    # solda 640 px bos beton: ilk bakista panoramanin kenari gorunmesin (ogeler 5120'lik gorunume cizilir, gorunum tam duzlemin parcasi)
    W, H = 5120, 1440
    TAM_W = 5760
    duzlem = beton(TAM_W, H, 3)   # (cetele dongusundeki 'tam' bayragiyla karismasin)
    img = duzlem[:, TAM_W - W:]

    # 1) karantina ilani (x 170..720)
    p = kagit(540, 700, (0.80, 0.75, 0.62), 5)
    metin_ciz(p, "KARANTİNA BÖLGESİ", 270, 58, 42, (0.12, 0.1, 0.09), "orta")
    metin_ciz(p, "GİRİŞ YASAKTIR", 270, 126, 46, (0.55, 0.08, 0.06), "orta")
    for i, s in enumerate(("BU HATTIN ÖTESİNDE ENFEKTE", "BİREYLER BULUNMAKTADIR.", "GÖRÜLDÜĞÜ YERDE ATEŞ EDİLİR.", "YARALANANLAR BİLDİRİLMELİ,", "YAKINLARINIZ OLSA BİLE.")):
        metin_ciz(p, s, 270, 214 + i * 40, 24, (0.2, 0.17, 0.15), "orta")
    metin_ciz(p, "BÖLGE KOMUTANLIĞI  ·  3. GÜN", 270, 430, 20, (0.3, 0.27, 0.25), "orta")
    damga(p, "TAHLİYE İPTAL", 300, 560, 54, -14, 9)
    bant(p, 40, 14, 90, 30, 12, 4); bant(p, 500, 18, 90, 30, -8, 5)
    bindir(img, p, 180, 170, -2.2)

    # 2) gun cetelesi (x 850..1500): 4 dik + 1 capraz gruplar, sonuncu grup yarim, uzun bir surtme cizigi
    r = np.random.default_rng(44)
    x, y = 870, 380
    for g in range(27):
        if g and g % 9 == 0: x, y = 870, y + 170
        tam = g < 26
        for k in range(4 if tam else 2):
            kazi(img, "I", x + k * 22 + r.uniform(-3, 3), y + r.uniform(-6, 6), 92, r.uniform(-8, 8), 0.9, 100 + g * 5 + k)
        if tam: kazi(img, "/", x + 10, y - 6, 110, r.uniform(-6, 6), 0.9, 300 + g)
        x += 125
    kazi(img, "17. GÜN", 880, 300, 44, -1.5, 0.8, 401)
    # cetele biten yerden asagi inen tek uzun cizik
    uz = Image.new("L", (W, H), 0); d = ImageDraw.Draw(uz)
    pts = [(1330, 740)]
    for k in range(40):
        pts.append((pts[-1][0] + r.uniform(-6, 9), pts[-1][1] + 14))
    d.line(pts, fill=255, width=2)
    ua = np.asarray(uz.filter(ImageFilter.GaussianBlur(0.6)), np.float32) / 255.0
    img *= (1 - 0.6 * ua)[..., None]; img += (0.25 * np.roll(ua, (2, 2), axis=(0, 1)))[..., None]

    # 3) cocuk resmi (x 1600..2160)
    cr = cocuk_resmi(21)
    bant(cr, 60, 12, 100, 32, 9, 6); bant(cr, 500, 14, 100, 32, -11, 7)
    bindir(img, cr, 1600, 300, 3.5)

    # 4) kazinmis CIKIS YOK (x 2250..2950)
    kazi(img, "ÇIKIŞ YOK", 2260, 420, 168, -3.0, 1.0, 501)
    kazi(img, "HEPSİ", 2330, 650, 72, 2.0, 0.75, 502)
    kazi(img, "DÖNDÜ", 2640, 668, 72, -1.0, 0.75, 503)

    # 5) kanli el izleri (x 2950..3550): biri asagi surtulmus, zeminde iz
    kanli_el(img, 3010, 330, 1.05, 12, 0, 12)
    kanli_el(img, 3250, 400, 1.0, -8, 300, 13)
    kanli_el(img, 3120, 900, 0.9, 170, 60, 14)
    # zeminde kan izi
    lek = Image.new("L", (W, H), 0); d = ImageDraw.Draw(lek)
    for _ in range(18):
        cx, cy = r.uniform(3050, 3500), r.uniform(1200, 1400)
        rx, ry = r.uniform(40, 140), r.uniform(8, 22)
        d.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=int(r.uniform(90, 200)))
    la = np.asarray(lek.filter(ImageFilter.GaussianBlur(6)), np.float32) / 255.0 * 0.8
    _karistir(img, la, np.array([0.28, 0.02, 0.015], np.float32), 0, 0)

    # 6) kazinmis SES CIKARMA / DUYUYORLAR (x 3600..4280)
    kazi(img, "SES ÇIKARMA", 3500, 330, 96, 1.5, 1.0, 601)
    kazi(img, "DUYUYORLAR", 3560, 520, 96, -2.0, 1.0, 602)
    kazi(img, "KAÇ", 3780, 760, 130, 6.0, 0.9, 603)

    # 7) kapi boslugu (x 4330..5120): zifiri karanlik, kirik kasa
    x0 = 4330
    kasa = Image.new("L", (W, H), 0); d = ImageDraw.Draw(kasa)
    d.rectangle([x0, 0, W, int(H * 0.86)], fill=255)
    ka = np.asarray(kasa, np.float32) / 255.0
    karanlik = 0.012 + 0.012 * gurultu(W, H, 20, 3, 0.5, 71)
    img[:] = img * (1 - ka)[..., None] + (ka * karanlik)[..., None] * np.array([0.9, 0.95, 1.0], np.float32)
    # kasa: dik kenar (acik) ve ust kiris
    img[0:int(H * 0.86), x0 - 22:x0 - 4] = np.array([0.52, 0.47, 0.40], np.float32) * (0.8 + 0.4 * gurultu(18, int(H * 0.86), 3, 3, 0.5, 72))[..., None]
    img[0:int(H * 0.86), x0 - 4:x0 + 2] *= 0.35
    img[int(H * 0.86):int(H * 0.86) + 10, x0 - 22:] = np.array([0.22, 0.20, 0.17], np.float32)
    # esikte kan izi karanliga girer
    lek = Image.new("L", (W, H), 0); d = ImageDraw.Draw(lek)
    for _ in range(10):
        cx, cy = r.uniform(4200, 4700), r.uniform(1240, 1400)
        d.ellipse([cx - r.uniform(30, 120), cy - 12, cx + r.uniform(30, 120), cy + 12], fill=int(r.uniform(80, 180)))
    la = np.asarray(lek.filter(ImageFilter.GaussianBlur(5)), np.float32) / 255.0 * 0.7
    _karistir(img, la, np.array([0.26, 0.02, 0.015], np.float32), 0, 0)

    out = (np.clip(duzlem, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(out).save(os.path.join(CIKTI, "fener_duvar.png"), optimize=True)
    Image.fromarray(out).resize((2880, 720), Image.LANCZOS).save(os.path.join(CIKTI, "onizleme_duvar.jpg"), quality=88)
    print("fener_duvar.png", out.shape)


def son():
    W, H = 2048, 1152
    img = beton(W, H, 9)
    kazi(img, "BÖLGEYİ", 1024 - 520, 250, 240, -1.2, 1.0, 801)
    kan_yazi(img, "KORU.", 1024 - 430, 560, 330, 31)
    kanli_el(img, 1560, 520, 1.1, -24, 180, 15)
    out = (np.clip(img, 0, 1) * 255).astype(np.uint8)
    Image.fromarray(out).save(os.path.join(CIKTI, "fener_son.png"), optimize=True)
    Image.fromarray(out).resize((1024, 576), Image.LANCZOS).save(os.path.join(CIKTI, "onizleme_son.jpg"), quality=88)
    print("fener_son.png", out.shape)


if __name__ == "__main__":
    duvar()
    son()
