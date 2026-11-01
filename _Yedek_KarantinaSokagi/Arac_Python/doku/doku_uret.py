# Karantina Sokagi - atmosfer dokulari (PIL + numpy). Cikti: Assets/KarantinaSokagi/Dokular/Uretilen/Atmosfer
# Calistir: X:\venv\Scripts\python.exe -I doku_uret.py <proje_kok> <font_klasoru>
import os, sys, math, json
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

KOK, FONT = sys.argv[1], sys.argv[2]
CIKTI = os.path.join(KOK, 'Assets', 'KarantinaSokagi', 'Dokular', 'Uretilen', 'Atmosfer')
os.makedirs(CIKTI, exist_ok=True)
rng = np.random.default_rng(29102026)
RAPOR = []


def F(ad, boy):
    return ImageFont.truetype(os.path.join(FONT, ad), boy)


def kaydet(img, ad, not_=''):
    # KarantinaIceAktarma adlandirma kurali: _rgba = saydamlik (alphaIsTransparency), _nor_gl = normal haritasi
    if img.mode == 'RGBA' and not ad.endswith('_rgba'):
        ad += '_rgba'
    yol = os.path.join(CIKTI, ad + '.png')
    img.save(yol)
    RAPOR.append((ad, img.size, img.mode, not_))
    return ad


def periyodik_gurultu(w, h, olcek, kanal=1):
    """FFT ile periyodik (dosenebilir) yumusak gurultu, 0..1."""
    out = []
    for _ in range(kanal):
        X = rng.standard_normal((h, w)) + 1j * rng.standard_normal((h, w))
        fy = np.fft.fftfreq(h)[:, None]; fx = np.fft.fftfreq(w)[None, :]
        r = np.sqrt(fx ** 2 + fy ** 2) * max(w, h)
        X *= np.exp(-(r / olcek) ** 2)
        y = np.real(np.fft.ifft2(X))
        y = (y - y.min()) / (y.max() - y.min() + 1e-9)
        out.append(y)
    return out[0] if kanal == 1 else np.stack(out, -1)


def kirlet(img, guc=0.35, pas=False):
    """Tabela/afis eskitme: leke, solma, kenar kararmasi, cizik, (istege bagli) pas akintisi."""
    a = np.asarray(img.convert('RGB')).astype(np.float32) / 255
    h, w, _ = a.shape
    n1 = periyodik_gurultu(w, h, 18)
    n2 = periyodik_gurultu(w, h, 90)
    kir = (0.55 + 0.45 * n1) * (0.8 + 0.2 * n2)
    a *= (1 - guc) + guc * kir[..., None]
    # solma (gunes): hafif gri-sariya cekilme
    a = a * 0.9 + np.array([0.08, 0.075, 0.06]) * 0.9
    # kenar kararmasi
    yy, xx = np.mgrid[0:h, 0:w]
    kenar = np.minimum.reduce([xx, w - 1 - xx, yy, h - 1 - yy]).astype(np.float32)
    a *= (0.72 + 0.28 * np.clip(kenar / (0.08 * min(w, h)), 0, 1))[..., None]
    img2 = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
    d = ImageDraw.Draw(img2)
    for _ in range(int(40 * guc)):
        x0, y0 = rng.integers(0, w), rng.integers(0, h)
        L = rng.integers(10, 80); ang = rng.uniform(0, math.pi)
        d.line([(x0, y0), (x0 + L * math.cos(ang), y0 + L * math.sin(ang))], fill=(205, 200, 190), width=1)
    if pas:
        for _ in range(6):
            x = int(rng.integers(0, w))
            boy = int(rng.integers(h // 5, h // 2))
            for k in range(boy):
                alfa = (1 - k / boy) * 0.45
                for dx in range(-2, 3):
                    if 0 <= x + dx < w:
                        r, g, b = img2.getpixel((x + dx, k))
                        img2.putpixel((x + dx, k), (int(r * (1 - alfa) + 110 * alfa), int(g * (1 - alfa) + 55 * alfa), int(b * (1 - alfa) + 25 * alfa)))
    return img2


def ortali_yazi(d, metin, font, y, w, renk, golge=None):
    bb = d.textbbox((0, 0), metin, font=font)
    x = (w - (bb[2] - bb[0])) // 2 - bb[0]
    if golge: d.text((x + 3, y + 3), metin, font=font, fill=golge)
    d.text((x, y), metin, font=font, fill=renk)
    return bb[3] - bb[1]


def sigdir(d, metin, font_ad, azami_gen, boy):
    while boy > 10:
        f = F(font_ad, boy)
        bb = d.textbbox((0, 0), metin, font=f)
        if bb[2] - bb[0] <= azami_gen: return f
        boy -= 4
    return F(font_ad, boy)


# =================================================================== cuval (kum torbasi)
def cuval():
    W = H = 512
    y, x = np.mgrid[0:H, 0:W].astype(np.float32)
    s = 2 * np.pi * 48 / W   # 48 iplik
    yatay = 0.5 + 0.5 * np.sin(y * s)
    dikey = 0.5 + 0.5 * np.sin(x * s)
    dama = (np.sin(x * s / 2) * np.sin(y * s / 2)) > 0       # dokuma alternansi
    yuk = np.where(dama, yatay * 0.7 + dikey * 0.3, dikey * 0.7 + yatay * 0.3)
    n = periyodik_gurultu(W, H, 120)
    n2 = periyodik_gurultu(W, H, 14)
    yuk = yuk * (0.8 + 0.2 * n) + 0.15 * (n2 - 0.5)
    renk = np.stack([0.50 + 0.10 * n2, 0.42 + 0.08 * n2, 0.30 + 0.06 * n2], -1)
    renk *= (0.62 + 0.38 * yuk)[..., None]
    kir = periyodik_gurultu(W, H, 6)
    renk *= (0.78 + 0.22 * kir)[..., None]                 # toprak/ islaklik lekeleri
    kaydet(Image.fromarray((np.clip(renk, 0, 1) * 255).astype(np.uint8)), 'cuval_renk', 'Kum torbasi cuvali (dosenebilir)')
    # normal (yukseklikten)
    gy, gx = np.gradient(yuk)
    nrm = np.stack([-gx * 3.0, -gy * 3.0, np.ones_like(gx)], -1)
    nrm /= np.linalg.norm(nrm, axis=-1, keepdims=True)
    kaydet(Image.fromarray(((nrm * 0.5 + 0.5) * 255).astype(np.uint8)), 'cuval_nor_gl', 'Kum torbasi normal haritasi (OpenGL)')


# =================================================================== kan
def kan_lekesi(tur, tohum, W=512):
    r = np.random.default_rng(tohum)
    a = Image.new('L', (W, W), 0)
    d = ImageDraw.Draw(a)
    c = W / 2
    if tur == 'havuz':
        # duzensiz gol: ust uste elipsler + kenarda damlalar
        for _ in range(26):
            rx, ry = r.uniform(40, 130), r.uniform(30, 110)
            ox, oy = r.normal(0, 45), r.normal(0, 40)
            d.ellipse([c + ox - rx, c + oy - ry, c + ox + rx, c + oy + ry], fill=255)
        for _ in range(40):
            ang = r.uniform(0, 2 * np.pi); rr = r.uniform(150, 235); s = r.uniform(3, 12)
            x, y = c + rr * np.cos(ang), c + rr * np.sin(ang)
            d.ellipse([x - s, y - s, x + s, y + s], fill=255)
    elif tur == 'sicrama':
        d.ellipse([c - 60, c - 55, c + 60, c + 55], fill=255)
        for _ in range(70):
            ang = r.uniform(0, 2 * np.pi); rr = r.uniform(60, 240)
            s = max(2, 18 * (1 - rr / 250) * r.uniform(0.4, 1.2))
            x, y = c + rr * np.cos(ang), c + rr * np.sin(ang)
            d.ellipse([x - s, y - s * 0.7, x + s, y + s * 0.7], fill=255)
            if r.random() < 0.35:   # uzayan kuyruk
                x2, y2 = c + (rr + 25) * np.cos(ang), c + (rr + 25) * np.sin(ang)
                d.line([(x, y), (x2, y2)], fill=255, width=int(max(1, s * 0.6)))
    elif tur == 'surukleme':
        # surukleme izi: asagidan yukari daralan, kesik kesik
        for i in range(60):
            t = i / 59
            y = W * 0.92 - t * W * 0.84
            gen = 110 * (1 - 0.65 * t) * r.uniform(0.7, 1.1)
            x = c + 25 * np.sin(t * 5.5) + r.normal(0, 4)
            if r.random() < 0.85:
                d.ellipse([x - gen / 2, y - 9, x + gen / 2, y + 9], fill=int(255 * (1 - 0.45 * t)))
        for _ in range(25):
            x, y = c + r.normal(0, 70), r.uniform(0.1, 0.95) * W
            s = r.uniform(2, 7)
            d.ellipse([x - s, y - s, x + s, y + s], fill=200)
    else:  # damlalar
        for _ in range(45):
            x, y = r.uniform(40, W - 40), r.uniform(40, W - 40); s = r.uniform(3, 16)
            d.ellipse([x - s, y - s, x + s, y + s], fill=255)
    a = a.filter(ImageFilter.GaussianBlur(2.2))
    al = np.asarray(a).astype(np.float32) / 255
    n = periyodik_gurultu(W, W, 40)
    al = np.clip(al * (0.75 + 0.35 * n), 0, 1)
    # renk: ortasi koyu-taze, kenarlari kurumus kahverengi
    koyu = np.array([0.22, 0.012, 0.012]); kuru = np.array([0.30, 0.09, 0.05])
    agirlik = np.clip(al * 1.3, 0, 1)[..., None]
    renk = kuru * (1 - agirlik) + koyu * agirlik
    renk *= (0.8 + 0.3 * n)[..., None]
    rgba = np.concatenate([renk, np.clip(al * 1.15, 0, 1)[..., None] ** 0.9], -1)
    return Image.fromarray((np.clip(rgba, 0, 1) * 255).astype(np.uint8), 'RGBA')


# =================================================================== tabelalar / afisler
def tehlike_seridi(d, x0, y0, x1, y1, renk1, renk2, adim=40):
    d.rectangle([x0, y0, x1, y1], fill=renk1)
    for k in range(-((y1 - y0) // adim) - 2, (x1 - x0) // adim + 2):
        x = x0 + k * adim
        d.polygon([(x, y1), (x + adim // 2, y1), (x + adim // 2 + (y1 - y0), y0), (x + (y1 - y0), y0)], fill=renk2)


def biyotehlike(d, cx, cy, R, renk, zemin):
    # uc hilal + orta halka (basitlestirilmis biyolojik tehlike isareti)
    for k in range(3):
        a = math.radians(90 + 120 * k)
        x, y = cx + R * 0.48 * math.cos(a), cy - R * 0.48 * math.sin(a)
        d.ellipse([x - R * 0.5, y - R * 0.5, x + R * 0.5, y + R * 0.5], fill=renk)
        x2, y2 = cx + R * 0.62 * math.cos(a), cy - R * 0.62 * math.sin(a)
        d.ellipse([x2 - R * 0.36, y2 - R * 0.36, x2 + R * 0.36, y2 + R * 0.36], fill=zemin)
    d.ellipse([cx - R * 0.42, cy - R * 0.42, cx + R * 0.42, cy + R * 0.42], outline=renk, width=int(R * 0.12))
    d.ellipse([cx - R * 0.13, cy - R * 0.13, cx + R * 0.13, cy + R * 0.13], fill=zemin)


def tabela_karantina():
    W, H = 1024, 640
    img = Image.new('RGB', (W, H), (236, 190, 28))
    d = ImageDraw.Draw(img)
    tehlike_seridi(d, 0, 0, W, 70, (236, 190, 28), (24, 22, 20))
    tehlike_seridi(d, 0, H - 70, W, H, (236, 190, 28), (24, 22, 20))
    ortali_yazi(d, 'KARANTİNA', F('Anton.ttf', 190), 92, W, (22, 20, 18))
    ortali_yazi(d, 'BÖLGESİ', F('Anton.ttf', 150), 300, W, (22, 20, 18))
    ortali_yazi(d, 'GİRİŞ KESİNLİKLE YASAKTIR', F('Oswald.ttf', 54), 478, W, (130, 18, 14))
    kaydet(kirlet(img, 0.42, pas=True), 'tabela_karantina', 'Sari-siyah KARANTINA BOLGESI tabelasi')


def tabela_enfeksiyon():
    W, H = 1024, 640
    img = Image.new('RGB', (W, H), (238, 236, 228))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, W - 1, H - 1], outline=(170, 22, 18), width=36)
    biyotehlike(d, 190, 300, 150, (170, 22, 18), (238, 236, 228))
    f1 = F('Anton.ttf', 120)
    d.text((370, 120), 'DİKKAT!', font=f1, fill=(170, 22, 18))
    f2 = F('Oswald.ttf', 60)
    d.text((372, 290), 'ENFEKSİYON TEHLİKESİ', font=f2, fill=(30, 28, 26))
    f3 = F('RobotoCondensed.ttf', 38)
    d.text((374, 395), 'Isırık ve yaralanmaları', font=f3, fill=(40, 38, 36))
    d.text((374, 445), 'derhal kontrol noktasına bildirin.', font=f3, fill=(40, 38, 36))
    kaydet(kirlet(img, 0.38, pas=True), 'tabela_enfeksiyon', 'Biyolojik tehlike / enfeksiyon uyarisi')


def tabela_dur():
    W, H = 1024, 512
    img = Image.new('RGB', (W, H), (178, 24, 22))
    d = ImageDraw.Draw(img)
    d.rectangle([18, 18, W - 19, H - 19], outline=(236, 232, 226), width=14)
    ortali_yazi(d, 'DUR', F('BlackOpsOne.ttf', 210), 40, W, (240, 236, 230))
    ortali_yazi(d, 'ASKERİ KONTROL NOKTASI', F('BlackOpsOne.ttf', 66), 300, W, (240, 236, 230))
    ortali_yazi(d, 'ARAÇ VE YAYA GEÇİŞİ YASAK', F('Oswald.ttf', 44), 400, W, (240, 236, 230))
    kaydet(kirlet(img, 0.35), 'tabela_dur', 'Kirmizi DUR - ASKERI KONTROL NOKTASI')


def tabela_tahliye():
    W, H = 1024, 512
    img = Image.new('RGB', (W, H), (24, 112, 60))
    d = ImageDraw.Draw(img)
    d.rectangle([14, 14, W - 15, H - 15], outline=(235, 238, 230), width=10)
    ortali_yazi(d, 'TAHLİYE NOKTASI', F('Anton.ttf', 120), 50, W, (240, 242, 236))
    # ok
    d.polygon([(300, 330), (620, 330), (620, 270), (760, 370), (620, 470), (620, 410), (300, 410)], fill=(240, 242, 236))
    d.text((140, 318), '2 KM', font=F('Oswald.ttf', 80), fill=(240, 242, 236))
    img = kirlet(img, 0.45)
    # ustune sonradan sprey: "YALAN"
    kat = Image.new('RGBA', (W, H), (0, 0, 0, 0))
    dk = ImageDraw.Draw(kat)
    dk.text((540, 150), 'YALAN', font=F('CaveatBrush.ttf', 210), fill=(200, 20, 20, 235))
    kat = kat.filter(ImageFilter.GaussianBlur(1.2))
    img = Image.alpha_composite(img.convert('RGBA'), kat).convert('RGB')
    kaydet(img, 'tabela_tahliye', 'Yesil TAHLIYE NOKTASI tabelasi, uzerine sprey "YALAN"')


def afis_salgin():
    W, H = 640, 900
    img = Image.new('RGB', (W, H), (232, 228, 214))
    d = ImageDraw.Draw(img)
    d.rectangle([0, 0, W, 170], fill=(176, 26, 20))
    ortali_yazi(d, 'SALGIN UYARISI', F('Anton.ttf', 96), 28, W, (245, 240, 232))
    biyotehlike(d, W // 2, 300, 95, (176, 26, 20), (232, 228, 214))
    f = F('Oswald.ttf', 40)
    satirlar = ['• Evlerinizden çıkmayın', '• Belirti gösterenlerden', '   uzak durun', '• Ateş, saldırganlık,', '   kızarmış gözler:', '   DERHAL BİLDİRİN']
    y = 430
    for s in satirlar:
        d.text((60, y), s, font=f, fill=(30, 28, 26)); y += 58
    d.rectangle([0, H - 90, W, H], fill=(30, 30, 30))
    ortali_yazi(d, 'ACİL HAT: 112', F('Oswald.ttf', 50), H - 78, W, (240, 236, 228))
    img = kirlet(img, 0.5)
    # yirtik kose
    m = Image.new('L', (W, H), 255)
    dm = ImageDraw.Draw(m)
    dm.polygon([(W, H), (W - 170, H), (W - 120, H - 60), (W - 60, H - 90), (W, H - 210)], fill=0)
    rgba = img.convert('RGBA'); rgba.putalpha(m)
    kaydet(rgba, 'afis_salgin', 'Salgin uyari afisi (duvara yapistirilmis, yirtik kose)')


def karton_yardim():
    W, H = 768, 512
    n = periyodik_gurultu(W, H, 25)
    a = np.stack([0.62 + 0.08 * n, 0.50 + 0.07 * n, 0.33 + 0.05 * n], -1)
    oluk = 0.93 + 0.07 * np.sin(np.arange(W)[None, :] * 2 * np.pi / 9)
    a *= oluk[..., None]
    img = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
    d = ImageDraw.Draw(img)
    d.text((40, 40), 'YARDIM EDİN!', font=F('CaveatBrush.ttf', 150), fill=(25, 22, 22))
    d.text((70, 260), '3 KİŞİYİZ', font=F('CaveatBrush.ttf', 120), fill=(25, 22, 22))
    d.text((480, 380), 'SU YOK', font=F('CaveatBrush.ttf', 70), fill=(130, 20, 20))
    kaydet(kirlet(img, 0.3), 'karton_yardim', 'Pencereye konmus karton: YARDIM EDIN! 3 KISIYIZ')


# =================================================================== dikkat seridi
def dikkat_seridi():
    W, H = 2048, 96
    img = Image.new('RGB', (W, H), (238, 196, 20))
    d = ImageDraw.Draw(img)
    f = F('Anton.ttf', 64)
    x = 0
    while x < W:
        for k in range(4):
            x0 = x + k * 34
            d.polygon([(x0, H), (x0 + 17, H), (x0 + 17 + H * 0.5, 0), (x0 + H * 0.5, 0)], fill=(20, 18, 16))
        x += 170
        d.text((x, 8), 'DİKKAT', font=f, fill=(20, 18, 16))
        x += 300
        d.text((x, 8), 'KARANTİNA', font=f, fill=(20, 18, 16))
        x += 440
    img = kirlet(img, 0.18)
    kaydet(img, 'serit_dikkat', 'Dikkat seridi (yatay dosenir)')


# =================================================================== grafiti
GRAFITILER = [
    ('ÖLÜLER YÜRÜYOR', (178, 18, 16)),
    ('ÇIKIŞ YOK', (18, 18, 18)),
    ('BİZİ BIRAKTILAR', (225, 225, 220)),
    ('ISIRILANI VURUN', (178, 18, 16)),
    ('12 KİŞİ İÇERİDE', (30, 80, 40)),
    ('SAĞ KALAN VAR', (225, 225, 220)),
]


def grafiti(metin, renk, tohum):
    r = np.random.default_rng(tohum)
    W, H = 1536, 384
    kat = Image.new('L', (W, H), 0)
    d = ImageDraw.Draw(kat)
    f = sigdir(d, metin, 'CaveatBrush.ttf', W - 120, 230)
    bb = d.textbbox((0, 0), metin, font=f)
    x = (W - (bb[2] - bb[0])) // 2 - bb[0]
    y = (H - (bb[3] - bb[1])) // 2 - bb[1] - 20
    d.text((x, y), metin, font=f, fill=255)
    a = np.asarray(kat).astype(np.float32) / 255
    # boya akintilari: harflerin alt kenarindan asagi
    alt = (a > 0.5) & (np.roll(a, -1, axis=0) < 0.5)
    ys, xs = np.nonzero(alt)
    for _ in range(int(len(xs) * 0.012)):
        i = r.integers(0, len(xs))
        uz = int(r.uniform(15, 90))
        x0, y0 = xs[i], ys[i]
        for k in range(uz):
            yy = y0 + k
            if yy >= H: break
            gen = max(1, int(3 * (1 - k / uz)))
            a[yy, max(0, x0 - gen):x0 + gen] = np.maximum(a[yy, max(0, x0 - gen):x0 + gen], 0.9 * (1 - k / uz) + 0.1)
    img = Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.6))
    a = np.asarray(img).astype(np.float32) / 255
    # sprey tozu: kenarda noktacikli dagilma
    hale = np.asarray(Image.fromarray((a * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(9))).astype(np.float32) / 255
    toz = (r.random(a.shape) < hale * 0.35).astype(np.float32) * 0.5
    al = np.clip(np.maximum(a, toz), 0, 1)
    n = periyodik_gurultu(W, H, 30)
    al *= 0.82 + 0.18 * n
    rgb = np.ones((H, W, 3)) * np.array(renk) / 255
    rgba = np.concatenate([rgb, al[..., None]], -1)
    return Image.fromarray((np.clip(rgba, 0, 1) * 255).astype(np.uint8), 'RGBA')


# =================================================================== kursun delikleri / kirik cam
def kursun_delikleri():
    W = 512
    img = Image.new('RGBA', (W, W), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    for _ in range(14):
        x, y = rng.uniform(60, W - 60), rng.uniform(60, W - 60)
        R = rng.uniform(16, 30)
        # yontulmus beton halesi
        for k in range(10):
            ang = rng.uniform(0, 2 * np.pi); rr = R * rng.uniform(0.8, 1.6)
            d.polygon([(x, y), (x + rr * np.cos(ang - 0.3), y + rr * np.sin(ang - 0.3)), (x + rr * np.cos(ang + 0.3), y + rr * np.sin(ang + 0.3))], fill=(150, 146, 138, 170))
        d.ellipse([x - R * 0.55, y - R * 0.55, x + R * 0.55, y + R * 0.55], fill=(60, 58, 55, 230))
        d.ellipse([x - R * 0.3, y - R * 0.3, x + R * 0.3, y + R * 0.3], fill=(12, 12, 12, 255))
        for _ in range(4):
            ang = rng.uniform(0, 2 * np.pi); L = R * rng.uniform(1.5, 3)
            d.line([(x, y), (x + L * np.cos(ang), y + L * np.sin(ang))], fill=(40, 40, 40, 160), width=2)
    kaydet(img.filter(ImageFilter.GaussianBlur(0.6)), 'kursun_delikleri', 'Beton/duvar kursun delikleri (seffaf)')


def kirik_cam():
    W = 512
    n = periyodik_gurultu(W, W, 20)
    taban = np.stack([0.18 + 0.1 * n, 0.21 + 0.1 * n, 0.22 + 0.1 * n, 0.55 + 0.25 * n], -1)
    img = Image.fromarray((np.clip(taban, 0, 1) * 255).astype(np.uint8), 'RGBA')
    d = ImageDraw.Draw(img)
    for _ in range(2):
        cx, cy = rng.uniform(120, 390), rng.uniform(120, 390)
        # delik (seffaf) ve catlak isinlari
        delik = [(cx + rng.uniform(30, 75) * np.cos(a), cy + rng.uniform(30, 75) * np.sin(a)) for a in np.linspace(0, 2 * np.pi, 11)[:-1]]
        d.polygon(delik, fill=(0, 0, 0, 0))
        for _ in range(14):
            a = rng.uniform(0, 2 * np.pi); L = rng.uniform(120, 330)
            pts = [(cx, cy)]
            for s in range(1, 6):
                t = s / 5
                pts.append((cx + L * t * np.cos(a + rng.normal(0, 0.06)), cy + L * t * np.sin(a + rng.normal(0, 0.06))))
            d.line(pts, fill=(225, 232, 235, 230), width=2)
        for R in (95, 160):
            d.arc([cx - R, cy - R, cx + R, cy + R], rng.uniform(0, 90), rng.uniform(200, 340), fill=(215, 222, 225, 200), width=2)
    kaydet(img, 'cam_kirik', 'Kirik pencere cami (catlaklar + seffaf delik)')


# =================================================================== dukkan tabelalari / tente / yanan pencere
DUKKANLAR = [
    ('BAKKAL', (28, 64, 128), (240, 236, 226)), ('ECZANE', (238, 236, 232), (190, 24, 30)), ('BERBER', (25, 25, 28), (230, 196, 70)),
    ('KASAP', (150, 24, 22), (242, 238, 230)), ('TERZİ', (60, 92, 60), (240, 236, 226)), ('KIRTASİYE', (240, 200, 40), (30, 30, 30)),
    ('FIRIN', (112, 60, 30), (245, 225, 180)), ('ÇAY OCAĞI', (30, 30, 30), (235, 140, 40)), ('NALBUR', (70, 70, 74), (240, 210, 60)),
    ('TUHAFİYE', (120, 40, 90), (240, 230, 235)),
]


def dukkan_tabelasi(ad, zemin, yazi, i):
    W, H = 1536, 320
    img = Image.new('RGB', (W, H), zemin)
    d = ImageDraw.Draw(img)
    d.rectangle([10, 10, W - 11, H - 11], outline=tuple(int(c * 0.7) for c in zemin), width=12)
    f = sigdir(d, ad, 'Anton.ttf' if i % 2 == 0 else 'Oswald.ttf', W - 200, 230)
    bb = d.textbbox((0, 0), ad, font=f)
    x = (W - (bb[2] - bb[0])) // 2 - bb[0]; y = (H - (bb[3] - bb[1])) // 2 - bb[1]
    d.text((x + 5, y + 5), ad, font=f, fill=tuple(int(c * 0.45) for c in zemin))
    d.text((x, y), ad, font=f, fill=yazi)
    img = kirlet(img, 0.45, pas=(i % 3 == 0))
    # bir harf dusmus: o bolgede yazi zemine karisir, harfin soluk izi kalir (yapistirma lekesi)
    if i % 4 == 1:
        x0 = int(rng.uniform(W * 0.55, W * 0.75))
        bolge = img.crop((x0, 25, x0 + 120, H - 25))
        a = np.asarray(bolge).astype(np.float32) / 255
        z = np.array(zemin, np.float32) / 255
        n = periyodik_gurultu(a.shape[1], a.shape[0], 10)
        iz = 0.18 + 0.1 * n[..., None]                       # harfin izi biraz gorunsun
        a = a * iz + z * (1 - iz) * (0.85 + 0.15 * n[..., None])
        img.paste(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.5)), (x0, 25))
    return img


def tente(renk1, renk2, ad):
    W = H = 512
    y, x = np.mgrid[0:H, 0:W].astype(np.float32)
    serit = (np.floor(x / (W / 8)) % 2).astype(bool)
    rgb = np.where(serit[..., None], np.array(renk1) / 255, np.array(renk2) / 255)
    n = periyodik_gurultu(W, H, 30); n2 = periyodik_gurultu(W, H, 5)
    rgb *= (0.7 + 0.3 * n)[..., None]
    rgb *= (0.85 + 0.15 * n2)[..., None]
    rgb *= (1 - 0.3 * (y / H))[..., None]       # alt kisim kirli/golgede
    kaydet(Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8)), ad, 'Cizgili tente kumasi (dosenebilir)')


def yanan_pencere(tohum, ad):
    r = np.random.default_rng(tohum)
    W, H = 256, 384
    y, x = np.mgrid[0:H, 0:W].astype(np.float32)
    isik = np.exp(-(((x - W * r.uniform(0.35, 0.65)) / (W * 0.45)) ** 2 + ((y - H * 0.55) / (H * 0.6)) ** 2))
    kivrim = 0.75 + 0.25 * np.sin(x / W * 2 * np.pi * r.uniform(5, 9) + r.uniform(0, 6)) ** 2   # perde kivrimlari
    aralik = np.abs(x - W / 2) < W * r.uniform(0.04, 0.12)                                      # perdeler arasi bosluk daha parlak
    parlak = isik * kivrim * 0.85 + aralik * isik * 0.5
    rgb = np.stack([parlak * 1.0, parlak * 0.62, parlak * 0.30], -1)
    kaydet(Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8)), ad, 'Gece icerden yanan pencere (perde ardinda mum/fener)')


def duman():
    """Tek, yumusak kenarli duman pufu (beyaz; renk malzemeden/parcaciktan gelir). Kenarlar tamamen seffaf."""
    W = 256
    y, x = np.mgrid[0:W, 0:W].astype(np.float32)
    r = np.sqrt((x - W / 2) ** 2 + (y - W / 2) ** 2) / (W / 2)
    n = periyodik_gurultu(W, W, 10) * 0.55 + periyodik_gurultu(W, W, 26) * 0.45
    al = np.clip(1 - r * (1.05 + 0.5 * (n - 0.5)), 0, 1) ** 1.6
    al *= 0.55 + 0.45 * n
    kenar = np.clip((1 - r) / 0.12, 0, 1)          # en dis halka kesin sifir: kare kenari gorunmesin
    al *= kenar
    rgb = np.ones((W, W, 3)) * (0.75 + 0.25 * n[..., None])
    kaydet(Image.fromarray((np.clip(np.concatenate([rgb, al[..., None]], -1), 0, 1) * 255).astype(np.uint8), 'RGBA'), 'duman', 'Yumusak duman pufu (parcacik)')


def eskileri_temizle():
    """Bu calistirmada uretilmeyen (adi degismis) eski PNG'leri ve meta'larini siler; uretilenlerin meta'si (GUID) korunur."""
    yazilan = {r[0] + '.png' for r in RAPOR}
    for eski in os.listdir(CIKTI):
        if eski.endswith('.png') and eski not in yazilan:
            os.remove(os.path.join(CIKTI, eski))
            if os.path.exists(os.path.join(CIKTI, eski + '.meta')):
                os.remove(os.path.join(CIKTI, eski + '.meta'))
            print('silindi (eski ad):', eski)


def main():
    cuval()
    for i, (tur, s) in enumerate([('havuz', 1), ('havuz', 2), ('sicrama', 3), ('sicrama', 4), ('surukleme', 5), ('damla', 6)]):
        kaydet(kan_lekesi(tur, s), f'kan_{i + 1}', 'Kan: ' + tur)
    tabela_karantina(); tabela_enfeksiyon(); tabela_dur(); tabela_tahliye(); afis_salgin(); karton_yardim()
    dikkat_seridi()
    for i, (m, c) in enumerate(GRAFITILER):
        kaydet(grafiti(m, c, 100 + i), f'grafiti_{i + 1}', 'Grafiti: ' + m)
    kursun_delikleri(); kirik_cam()
    for i, (ad, z, y) in enumerate(DUKKANLAR):
        kaydet(dukkan_tabelasi(ad, z, y, i), f'dukkan_{i + 1}', 'Dukkan tabelasi: ' + ad)
    tente((168, 30, 28), (232, 226, 212), 'tente_1'); tente((40, 96, 52), (230, 224, 208), 'tente_2'); tente((36, 64, 120), (226, 222, 210), 'tente_3')
    for i in range(3):
        yanan_pencere(200 + i, f'pencere_isik_{i + 1}')
    duman()
    eskileri_temizle()
    with open(os.path.join(os.path.dirname(__file__), 'doku_rapor.json'), 'w', encoding='utf-8') as f:
        json.dump(RAPOR, f, ensure_ascii=False, indent=1)
    for r in RAPOR: print(r)


if __name__ == '__main__':
    main()
