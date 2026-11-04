import sys, os, wave
import numpy as np

# patlayan varil sesleri: alev alma (fuu) + basinc tislamasi
cikti = sys.argv[1]
os.makedirs(cikti, exist_ok=True)
SR = 44100
rng = np.random.default_rng(7)


def bant(x, f0, f1):
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    maske = np.clip((f - f0) / (0.15 * f0 + 1), 0, 1) * np.clip((f1 - f) / (0.15 * f1 + 1), 0, 1)
    return np.fft.irfft(X * maske, len(x))


def yaz(ad, x):
    x = x / (np.max(np.abs(x)) + 1e-9) * 0.5
    with wave.open(os.path.join(cikti, ad), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype(np.int16).tobytes())


# alev alma: kısa, alçak frekanslı hava emişi + çıtırtı
n = int(0.75 * SR)
t = np.arange(n) / SR
gov = bant(rng.standard_normal(n), 60, 900)
gov *= np.minimum(t / 0.04, 1) * np.exp(-t * 4.5)
ust = bant(rng.standard_normal(n), 1500, 6000) * np.minimum(t / 0.02, 1) * np.exp(-t * 7) * 0.35
cit = np.zeros(n)
for _ in range(14):
    i = rng.integers(int(0.03 * SR), int(0.6 * SR))
    L = rng.integers(60, 260)
    cit[i:i + L] += rng.standard_normal(min(L, n - i)) * np.exp(-np.arange(min(L, n - i)) / 40) * rng.uniform(0.2, 0.6)
yaz("varil_alev_alma.wav", gov + ust + bant(cit, 800, 9000) * 0.5)

# tıslama: basınçlı gaz, titreşimli; sona doğru yükselir
n = int(2.8 * SR)
t = np.arange(n) / SR
his = bant(rng.standard_normal(n), 2500, 11000)
gurul = bant(rng.standard_normal(n), 150, 1200) * 0.25
titre = 1 + 0.25 * np.sin(2 * np.pi * (18 + 10 * t) * t + rng.uniform(0, 6)) + 0.1 * bant(rng.standard_normal(n), 5, 40) * 8
zarf = np.minimum(t / 0.06, 1) * (0.55 + 0.45 * (t / t[-1]) ** 1.5) * np.minimum((t[-1] - t) / 0.15, 1)
yaz("varil_tislama.wav", (his + gurul) * titre * zarf)
print("tamam")
