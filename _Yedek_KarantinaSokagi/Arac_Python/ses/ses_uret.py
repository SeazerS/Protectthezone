# Protectthezone - sentetik ses uretimi (sesi olmayan olaylar + Karantina Sokagi ortam sesleri).
# Calistir: X:\venv\Scripts\python.exe ses_uret.py <proje_kok>
# Ortak efektler -> Assets/Audio/Uretilen, sahne ortami -> Assets/KarantinaSokagi/Ses
import os, sys, json
import numpy as np
from dsp import *

KOK = sys.argv[1] if len(sys.argv) > 1 else r'X:\proje_kopya'
ORTAK = os.path.join(KOK, 'Assets', 'Audio', 'Uretilen')
SAHNE = os.path.join(KOK, 'Assets', 'KarantinaSokagi', 'Ses')
os.makedirs(ORTAK, exist_ok=True)
os.makedirs(SAHNE, exist_ok=True)
RAPOR = {}


DONGULER = ('ruzgar_gunduz', 'ruzgar_gece', 'gece_bocekleri', 'ates_citirti', 'lamba_vizilti', 'garaj_ortam',
            'jenerator_ugultu', 'elektrik_kutusu_ugultu')


def yaz(klasor, ad, x, aciklama):
    x = np.asarray(x)
    once = np.max(np.abs(x))
    if ad in DONGULER:
        # Dongu: filtre baslangic gecici rejimi dikisi bozmasin - iki tur uc uca filtrelenip ikincisi alinir.
        n = x.shape[-1]
        x = dc_sil(np.concatenate([x, x], axis=-1))[..., n:]
    else:
        x = dc_sil(x)
    # DC filtresi alcak frekansli sinyallerde tepeyi buyutebiliyor: kirpilmasin diye eski tepeye (en fazla -1 dB) cek.
    hedef = min(once, 10 ** (-1 / 20))
    tepe = np.max(np.abs(x))
    if tepe > hedef:
        x *= hedef / tepe
    yol = os.path.join(klasor, ad + '.wav')
    kaydet(yol, x)
    n = x.shape[-1]
    RAPOR[ad] = dict(klasor=os.path.basename(klasor), sure=round(n / SR, 2), kanal=1 if x.ndim == 1 else x.shape[0],
                     tepe_db=round(20 * np.log10(np.max(np.abs(x)) + 1e-12), 1),
                     rms_db=round(20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-12), 1), aciklama=aciklama)


# ---------------------------------------------------------------- yansima tepkileri
tohum(1)
IR_SOKAK = ir_olustur(1.6, 1.3, 0.55, 0.015)
IR_SOKAK_S = ir_olustur(1.6, 1.3, 0.55, 0.015, stereo=True)
IR_UZAK = ir_olustur(3.2, 2.6, 1.2, 0.045)
IR_UZAK_S = ir_olustur(3.2, 2.6, 1.2, 0.045, stereo=True)
IR_GARAJ = ir_olustur(2.6, 2.2, 1.4, 0.008)
IR_KUCUK = ir_olustur(0.35, 0.3, 0.15, 0.004)


def periyodik_egri(n, k_max=6, guc=1.0):
    """Dongu boyunca periyodik, yavas 0..1 egri (uc uca eklenince dikissiz)."""
    t = np.arange(n) / n
    y = np.zeros(n)
    for k in range(1, k_max + 1):
        y += (1.0 / k ** guc) * np.cos(2 * np.pi * k * t + rng.random() * 2 * np.pi)
    y -= y.min()
    return y / (y.max() + 1e-12)


def stft_sekillendir(x, kazanc_fn, nperseg=2048):
    """kazanc_fn(frekanslar[F], zamanlar[T]) -> [F,T] maske."""
    f, t, Z = signal.stft(x, SR, nperseg=nperseg, noverlap=nperseg * 3 // 4, boundary='even')
    M = kazanc_fn(f, t)
    _, y = signal.istft(Z * M, SR, nperseg=nperseg, noverlap=nperseg * 3 // 4, boundary=True)
    return y[:len(x)] if len(y) >= len(x) else np.pad(y, (0, len(x) - len(y)))


# ================================================================== ORTAM YATAKLARI (stereo dongu)
def ruzgar(sn, karanlik, s):
    tohum(s)
    gecis = 4.0
    n = sure(sn + gecis)
    kanallar = []
    ortak_sert = yumusak_rastgele(n, 0.07) ** 1.4          # iki kanalda ortak buyuk ruzgar
    hizli_ortak = yumusak_rastgele(n, 0.3)
    for c in range(2):
        sert = 0.12 + 0.88 * (0.6 * ortak_sert + 0.25 * hizli_ortak + 0.15 * yumusak_rastgele(n, 0.5))
        taban = alcak(kahverengi(n), 260 if karanlik else 380, 2) * (0.35 + 0.65 * sert)
        # "vuuu" - kesimi ruzgarla acilan pembe gurultu
        govde = pembe(n)
        tz = np.arange(n) / SR

        def maske(f, t, sert=sert):
            s_t = np.interp(t, tz, sert)
            kesim = (300 if karanlik else 420) + (900 if karanlik else 1500) * s_t ** 1.5
            return 1.0 / (1.0 + (f[:, None] / kesim[None, :]) ** 4) * (0.12 + 0.88 * s_t[None, :] ** 1.3)

        govde = stft_sekillendir(govde, maske)
        # islik: kopruler/kablolar arasinda dar rezonans, sadece sert esintide
        islik = np.zeros(n)
        for fc, q in ((520 if karanlik else 640, 18), (880 if karanlik else 1040, 22)):
            islik += rezonans(beyaz(n), fc * (0.97 + 0.06 * c), q)
        islik *= (np.clip(sert - 0.55, 0, 1) / 0.45) ** 2 * (0.08 if karanlik else 0.05)
        # yaprak/cop hisirtisi (gunduz daha belirgin)
        hisirti = yuksek(beyaz(n), 2800) * (sert ** 2) * (0.012 if karanlik else 0.028)
        y = 0.55 * taban + 1.0 * govde + islik + hisirti
        kanallar.append(y)
    y = np.stack(kanallar)
    y = dongu_yap(y, gecis)
    return normalle_rms(y, -23 if karanlik else -21, -3)


def gece_bocekleri(sn, s):
    tohum(s)
    gecis = 3.0
    n = sure(sn + gecis)
    y = np.zeros((2, n))
    for v in range(9):
        f = rng.uniform(3900, 5300)
        pan = rng.uniform(-0.9, 0.9)
        uzaklik = rng.uniform(0.25, 1.0)          # 1 = yakin
        periyot = rng.uniform(0.32, 0.85)
        darbe_sayisi = int(rng.integers(2, 5))
        darbe = rng.uniform(0.010, 0.018)
        aralik = rng.uniform(0.012, 0.02)
        nd = sure(darbe)
        td = zaman(nd)
        sablon = (np.sin(2 * np.pi * f * td) + 0.25 * np.sin(2 * np.pi * 2 * f * td)) * np.hanning(nd)
        aktif = yumusak_rastgele(n, 0.05) > rng.uniform(0.25, 0.5)   # zaman zaman susar
        t0 = rng.uniform(0, periyot)
        tek = np.zeros(n)
        while t0 < (n / SR) - 0.2:
            i0 = sure(t0)
            if aktif[min(i0, n - 1)]:
                gen = rng.uniform(0.7, 1.0)
                for p in range(darbe_sayisi):
                    i = i0 + sure(p * (darbe + aralik))
                    if i + nd < n:
                        tek[i:i + nd] += gen * sablon
            t0 += periyot * rng.uniform(0.92, 1.08)
        if uzaklik < 0.6:
            tek = alcak(tek, 3000 + 4000 * uzaklik, 2)
        tek *= uzaklik ** 1.5
        y[0] += tek * np.sqrt((1 - pan) / 2)
        y[1] += tek * np.sqrt((1 + pan) / 2)
    hava = np.stack([bant(pembe(n), 1500, 7000, 2) for _ in range(2)]) * 0.03
    y = y + hava
    y = yansit(y[0] * 0.5 + y[1] * 0.5, IR_SOKAK_S, 0.25, son_yumusat=False)[:, :n] * 0.4 + y * 0.8
    y = dongu_yap(y, gecis)
    return normalle_rms(y, -27, -4)


# ================================================================== 3B DONGULER (mono)
def ates_citirti(sn, s):
    tohum(s)
    gecis = 2.0
    n = sure(sn + gecis)
    ugultu = alcak(kahverengi(n), 260, 2) * (0.65 + 0.35 * yumusak_rastgele(n, 1.2))
    titreme = bant(pembe(n), 250, 1100, 2) * yumusak_rastgele(n, 3.5) * 0.35
    y = 0.6 * ugultu + titreme
    # citirtilar: Poisson ~15/sn kisa, ~1.2/sn buyuk patlama
    for oran, uz_min, uz_max, b1, b2, gen in ((15, 0.0008, 0.005, 1800, 9000, 0.9), (1.3, 0.012, 0.035, 500, 3500, 1.6)):
        sayi = rng.poisson(oran * n / SR)
        for _ in range(sayi):
            i = int(rng.integers(0, n - sure(0.06)))
            k = sure(rng.uniform(uz_min, uz_max) * 6)
            g = bant(beyaz(k), b1, b2, 2) * np.exp(-zaman(k) / (k / SR / 6))
            y[i:i + k] += gen * rng.lognormal(-0.5, 0.6) * g / (np.max(np.abs(g)) + 1e-12)
    y += yuksek(beyaz(n), 4500) * 0.02
    y = dongu_yap(y, gecis)
    return normalle_rms(y, -20, -2)


def jenerator_ugultu(s):
    tohum(s)
    L = 4.0                         # 25 Hz atesleme -> 100 tam devir, dikissiz
    n = sure(L)
    t = zaman(n)
    y = np.zeros(n)
    # egzoz darbeleri (dairesel yerlestirme)
    f_ates = 25.0
    for i in range(int(L * f_ates)):
        bas = int(round(i / f_ates * SR))
        k = sure(0.03)
        g = bant(beyaz(k), 70, 650, 2) * np.exp(-zaman(k) / 0.009) * rng.uniform(0.75, 1.0)
        idx = (bas + np.arange(k)) % n
        y[idx] += g
    # motor harmonikleri
    for h, a in ((1, 0.5), (2, 0.8), (3, 0.35), (4, 0.3), (6, 0.15), (8, 0.08)):
        y += a * 0.25 * np.sin(2 * np.pi * f_ates * h * t + rng.random() * 6.28)
    # alternator: 50 Hz sebeke (100 Hz vizilti) + harmonikler
    for h, a in ((100, 0.08), (200, 0.05), (300, 0.035), (500, 0.02)):
        y += a * np.sin(2 * np.pi * h * t + rng.random() * 6.28)
    # mekanik tikirti: 25 Hz ile genlik modulasyonlu metal gurultu
    tik = bant(beyaz(n), 1200, 3800, 2) * (0.5 + 0.5 * np.sin(2 * np.pi * f_ates * t)) ** 6 * 0.18
    y += tik
    # dairesel kalinti: filtreler baslangicta gecici rejim yaratir -> iki kez uretip ortadakini al
    y2 = np.concatenate([y, y, y])
    y2 = alcak(y2, 5000, 2)
    y = y2[n:2 * n]
    return normalle_rms(y, -18, -2)


def elektrik_ugultu(s, f=100.0, cizirti=0.4, L=3.0):
    tohum(s)
    n = sure(L)
    t = zaman(n)
    y = np.zeros(n)
    for k in range(1, 40):
        a = (1.0 / k ** 0.85) * (1.4 if k % 2 else 0.7)
        if f * k > 12000: break
        y += a * np.sin(2 * np.pi * f * k * t + rng.random() * 6.28)
    y /= np.max(np.abs(y))
    sizzle = yuksek(np.tile(beyaz(sure(1.0)), int(np.ceil(L)))[:n], 3500) * np.abs(np.sin(2 * np.pi * f / 2 * t)) ** 10
    y = 0.35 * y + cizirti * 0.25 * sizzle
    y3 = alcak(np.concatenate([y, y, y]), 9000, 2)
    return normalle_rms(y3[n:2 * n], -24, -4)


def garaj_ortam(sn, s):
    tohum(s)
    n = sure(sn)
    kuru = np.zeros(n)
    t0 = 0.3
    while t0 < sn - 0.2:
        f0 = rng.uniform(900, 2300)
        k = sure(0.09)
        tk = zaman(k)
        f = f0 * (0.58 + 0.42 * np.exp(-tk / 0.012))
        faz = 2 * np.pi * np.cumsum(f) / SR
        damla = np.sin(faz) * np.exp(-tk / rng.uniform(0.018, 0.045))
        damla[:sure(0.0015)] += beyaz(sure(0.0015)) * 0.06
        i = sure(t0)
        idx = (i + np.arange(k)) % n
        kuru[idx] += damla * rng.uniform(0.35, 1.0)
        t0 += rng.uniform(0.35, 2.4)
    # dairesel yansima: dongu dikissiz olsun
    ir = IR_GARAJ
    m = n + len(ir)
    Y = np.fft.rfft(kuru, m) * np.fft.rfft(ir, m)
    y = np.fft.irfft(Y, m)
    islak = y[:n].copy()
    islak[:len(ir)] += y[n:n + len(ir)][:min(len(ir), n)]
    islak = alcak(np.concatenate([islak, islak]), 4500, 2)[n:]   # beton garaj: koyu yanki (dairesel)
    islak *= np.std(kuru) / (np.std(islak) + 1e-12)
    # oda ugultusu da dairesel (FFT gurultusu + iki tur filtre) - damlalar ve yanki zaten dairesel yerlestirildi
    oda_g = pembe(n)
    oda = alcak(np.concatenate([oda_g, oda_g]), 110, 2)[n:] * 0.25 + 0.02 * np.sin(2 * np.pi * 50 * zaman(n))
    y = 0.45 * kuru + 0.9 * islak + oda * 0.12
    return normalle_rms(y, -26, -4)


def lamba_cizirti(s):
    tohum(s)
    n = sure(0.32)
    t = zaman(n)
    vizz = sum((1 / k) * np.sin(2 * np.pi * 100 * k * t) for k in range(1, 30))
    kapi = np.zeros(n)
    i = 0
    while i < n:
        uz = sure(rng.uniform(0.004, 0.02))
        if rng.random() < 0.55:
            kapi[i:i + uz] = 1.0
        i += uz
    kapi = alcak(kapi, 300, 1)
    cit = yuksek(beyaz(n), 2500) * (rng.random(n) < 0.02) * 3
    y = (0.5 * vizz / np.max(np.abs(vizz)) + bant(beyaz(n), 2000, 8000, 2) * 0.6) * kapi + cit * 0.3
    y[:sure(0.002)] += beyaz(sure(0.002)) * 0.8
    y *= np.exp(-t / 0.2)
    return normalle_tepe(kenar_yumusat(y, 0.001, 0.02), -4)


# ================================================================== UZAK OLAYLAR (mono, tek sefer)
def gok_gurultusu(s, sure_sn=9.0):
    tohum(s)
    n = sure(sure_sn)
    t = zaman(n)
    rumble = alcak(kahverengi(n, 0.9996), 140, 3)
    zarf = np.zeros(n)
    bas = rng.uniform(0.0, 0.4)
    for j in range(int(rng.integers(3, 6))):
        t0 = bas + j * rng.uniform(0.3, 0.9)
        yuk = rng.uniform(0.15, 0.6)
        boz = rng.uniform(0.8, 2.6)
        a = (0.8 ** j) * rng.uniform(0.6, 1.0)
        zz = np.where(t < t0, 0, np.where(t < t0 + yuk, (t - t0) / yuk, np.exp(-(t - t0 - yuk) / boz)))
        zarf += a * zz
    catirti = bant(beyaz(n), 250, 2200, 2) * np.exp(-np.maximum(0, t - bas) / 0.3) * (t >= bas) * 0.25
    y = rumble * zarf + catirti
    y = uzaklastir(y, 900, IR_UZAK, 0.45)
    y = alcak(y, 900, 2)
    return normalle_tepe(kenar_yumusat(y, 0.05, 0.8), -3)


def uzak_siren(s, tur='uzun'):
    tohum(s)
    sn = 11.0
    n = sure(sn)
    t = zaman(n)
    if tur == 'uzun':
        f = 680 + 470 * (0.5 - 0.5 * np.cos(2 * np.pi * t / 4.3))
    else:
        f = 700 + 520 * (0.5 - 0.5 * np.cos(2 * np.pi * t / 0.38))
    doppler = 1 + 0.025 * (0.5 - t / sn)
    faz = 2 * np.pi * np.cumsum(f * doppler) / SR
    y = np.sin(faz) + 0.55 * np.sin(2 * faz) + 0.3 * np.sin(3 * faz) + 0.15 * np.sin(4 * faz)
    zarf = np.clip(t / 2.0, 0, 1) * np.clip((sn - t) / 3.5, 0, 1)
    y *= zarf * (0.8 + 0.2 * yumusak_rastgele(n, 0.4))
    y = uzaklastir(y, 600, IR_UZAK, 0.62)
    return normalle_tepe(kenar_yumusat(y, 0.05, 1.0), -6)


def inleme(s, f_bas, f_son, sn, unlu_a, unlu_b, mesafe):
    tohum(s)
    n = sure(sn)
    t = zaman(n)
    f0 = np.linspace(f_bas, f_son, n) * (1 + 0.025 * np.sin(2 * np.pi * 4.5 * t)) * (1 + 0.04 * (yumusak_rastgele(n, 6) - 0.5))
    faz = np.cumsum(f0) / SR
    testere = 2 * (faz % 1.0) - 1
    kaynak = alcak(testere, 2800, 2) + bant(beyaz(n), 500, 4000, 2) * 0.12
    # hirilti: 30-40 Hz kismi genlik modulasyonu (ses telleri tikirtisi)
    kaynak *= 1 - 0.45 * (0.5 + 0.5 * np.sin(2 * np.pi * rng.uniform(28, 38) * t)) ** 3

    def formant(x, unlu):
        return sum(rezonans(x, F, F / B) * g for F, B, g in unlu)

    a = formant(kaynak, unlu_a)
    b = formant(kaynak, unlu_b)
    w = np.clip((t - sn * 0.3) / (sn * 0.4), 0, 1)
    y = a * (1 - w) + b * w
    y *= adsr(n, 0.35, 0.3, 0.8, sn * 0.45)
    y = uzaklastir(y, mesafe, IR_UZAK, 0.6)
    return normalle_tepe(kenar_yumusat(y, 0.02, 0.6), -4)


O = [(570, 90, 1.0), (840, 110, 0.6), (2410, 170, 0.25)]
U = [(440, 80, 1.0), (1020, 120, 0.35), (2240, 160, 0.2)]
A = [(730, 100, 1.0), (1090, 120, 0.7), (2440, 180, 0.3)]
E = [(530, 90, 0.9), (1840, 140, 0.45), (2480, 170, 0.3)]


def metal_gicirti(s, sn=2.2):
    tohum(s)
    n = sure(sn)
    hiz = 45 + 170 * yumusak_rastgele(n, 1.3) ** 1.5
    darbeler = np.zeros(n)
    t0 = 0.05
    while t0 < sn - 0.05:
        i = sure(t0)
        darbeler[i] = rng.uniform(0.6, 1.0)
        t0 += 1.0 / hiz[i] * rng.uniform(0.9, 1.1)
    y = np.zeros(n)
    for f, q, g in ((rng.uniform(480, 620), 30, 1.0), (rng.uniform(1100, 1350), 35, 0.6), (rng.uniform(2200, 2600), 40, 0.35), (3900, 45, 0.15)):
        y += g * rezonans(darbeler, f, q)
    zarf = np.sin(np.pi * np.clip(zaman(n) / sn, 0, 1)) ** 0.7
    y *= zarf
    y = uzaklastir(y, 35, IR_SOKAK, 0.4)
    return normalle_tepe(kenar_yumusat(y, 0.01, 0.4), -6)


def uzak_silah(s, otomatik):
    tohum(s)
    sn = 5.0
    n = sure(sn)
    y = np.zeros(n)
    zamanlar = []
    if otomatik:
        t0 = 0.2
        for _ in range(int(rng.integers(4, 9))):
            zamanlar.append(t0)
            t0 += rng.uniform(0.085, 0.12)
        if rng.random() < 0.6:
            t0 += rng.uniform(0.5, 0.9)
            for _ in range(int(rng.integers(3, 6))):
                zamanlar.append(t0)
                t0 += rng.uniform(0.085, 0.12)
    else:
        t0 = 0.2
        for _ in range(int(rng.integers(2, 4))):
            zamanlar.append(t0)
            t0 += rng.uniform(0.5, 1.1)
    for tz in zamanlar:
        k = sure(0.25)
        tk = zaman(k)
        atis = bant(beyaz(k), 150, 2800, 2) * np.exp(-tk / 0.035) + 0.8 * np.sin(2 * np.pi * 75 * tk) * np.exp(-tk / 0.06)
        i = sure(tz)
        if i + k < n:
            y[i:i + k] += atis * rng.uniform(0.7, 1.0)
    # bina yansimalari
    for gec, g in ((0.21, 0.35), (0.47, 0.22), (0.83, 0.12)):
        d = sure(gec)
        y[d:] += g * alcak(y[:-d], 1200, 2)
    y = uzaklastir(y, 450, IR_UZAK, 0.55)
    return normalle_tepe(kenar_yumusat(y, 0.01, 0.5), -6)


def telsiz(s):
    tohum(s)
    hece = int(rng.integers(6, 14))
    parcalar = []
    # squelch acilisi
    k = sure(0.05)
    parcalar.append(bant(beyaz(k), 800, 3500, 2) * np.exp(-zaman(k) / 0.02) * 0.6)
    parcalar.append(np.zeros(sure(0.06)))
    f_temel = rng.uniform(105, 150)
    for h in range(hece):
        uz = rng.uniform(0.07, 0.2)
        n = sure(uz)
        t = zaman(n)
        unlu = [O, U, A, E][int(rng.integers(0, 4))]
        f0 = f_temel * (1 + rng.uniform(-0.12, 0.18)) * (1 - 0.15 * t / uz)
        faz = np.cumsum(np.full(n, f0) if np.isscalar(f0) else f0) / SR
        kaynak = alcak(2 * (faz % 1.0) - 1, 3000, 2)
        sesli = sum(rezonans(kaynak, F * rng.uniform(0.95, 1.08), F / B) * g for F, B, g in unlu)
        sesli *= np.hanning(n) ** 0.6
        parcalar.append(sesli)
        if rng.random() < 0.45:
            kn = sure(rng.uniform(0.02, 0.06))
            parcalar.append(bant(beyaz(kn), 2500, 6000, 2) * np.hanning(kn) * 0.25)
        if rng.random() < 0.18:
            parcalar.append(np.zeros(sure(rng.uniform(0.08, 0.25))))
    k = sure(0.16)
    parcalar.append(bant(beyaz(k), 600, 4000, 2) * np.exp(-zaman(k) / 0.06) * 0.7)
    y = np.concatenate(parcalar)
    n = len(y)
    y = y / (np.max(np.abs(y)) + 1e-12)
    y += bant(beyaz(n), 400, 3200, 2) * 0.05            # parazit
    y *= 1 + 0.15 * np.sin(2 * np.pi * 7 * zaman(n))     # dalgalanma
    y = bant(y, 350, 3200, 4)
    y = yumusak_kirp(y * 2.5, 2.0)
    y = yansit(y, IR_KUCUK, 0.15)
    return normalle_tepe(kenar_yumusat(y, 0.002, 0.03), -5)


def helikopter(s):
    tohum(s)
    sn = 16.0
    n = sure(sn)
    t = zaman(n)
    # mesafe: 520 m -> 240 m -> 560 m
    d = 240 + 300 * np.abs((t - sn * 0.48) / (sn * 0.5)) ** 1.6
    hizlanma = np.gradient(d) * SR
    doppler = 1 - hizlanma / 343.0
    gecis = 18.5 * doppler
    faz = np.cumsum(gecis) / SR
    vurus = (0.5 + 0.5 * np.cos(2 * np.pi * faz)) ** 8
    pal = alcak(beyaz(n), 520, 2) * vurus * 1.4 + 0.6 * np.sin(2 * np.pi * 62 * t) * vurus
    yikama = alcak(pembe(n), 700, 2) * 0.35
    turbin = 0.02 * np.sin(2 * np.pi * np.cumsum(2350 * doppler) / SR)
    y = (pal + yikama + turbin) * (240 / d)
    kesim = 2500 * (240 / d) ** 0.8 + 400
    y = stft_sekillendir(y, lambda f, tt: 1.0 / (1.0 + (f[:, None] / np.interp(tt, t, kesim)[None, :]) ** 4))
    y = yansit(y, IR_UZAK, 0.45)
    return normalle_tepe(kenar_yumusat(y, 1.0, 2.5), -6)


# ================================================================== OYUN EFEKTLERI (mono)
def bomba(s):
    tohum(s)
    sn = 4.2
    n = sure(sn)
    t = zaman(n)
    y = np.zeros(n)
    nb = sure(1.8)
    gumburtu = 1.1 * sinus_tarama(nb, 95, 26, 0.5, ((1, 1.0), (2, 0.35))) * np.exp(-zaman(nb) / 0.5)
    y[:nb] += kenar_yumusat(gumburtu, 0, 0.7)
    y += 0.9 * alcak(beyaz(n), 7000, 2) * np.exp(-t / 0.05)
    y += 0.7 * bant(beyaz(n), 220, 2600, 2) * np.exp(-t / 0.22)
    gec = sure(0.03)
    kuyruk = alcak(kahverengi(n), 420, 2) * np.exp(-t / 0.95) * 0.7
    y[gec:] += kuyruk[:-gec]
    # dusen enkaz / cam
    for _ in range(70):
        tz = 0.15 + rng.exponential(0.45)
        if tz > sn - 0.1: continue
        k = sure(rng.uniform(0.002, 0.006) * 5)
        g = bant(beyaz(k), 1800, 7500, 2) * np.exp(-zaman(k) / (k / SR / 5))
        i = sure(tz)
        y[i:i + k] += g * rng.uniform(0.03, 0.12) * np.exp(-tz / 1.2)
    for gec_sn, g in ((0.17, 0.4), (0.34, 0.25), (0.56, 0.14)):
        d = sure(gec_sn)
        y[d:] += g * alcak(y[:-d], 900, 2)
    y = yansit(y, IR_SOKAK, 0.32)
    y = yumusak_kirp(y / (np.max(np.abs(y)) + 1e-12) * 1.6, 1.8)
    return normalle_tepe(kenar_yumusat(y, 0.0005, 0.6), -1)


def isabet_beton(s):
    tohum(s)
    n = sure(0.4)
    t = zaman(n)
    y = yuksek(beyaz(n), 3000) * np.exp(-t / 0.0012) * 1.2
    y += bant(beyaz(n), 900, 6500, 2) * np.exp(-t / rng.uniform(0.035, 0.06)) * (0.6 + 0.4 * rng.random(n))
    y += np.sin(2 * np.pi * rng.uniform(150, 230) * t) * np.exp(-t / 0.018) * 0.5
    for _ in range(int(rng.integers(3, 7))):
        tz = rng.uniform(0.04, 0.28)
        k = sure(0.006)
        i = sure(tz)
        y[i:i + k] += bant(beyaz(k), 2500, 8000, 2) * np.exp(-zaman(k) / 0.0012) * rng.uniform(0.05, 0.2)
    y = yansit(y, IR_KUCUK, 0.2)
    return normalle_tepe(kenar_yumusat(y, 0.0002, 0.05), -2)


def isabet_metal(s):
    tohum(s)
    n = sure(1.0)
    modlar = [(rng.uniform(1700, 2600), 1.0, rng.uniform(0.12, 0.3)), (rng.uniform(3100, 4200), 0.7, rng.uniform(0.08, 0.2)),
              (rng.uniform(4800, 6000), 0.45, rng.uniform(0.05, 0.12)), (rng.uniform(6500, 8200), 0.3, 0.04),
              (rng.uniform(900, 1300), 0.35, 0.09)]
    y = modal(n, modlar, 1.2, (3000, 10000), 0.0015)
    return normalle_tepe(kenar_yumusat(yansit(y, IR_KUCUK, 0.15), 0.0002, 0.08), -3)


def isabet_ahsap(s):
    tohum(s)
    n = sure(0.35)
    t = zaman(n)
    modlar = [(rng.uniform(210, 300), 1.0, 0.05), (rng.uniform(480, 620), 0.6, 0.035), (rng.uniform(900, 1150), 0.4, 0.02)]
    y = modal(n, modlar, 0.9, (1500, 6000), 0.004)
    y += bant(beyaz(n), 1500, 5000, 2) * np.exp(-t / 0.025) * (rng.random(n) < 0.3) * 0.5
    return normalle_tepe(kenar_yumusat(y, 0.0002, 0.05), -2)


def isabet_et(s):
    tohum(s)
    n = sure(0.3)
    t = zaman(n)
    y = np.sin(2 * np.pi * rng.uniform(85, 130) * t) * np.exp(-t / 0.045)
    islak = bant(beyaz(n), 380, 1700, 2) * np.exp(-t / 0.04) * (1 + 0.6 * np.sin(2 * np.pi * 55 * t))
    y = y * 0.9 + islak * 0.8
    y[:sure(0.002)] += alcak(beyaz(sure(0.002)), 3000) * 0.5
    y = alcak(y, 4000, 2)
    return normalle_tepe(kenar_yumusat(y, 0.0003, 0.04), -2)


def sekme(s):
    tohum(s)
    n = sure(0.55)
    t = zaman(n)
    f0, f1 = rng.uniform(3200, 4200), rng.uniform(900, 1500)
    f = f1 + (f0 - f1) * np.exp(-t / 0.18)
    f *= 1 + 0.01 * np.sin(2 * np.pi * 32 * t)
    faz = 2 * np.pi * np.cumsum(f) / SR
    y = np.sin(faz) + 0.2 * np.sin(2 * faz)
    y += 0.25 * bant(beyaz(n), 1500, 6000, 2)
    y *= np.clip(t / 0.015, 0, 1) * np.exp(-t / 0.2)
    y[:sure(0.003)] += yuksek(beyaz(sure(0.003)), 3000) * 0.6
    y = yansit(y, IR_SOKAK, 0.2)
    return normalle_tepe(kenar_yumusat(y, 0.0002, 0.08), -4)


def jenerator_vurus(s):
    tohum(s)
    n = sure(2.2)
    t = zaman(n)
    modlar = [(rng.uniform(135, 175), 1.0, 0.5), (rng.uniform(300, 360), 0.75, 0.38), (rng.uniform(510, 600), 0.55, 0.3),
              (rng.uniform(860, 960), 0.4, 0.2), (rng.uniform(1380, 1620), 0.28, 0.12), (rng.uniform(2250, 2650), 0.16, 0.08)]
    y = modal(n, modlar, 1.5, (300, 4500), 0.006)
    # gevsek panel tingirtisi
    tingirti = 1 + 0.55 * np.sign(np.sin(2 * np.pi * rng.uniform(32, 42) * t)) * np.clip((t - 0.05) / 0.1, 0, 1)
    y *= tingirti
    y += 0.5 * np.sin(2 * np.pi * 70 * t) * np.exp(-t / 0.08)
    y = yansit(y, IR_SOKAK, 0.25)
    return normalle_tepe(kenar_yumusat(yumusak_kirp(y / np.max(np.abs(y)) * 1.3, 1.4), 0.0003, 0.2), -1.5)


def elektrik_carpma(s):
    tohum(s)
    sn = rng.uniform(0.5, 0.8)
    n = sure(sn)
    t = zaman(n)
    f = rng.uniform(110, 150)
    testere = 2 * ((f * t) % 1.0) - 1
    vizz = bant(testere + 0.5 * (2 * ((2.03 * f * t) % 1.0) - 1), 700, 6500, 2)
    kapi = np.zeros(n)
    i = 0
    while i < n:
        uz = sure(rng.uniform(0.004, 0.018))
        if rng.random() < 0.6: kapi[i:i + uz] = rng.uniform(0.5, 1.0)
        i += uz
    kapi = alcak(kapi, 400, 1)
    cit = bant(beyaz(n), 3000, 11000, 2) * (rng.random(n) < 0.06) * 2.5
    y = (vizz * 0.9 + cit * 0.5) * kapi
    y /= np.max(np.abs(y)) + 1e-12
    y[:sure(0.004)] += yuksek(beyaz(sure(0.004)), 2000) * 0.35     # ilk sasirtan cat
    y *= np.exp(-t / (sn * 0.55))
    return normalle_rms(kenar_yumusat(y, 0.0003, 0.05), -17, -1.5)


def savunma_alarmi():
    tohum(7)
    n = sure(1.0)
    t = zaman(n)
    y = np.zeros(n)
    for bas in (0.0, 0.2):
        k = sure(0.14)
        tk = zaman(k)
        ton = np.sign(np.sin(2 * np.pi * 988 * tk)) * 0.6 + np.sin(2 * np.pi * 988 * tk)
        ton = alcak(ton, 4500, 2) * adsr(k, 0.004, 0.02, 0.85, 0.02)
        i = sure(bas)
        y[i:i + k] += ton
    return normalle_tepe(y, -4)


def hava_sireni():
    tohum(8)
    sn = 9.0
    n = sure(sn)
    t = zaman(n)

    def siren(gecikme, ayar, mesafe):
        tt = np.maximum(0, t - gecikme)
        yuksel = 1 - np.exp(-tt / 0.9)
        dus = np.clip((tt - 5.2) / 3.0, 0, 1)
        f = (175 + 330 * yuksel) * (1 - 0.55 * dus ** 1.3) * ayar
        f *= 1 + 0.006 * np.sin(2 * np.pi * 0.7 * tt)
        faz = 2 * np.pi * np.cumsum(f) / SR
        y = sum(a * np.sin(h * faz) for h, a in ((1, 1.0), (2, 0.35), (3, 0.5), (4, 0.18), (5, 0.25), (7, 0.1)))
        y *= np.clip(tt / 0.4, 0, 1) * (t >= gecikme) * np.clip((sn - t) / 1.2, 0, 1)
        return uzaklastir(y, mesafe, IR_UZAK, 0.6)

    y = siren(0.0, 1.0, 380)[:n] + 0.55 * siren(0.75, 0.985, 900)[:n]
    return normalle_tepe(kenar_yumusat(y, 0.05, 1.0), -3)


def boss_geliyor():
    tohum(9)
    sn = 5.0
    n = sure(sn)
    t = zaman(n)
    y = 1.2 * sinus_tarama(n, 62, 36, 0.4, ((1, 1.0), (2, 0.3))) * np.exp(-t / 1.3)
    y += 0.8 * alcak(beyaz(n), 1400, 2) * np.exp(-t / 0.12)
    kume = np.zeros(n)
    for f in (65.4, 69.3, 98.0, 138.6, 146.8):
        faz = (f * (1 + 0.003 * rng.standard_normal()) * t) % 1.0
        kume += 2 * faz - 1
    kesim = 250 + 1700 * np.clip(t / 0.8, 0, 1) * np.exp(-np.maximum(0, t - 0.8) / 1.6)
    kume = stft_sekillendir(kume, lambda f, tt: 1.0 / (1.0 + (f[:, None] / np.interp(tt, t, kesim)[None, :]) ** 4))
    y += 0.35 * kume * np.clip(t / 0.25, 0, 1) * np.exp(-np.maximum(0, t - 0.6) / 1.8)
    hirilti = alcak(kahverengi(n), 220, 2) * (0.6 + 0.4 * np.sin(2 * np.pi * 27 * t)) * np.exp(-t / 1.5) * 0.6
    y += hirilti
    y = yansit(y, IR_UZAK, 0.35)
    y = yumusak_kirp(y / np.max(np.abs(y)) * 1.4, 1.4)
    return normalle_tepe(kenar_yumusat(y, 0.0005, 0.8), -1)


def dalga_temizlendi():
    tohum(10)
    sn = 3.2
    n = sure(sn)
    t = zaman(n)
    y = np.zeros(n)
    for f, a, gec in ((220.0, 1.0, 0.0), (329.6, 0.7, 0.12), (440.0, 0.35, 0.25)):
        tt = np.maximum(0, t - gec)
        ton = np.sin(2 * np.pi * f * tt) + 0.2 * np.sin(4 * np.pi * f * tt)
        y += a * ton * np.clip(tt / 0.35, 0, 1) * np.exp(-tt / 1.1) * (t >= gec)
    y = alcak(y, 2500, 2)
    y = yansit(y, IR_SOKAK, 0.35)
    return normalle_tepe(kenar_yumusat(y, 0.01, 0.5), -6)


def carpma(s, tur):
    tohum(s)
    if tur == 'metal':
        n = sure(2.6)
        modlar = [(rng.uniform(90, 125), 0.8, 0.7), (rng.uniform(225, 275), 0.65, 0.5), (rng.uniform(400, 470), 0.5, 0.42),
                  (rng.uniform(680, 770), 0.4, 0.3), (rng.uniform(1080, 1260), 0.3, 0.2), (rng.uniform(1750, 2150), 0.2, 0.12)]
        y = modal(n, modlar, 1.2, (500, 5000), 0.005)
        t = zaman(n)
        y *= 1 + 0.35 * np.sign(np.sin(2 * np.pi * rng.uniform(25, 40) * t)) * np.clip((t - 0.04) / 0.1, 0, 1) * np.exp(-t / 0.5)
        y = yansit(y, IR_SOKAK, 0.22)
    elif tur == 'plastik':
        n = sure(0.45)
        t = zaman(n)
        y = np.sin(2 * np.pi * rng.uniform(95, 130) * t) * np.exp(-t / 0.05)
        y += modal(n, [(rng.uniform(340, 420), 0.5, 0.06), (rng.uniform(580, 700), 0.35, 0.04), (1250, 0.15, 0.02)], 0.6, (800, 4000), 0.004)
        y = yansit(y, IR_KUCUK, 0.2)
    elif tur == 'ahsap':
        n = sure(0.55)
        t = zaman(n)
        y = modal(n, [(rng.uniform(180, 235), 1.0, 0.09), (rng.uniform(410, 490), 0.6, 0.06), (rng.uniform(740, 850), 0.4, 0.04), (1300, 0.2, 0.03)],
                  0.8, (1200, 5000), 0.005)
        y += bant(beyaz(n), 1500, 5000, 2) * np.exp(-t / 0.03) * (rng.random(n) < 0.25) * 0.4
        y = yansit(y, IR_KUCUK, 0.2)
    else:  # karton
        n = sure(0.4)
        t = zaman(n)
        y = bant(beyaz(n), 120, 900, 2) * np.exp(-t / 0.055) + 0.6 * np.sin(2 * np.pi * 80 * t) * np.exp(-t / 0.05)
        y += bant(beyaz(n), 1000, 3000, 2) * np.exp(-t / 0.02) * 0.2
    return normalle_tepe(kenar_yumusat(y, 0.0003, 0.08), -2)


def fener(s, perde):
    tohum(s)
    n = sure(0.09)
    y = np.zeros(n)
    for bas, g in ((0.0, 1.0), (0.011, 0.55)):
        k = sure(0.012)
        tk = zaman(k)
        tik = yuksek(beyaz(k), 2500) * np.exp(-tk / 0.0006) + 0.5 * np.sin(2 * np.pi * 3200 * perde * tk) * np.exp(-tk / 0.004)
        i = sure(bas)
        y[i:i + k] += g * tik
    return normalle_tepe(kenar_yumusat(y, 0.0001, 0.01), -6)


def silah_degistir(s):
    # Silah degistirme: kumas/kayis hisirtisi (silah indirilip kaldiriliyor) + metal govde "klak" + hafif emniyet tiki.
    tohum(s)
    n = sure(0.42)
    t = zaman(n)
    hisirti = bant(beyaz(n), 900, 4200, 2)
    zarf = np.exp(-((t - 0.05) / 0.035) ** 2) * 0.55 + np.exp(-((t - 0.13) / 0.03) ** 2) * 0.35
    y = 0.35 * hisirti * zarf
    for bas, g, perde, bozunma in ((0.155, 1.0, 1.0, 1.0), (0.27, 0.45, 1.35, 0.6)):
        k = sure(0.12)
        darbe = modal(k, [(1850 * perde, 1.0, 0.035 * bozunma), (2930 * perde, 0.7, 0.025 * bozunma),
                          (4720 * perde, 0.45, 0.018 * bozunma), (6150 * perde, 0.25, 0.012 * bozunma)],
                      vurus_gurultu=0.8, vurus_bant=(2500, 9000), vurus_sure=0.0015)
        tk = zaman(k)
        darbe += 0.6 * np.sin(2 * np.pi * 170 * tk) * np.exp(-tk / (0.03 * bozunma))   # elde tutulan govdenin tok sesi
        i = sure(bas)
        y[i:i + k] += g * darbe[:n - i]
    y = yansit(y, IR_KUCUK, islak=0.12)
    return normalle_tepe(kenar_yumusat(y, 0.002, 0.03), -8)


# ================================================================== URET
def main():
    # ortam yataklari
    yaz(SAHNE, 'ruzgar_gunduz', ruzgar(42, False, 101), 'Gunduz ruzgari (stereo dongu, esinti + yaprak hisirtisi)')
    yaz(SAHNE, 'ruzgar_gece', ruzgar(42, True, 102), 'Gece ruzgari (daha koyu, ugultulu, kablo isligi)')
    yaz(SAHNE, 'gece_bocekleri', gece_bocekleri(30, 103), 'Gece cirkir bocekleri (stereo dongu)')
    yaz(SAHNE, 'ates_citirti', ates_citirti(12, 104), 'Varil atesi citirtisi (3B dongu)')
    yaz(SAHNE, 'lamba_vizilti', elektrik_ugultu(105, 100.0, 0.4, 3.0), 'Sokak lambasi elektrik vizirtisi (3B dongu)')
    yaz(SAHNE, 'garaj_ortam', garaj_ortam(16, 106), 'Garaj ici damlama + beton yanki + oda ugultusu (3B dongu)')
    for i in range(2):
        yaz(SAHNE, f'lamba_cizirti_{i + 1}', lamba_cizirti(110 + i), 'Titrek lamba cizirtisi')
    for i in range(3):
        yaz(SAHNE, f'uzak_gok_gurultusu_{i + 1}', gok_gurultusu(120 + i, [9, 8, 10][i]), 'Uzak gok gurultusu')
    yaz(SAHNE, 'uzak_siren_1', uzak_siren(130, 'uzun'), 'Uzak ambulans/polis sireni (uzun)')
    yaz(SAHNE, 'uzak_siren_2', uzak_siren(131, 'kisa'), 'Uzak polis sireni (kisa yelp)')
    inlemeler = [(140, 120, 82, 2.4, O, U, 70), (141, 150, 95, 2.0, A, O, 90), (142, 100, 70, 2.8, U, O, 60), (143, 135, 120, 1.6, E, A, 110)]
    for i, (s, fb, fs, sn, ua, ub, m) in enumerate(inlemeler):
        yaz(SAHNE, f'uzak_inleme_{i + 1}', inleme(s, fb, fs, sn, ua, ub, m), 'Uzak zombi inlemesi (formant sentezi)')
    for i in range(2):
        yaz(SAHNE, f'metal_gicirti_{i + 1}', metal_gicirti(150 + i), 'Ruzgarda gicirdayan metal (tabela/kapi)')
    yaz(SAHNE, 'uzak_silah_1', uzak_silah(160, True), 'Uzak otomatik silah sesi')
    yaz(SAHNE, 'uzak_silah_2', uzak_silah(161, True), 'Uzak otomatik silah sesi')
    yaz(SAHNE, 'uzak_silah_3', uzak_silah(162, False), 'Uzak tek atislar')
    for i in range(4):
        yaz(SAHNE, f'telsiz_{i + 1}', telsiz(170 + i), 'Kontrol noktasi telsizi (anlasilmaz konusma + squelch)')
    yaz(SAHNE, 'uzak_helikopter', helikopter(180), 'Uzaktan gecen helikopter')

    # ortak oyun efektleri
    for i in range(2):
        yaz(ORTAK, f'bomba_patlama_{i + 1}', bomba(200 + i), 'El bombasi patlamasi')
    for i in range(4):
        yaz(ORTAK, f'isabet_beton_{i + 1}', isabet_beton(210 + i), 'Mermi beton/asfalt isabeti')
    for i in range(3):
        yaz(ORTAK, f'isabet_metal_{i + 1}', isabet_metal(220 + i), 'Mermi metal isabeti')
    for i in range(2):
        yaz(ORTAK, f'isabet_ahsap_{i + 1}', isabet_ahsap(230 + i), 'Mermi ahsap isabeti')
    for i in range(3):
        yaz(ORTAK, f'isabet_et_{i + 1}', isabet_et(240 + i), 'Mermi zombi isabeti')
    for i in range(3):
        yaz(ORTAK, f'sekme_{i + 1}', sekme(250 + i), 'Mermi sekmesi')
    for i in range(3):
        yaz(ORTAK, f'jenerator_vurus_{i + 1}', jenerator_vurus(260 + i), 'Zombi jeneratore vuruyor (metal govde)')
    for i in range(3):
        yaz(ORTAK, f'elektrik_carpma_{i + 1}', elektrik_carpma(270 + i), 'Elektrik ark/carpma')
    yaz(ORTAK, 'savunma_alarmi', savunma_alarmi(), 'Savunma kritik alarmi (1 sn dongu)')
    yaz(ORTAK, 'dalga_sireni', hava_sireni(), 'Dalga basi hava saldirisi sireni (uzak, iki siren)')
    yaz(ORTAK, 'boss_geliyor', boss_geliyor(), 'Boss giris vurgusu')
    yaz(ORTAK, 'dalga_temizlendi', dalga_temizlendi(), 'Dalga temizlendi (sakin ton)')
    for i in range(3):
        yaz(ORTAK, f'carpma_metal_{i + 1}', carpma(280 + i, 'metal'), 'Varil/cop kutusu carpmasi')
    for i in range(2):
        yaz(ORTAK, f'carpma_plastik_{i + 1}', carpma(290 + i, 'plastik'), 'Plastik kutu carpmasi')
    for i in range(2):
        yaz(ORTAK, f'carpma_ahsap_{i + 1}', carpma(295 + i, 'ahsap'), 'Ahsap sandik carpmasi')
    for i in range(2):
        yaz(ORTAK, f'carpma_karton_{i + 1}', carpma(298 + i, 'karton'), 'Karton kutu carpmasi')
    yaz(ORTAK, 'fener_ac', fener(300, 1.0), 'El feneri acma tiki')
    yaz(ORTAK, 'fener_kapa', fener(301, 0.8), 'El feneri kapama tiki')
    yaz(ORTAK, 'silah_degistir', silah_degistir(320), 'Silah degistirme (hisirti + metal klak), 29.10 aksam')
    yaz(ORTAK, 'jenerator_ugultu', jenerator_ugultu(310), 'Dizel jenerator rolanti (3B dongu, 4 sn)')
    yaz(ORTAK, 'elektrik_kutusu_ugultu', elektrik_ugultu(311, 100.0, 0.25, 3.0), 'Elektrik kutusu ugultusu (3B dongu)')

    with open(os.path.join(os.path.dirname(__file__), 'ses_rapor.json'), 'w', encoding='utf-8') as f:
        json.dump(RAPOR, f, ensure_ascii=False, indent=1)
    for ad, r in RAPOR.items():
        print(f"{ad:28s} {r['sure']:6.2f} sn  {r['kanal']}k  tepe {r['tepe_db']:6.1f} dB  rms {r['rms_db']:6.1f} dB")


if __name__ == '__main__':
    main()
