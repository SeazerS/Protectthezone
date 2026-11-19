"""WinterAp marka logosu: buz kristali yuzeyli (faset) "W" monogrami + kar tanesi dallari + "WinterAp" yazi isareti.
Ayni geometriden PNG (PIL, 4x ornekleme) ve SVG (vektor kaynak) uretir; Unity icin parcalar (4 kiris ayri), yazi isareti, parlama dokusu.
kullanim: python logo_uret.py <cikti klasoru> [unity cikti klasoru]
"""
import os, sys, math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

CIKTI = sys.argv[1]
UNITY = sys.argv[2] if len(sys.argv) > 2 else None
os.makedirs(CIKTI, exist_ok=True)
if UNITY: os.makedirs(UNITY, exist_ok=True)
S = 4                      # ornekleme
BOY = 1000                 # tasarim uzayi (mark)
FONT_YOLU = r"C:\Windows\Fonts\bahnschrift.ttf"

# ---- renkler ----
UST = (216, 250, 255); ORTA = (82, 204, 255); ALT = (19, 72, 214)
BEYAZ = (255, 255, 255); CYAN = (79, 216, 255)
YAZI_BEYAZ = (242, 247, 250); YAZI_CYAN = (95, 211, 255)


def lerp(a, b, u): return tuple(int(round(a[i] + (b[i] - a[i]) * u)) for i in range(3))
def renk(y):
    u = y / BOY
    return lerp(UST, ORTA, u / 0.45) if u < 0.45 else lerp(ORTA, ALT, (u - 0.45) / 0.55)
def aydinlat(c, k): return tuple(int(min(255, v + (255 - v) * k)) for v in c)
def karart(c, k): return tuple(int(v * k) for v in c)
def norm(v):
    l = math.hypot(*v); return (v[0] / l, v[1] / l)


# ---- geometri: dort kiris (W), her biri (ust nokta, alt nokta) ----
L, M, R = (140.0, 215.0), (500.0, 370.0), (860.0, 215.0)
B1, B2 = (320.0, 860.0), (680.0, 860.0)
KIRISLER = [(L, B1), (M, B1), (M, B2), (R, B2)]
W_UST, W_ALT = 92.0, 18.0
KAR_MERKEZ, KAR_R = (500.0, 212.0), 126.0      # kar tanesi: W'nin orta tepesinin ustunde


def kiris_poligonu(P, Q, egim, wt=W_UST, wb=W_ALT):
    d = norm((Q[0] - P[0], Q[1] - P[1])); n = (-d[1], d[0])
    # ust kenar egik kesilir (faset); egim isareti kirisin hangi yana yattigini belirler (orta cift tepe yapar)
    a = (P[0] + n[0] * wt, P[1] + n[1] * wt - 16 * egim); b = (P[0] - n[0] * wt, P[1] - n[1] * wt + 16 * egim)
    c = (Q[0] - n[0] * wb, Q[1] - n[1] * wb); e = (Q[0] + n[0] * wb, Q[1] + n[1] * wb)
    orta_ust = (P[0], P[1]); orta_alt = (Q[0], Q[1])
    sol = [a, orta_ust, orta_alt, e]; sag = [orta_ust, b, c, orta_alt]
    return [a, b, c, e], sol, sag


def kar_tanesi(C=KAR_MERKEZ, R_=KAR_R):
    """alti kollu kar tanesi: ana kollar + her kolda iki yan dal + merkez altigen; poligon listesi"""
    out = []
    def cubuk(A, Bv, w0, w1):
        dd = norm((Bv[0] - A[0], Bv[1] - A[1])); nn = (-dd[1], dd[0])
        return [(A[0] + nn[0] * w0, A[1] + nn[1] * w0), (A[0] - nn[0] * w0, A[1] - nn[1] * w0), (Bv[0] - nn[0] * w1, Bv[1] - nn[1] * w1), (Bv[0] + nn[0] * w1, Bv[1] + nn[1] * w1)]
    for k in range(6):
        ang = math.radians(90 + k * 60)
        d = (math.cos(ang), -math.sin(ang))
        uc = (C[0] + d[0] * R_, C[1] + d[1] * R_)
        out.append(cubuk(C, uc, 10.5, 3.5))
        for oran, uz in ((0.5, 0.36), (0.74, 0.22)):
            kok = (C[0] + d[0] * R_ * oran, C[1] + d[1] * R_ * oran)
            for s in (-1, 1):
                a2 = ang + math.radians(60 * s)
                dd = (math.cos(a2), -math.sin(a2))
                out.append(cubuk(kok, (kok[0] + dd[0] * R_ * uz, kok[1] + dd[1] * R_ * uz), 7.0, 2.5))
    alt = [(C[0] + math.cos(math.radians(30 + k * 60)) * R_ * 0.16, C[1] - math.sin(math.radians(30 + k * 60)) * R_ * 0.16) for k in range(6)]
    out.append(alt)
    return out


def dallar(P, yon, uzun=95.0, yan=56.0, w=22.0):
    """kar tanesi ucu: ana dal + iki yan dal (poligon listesi, kalinlik ucta incelir)"""
    d = norm(yon); n = (-d[1], d[0])
    out = []
    def cubuk(A, Bv, w0, w1):
        dd = norm((Bv[0] - A[0], Bv[1] - A[1])); nn = (-dd[1], dd[0])
        return [(A[0] + nn[0] * w0, A[1] + nn[1] * w0), (A[0] - nn[0] * w0, A[1] - nn[1] * w0), (Bv[0] - nn[0] * w1, Bv[1] - nn[1] * w1), (Bv[0] + nn[0] * w1, Bv[1] + nn[1] * w1)]
    uc = (P[0] + d[0] * uzun, P[1] + d[1] * uzun)
    out.append(cubuk(P, uc, w * 0.5, 3.0))
    kok = (P[0] + d[0] * uzun * 0.42, P[1] + d[1] * uzun * 0.42)
    for s in (-1, 1):
        ang = math.radians(58 * s)
        dd = (d[0] * math.cos(ang) - d[1] * math.sin(ang), d[0] * math.sin(ang) + d[1] * math.cos(ang))
        out.append(cubuk(kok, (kok[0] + dd[0] * yan, kok[1] + dd[1] * yan), w * 0.34, 2.5))
    return out


def parcalar():
    """Unity parcalari: 4 kiris + kar tanesi. her parca: {'kiris': (tam, sol, sag) | None, 'dallar': [...]}"""
    out = []
    egimler = (1, -1, 1, -1)
    for i, (P, Q) in enumerate(KIRISLER):
        tam, sol, sag = kiris_poligonu(P, Q, egimler[i])
        out.append({"kiris": (tam, sol, sag), "dallar": []})
    out.append({"kiris": None, "dallar": kar_tanesi()})
    return out


# ---- PIL cizim ----
def sc(poly, ofs=(0, 0)): return [((x + ofs[0]) * S, (y + ofs[1]) * S) for x, y in poly]


def gradyan_doku(w, h, ofs_y=0, aydinlik=0.0, karanlik=1.0):
    g = Image.new("RGB", (w, h))
    px = g.load()
    for y in range(h):
        c = renk((y / S) - ofs_y)
        if aydinlik > 0: c = aydinlat(c, aydinlik)
        if karanlik < 1: c = karart(c, karanlik)
        for x in range(w): px[x, y] = c
    return g


def mark_ciz(parca_secimi=None, boy=BOY, ofs=(0, 0), glow=True, acik_fon=False):
    """mark (ya da secili parcalar) RGBA, boy x boy tasarim uzayi; acik fonda kar tanesi koyu"""
    W = H = boy * S
    sekil = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(sekil)
    katman = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    grad_sol = gradyan_doku(W, H, ofs[1], aydinlik=0.22)
    grad_sag = gradyan_doku(W, H, ofs[1], karanlik=0.74)
    grad_dal = gradyan_doku(W, H, ofs[1], karanlik=0.9) if acik_fon else gradyan_doku(W, H, ofs[1], aydinlik=0.55)
    for i, p in enumerate(parcalar()):
        if parca_secimi is not None and i not in parca_secimi: continue
        if p["kiris"] is not None:
            tam, sol, sag = p["kiris"]
            for poly, grad in ((sol, grad_sol), (sag, grad_sag)):
                m = Image.new("L", (W, H), 0); ImageDraw.Draw(m).polygon(sc(poly, ofs), fill=255)
                katman.paste(grad, (0, 0), m)
            d.polygon(sc(tam, ofs), fill=255)
            # sol kenar boyunca ince beyaz parlama (buz kenari)
            a, b, c, e = tam
            dd = norm((e[0] - a[0], e[1] - a[1])); nn = (-dd[1], dd[0]); k = 9.0
            kenar = [a, (a[0] - nn[0] * k, a[1] - nn[1] * k), (e[0] - nn[0] * 3, e[1] - nn[1] * 3), e]
            m = Image.new("L", (W, H), 0); ImageDraw.Draw(m).polygon(sc(kenar, ofs), fill=150)
            katman.paste(Image.new("RGB", (W, H), BEYAZ), (0, 0), m)
        for dal in p["dallar"]:
            m = Image.new("L", (W, H), 0); ImageDraw.Draw(m).polygon(sc(dal, ofs), fill=255)
            katman.paste(grad_dal, (0, 0), m)
            d.polygon(sc(dal, ofs), fill=255)
    # alfa = sekil maskesi
    katman.putalpha(sekil)
    if not glow: return katman
    # parlama: genis cyan + dar beyaz, sekillerin altinda
    g1 = sekil.filter(ImageFilter.GaussianBlur(44 * S)).point(lambda v: int(v * 0.62))
    g2 = sekil.filter(ImageFilter.GaussianBlur(10 * S)).point(lambda v: int(v * 0.5))
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    out.paste(Image.new("RGB", (W, H), CYAN), (0, 0), g1)
    ek = Image.new("RGBA", (W, H), (0, 0, 0, 0)); ek.paste(Image.new("RGB", (W, H), (190, 240, 255)), (0, 0), g2)
    out = Image.alpha_composite(out, ek)
    out = Image.alpha_composite(out, katman)
    return out


def kucult(im, boy): return im.resize((boy, int(boy * im.height / im.width)), Image.LANCZOS)


def yazi_isareti(yuk=180, koyu=False):
    """'Winter' beyaz (acik fonda lacivert) + 'Ap' cyan, Bahnschrift SemiBold, aralikli; RGBA (sikica kirpilmis)"""
    f = ImageFont.truetype(FONT_YOLU, yuk * S); f.set_variation_by_name("SemiBold")
    takip = int(yuk * S * 0.045)
    parcalar_ = [("Winter", (11, 31, 58) if koyu else YAZI_BEYAZ), ("Ap", (30, 150, 220) if koyu else YAZI_CYAN)]
    gen = sum(sum(f.getlength(ch) + takip for ch in s) for s, _ in parcalar_) + takip * 2
    W, H = int(gen) + 40 * S, int(yuk * S * 1.5)
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    x = 20 * S; y = int(yuk * S * 0.12)
    for s, c in parcalar_:
        for ch in s:
            d.text((x, y), ch, font=f, fill=c + (255,))
            x += f.getlength(ch) + takip
        x += int(takip * 1.1)
    # "Ap" ustune hafif dikey gradyan (ust acik): cyan kismi
    bbox = im.getbbox()
    im = im.crop(bbox)
    return im


def svg_yaz(yol):
    """vektor kaynak: ayni geometri, gradyan + parlama suzgeci"""
    parts = []
    parts.append(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {BOY} {BOY}" width="{BOY}" height="{BOY}">')
    parts.append('<defs>')
    parts.append(f'<linearGradient id="g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="rgb{UST}"/><stop offset="0.45" stop-color="rgb{ORTA}"/><stop offset="1" stop-color="rgb{ALT}"/></linearGradient>')
    parts.append(f'<linearGradient id="gl" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="rgb{aydinlat(UST, 0.22)}"/><stop offset="0.45" stop-color="rgb{aydinlat(ORTA, 0.22)}"/><stop offset="1" stop-color="rgb{aydinlat(ALT, 0.22)}"/></linearGradient>')
    parts.append(f'<linearGradient id="gd" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="rgb{karart(UST, 0.74)}"/><stop offset="0.45" stop-color="rgb{karart(ORTA, 0.74)}"/><stop offset="1" stop-color="rgb{karart(ALT, 0.74)}"/></linearGradient>')
    parts.append(f'<linearGradient id="gb" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="rgb{aydinlat(UST, 0.55)}"/><stop offset="1" stop-color="rgb{aydinlat(ALT, 0.55)}"/></linearGradient>')
    parts.append('<filter id="glow" x="-30%" y="-30%" width="160%" height="160%"><feGaussianBlur stdDeviation="30" result="b"/><feFlood flood-color="rgb(79,216,255)" flood-opacity="0.6"/><feComposite in2="b" operator="in"/><feMerge><feMergeNode/><feMergeNode in="SourceGraphic"/></feMerge></filter>')
    parts.append('</defs>')
    def pts(poly): return " ".join(f"{x:.1f},{y:.1f}" for x, y in poly)
    parts.append('<g filter="url(#glow)">')
    for p in parcalar():
        if p["kiris"] is not None:
            tam, sol, sag = p["kiris"]
            parts.append(f'<polygon points="{pts(sol)}" fill="url(#gl)"/>')
            parts.append(f'<polygon points="{pts(sag)}" fill="url(#gd)"/>')
        for dal in p["dallar"]: parts.append(f'<polygon points="{pts(dal)}" fill="url(#gb)"/>')
    parts.append('</g>')
    parts.append('</svg>')
    # yazi isaretiyle birlikte yatay yerlesim (yazi: Bahnschrift SemiBold; yoksa sistem yedegi)
    parts2 = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 2600 1000" width="2600" height="1000">']
    parts2 += parts[1:-1]
    parts2.append(f'<text x="1120" y="640" font-family="Bahnschrift, DIN Alternate, Arial, sans-serif" font-weight="600" font-size="330" letter-spacing="14" fill="rgb{YAZI_BEYAZ}">Winter<tspan fill="rgb{YAZI_CYAN}" dx="24">Ap</tspan></text>')
    parts2.append('</svg>')
    with open(yol.replace("_mark.svg", "_logo_yatay.svg"), "w", encoding="utf-8") as fh: fh.write("\n".join(parts2))
    with open(yol, "w", encoding="utf-8") as fh: fh.write("\n".join(parts))


def onizleme(mark, yazi, arka, yol, acik=False):
    W, H = 1920, 1080
    im = Image.new("RGBA", (W, H), arka + (255,))
    if not acik:
        # koyu fonda hafif mavi vinyet
        a = np.zeros((H, W), dtype=np.float32)
        yy, xx = np.mgrid[0:H, 0:W]
        r = np.sqrt(((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2)
        a = np.clip(1 - r / 1.1, 0, 1) ** 2 * 0.35
        v = Image.fromarray((a * 255).astype(np.uint8), "L")
        im.paste(Image.new("RGB", (W, H), (20, 60, 110)), (0, 0), v)
    m = kucult(mark, 560); y = kucult(yazi, 760)
    top = m.width + 70 + y.width
    x0 = (W - top) // 2
    im.alpha_composite(m, (x0, (H - m.height) // 2 - 10))
    im.alpha_composite(y, (x0 + m.width + 70, (H - y.height) // 2 + 6))
    im.convert("RGB").save(yol, optimize=True)


if __name__ == "__main__":
    mark = mark_ciz()                               # 4000x4000
    mark_2048 = kucult(mark, 2048)
    mark_2048.save(os.path.join(CIKTI, "winterap_mark.png"), optimize=True)
    yazi = yazi_isareti(); yazi_k = kucult(yazi, 3000)
    yazi_k.save(os.path.join(CIKTI, "winterap_yazi.png"), optimize=True)
    # yatay ve dikey yerlesim (saydam)
    m = kucult(mark, 900); y = kucult(yazi, 1500)
    yat = Image.new("RGBA", (m.width + 110 + y.width + 80, 1000), (0, 0, 0, 0))
    yat.alpha_composite(m, (40, 50)); yat.alpha_composite(y, (m.width + 110, (1000 - y.height) // 2 + 10))
    yat.save(os.path.join(CIKTI, "winterap_logo_yatay.png"), optimize=True)
    dik = Image.new("RGBA", (max(m.width, y.width) + 160, m.height + y.height + 150), (0, 0, 0, 0))
    dik.alpha_composite(m, ((dik.width - m.width) // 2, 40)); dik.alpha_composite(y, ((dik.width - y.width) // 2, m.height + 60))
    dik.save(os.path.join(CIKTI, "winterap_logo_dikey.png"), optimize=True)
    onizleme(mark, yazi, (7, 11, 20), os.path.join(CIKTI, "onizleme_koyu.png"))
    yazi_koyu = yazi_isareti(koyu=True)
    kucult(yazi_koyu, 3000).save(os.path.join(CIKTI, "winterap_yazi_acik_fon.png"), optimize=True)
    mark_acik = mark_ciz(glow=False, acik_fon=True)
    kucult(mark_acik, 2048).save(os.path.join(CIKTI, "winterap_mark_acik_fon.png"), optimize=True)
    onizleme(mark_acik, yazi_koyu, (244, 248, 251), os.path.join(CIKTI, "onizleme_acik.png"), acik=True)
    svg_yaz(os.path.join(CIKTI, "winterap_mark.svg"))
    # sadece mark, koyu kart (simge / avatar)
    kart = Image.new("RGBA", (1024, 1024), (7, 11, 20, 255)); m1 = kucult(mark, 820); kart.alpha_composite(m1, ((1024 - m1.width) // 2, (1024 - m1.height) // 2))
    kart.convert("RGB").save(os.path.join(CIKTI, "winterap_simge_1024.png"), optimize=True)
    if UNITY:
        for i in range(5):
            kucult(mark_ciz(parca_secimi=[i]), 1024).save(os.path.join(UNITY, f"parca_{i}.png"), optimize=True)
        # Unity'deki tam mark kar tanesiz: kar tanesi ayri parca (parca_4) olarak kalir, cakisma olmasin
        kucult(mark_ciz(parca_secimi=[0, 1, 2, 3]), 1024).save(os.path.join(UNITY, "mark.png"), optimize=True)
        kucult(yazi, 2048).save(os.path.join(UNITY, "yazi.png"), optimize=True)
        # yumusak radyal parlama
        n = 512; a = np.zeros((n, n), dtype=np.float32); yy, xx = np.mgrid[0:n, 0:n]
        r = np.sqrt((xx - n / 2) ** 2 + (yy - n / 2) ** 2) / (n / 2)
        a = np.clip(1 - r, 0, 1) ** 2.4
        g = Image.new("RGBA", (n, n), (255, 255, 255, 0)); g.putalpha(Image.fromarray((a * 255).astype(np.uint8), "L"))
        g.save(os.path.join(UNITY, "parlama.png"), optimize=True)
        # kar tanesi parcacigi (kucuk yumusak nokta)
        n = 64; yy, xx = np.mgrid[0:n, 0:n]; r = np.sqrt((xx - n / 2) ** 2 + (yy - n / 2) ** 2) / (n / 2)
        a = np.clip(1 - r * 1.15, 0, 1) ** 1.6
        g = Image.new("RGBA", (n, n), (255, 255, 255, 0)); g.putalpha(Image.fromarray((a * 255).astype(np.uint8), "L"))
        g.save(os.path.join(UNITY, "kar.png"), optimize=True)
    print("yazildi:", CIKTI, "mark", mark_2048.size, "yazi", yazi_k.size)
