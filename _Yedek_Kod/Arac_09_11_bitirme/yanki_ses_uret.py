# 04.11 gece yankı sesleri (sadece numpy): doğuş, rezonans, sönme, yankı öldürmesi. Çıktı: kopya Assets/Audio/Uretilen (+ .meta, + SesKutuphanesi alanları)
import numpy as np, wave, os, json, sys, uuid

SR = 44100
rng = np.random.default_rng(20261105)
CIKTI = sys.argv[1] if len(sys.argv) > 1 else r"X:\proje_kopya\Assets\Audio\Uretilen"
KUTUPHANE = sys.argv[2] if len(sys.argv) > 2 else r"X:\proje_kopya\Assets\Resources\SesKutuphanesi.asset"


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


def ekle(y, x, bas_sn, k=1.0):
    i = n_(bas_sn)
    m = min(len(x), len(y) - i)
    if m > 0: y[i:i + m] += k * x[:m]


def norm(x): return x / (np.max(np.abs(x)) + 1e-12)


def bitir(y, tepe_db=-3.0, giris=0.0008, cikis=0.012):
    y = y - np.mean(y)
    ni, nc = n_(giris), n_(cikis)
    if ni > 0: y[:ni] *= np.linspace(0, 1, ni)
    if nc > 0: y[-nc:] *= np.linspace(1, 0, nc)
    return y * (10 ** (tepe_db / 20) / (np.max(np.abs(y)) + 1e-12))


META = """fileFormatVersion: 2
guid: {guid}
AudioImporter:
  externalObjects: {{}}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 1
    conserveMemory: 0
  platformSettingOverrides: {{}}
  forceToMono: 0
  normalize: 1
  preloadAudioData: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData:
  assetBundleName:
  assetBundleVariant:
"""

guidler = {}


def kaydet(ad, alan, y):
    os.makedirs(CIKTI, exist_ok=True)
    yol = os.path.join(CIKTI, ad + ".wav")
    pcm = (np.clip(y, -1, 1) * 32767).astype('<i2')
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
    meta = yol + ".meta"
    if os.path.exists(meta):
        g = [l for l in open(meta, encoding="utf-8").read().splitlines() if l.startswith("guid:")][0].split()[1]
    else:
        g = uuid.uuid4().hex
        open(meta, "w", encoding="utf-8", newline="\n").write(META.format(guid=g))
    guidler[alan] = g
    tepe = np.max(np.abs(y)); rms = np.sqrt(np.mean(y ** 2))
    print(json.dumps({"ad": ad, "sure_ms": round(len(y) / SR * 1000), "tepe_db": round(20 * np.log10(tepe), 1),
                      "rms_db": round(20 * np.log10(rms + 1e-12), 1), "guid": g}))


def sweep(n, f0, f1, egri=1.0):
    t = t_(n)
    f = f0 + (f1 - f0) * (t / t[-1]) ** egri
    return np.sin(2 * np.pi * np.cumsum(f) / SR)


# 1) doğuş: derin "vuum" + yukarı süzülen parıltı + sayısal kekeme (kapılı gürültü) + havalı akor + tamamlanınca cam "tink"
n = n_(1.15)
y = np.zeros(n)
# alt vuruş
d = n_(0.5); td = t_(d)
fd = 38 + 70 * np.exp(-td / 0.06)
y_d = np.sin(2 * np.pi * np.cumsum(fd) / SR) * np.exp(-td / 0.16)
ekle(y, y_d, 0.0, 0.9)
# yukarı parıltı: 250 -> 7000 Hz süzülen dar bant gürültü
k = n_(0.62); tk = t_(k)
fk = 250 * (7000 / 250) ** (tk / tk[-1])
parilti = np.zeros(k)
par = 60
for i in range(par):
    a, b = i * k // par, (i + 1) * k // par
    f = fk[(a + b) // 2]
    parilti[a:b] = bant(gurultu(b - a + 400), f * 0.85, f * 1.18)[200:200 + (b - a)]
parilti = norm(parilti) * np.sin(np.linspace(0, np.pi, k)) ** 0.7
ekle(y, parilti, 0.03, 0.5)
# kekeme: 22 Hz kapı ile kesilen tiz gürültü, ilk 0.4 sn
g = n_(0.42); tg = t_(g)
kapi = (np.sin(2 * np.pi * 22 * tg) > 0.3).astype(float)
kek = norm(bant(gurultu(g), 1800, 5200)) * kapi * np.exp(-tg / 0.25)
ekle(y, kek, 0.0, 0.22)
# akor: A3 E4 A4 C#5, yavaş vibrato, 0.9 sn
a = n_(0.95); ta = t_(a)
vib = 1 + 0.004 * np.sin(2 * np.pi * 5.5 * ta)
akor = sum(w * np.sin(2 * np.pi * f * vib * ta + rng.random() * 6.28) for f, w in ((220, 1.0), (330, 0.7), (440, 0.55), (554.4, 0.35)))
akor = norm(akor) * np.minimum(ta / 0.12, 1) * np.exp(-np.maximum(ta - 0.3, 0) / 0.28)
ekle(y, akor, 0.08, 0.42)
# tink: E7 + partialler
c = n_(0.4)
tink = norm(modal(c, [(2637, 1.0, 0.11), (3951, 0.45, 0.08), (5274, 0.3, 0.06), (7902, 0.12, 0.04)]))
ekle(y, tink, 0.56, 0.5)
kaydet("yanki_dogus", "yankiDogus", bitir(y, -3.0, cikis=0.05))

# 2) rezonans: iki yükselen cam nota (E5 -> B5) + ince parıltı + yumuşak alt nabız
n = n_(0.75)
y = np.zeros(n)
for bas, f, k2 in ((0.0, 659.3, 0.8), (0.14, 987.8, 1.0)):
    nota = norm(modal(n_(0.5), [(f, 1.0, 0.16), (f * 2, 0.35, 0.1), (f * 3, 0.15, 0.06), (f * 4.2, 0.08, 0.04)]))
    ekle(y, nota, bas, 0.6 * k2)
sh = n_(0.45); tsh = t_(sh)
ekle(y, norm(bant(gurultu(sh), 4000, 9000)) * np.sin(np.linspace(0, np.pi, sh)) ** 2, 0.1, 0.12)
nb = n_(0.3); tb = t_(nb)
ekle(y, np.sin(2 * np.pi * 82 * tb) * np.exp(-tb / 0.08), 0.14, 0.5)
kaydet("yanki_rezonans", "yankiRezonans", bitir(y, -4.0, cikis=0.04))

# 3) sönme: sinyal kesiliyor: aşağı süzülen parıltı + giderek sıklaşan kapı + pes uğultu sönümü + son tık
n = n_(0.85)
y = np.zeros(n)
k = n_(0.6); tk = t_(k)
fk = 6000 * (220 / 6000) ** (tk / tk[-1])
asagi = np.zeros(k)
for i in range(par):
    a_, b_ = i * k // par, (i + 1) * k // par
    f = fk[(a_ + b_) // 2]
    asagi[a_:b_] = bant(gurultu(b_ - a_ + 400), f * 0.85, f * 1.18)[200:200 + (b_ - a_)]
asagi = norm(asagi) * np.exp(-tk / 0.5)
ekle(y, asagi, 0.0, 0.5)
g = n_(0.7); tg = t_(g)
hizi = 14 + 60 * (tg / tg[-1]) ** 2
kapi = (np.sin(2 * np.pi * np.cumsum(hizi) / SR) > 0.0).astype(float)
akor = norm(sum(w * np.sin(2 * np.pi * f * tg) for f, w in ((220, 1.0), (330, 0.6), (440, 0.4))))
ekle(y, akor * kapi * np.exp(-tg / 0.3), 0.0, 0.4)
ug = n_(0.6); tu = t_(ug)
ekle(y, np.sin(2 * np.pi * (55 + 20 * np.exp(-tu / 0.1)) * tu) * np.exp(-tu / 0.18), 0.0, 0.5)
ekle(y, norm(modal(n_(0.12), [(1500, 1.0, 0.01), (3000, 0.4, 0.006)])), 0.66, 0.35)
kaydet("yanki_sonme", "yankiSonme", bitir(y, -4.0, cikis=0.05))

# 4) yankı öldürmesi: kısa sayısal "blip" (inen sinüs) + ince tık; öldürme tok'unun hologram hali
n = n_(0.22); t = t_(n)
f = 1400 * (700 / 1400) ** (t / t[-1])
y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.06)
y += 0.5 * np.sin(2 * np.pi * np.cumsum(f * 2.01) / SR) * np.exp(-t / 0.03)
y += 0.35 * norm(bant(gurultu(n), 3000, 8000)) * np.exp(-t / 0.012)
kaydet("yanki_oldurme", "yankiOldurme", bitir(y, -5.0))

# SesKutuphanesi.asset: alanlar yoksa pompaliGumleme satırının altına ekle
veri = open(KUTUPHANE, 'rb').read()
nl = b"\r\n" if b"\r\n" in veri else b"\n"
eklenecek = b""
for alan, g in guidler.items():
    if (b"  " + alan.encode() + b":") in veri:
        print("zaten var:", alan); continue
    eklenecek += b"  " + alan.encode() + b": {fileID: 8300000, guid: " + g.encode() + b", type: 3}" + nl
if eklenecek:
    i = veri.index(b"  pompaliGumleme:")
    j = veri.index(nl, i) + len(nl)
    veri = veri[:j] + eklenecek + veri[j:]
    open(KUTUPHANE, 'wb').write(veri)
    print("kutuphane yazildi:", KUTUPHANE)
