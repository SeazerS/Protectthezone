# 04.11 aksam sesleri (sadece numpy): bomba yok tokadi, seri basamak vurgusu, pompali gumlemesi. Cikti: kopya Assets/Audio/Uretilen
import numpy as np, wave, os, json, sys

SR = 44100
rng = np.random.default_rng(20261104)
CIKTI = sys.argv[1] if len(sys.argv) > 1 else r"X:\proje_kopya\Assets\Audio\Uretilen"


def n_(sn): return int(round(sn * SR))
def t_(n): return np.arange(n) / SR


def biquad_bant(x, f0, q):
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
    f0 = np.sqrt(f1 * f2)
    q = f0 / max(1.0, f2 - f1)
    return biquad_bant(biquad_bant(x, f0, q), f0, q)


def alcak(x, fc):
    # tek kutuplu alcak geciren
    a = np.exp(-2 * np.pi * fc / SR)
    y = np.zeros_like(x); z = 0.0
    for i in range(len(x)):
        z = a * z + (1 - a) * x[i]; y[i] = z
    return y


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
    os.makedirs(CIKTI, exist_ok=True)
    pcm = (np.clip(y, -1, 1) * 32767).astype('<i2')
    with wave.open(os.path.join(CIKTI, ad + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    tepe = np.max(np.abs(y)); rms = np.sqrt(np.mean(y ** 2))
    son = np.nonzero(np.abs(y) > tepe * 0.1)[0]
    print(json.dumps({"ad": ad, "sure_ms": round(len(y) / SR * 1000), "tepe_db": round(20 * np.log10(tepe), 1),
                      "rms_db": round(20 * np.log10(rms + 1e-12), 1), "son_-20dB_ms": round(son[-1] / SR * 1000) if len(son) else 0}))


# 1) bomba yok: bos bez keseye iki yumusak tokat (kumas hisirtisi + bogukca "pat") + inen kisa iki nota (yok... ) hafif
n = n_(0.42)
y = np.zeros(n)
for bas, k in ((0.0, 0.85), (0.13, 1.0)):
    pat = modal(n_(0.09), [(170, 1.0, 0.03), (330, 0.5, 0.02), (520, 0.25, 0.012)])
    pat = alcak(pat, 900)
    his = bant(gurultu(n_(0.07)), 1200, 5200) * np.sin(np.linspace(0, np.pi, n_(0.07))) ** 2
    his = his / (np.max(np.abs(his)) + 1e-12)
    ekle(y, pat / (np.max(np.abs(pat)) + 1e-12), bas, 0.9 * k)
    ekle(y, his, bas + 0.004, 0.32 * k)
# inen iki nota: yumusak kare dalga degil, sinus + 2. harmonik, cok kisik
t2 = t_(n_(0.16))
nota = (np.sin(2 * np.pi * 523 * t2) + 0.3 * np.sin(2 * np.pi * 1046 * t2)) * np.exp(-t2 / 0.05)
ekle(y, nota, 0.24, 0.16)
t3 = t_(n_(0.2))
nota2 = (np.sin(2 * np.pi * 392 * t3) + 0.3 * np.sin(2 * np.pi * 784 * t3)) * np.exp(-t3 / 0.07)
ekle(y, nota2, 0.3, 0.16)
kaydet("bomba_yok", bitir(y, -6.0))

# 2) seri basamak: yukari suzulen kisa vinlama (hava) + tok darbe + metalik parlak "cin" (basamak buyudukce koddan tizlesir)
n = n_(0.5)
y = np.zeros(n)
k = n_(0.22)
tt = t_(k)
f = 400 + 2600 * (tt / tt[-1]) ** 1.6
faz = 2 * np.pi * np.cumsum(f) / SR
suz = bant(gurultu(k), 700, 5000) * np.sin(np.linspace(0, np.pi, k)) ** 1.2
suz = suz / (np.max(np.abs(suz)) + 1e-12) + 0.25 * np.sin(faz) * np.sin(np.linspace(0, np.pi, k))
ekle(y, suz, 0.0, 0.5)
# darbe
d = n_(0.26)
td = t_(d)
fd = 55 + 110 * np.exp(-td / 0.03)
fazd = 2 * np.pi * np.cumsum(fd) / SR
darbe = np.sin(fazd) * np.exp(-td / 0.09) + 0.3 * np.sin(2 * fazd) * np.exp(-td / 0.05)
darbe += vurus(d, 1200, 5000, 0.004, 0.6)
ekle(y, darbe, 0.2, 1.0)
# cin
c = n_(0.3)
cin = modal(c, [(2093, 0.9, 0.09), (3136, 0.5, 0.07), (4186, 0.35, 0.05), (6272, 0.15, 0.03)])
ekle(y, cin / (np.max(np.abs(cin)) + 1e-12), 0.205, 0.55)
kaydet("seri_basamak", bitir(y, -3.0))

# 3) pompali gumlemesi: gogsu titreten alcak frekansli darbe + kisa patlama gurultusu (silahin kendi sesinin altina)
n = n_(0.3)
tg = t_(n)
fg = 48 + 90 * np.exp(-tg / 0.02)
fazg = 2 * np.pi * np.cumsum(fg) / SR
y = np.sin(fazg) * np.exp(-tg / 0.075)
y += 0.4 * np.sin(2 * fazg) * np.exp(-tg / 0.04)
y += 0.35 * alcak(gurultu(n), 350) * np.exp(-tg / 0.03) / 0.25
y += vurus(n, 150, 900, 0.012, 0.5)
kaydet("pompali_gumleme", bitir(y, -2.5))
