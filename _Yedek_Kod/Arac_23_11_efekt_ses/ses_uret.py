# 23.11 (kullanici: "yerden alinan seylerde cikan sesler bu oyuna hic uygun degil"): kutu alma sesleri + jenerator destegi sesi yeniden.
# Eskileri (16.11 kutu_ses.py) iki notali "cin" melodileriydi (olcum: en guclu tepe E5 / G5 / B5, enerji payi 0.22-0.38 = atari sesi).
# Yenileri melodisiz, elle tutulur: oyundaki GERCEK kayitlardan (sarjor / surgu / kovan) dilimler + govde tinisi (modal) + kumas hisirtisi.
#   kutu_mermi_al   : sarjor klanki + kovan sikirtisi + ikinci klank
#   kutu_kit_al     : canta hisirtisi + alet takirtisi (anahtar) + toka
#   kutu_bomba_al   : agir metal govde + surgu klanki + pim halkasi cingirtisi
#   kutu_dolu       : tok cift vurus (melodisiz)
#   jenerator_destek: kontaktor klanki + 50 Hz trafo ugultusu kabarir + cizirti
#   destek_akim     : 2 sn kusursuz dongu, silah sarjliyken kisik trafo ugultusu
# python ses_uret.py <kaynak wav klasoru (44.1k mono)> <cikti klasoru>     (numpy; scipy yok)
import sys, os, wave, math
import numpy as np

SR = 44100
K, C = sys.argv[1], sys.argv[2]
os.makedirs(C, exist_ok=True)
rng = np.random.default_rng(23112026)

def oku(ad):
    with wave.open(os.path.join(K, ad + ".wav"), "rb") as w:
        x = np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(np.float64) / 32768
    return x

def yaz(ad, x, tepe=0.85, sikistir=1.6):
    x = x / (np.max(np.abs(x)) + 1e-9)
    # hafif doyum: gecici seslerin ortalama gucu dusuk kalir, biraz dolgunlastir
    if sikistir > 0: x = np.tanh(sikistir * x) / math.tanh(sikistir)
    x = np.clip(x * tepe, -1, 1)
    with wave.open(os.path.join(C, ad + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())
    return x

def suz(x, alt=None, ust=None):
    # FFT'de yumusak kenarli bant suzgeci
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    g = np.ones_like(f)
    if alt: g *= 1 / (1 + (alt / np.maximum(f, 1e-3)) ** 4)
    if ust: g *= 1 / (1 + (f / ust) ** 4)
    return np.fft.irfft(X * g, n)

def dilim(x, bas, sure, atak=0.002, sonum=0.02, norm=True):
    a, b = int(bas * SR), int((bas + sure) * SR)
    y = x[a:b].copy()
    na, ns = max(1, int(atak * SR)), max(1, int(sonum * SR))
    y[:na] *= np.linspace(0, 1, na)
    y[-ns:] *= np.linspace(1, 0, ns)
    if norm: y /= np.max(np.abs(y)) + 1e-9
    return y

def perde(x, oran):
    # oran > 1 = tiz ve kisa
    n = int(len(x) / oran)
    return np.interp(np.arange(n) * oran, np.arange(len(x)), x)

def koy(tampon, x, bas, kazanc=1.0):
    a = int(bas * SR)
    b = min(len(tampon), a + len(x))
    if b > a: tampon[a:b] += x[:b - a] * kazanc

def modal(temel, oranlar, sonumler, kazanclar, sure=0.35):
    t = np.arange(int(SR * sure)) / SR
    y = np.zeros_like(t)
    for o, s, g in zip(oranlar, sonumler, kazanclar):
        y += g * np.sin(2 * np.pi * temel * o * t + rng.uniform(0, 6.28)) * np.exp(-t / s)
    y *= np.minimum(t / 0.0006, 1.0)
    # vurus ani: 2 ms genis bant tik
    tik = rng.standard_normal(len(t)) * np.exp(-t / 0.0018)
    return y + suz(tik, 800, 9000) * 0.5

def hisirti(sure, alt, ust, tepeler):
    # kumas / canta: bantli gurultu, duzensiz kabarmalar (tepeler: (zaman, genislik, guc))
    t = np.arange(int(SR * sure)) / SR
    z = np.zeros_like(t)
    for (m, w, g) in tepeler: z += g * np.exp(-((t - m) / w) ** 2)
    # ince duzensizlik
    z *= 0.6 + 0.4 * np.abs(suz(rng.standard_normal(len(t)), None, 60)) / 0.05
    return suz(rng.standard_normal(len(t)), alt, ust) * np.clip(z, 0, 3)

def tok(sure, f0, f1, sonum):
    t = np.arange(int(SR * sure)) / SR
    f = f1 + (f0 - f1) * np.exp(-t / 0.02)
    return np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / sonum) * np.minimum(t / 0.001, 1.0)

def oda(x, sure=0.2, kazanc=0.09):
    n = int(SR * sure)
    ir = suz(rng.standard_normal(n), 300, 6000) * np.exp(-np.arange(n) / (SR * sure / 4.5))
    ir /= math.sqrt(float(np.sum(ir * ir)))
    y = np.convolve(x, ir)
    return np.pad(x, (0, n - 1)) + y * kazanc

reload1, reload2, reload3 = oku("reload1"), oku("reload2"), oku("reload3")
kovan9, surgu, sarjor, cizirti = oku("kovan9"), oku("surgu"), oku("sarjor"), oku("cizirti1")

# ---------------------------------------------------------------- 1) MERMI
x = np.zeros(int(SR * 0.62))
koy(x, perde(dilim(reload2, 0.285, 0.11), 1.06), 0.0, 0.85)
koy(x, hisirti(0.26, 400, 2500, [(0.06, 0.05, 1.0), (0.17, 0.04, 0.6)]), 0.01, 0.10)
koy(x, suz(dilim(kovan9, 0.05, 0.45, 0.002, 0.08), 1200, None), 0.06, 0.55)
koy(x, perde(suz(dilim(kovan9, 0.19, 0.21, 0.002, 0.05), 900, None), 0.84), 0.21, 0.28)
koy(x, perde(dilim(reload1, 0.885, 0.09), 0.92), 0.33, 0.6)
yaz("kutu_mermi_al", oda(x))

# ---------------------------------------------------------------- 2) ONARIM KITI
x = np.zeros(int(SR * 0.66))
koy(x, hisirti(0.34, 300, 3500, [(0.05, 0.04, 1.0), (0.16, 0.05, 0.8), (0.27, 0.03, 0.5)]), 0.0, 0.30)
anahtar = ([1, 2.31, 3.62, 5.08, 6.9], [0.032, 0.026, 0.02, 0.014, 0.009], [0.7, 0.6, 0.5, 0.35, 0.25])
koy(x, modal(1240, *anahtar), 0.07, 0.40)
koy(x, modal(1630, *anahtar), 0.15, 0.34)
koy(x, modal(990, *anahtar), 0.19, 0.28)
koy(x, modal(1410, *anahtar), 0.26, 0.16)
koy(x, perde(dilim(reload3, 0.61, 0.09), 0.8), 0.34, 0.75)
yaz("kutu_kit_al", oda(x))

# ---------------------------------------------------------------- 3) BOMBA
x = np.zeros(int(SR * 0.68))
koy(x, modal(165, [1, 2.25, 4.17, 6.85], [0.04, 0.034, 0.026, 0.016], [0.8, 0.7, 0.5, 0.3], 0.4), 0.0, 0.55)
koy(x, suz(rng.standard_normal(int(SR * 0.05)) * np.exp(-np.arange(int(SR * 0.05)) / (SR * 0.012)), None, 900), 0.0, 1.6)
koy(x, perde(dilim(surgu, 0.40, 0.10), 0.72), 0.015, 0.55)
koy(x, hisirti(0.22, 350, 2800, [(0.07, 0.05, 1.0), (0.16, 0.03, 0.5)]), 0.04, 0.12)
halka = ([1, 1.52, 2.41], [0.035, 0.025, 0.015], [1, 0.7, 0.5])
koy(x, modal(3900, *halka, sure=0.2), 0.17, 0.22)
koy(x, modal(4350, *halka, sure=0.2), 0.215, 0.16)
koy(x, modal(3650, *halka, sure=0.2), 0.27, 0.10)
yaz("kutu_bomba_al", oda(x))

# ---------------------------------------------------------------- 4) DOLU (alinamadi)
x = np.zeros(int(SR * 0.36))
def vurus(guc):
    y = modal(118, [1, 2.0, 3.47], [0.05, 0.035, 0.02], [1, 0.6, 0.3], 0.25) * 0.9
    g = suz(rng.standard_normal(int(SR * 0.04)) * np.exp(-np.arange(int(SR * 0.04)) / (SR * 0.009)), None, 700)
    y[:len(g)] += g * 1.4
    return suz(y, None, 1800) * guc
koy(x, vurus(1.0), 0.0)
koy(x, vurus(0.8), 0.085)
koy(x, perde(dilim(sarjor, 0.04, 0.08), 0.6), 0.09, 0.22)
yaz("kutu_dolu", oda(x, 0.14, 0.06), 0.8)

# ---------------------------------------------------------------- 5) JENERATOR DESTEGI (kontaktor + trafo ugultusu + cizirti)
def ugultu(t, titreme):
    kazanc = [1.0, 0.8, 0.5, 0.3, 0.35, 0.2, 0.22, 0.1, 0.12]
    y = np.zeros_like(t)
    for k, g in enumerate(kazanc, 1):
        y += g * np.sin(2 * np.pi * 50 * k * t + 0.7 * k)
    return np.tanh(2.2 * y / 2.0) * titreme

x = np.zeros(int(SR * 1.15))
t = np.arange(len(x)) / SR
koy(x, perde(dilim(reload2, 0.285, 0.115), 0.55), 0.0, 0.9)
koy(x, tok(0.25, 95, 62, 0.09), 0.0, 0.9)
kabarma = np.where(t < 0.22, 0.5 - 0.5 * np.cos(np.pi * np.clip(t / 0.22, 0, 1)), 1.0) * np.where(t < 0.5, 1.0, np.exp(-(t - 0.5) / 0.22))
x += ugultu(t, 1 + 0.1 * np.sin(2 * np.pi * 7 * t)) * kabarma * 0.5
zamanlar = np.sort(rng.uniform(0.05, 0.6, 9))
for i, z in enumerate(zamanlar):
    bas = rng.uniform(0.02, 0.2)
    koy(x, suz(dilim(cizirti, bas, rng.uniform(0.03, 0.06), 0.001, 0.01), 1500, None), z, rng.uniform(0.25, 0.5) * (1 - 0.06 * i))
yaz("jenerator_destek", oda(x, 0.3, 0.1), 0.8, 1.2)

# ---------------------------------------------------------------- 6) DESTEK AKIMI (2 sn dongu: butun bilesenler 2 sn'de tam periyot)
n = SR * 2
t = np.arange(n) / SR
y = ugultu(t, 1 + 0.12 * np.sin(2 * np.pi * 0.5 * t) + 0.05 * np.sin(2 * np.pi * 3 * t))
# periyodik cizirti: rastgele fazli bant spektrumu (ters FFT kendiliginden donguludur), 100 Hz genlik kipi
S = np.zeros(n // 2 + 1, dtype=complex)
f = np.fft.rfftfreq(n, 1 / SR)
bant = (f > 1500) & (f < 6000)
S[bant] = np.exp(1j * rng.uniform(0, 2 * np.pi, int(bant.sum())))
g = np.fft.irfft(S, n)
g = g / (np.max(np.abs(g)) + 1e-9) * (0.6 + 0.4 * np.sin(2 * np.pi * 100 * t))
yaz("destek_akim", y + g * 0.16, 0.5, 0)
print("yazildi:", sorted(os.listdir(C)))
