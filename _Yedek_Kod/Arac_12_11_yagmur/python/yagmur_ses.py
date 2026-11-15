# yagmur dongusu + yakin gok gurultusu (sentez, sadece numpy; ses calinmaz)
import sys, os, wave
import numpy as np

SR = 44100
rng = np.random.default_rng(12112026)
OUT = sys.argv[1]
os.makedirs(OUT, exist_ok=True)


def yaz(ad, x):
    x = np.clip(x, -1, 1)
    if x.ndim == 1:
        x = x[:, None]
    v = (x * 32767).astype(np.int16)
    with wave.open(os.path.join(OUT, ad), "wb") as w:
        w.setnchannels(v.shape[1]); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes(v.tobytes())


def bant(x, lo, hi, egim=0.0):
    """fft ile yumusak bant gecirgen (egim: dB/oktav, 1 kHz referans)"""
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    g = np.ones_like(f)
    if lo > 0:
        g *= 1 / np.sqrt(1 + (lo / np.maximum(f, 1e-3)) ** 4)
    if hi > 0:
        g *= 1 / np.sqrt(1 + (f / hi) ** 4)
    if egim:
        g *= (np.maximum(f, 20) / 1000.0) ** (egim / 6.02)
    return np.fft.irfft(X * g, n)


def rms(x):
    return np.sqrt(np.mean(x ** 2) + 1e-12)


# ---------------------------------------------------------------- yagmur
def yagmur(sure=26.0, xf=2.0):
    n = int((sure + xf) * SR)
    kanal = []
    for k in range(2):
        hisirti = bant(rng.standard_normal(n), 700, 9000, egim=-1.5)
        govde = bant(rng.standard_normal(n), 90, 500, egim=-3)
        x = hisirti * 0.5 + govde * 0.35
        # ince damlalar: kisa sonumlu tikirtilar
        tik = np.zeros(n)
        adet = int(n / SR * 900)
        yer = rng.integers(0, n - 400, adet)
        for p in yer:
            L = rng.integers(40, 220)
            fr = rng.uniform(1800, 7000)
            t = np.arange(L) / SR
            tik[p:p + L] += np.sin(2 * np.pi * fr * t) * np.exp(-t * rng.uniform(900, 2600)) * rng.lognormal(-1.2, 0.6)
        # iri damla / oluk: perdesi dusen tok "plop"
        adet2 = int(n / SR * 7)
        for p in rng.integers(0, n - 4000, adet2):
            L = 3500
            t = np.arange(L) / SR
            f0 = rng.uniform(380, 900)
            faz = 2 * np.pi * np.cumsum(f0 * np.exp(-t * 18)) / SR
            tik[p:p + L] += np.sin(faz) * np.exp(-t * 60) * rng.uniform(0.15, 0.4)
        tik = bant(tik, 250, 11000)
        x = x / rms(x) * 0.08 + tik / rms(tik) * 0.035
        kanal.append(x)
    x = np.stack(kanal, 1)
    # ruzgar dalgasi: yavas ses kabarmasi
    t = np.arange(n) / SR
    zarf = 1 + 0.13 * np.sin(2 * np.pi * 0.07 * t + 1.3) + 0.07 * np.sin(2 * np.pi * 0.19 * t)
    x *= zarf[:, None]
    # dongu: son xf saniye basa esit gucle karisir
    m = int(xf * SR)
    a = np.linspace(0, np.pi / 2, m)
    bas = x[:m] * np.sin(a)[:, None] + x[-m:] * np.cos(a)[:, None]
    y = np.concatenate([bas, x[m:-m]], 0)
    y = y / rms(y) * 10 ** (-20 / 20)
    return y


# ---------------------------------------------------------------- gok gurultusu (yakin)
def gurultu(tohum, sure=8.5, catirti=1.0):
    r = np.random.default_rng(tohum)
    n = int(sure * SR)
    t = np.arange(n) / SR
    kanal = []
    tepeler = [(r.uniform(0.25, 0.6), r.uniform(0.35, 0.7), 1.0)]
    for _ in range(r.integers(3, 6)):
        tepeler.append((r.uniform(0.6, sure * 0.6), r.uniform(0.4, 1.4), r.uniform(0.3, 0.8)))
    for k in range(2):
        kahve = np.cumsum(r.standard_normal(n))
        kahve -= np.convolve(kahve, np.ones(4410) / 4410, mode="same")
        alcak = bant(kahve, 25, 180)
        orta = bant(r.standard_normal(n), 120, 900, egim=-4)
        zarf = np.zeros(n)
        for (m, s, a) in tepeler:
            zarf += a * np.exp(-0.5 * ((t - m) / s) ** 2) * (1 + 0.25 * np.sin(2 * np.pi * r.uniform(3, 7) * t))
        zarf += 0.35 * np.exp(-t / 2.2)
        x = alcak / rms(alcak) * 0.6 * zarf + orta / rms(orta) * 0.22 * zarf * np.exp(-t / 1.6)
        # catirti: sert, genis bantli patlama + kirik yansimalar
        c = r.standard_normal(n) * np.exp(-t / 0.05) * (t > 0.0)
        for _ in range(6):
            g = r.uniform(0.03, 0.35)
            c += r.standard_normal(n) * np.exp(-np.maximum(t - g, 0) / 0.03) * (t > g) * r.uniform(0.2, 0.6)
        c = bant(c, 300, 9000, egim=-2)
        x += c / rms(c[: int(0.4 * SR)]) * 0.35 * catirti
        x *= np.minimum(1, t / 0.004)
        x *= np.minimum(1, (sure - t) / 1.5)
        kanal.append(x)
    y = np.stack(kanal, 1)
    y = y / np.max(np.abs(y)) * 10 ** (-1 / 20)
    return y


y = yagmur()
yaz("yagmur_dongu.wav", y)
print("yagmur", y.shape[0] / SR, "sn rms dB", 20 * np.log10(rms(y)))
for i, (toh, cat) in enumerate([(31, 1.0), (47, 0.75), (83, 0.5)], 1):
    g = gurultu(toh, sure=8.5 - i * 0.5, catirti=cat)
    yaz(f"gok_gurultusu_yakin_{i}.wav", g)
    print("gurultu", i, g.shape[0] / SR, "sn tepe", np.max(np.abs(g)))
