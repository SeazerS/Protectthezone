# kutu alma sesleri + jeneratör desteği (16.11): kutu_mermi_al (kapak + yükselen çın), kutu_kit_al (fermuar + iki nota),
# kutu_bomba_al (ağır kapak + pes çın), kutu_dolu (tok çift vuruş + inen ton), jenerator_destek (elektrik dolumu). numpy, scipy yok
import sys, os, math, wave
import numpy as np

SR = 44100
cikti = sys.argv[1]
os.makedirs(cikti, exist_ok=True)
rng = np.random.default_rng(16112026)

def yaz(ad, x, tepe=0.86):
    x = np.clip(x / (np.max(np.abs(x)) + 1e-9) * tepe, -1, 1)
    with wave.open(os.path.join(cikti, ad), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())

def t_of(sure): return np.arange(int(SR * sure)) / SR

def lowpass(x, kesim):
    a = math.exp(-2 * math.pi * kesim / SR)
    y = np.empty_like(x); z = 0.0
    for i in range(len(x)):
        z = a * z + (1 - a) * x[i]; y[i] = z
    return y

def highpass(x, kesim): return x - lowpass(x, kesim)
def bandpass(x, alt, ust): return lowpass(highpass(x, alt), ust)

def zarf(t, atak, cozulme):
    return np.minimum(t / max(atak, 1e-4), 1.0) * np.exp(-np.clip(t, 0, None) / cozulme)

def nota(t, f, bas, cozulme, harmonikler=((1, 1.0), (2, 0.35), (3, 0.12)), gecikme=0.0):
    tt = t - bas
    m = np.where(tt >= 0, 1.0, 0.0)
    tt = np.clip(tt, 0, None)
    s = np.zeros_like(t)
    for k, g in harmonikler:
        s += g * np.sin(2 * np.pi * f * k * tt + 0.3 * k)
    return s * zarf(tt, 0.004, cozulme) * m

def can(t, f, bas, cozulme=0.35):
    # çan: inharmonik üst tonlar
    tt = np.clip(t - bas, 0, None); m = np.where(t >= bas, 1.0, 0.0)
    s = (np.sin(2 * np.pi * f * tt) + 0.45 * np.sin(2 * np.pi * f * 2.76 * tt) * np.exp(-tt * 9)
         + 0.25 * np.sin(2 * np.pi * f * 5.4 * tt) * np.exp(-tt * 14))
    return s * zarf(tt, 0.003, cozulme) * m

def tik(t, bas, sure, alt, ust, guc=1.0):
    n = rng.standard_normal(len(t))
    tt = t - bas
    z = np.where(tt >= 0, np.exp(-np.clip(tt, 0, None) / sure), 0.0)
    return bandpass(n * z, alt, ust) * guc

def kisa_reverb(x, sure=0.35, kazanc=0.18):
    n = int(SR * sure)
    ir = rng.standard_normal(n) * np.exp(-np.arange(n) / (SR * sure / 4))
    ir /= math.sqrt(float(np.sum(ir * ir))) * 3.0
    y = np.convolve(x, ir)
    return np.pad(x, (0, n - 1)) * (1 - kazanc) + y * kazanc

# 1) MERMİ: metal kapak klik (2-5 kHz), pirinç kovan tınısı, yükselen iki nota E5 -> B5
t = t_of(0.6)
x = tik(t, 0.0, 0.012, 1800, 5200, 2.2) + tik(t, 0.03, 0.02, 900, 3000, 1.2)
x += can(t, 5200, 0.012, 0.09) * 0.25
x += nota(t, 659.25, 0.05, 0.16) * 0.55 + nota(t, 987.77, 0.13, 0.22) * 0.6
x += can(t, 1318.5, 0.13, 0.25) * 0.18
yaz("kutu_mermi_al.wav", kisa_reverb(x))

# 2) KİT: fermuar (40 Hz darbeli gürültü, 0.14 sn), yumuşak pop, sıcak iki nota C5 -> G5 (üçgen)
t = t_of(0.62)
darbe = (np.sin(2 * np.pi * 42 * t) > 0.2).astype(float)
fermuar = bandpass(rng.standard_normal(len(t)) * darbe * np.where(t < 0.14, 1.0, 0.0) * (0.4 + t / 0.14), 1500, 6000) * 1.4
pop = tik(t, 0.15, 0.01, 300, 1500, 1.5)
ucgen = lambda f, tt: (2 / np.pi) * np.arcsin(np.sin(2 * np.pi * f * tt))
def yumusak(f, bas, coz):
    tt = np.clip(t - bas, 0, None); m = np.where(t >= bas, 1.0, 0.0)
    return lowpass(ucgen(f, tt), 2200) * zarf(tt, 0.012, coz) * m
x = fermuar + pop + yumusak(523.25, 0.17, 0.2) * 0.7 + yumusak(783.99, 0.27, 0.28) * 0.75
yaz("kutu_kit_al.wav", kisa_reverb(x))

# 3) BOMBA: ağır tahta kapak (110 Hz + gürültü), metal şıkırtı (iki klik), pes çın A4 -> E5
t = t_of(0.66)
tok = np.sin(2 * np.pi * (110 * np.exp(-t * 6) + 70) * t) * zarf(t, 0.003, 0.08) * 1.3
x = tok + tik(t, 0.0, 0.025, 200, 1400, 1.6) + tik(t, 0.09, 0.008, 2500, 7000, 0.7) + tik(t, 0.13, 0.008, 2500, 7000, 0.55)
x += nota(t, 440.0, 0.16, 0.2, ((1, 1.0), (2, 0.4), (3, 0.15), (4, 0.06))) * 0.55 + nota(t, 659.25, 0.26, 0.3) * 0.5
yaz("kutu_bomba_al.wav", kisa_reverb(x))

# 4) DOLU: tok çift vuruş (90 Hz, 70 ms ara) + inen ton 420 -> 290 Hz (yumuşak kare)
t = t_of(0.5)
def vurus(bas):
    tt = np.clip(t - bas, 0, None); m = np.where(t >= bas, 1.0, 0.0)
    return (np.sin(2 * np.pi * 90 * tt) * zarf(tt, 0.002, 0.045) + tik(t, bas, 0.012, 150, 900, 0.8)) * m
f = 420 * np.exp(-np.clip(t - 0.1, 0, None) * 1.6) + 0
f = np.where(t >= 0.1, 290 + (420 - 290) * np.exp(-(t - 0.1) * 7), 420)
faz = np.cumsum(f) / SR
kare = np.tanh(3 * np.sin(2 * np.pi * faz)) * np.where(t >= 0.1, 1.0, 0.0) * zarf(np.clip(t - 0.1, 0, None), 0.01, 0.16)
x = vurus(0.0) * 1.2 + vurus(0.07) * 1.0 + lowpass(kare, 1600) * 0.45
yaz("kutu_dolu.wav", x, 0.8)

# 5) JENERATÖR DESTEĞİ: elektrik dolumu, 180 -> 640 Hz yükselen testere (0.45 sn) + cızırtı, sonda yumuşak "ting"
t = t_of(0.85)
f = 180 + (640 - 180) * np.clip(t / 0.45, 0, 1) ** 1.4
faz = np.cumsum(f) / SR
testere = (2 * (faz % 1.0) - 1) * zarf(t, 0.03, 0.5) * np.where(t < 0.5, 1.0, np.exp(-(t - 0.5) * 9))
testere = lowpass(testere, 1800)
cizirti = bandpass(rng.standard_normal(len(t)) * (rng.random(len(t)) < 0.08), 2000, 7000) * zarf(t, 0.02, 0.4) * 0.5
x = testere * 0.7 + cizirti + can(t, 1760, 0.46, 0.3) * 0.35 + nota(t, 880, 0.46, 0.3) * 0.25
yaz("jenerator_destek.wav", kisa_reverb(x, 0.4, 0.22), 0.8)

print("yazildi:", sorted(os.listdir(cikti)))
