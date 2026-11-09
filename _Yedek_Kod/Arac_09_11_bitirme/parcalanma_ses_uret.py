# 09.11 parçalanma sesleri (sadece numpy): uzuv kopma x2, kafa patlama, et düşme x2. Çıktı: kopya Assets/Audio/Uretilen (+ .meta, + SesKutuphanesi alanları)
import numpy as np, wave, os, json, sys, uuid

SR = 44100
rng = np.random.default_rng(20261109)
CIKTI = sys.argv[1] if len(sys.argv) > 1 else r"X:\proje_kopya\Assets\Audio\Uretilen"
KUTUPHANE = sys.argv[2] if len(sys.argv) > 2 else r"X:\proje_kopya\Assets\Resources\SesKutuphanesi.asset"


def n_(sn): return int(round(sn * SR))
def t_(n): return np.arange(n) / SR
def gurultu(n): return rng.standard_normal(n)
def norm(x): return x / (np.max(np.abs(x)) + 1e-12)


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


def ekle(y, x, bas_sn, k=1.0):
    i = n_(bas_sn)
    m = min(len(x), len(y) - i)
    if m > 0: y[i:i + m] += k * x[:m]


def bitir(y, tepe_db=-3.0, giris=0.0008, cikis=0.02):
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


def kaydet(ad, y):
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
    tepe = np.max(np.abs(y)); rms = np.sqrt(np.mean(y ** 2))
    print(json.dumps({"ad": ad, "sure_ms": round(len(y) / SR * 1000), "tepe_db": round(20 * np.log10(tepe), 1), "rms_db": round(20 * np.log10(rms + 1e-12), 1), "guid": g}))
    return g


# ıslak "şlap": kısa bant gürültü + rezonans (et), hızlı sönüm
def islak(sure, f1, f2, sonum, rezonans=None):
    n = n_(sure); t = t_(n)
    x = norm(bant(gurultu(n), f1, f2)) * np.exp(-t / sonum)
    if rezonans:
        for f, a, d in rezonans:
            x += a * np.sin(2 * np.pi * f * t + rng.random() * 6.28) * np.exp(-t / d)
    return x


# kemik çıtırtısı: birkaç çok kısa tık (yüksek bant) art arda
def citirti(sure, adet, f1=1800, f2=7000):
    n = n_(sure); y = np.zeros(n)
    for i in range(adet):
        bas = rng.uniform(0, sure * 0.7)
        k = n_(rng.uniform(0.004, 0.012))
        tik = norm(bant(gurultu(k + 200), f1, f2))[:k] * np.exp(-t_(k) / 0.003)
        ekle(y, tik, bas, rng.uniform(0.5, 1.0))
    return y


# yırtılma: genliği titreyen, yavaşça süzülen gürültü (kumaş + et)
def yirtilma(sure):
    n = n_(sure); t = t_(n)
    x = bant(gurultu(n), 500, 3800)
    zarf = np.abs(np.sin(2 * np.pi * rng.uniform(25, 40) * t + rng.random() * 6)) ** 1.5
    zarf *= np.sin(np.linspace(0, np.pi, n)) ** 0.6
    return norm(x * zarf)


guidler = {}
uzuv = []
for v in range(2):
    n = n_(0.62)
    y = np.zeros(n)
    ekle(y, islak(0.28, 120, 900, 0.06, [(85 + 20 * v, 0.6, 0.08), (160, 0.3, 0.05)]), 0.0, 1.0)
    ekle(y, citirti(0.12, 5 + v * 2), 0.01, 0.55)
    ekle(y, yirtilma(0.26), 0.03, 0.45)
    ekle(y, islak(0.22, 300, 2500, 0.05), 0.16 + 0.04 * v, 0.5)
    uzuv.append(kaydet("uzuv_kopma_%d" % (v + 1), bitir(y, -2.5)))

# kafa patlama: tok alt darbe + büyük ıslak patlama + kemik kırılması + dağılan damla sesleri
n = n_(0.9)
y = np.zeros(n)
d = n_(0.4); td = t_(d)
fd = 45 + 90 * np.exp(-td / 0.025)
ekle(y, np.sin(2 * np.pi * np.cumsum(fd) / SR) * np.exp(-td / 0.09), 0.0, 0.9)
ekle(y, islak(0.35, 150, 2200, 0.07, [(110, 0.5, 0.06), (230, 0.3, 0.04)]), 0.0, 1.0)
ekle(y, citirti(0.15, 9), 0.0, 0.7)
for i in range(7):
    ekle(y, islak(0.08, 600, 4000, 0.015), rng.uniform(0.18, 0.75), rng.uniform(0.12, 0.3))
kafa = kaydet("kafa_patlama", bitir(y, -2.0, cikis=0.05))

dusme = []
for v in range(2):
    n = n_(0.3)
    y = np.zeros(n)
    ekle(y, islak(0.2, 80, 700, 0.035, [(70 + 25 * v, 0.7, 0.05)]), 0.0, 1.0)
    ekle(y, islak(0.1, 400, 2400, 0.02), 0.0, 0.35)
    dusme.append(kaydet("et_dusme_%d" % (v + 1), bitir(y, -4.0)))

# SesKutuphanesi.asset: alanlar yoksa yankiOldurme (yoksa pompaliGumleme) satırının altına
veri = open(KUTUPHANE, 'rb').read()
nl = b"\r\n" if b"\r\n" in veri else b"\n"
def ref(g): return b"{fileID: 8300000, guid: " + g.encode() + b", type: 3}"
eklenecek = b""
if b"  uzuvKopma:" not in veri:
    eklenecek += b"  uzuvKopma:" + nl + b"".join(b"  - " + ref(g) + nl for g in uzuv)
if b"  kafaPatlama:" not in veri:
    eklenecek += b"  kafaPatlama: " + ref(kafa) + nl
if b"  etDusme:" not in veri:
    eklenecek += b"  etDusme:" + nl + b"".join(b"  - " + ref(g) + nl for g in dusme)
if eklenecek:
    anahtar = b"  yankiOldurme:" if b"  yankiOldurme:" in veri else b"  pompaliGumleme:"
    i = veri.index(anahtar)
    j = veri.index(nl, i) + len(nl)
    veri = veri[:j] + eklenecek + veri[j:]
    open(KUTUPHANE, 'wb').write(veri)
    print("kutuphane yazildi")
