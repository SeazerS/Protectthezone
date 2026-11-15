import sys, os, wave
import numpy as np

# sniper dolum sesi: oyunun kendi kayitlarindan, animasyonun gercek zamanina gore (durum hizi 1.35, 3.44 sn)
SES = sys.argv[1]      # cozulmus wav klasoru (ses_analiz.py ciktisi)
CIKTI = sys.argv[2]
SR = 44100

def oku(ad):
    w = wave.open(os.path.join(SES, ad + ".wav"))
    return np.frombuffer(w.readframes(w.getnframes()), dtype=np.int16).astype(np.float32) / 32768

def kes(x, bas, son, fade=0.006):
    s = x[int(bas * SR):int(son * SR)].copy()
    n = int(fade * SR)
    s[:n] *= np.linspace(0, 1, n)
    s[-n * 3:] *= np.linspace(1, 0, n * 3)
    return s

def perde(x, p):
    # basit yeniden ornekleme: perde ve sure birlikte
    i = np.arange(0, len(x) - 1, p)
    return np.interp(i, np.arange(len(x)), x).astype(np.float32)

kar = oku("u_azd0z4ksl5-kar98_rechamber-506178")
ejd = oku("dragon-studio-gun-reload-504026")
ak = oku("Sarjordoldurma")
kov = oku("BLLTShel_Bullet case 9 mm on concrete 1 ")

UZUN = 3.45
y = np.zeros(int(UZUN * SR) + SR // 2, dtype=np.float32)

def koy(s, t, ses):
    i = int(t * SR)
    y[i:i + len(s)] += s[:len(y) - i] * ses

# (parca, baslangic sn, ses) - vurus anlari yorumda
koy(kes(kar, 0.30, 0.58), 0.28, 1.0)                 # surgu kalkar + geri: 0.33
koy(kes(kov, 0.03, 0.80), 0.80, 0.22)                # bos kovan yere: 0.84
koy(kes(ejd, 0.52, 0.74), 1.69, 0.5)                 # ilk mermi kilavuza: 1.72
koy(kes(ak, 0.0, 0.29), 2.04, 0.55)                  # mermiler basilir: 2.07
koy(perde(kes(ak, 0.0, 0.29), 1.06), 2.37, 0.75)     # son mermi oturur: 2.40
koy(kes(kar, 0.62, 0.98), 2.69, 1.0)                 # surgu one + kilit: 2.76 / 2.92

y = y[:int(UZUN * SR)]
tepe = np.max(np.abs(y))
if tepe > 0.95: y *= 0.95 / tepe
y16 = (np.clip(y, -1, 1) * 32767).astype(np.int16)
os.makedirs(os.path.dirname(CIKTI), exist_ok=True)
w = wave.open(CIKTI, "wb")
w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
w.writeframes(y16.tobytes())
w.close()

pen = int(0.01 * SR)
zarf = np.array([np.sqrt(np.mean(y[i:i + pen] ** 2)) for i in range(0, len(y) - pen, pen)])
db = 20 * np.log10(zarf + 1e-6)
ons = []
for i in range(2, len(db)):
    if db[i] > -45 and db[i] - db[i - 2] > 9 and (not ons or i * 0.01 - ons[-1] > 0.06):
        ons.append(i * 0.01)
print(CIKTI, f"{len(y)/SR:.2f} sn tepe {np.max(np.abs(y)):.2f} rms {20*np.log10(np.sqrt(np.mean(y**2))):.1f} dB")
print("vuruslar:", " ".join(f"{t:.2f}" for t in ons))
print("zarf:", " ".join(f"{i*0.1:.1f}:{max(db[i*10:i*10+10]):.0f}" for i in range(int(len(db) / 10))))
