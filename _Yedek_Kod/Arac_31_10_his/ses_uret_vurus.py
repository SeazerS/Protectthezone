# vurus geri bildirimi + silah mekanigi sesleri (sadece numpy). Cikti: X:/proje_kopya/Assets/Audio/Uretilen/
import numpy as np, wave, os, json

SR = 44100
rng = np.random.default_rng(20261031)
CIKTI = r"X:\proje_kopya\Assets\Audio\Uretilen"


def n_(sn): return int(round(sn * SR))
def t_(n): return np.arange(n) / SR


def biquad_bant(x, f0, q):
    # RBJ bant geciren (0 dB tepe), dogrudan form
    w0 = 2 * np.pi * f0 / SR
    a = np.sin(w0) / (2 * q)
    b0, b1, b2 = a, 0.0, -a
    a0, a1, a2 = 1 + a, -2 * np.cos(w0), 1 - a
    b0, b1, b2, a1, a2 = b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0
    y = np.zeros_like(x)
    x1 = x2 = y1 = y2 = 0.0
    for i in range(len(x)):
        v = b0 * x[i] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2
        x2, x1, y2, y1 = x1, x[i], y1, v
        y[i] = v
    return y


def bant(x, f1, f2):
    # iki kez gecir: daha dik kenar
    f0 = np.sqrt(f1 * f2)
    q = f0 / max(1.0, f2 - f1)
    return biquad_bant(biquad_bant(x, f0, q), f0, q)


def gurultu(n): return rng.standard_normal(n)


def modal(n, modlar):
    t = t_(n)
    y = np.zeros(n)
    for f, a, d in modlar:
        y += a * np.sin(2 * np.pi * f * t + rng.random() * 2 * np.pi) * np.exp(-t / d)
    return y


def vurus(n, f1, f2, d, k=1.0):
    g = bant(gurultu(n), f1, f2) * np.exp(-t_(n) / d)
    return k * g / (np.max(np.abs(g)) + 1e-12)


def ekle(y, x, bas_sn, k=1.0):
    i = n_(bas_sn)
    m = min(len(x), len(y) - i)
    if m > 0: y[i:i + m] += k * x[:m]


def bitir(y, tepe_db=-3.0, giris=0.0008, cikis=0.012):
    y = y - np.mean(y)
    ni, nc = n_(giris), n_(cikis)
    if ni > 0: y[:ni] *= np.linspace(0, 1, ni)
    if nc > 0: y[-nc:] *= np.linspace(1, 0, nc)
    return y * (10 ** (tepe_db / 20) / (np.max(np.abs(y)) + 1e-12))


def kaydet(ad, y):
    pcm = (np.clip(y, -1, 1) * 32767).astype('<i2')
    with wave.open(os.path.join(CIKTI, ad + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    tepe = np.max(np.abs(y)); rms = np.sqrt(np.mean(y ** 2))
    zarf = np.abs(y)
    # -20 dB'ye inis zamani
    esik = tepe * 0.1
    son = np.nonzero(zarf > esik)[0]
    print(json.dumps({"ad": ad, "sure_ms": round(len(y) / SR * 1000), "tepe_db": round(20 * np.log10(tepe), 1),
                      "rms_db": round(20 * np.log10(rms + 1e-12), 1), "son_-20dB_ms": round(son[-1] / SR * 1000) if len(son) else 0}))


# 1) isabet tiki: kuru, kisa, parlak
n = n_(0.05)
y = modal(n, [(2650, 1.0, 0.009), (4150, 0.45, 0.006), (6900, 0.2, 0.003)])
y += vurus(n, 3000, 9000, 0.0012, 0.9)
kaydet("vurus_tik", bitir(y, -4.0))

# 2) kafa vurusu: kirilan bir "cin" + kisa kitirti + alttan tok
n = n_(0.18)
y = modal(n, [(1850, 0.8, 0.06), (3020, 0.6, 0.045), (4770, 0.4, 0.03), (6380, 0.22, 0.018)])
y += vurus(n, 2000, 10000, 0.003, 1.1)
y += 0.45 * np.sin(2 * np.pi * 190 * t_(n)) * np.exp(-t_(n) / 0.025)
ekle(y, vurus(n_(0.03), 2500, 8000, 0.002, 0.35), 0.011)
kaydet("vurus_kafa", bitir(y, -3.0))

# 3) oldurme: alcak, tok bir "gum" (frekansi dusen sinus) + tik
n = n_(0.24)
t = t_(n)
f = 60 + 90 * np.exp(-t / 0.035)
faz = 2 * np.pi * np.cumsum(f) / SR
y = np.sin(faz) * np.exp(-t / 0.07)
# küçük hoparlörde de duyulsun: 2. ve 3. harmonik
y += 0.35 * np.sin(2 * faz) * np.exp(-t / 0.05) + 0.15 * np.sin(3 * faz) * np.exp(-t / 0.035)
y += 0.35 * bant(gurultu(n), 300, 1400) * np.exp(-t / 0.03) / 3.0
y += vurus(n, 1500, 6000, 0.0018, 0.55)
kaydet("vurus_oldurme", bitir(y, -3.0))

# 4) magnum horozu: iki mekanik tik (geri cekme + kilitlenme) ve hafif yay cinlamasi
n = n_(0.12)
y = np.zeros(n)
t1 = modal(n_(0.03), [(3200, 0.7, 0.005), (5400, 0.35, 0.003)]) + vurus(n_(0.03), 2000, 9000, 0.0015, 0.6)
t2 = modal(n_(0.05), [(2400, 1.0, 0.009), (4300, 0.55, 0.006), (7100, 0.2, 0.003)]) + vurus(n_(0.05), 1800, 8000, 0.002, 0.9)
ekle(y, t1, 0.0, 0.55)
ekle(y, t2, 0.028, 1.0)
y += 0.12 * np.sin(2 * np.pi * 1120 * t_(n)) * np.exp(-t_(n) / 0.03)
kaydet("magnum_horoz", bitir(y, -3.0))

# 5) surgu acma: kaldirma tiki, surtunme, sonda sert "klak"
n = n_(0.26)
y = np.zeros(n)
ekle(y, modal(n_(0.04), [(1900, 0.8, 0.008), (3600, 0.4, 0.005)]) + vurus(n_(0.04), 1500, 7000, 0.002, 0.7), 0.0, 0.7)
k = n_(0.15)
surt = bant(gurultu(k), 1500, 5200) * np.sin(np.linspace(0, np.pi, k)) ** 1.5
ekle(y, surt / (np.max(np.abs(surt)) + 1e-12), 0.03, 0.22)
ekle(y, modal(n_(0.06), [(1400, 1.0, 0.016), (2700, 0.6, 0.011), (4200, 0.3, 0.006)]) + vurus(n_(0.06), 1000, 7000, 0.003, 1.0), 0.18, 1.0)
kaydet("surgu_ac", bitir(y, -3.0))

# 6) surgu kapama: kisa surtunme, dolu bir "cak", kilit tiki
n = n_(0.22)
y = np.zeros(n)
k = n_(0.09)
surt = bant(gurultu(k), 1200, 4500) * np.sin(np.linspace(0, np.pi, k)) ** 1.5
ekle(y, surt / (np.max(np.abs(surt)) + 1e-12), 0.0, 0.2)
ekle(y, modal(n_(0.07), [(900, 1.0, 0.02), (1700, 0.7, 0.014), (3300, 0.35, 0.008)]) + vurus(n_(0.07), 900, 6000, 0.003, 1.1), 0.095, 1.0)
ekle(y, modal(n_(0.04), [(2600, 0.8, 0.007), (4800, 0.4, 0.004)]) + vurus(n_(0.04), 2000, 9000, 0.0015, 0.6), 0.15, 0.6)
kaydet("surgu_kapa", bitir(y, -3.0))
