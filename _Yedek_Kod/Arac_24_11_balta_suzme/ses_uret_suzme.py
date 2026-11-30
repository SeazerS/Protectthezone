# 24.11 aksam 2: balta incelemesinde iki parmak agzin kenarindayken baltanin parmaklarin uzerinden cekilmesi: ince celik suzulmesi.
# Sentez nota / cin YOK (kullanici istemiyor): oyundaki gercek kayitlardan dilimler:
#   balta_cek.wav      (balta cekilirken celik surtunmesi, 5.5 kHz merkez)  -> yavaslatilip uzatilir, 2-9 kHz, govde
#   metal_gicirti_1    (metal gicirtisi, 2.6 kHz)                           -> 0.5 sn dilim, cok kisik, celigin "sesi"
#   lamba_cizirti_1    (cizirti)                                            -> parmak derisinin keskin kenarda surtunme tanecikleri
# Zarf: 0.08 sn giris, hareket boyunca (0.6 sn) hafif dalgali, 0.12 sn cikis; sonda cok kisik "ucundan kalkma" tiki (balta_cek'in basi).
# python ses_uret_suzme.py <proje kok>   -> Assets\Audio\Uretilen\balta_suzme.wav (+ .meta)
import sys, os, wave, math
import numpy as np

SR = 44100
PROJE = sys.argv[1]
rng = np.random.default_rng(24112026)


def oku(yol):
    with wave.open(os.path.join(PROJE, yol), "rb") as w:
        n, sw, ch, sr = w.getnframes(), w.getsampwidth(), w.getnchannels(), w.getframerate()
        d = w.readframes(n)
    x = np.frombuffer(d, "<i2").astype(np.float64) / 32768 if sw == 2 else np.frombuffer(d, "<i4").astype(np.float64) / 2147483648
    if ch > 1: x = x.reshape(-1, ch).mean(axis=1)
    if sr != SR: x = np.interp(np.arange(int(len(x) * SR / sr)) * sr / SR, np.arange(len(x)), x)
    return x


def suz(x, alt=None, ust=None):
    n = len(x)
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(n, 1 / SR)
    g = np.ones_like(f)
    if alt: g *= 1 / (1 + (alt / np.maximum(f, 1e-3)) ** 4)
    if ust: g *= 1 / (1 + (f / ust) ** 4)
    return np.fft.irfft(X * g, n)


def dilim(x, bas, sure, atak=0.005, sonum=0.03):
    a, b = int(bas * SR), int((bas + sure) * SR)
    y = x[a:b].copy()
    na, ns = max(1, int(atak * SR)), max(1, int(sonum * SR))
    y[:na] *= np.linspace(0, 1, na)
    y[-ns:] *= np.linspace(1, 0, ns)
    return y / (np.max(np.abs(y)) + 1e-9)


def perde(x, oran):
    n = int(len(x) / oran)
    return np.interp(np.arange(n) * oran, np.arange(len(x)), x)


def koy(tampon, x, bas, kazanc=1.0):
    a = int(bas * SR); b = min(len(tampon), a + len(x))
    if b > a: tampon[a:b] += x[:b - a] * kazanc


cek = oku(r"Assets\Audio\Uretilen\balta_cek.wav")
gicirti = oku(r"Assets\Audio\Karantina\metal_gicirti_1.wav")
cizirti = oku(r"Assets\Audio\Karantina\lamba_cizirti_1.wav")

SURE = 0.78
N = int(SR * SURE)
t = np.arange(N) / SR
# hareket zarfi: 0.08 giris, 0.6 suzulme (hafif dalgali: parmak derisi kenar boyunca takilir), 0.12 cikis
zarf = np.minimum(t / 0.08, 1.0) * np.minimum(np.maximum((SURE - t) / 0.12, 0.0), 1.0)
zarf *= 0.85 + 0.15 * np.sin(2 * np.pi * 9.0 * t + 0.6) * np.sin(2 * np.pi * 2.3 * t)
y = np.zeros(N)
# govde: balta_cek'in surtunme bolumu (0.05-0.40) yavaslatilip uzatilir (oran 0.55 -> ~0.64 sn), 2-9 kHz
govde = perde(dilim(cek, 0.05, 0.35, 0.01, 0.03), 0.55)
govde = suz(govde, 2000, 9000)
koy(y, govde / (np.max(np.abs(govde)) + 1e-9), 0.03, 0.65)
# celigin ince sesi: gicirtinin 1.0-1.6 sn dilimi, 1.8-6 kHz, cok kisik, tizlestirilmis (oran 1.6)
# (ilk denemede 0.16 kazancla 2.1 kHz'de keskin tepe cikti -> tepe/medyan 4601; 0.05'e indi, govde 0.65)
celik = suz(perde(dilim(gicirti, 1.0, 0.6, 0.02, 0.06), 1.6), 1800, 6000)
koy(y, celik / (np.max(np.abs(celik)) + 1e-9), 0.05, 0.05)
# deri tanecikleri: cizirti kirpintilari rastgele (6-9 kez), 3-10 kHz
for k in range(8):
    bas = 0.08 + 0.55 * k / 8 + rng.uniform(-0.02, 0.02)
    par = suz(dilim(cizirti, rng.uniform(0.0, 0.2), 0.06, 0.003, 0.02), 3000, 10000)
    koy(y, par, bas, rng.uniform(0.08, 0.16))
y *= zarf
# ucundan kalkma: balta_cek'in ilk 40 ms'i (tik), kisik
koy(y, dilim(cek, 0.0, 0.04, 0.001, 0.015), SURE - 0.09, 0.22)
# yumusak sikistirma, tepe
y = y / (np.max(np.abs(y)) + 1e-9)
y = np.tanh(1.4 * y) / math.tanh(1.4)
y = np.clip(y * 0.7, -1, 1)

cikti = os.path.join(PROJE, r"Assets\Audio\Uretilen")
with wave.open(os.path.join(cikti, "balta_suzme.wav"), "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((y * 32767).astype("<i2").tobytes())
# meta: balta_cek'inkinden, yeni guid
meta_yol = os.path.join(cikti, "balta_suzme.wav.meta")
if not os.path.exists(meta_yol):
    m = open(os.path.join(cikti, "balta_cek.wav.meta"), encoding="utf-8").read()
    m = m.replace("guid: 3140f382e586cec4f88b319bd3485e7d", "guid: 7b2e9c41a5d34f6e8b1c0d2e3f4a5b61")
    open(meta_yol, "w", encoding="utf-8", newline="\n").write(m)
# olcu
seg = int(SR * 0.05)
env = [float(np.sqrt(np.mean(y[i:i + seg] ** 2))) for i in range(0, N, seg)]
X = np.abs(np.fft.rfft(y * np.hanning(N))); f = np.fft.rfftfreq(N, 1 / SR)
print(f"balta_suzme.wav {SURE:.2f} s, spektral merkez {float(np.sum(f * X) / np.sum(X)):.0f} Hz, 50 ms rms:", " ".join(f"{e:.2f}" for e in env))
# yatay cizgi (nota) olcusu: spektrumun en keskin tepesi / medyan
P = X ** 2
print(f"tepe / medyan {float(np.max(P) / np.median(P)):.0f} (nota varsa binlerce; gurultu govdesi yuzler)")
