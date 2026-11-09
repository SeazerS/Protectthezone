# magnum gumlemesi (numpy): keskin catirti + alt bas vurusu + kisa metalik cinlama; SesKutuphanesi.magnumGumleme
import numpy as np, wave, os, sys, uuid, json
SR = 44100
rng = np.random.default_rng(20261109)
CIKTI, KUTUPHANE = sys.argv[1], sys.argv[2]
def n_(sn): return int(round(sn * SR))
def t_(n): return np.arange(n) / SR
def norm(x): return x / (np.max(np.abs(x)) + 1e-12)
def alcak(x, fc):
    a = np.exp(-2 * np.pi * fc / SR); y = np.zeros_like(x); z = 0.0
    for i in range(len(x)): z = a * z + (1 - a) * x[i]; y[i] = z
    return y
def yuksek(x, fc): return x - alcak(x, fc)
n = n_(0.42); t = t_(n); y = np.zeros(n)
# alt vurus: 60 -> 38 Hz suzulen
f = 38 + 95 * np.exp(-t / 0.018)
y += np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.09) * 1.0
y += 0.35 * np.sin(2 * np.pi * np.cumsum(f * 2.02) / SR) * np.exp(-t / 0.05)
# catirti: genis bant gurultu, cok kisa
g = rng.standard_normal(n)
y += norm(yuksek(alcak(g, 6500), 700)) * np.exp(-t / 0.011) * 0.9
# tok govde: 180 Hz civari sonumlu
y += 0.45 * np.sin(2 * np.pi * 175 * t) * np.exp(-t / 0.045)
# metalik cinlama (silindir / cerceve)
for fr, a, d in ((1180, 0.18, 0.06), (2350, 0.1, 0.04), (3100, 0.06, 0.03)):
    y += a * np.sin(2 * np.pi * fr * t + rng.random() * 6.28) * np.exp(-t / d)
y = y - np.mean(y)
y = y * (10 ** (-2.0 / 20) / (np.max(np.abs(y)) + 1e-12))
k = n_(0.02); y[-k:] *= np.linspace(1, 0, k)
os.makedirs(CIKTI, exist_ok=True)
yol = os.path.join(CIKTI, "magnum_gumleme.wav")
with wave.open(yol, "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
meta = yol + ".meta"
if os.path.exists(meta):
    g_ = [l for l in open(meta, encoding="utf-8").read().splitlines() if l.startswith("guid:")][0].split()[1]
else:
    g_ = uuid.uuid4().hex
    open(meta, "w", encoding="utf-8", newline="\n").write("""fileFormatVersion: 2
guid: %s
AudioImporter:
  externalObjects: {}
  serializedVersion: 7
  defaultSettings:
    serializedVersion: 2
    loadType: 0
    sampleRateSetting: 0
    sampleRateOverride: 44100
    compressionFormat: 1
    quality: 1
    conserveMemory: 0
  platformSettingOverrides: {}
  forceToMono: 0
  normalize: 1
  preloadAudioData: 0
  loadInBackground: 0
  ambisonic: 0
  3D: 1
  userData:
  assetBundleName:
  assetBundleVariant:
""" % g_)
print(json.dumps({"ad": "magnum_gumleme", "sure_ms": round(len(y) / SR * 1000), "guid": g_}))
veri = open(KUTUPHANE, "rb").read()
nl = b"\r\n" if b"\r\n" in veri else b"\n"
if b"  magnumGumleme:" not in veri:
    i = veri.index(b"  pompaliGumleme:"); j = veri.index(nl, i) + len(nl)
    veri = veri[:j] + b"  magnumGumleme: {fileID: 8300000, guid: " + g_.encode() + b", type: 3}" + nl + veri[j:]
    open(KUTUPHANE, "wb").write(veri); print("kutuphane yazildi")
