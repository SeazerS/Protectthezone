import sys, os, wave
import numpy as np

# sniper dolum sesi 2: kelesin sarjor sesi YOK. surgu = kar98 kaydi, mermiler = tarakla basilan bes mermi (sentez metal tik + surtunme)
# animasyonun gercek zamani (durum hizi 1.35): surgu acilir 0.37, tufek yatar 0.5-0.8, mermi basilir 1.6-2.5, surgu kapanir 2.74-2.96
SES, CIKTI = sys.argv[1], sys.argv[2]
SR = 44100
rng = np.random.default_rng(1913)

def oku(ad):
    w = wave.open(os.path.join(SES, ad + ".wav"))
    return np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float64) / 32768

def kes(x, bas, son, giris=0.008, cikis=0.03):
    s = x[int(bas * SR):int(son * SR)].copy()
    a, b = int(giris * SR), int(cikis * SR)
    s[:a] *= np.linspace(0, 1, a)
    s[-b:] *= np.linspace(1, 0, b) ** 2
    return s

def tik(sure=0.09, frek=(2300, 3650, 5400, 7900), tau=(0.018, 0.012, 0.008, 0.005), ses=1.0, gurultu=0.35):
    n = int(sure * SR)
    t = np.arange(n) / SR
    s = np.zeros(n)
    for f, ta in zip(frek, tau):
        f2 = f * (1 + rng.normal(0, 0.02))
        s += np.sin(2 * np.pi * f2 * t + rng.random() * 6.28) * np.exp(-t / ta)
    nb = int(0.003 * SR)
    s[:nb] += rng.normal(0, gurultu * 3, nb) * np.linspace(1, 0, nb)
    return s / np.max(np.abs(s)) * ses

def surtunme(sure, ses):
    # parmakla bastirma: dar bantli metal surtunmesi
    n = int(sure * SR)
    g = rng.normal(0, 1, n)
    F = np.fft.rfft(g)
    fr = np.fft.rfftfreq(n, 1 / SR)
    F *= np.exp(-((fr - 3200) / 1400) ** 2)
    g = np.fft.irfft(F, n)
    zarf = np.sin(np.linspace(0, np.pi, n)) ** 0.7
    return g / np.max(np.abs(g)) * zarf * ses

kar = oku("u_azd0z4ksl5-kar98_rechamber-506178")
kov = oku("BLLTShel_Bullet case 9 mm on concrete 1 ")
UZUN = 3.45
y = np.zeros(int(UZUN * SR) + SR)

def koy(s, t, ses=1.0):
    i = int(t * SR)
    y[i:i + len(s)] += s * ses

koy(kes(kar, 0.30, 0.625), 0.28, 1.0)             # surgu kalkar + geri (0.33 / 0.40)
koy(kes(kov, 0.03, 0.70, 0.004, 0.08), 0.82, 0.16)  # bos kovan yere
# tarak yuvaya oturur, bes mermi basilir, tarak cikar
koy(tik(0.10, (1800, 2900, 4300, 6100), (0.03, 0.02, 0.012, 0.008)), 1.58, 0.42)
koy(surtunme(0.78, 0.05), 1.70)
for k, t in enumerate([1.74, 1.88, 2.02, 2.16, 2.31]):
    koy(tik(ses=1.0), t, 0.30 + 0.03 * k)
koy(tik(0.12, (1500, 2600, 3900), (0.04, 0.025, 0.015)), 2.47, 0.30)
koy(kes(kar, 0.625, 0.98, 0.006, 0.05), 2.68, 1.0)  # surgu one + kilit (2.75 / 2.91)

y = y[:int(UZUN * SR)]
y *= 0.95 / np.max(np.abs(y))
w = wave.open(CIKTI, "wb")
w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
w.writeframes((np.clip(y, -1, 1) * 32767).astype(np.int16).tobytes())
w.close()
pen = int(0.01 * SR)
zarf = np.array([np.sqrt(np.mean(y[i:i + pen] ** 2)) for i in range(0, len(y) - pen, pen)])
db = 20 * np.log10(zarf + 1e-6)
ons = [i * 0.01 for i in range(2, len(db)) if db[i] > -45 and db[i] - db[i - 2] > 9]
print(CIKTI, f"{len(y)/SR:.2f} sn rms {20*np.log10(np.sqrt(np.mean(y**2))):.1f} dB")
print("vuruslar:", " ".join(f"{t:.2f}" for t in ons))
print("zarf:", " ".join(f"{i*0.1:.1f}:{max(db[i*10:i*10+10]):.0f}" for i in range(int(len(db) / 10))))
