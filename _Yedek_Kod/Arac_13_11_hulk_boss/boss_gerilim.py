import sys, wave
import numpy as np

# boss gerilim donguksu: 19.2 sn (12 kalp atisi x 1.6 sn), her bilesen donguye tam oturur (frekanslar k/L)
CIKTI = sys.argv[1]
SR = 44100
L = 19.2
N = int(L * SR)
t = np.arange(N) / SR
rng = np.random.default_rng(66)

def kf(f):
    return round(f * L) / L

def sinus(f, faz=0.0):
    return np.sin(2 * np.pi * kf(f) * t + faz)

def bant(alt, ust, egim=0.0):
    # periyodik bant gurultusu: spektrumda rastgele faz
    fr = np.fft.rfftfreq(N, 1 / SR)
    A = np.zeros(len(fr), complex)
    m = (fr >= alt) & (fr <= ust)
    A[m] = np.exp(1j * rng.uniform(0, 2 * np.pi, m.sum())) * (fr[m] / alt) ** (-egim)
    # kenarlar yumusak
    A *= np.exp(-((np.maximum(0, alt - fr)) / (alt * 0.3 + 1)) ** 2)
    g = np.fft.irfft(A, N)
    return g / np.sqrt(np.mean(g ** 2))

def zarf(periyot_bolen, derin, faz=0.0):
    return 1 + derin * np.sin(2 * np.pi * periyot_bolen / L * t + faz)

y = np.zeros(N)
# alcak drone + harmonikler, iki kopya yavas carpar
f0 = 36.7
for h, a in [(1, 1.0), (2, 0.7), (3, 0.42), (4, 0.25), (5, 0.12)]:
    y += a * sinus(f0 * h, rng.random() * 6.28) * 0.5
    y += a * sinus(f0 * h + 2 / L * h, rng.random() * 6.28) * 0.35
y *= zarf(2, 0.25)
y *= 0.22
# yer altindan gelen guruldu
y += 0.10 * bant(35, 170, 1.2) * zarf(3, 0.4, 1.0)
# kucuk ikili: rahatsiz eden yuksek tel
cl = 0.6 * sinus(233.1) + 0.5 * sinus(246.9) + 0.25 * sinus(466.2)
y += 0.022 * cl * np.clip(zarf(4, 0.9, 2.0) - 0.3, 0, None)
# soguk ruzgar ugultusu
y += 0.012 * bant(1700, 3200, 0.5) * zarf(1, 0.8, 4.0)

# kalp atisi: lub (0) dub (0.3 sn)
def vurus(t0, guc):
    n = int(0.45 * SR)
    tt = np.arange(n) / SR
    fs = 48 + 30 * np.exp(-tt / 0.03)
    faz = 2 * np.pi * np.cumsum(fs) / SR
    s = np.sin(faz) * np.exp(-tt / 0.1) * (1 - np.exp(-tt / 0.004))
    s += 0.25 * rng.normal(0, 1, n) * np.exp(-tt / 0.006)
    i = (int(t0 * SR) + np.arange(n)) % N
    y[i] += s * guc

for k in range(12):
    vurus(k * 1.6, 0.33)
    vurus(k * 1.6 + 0.3, 0.23)

y *= 0.9 / np.max(np.abs(y))
w = wave.open(CIKTI, "wb")
w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
w.writeframes((np.clip(y, -1, 1) * 32767).astype(np.int16).tobytes())
w.close()
rms = 20 * np.log10(np.sqrt(np.mean(y ** 2)))
sicrama = abs(y[-1] - y[0]), abs(y[-2] - y[-1]), abs(y[1] - y[0])
spek = np.abs(np.fft.rfft(y)) ** 2
fr = np.fft.rfftfreq(N, 1 / SR)
def oran(a, b):
    return 10 * np.log10(spek[(fr >= a) & (fr < b)].sum() / spek.sum())
print(f"{CIKTI} {N/SR:.2f} sn rms {rms:.1f} dB, dongu sicrama {sicrama[0]:.4f} (komsu ornek farki {sicrama[1]:.4f}/{sicrama[2]:.4f})")
print("bant dB: <60 %.1f, 60-150 %.1f, 150-500 %.1f, 500-2k %.1f, >2k %.1f" % (oran(0, 60), oran(60, 150), oran(150, 500), oran(500, 2000), oran(2000, 22050)))
