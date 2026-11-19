"""video sesi (acilis girisi 4. surum, FENER): oyundaki gibi. giris sesi (0.9) + 16.3 sn'de menu muzigi yumusak giris (0.5 * yumusak(s/3.5)).
kullanim: python video_ses4.py <kare_klasoru (zaman.txt)> <cikti.wav> [<acilis_ses.wav yolu>]
"""
import sys, wave
import numpy as np

SR = 44100
PROJE = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone"
kare_klasoru, cikti = sys.argv[1], sys.argv[2]
SES = sys.argv[3] if len(sys.argv) > 3 else PROJE + r"\Assets\Resources\Acilis\acilis_ses.wav"
T_MENU = 16.3
FPS = 30.0


def oku(yol, ilk_sn=None):
    w = wave.open(yol, "rb")
    n = w.getnframes() if ilk_sn is None else min(w.getnframes(), int(ilk_sn * w.getframerate()))
    ch = w.getnchannels(); sr = w.getframerate()
    x = np.frombuffer(w.readframes(n), dtype="<i2").astype(np.float32) / 32768.0
    w.close()
    x = x.reshape(-1, ch)
    if ch == 1: x = np.repeat(x, 2, axis=1)
    assert sr == SR, (yol, sr)
    return x


def yumusak(x):
    x = min(1.0, max(0.0, x))
    return x * x * (3 - 2 * x)


z = [float(s.replace(",", ".")) for s in open(kare_klasoru + r"\zaman.txt", encoding="utf-8").read().split()]
z0 = z[0]
n_kare = len(z)
sure = n_kare / FPS
N = int(round(sure * SR))
mix = np.zeros((N, 2), dtype=np.float32)


def yerlestir(x, oyun_t, kazanc=1.0):
    i = int(round((oyun_t - z0) * SR))
    if i >= N: return
    a = max(0, -i)
    j = min(N, i + len(x))
    if j <= max(i, 0): return
    mix[max(i, 0):j] += x[a:a + (j - max(i, 0))] * kazanc


yerlestir(oku(SES), 0.0, 0.9)
muzik = oku(PROJE + r"\Assets\Audio\Uretilen\menu_muzik.wav", ilk_sn=8.0)
zarf = np.array([0.5 * yumusak((k / SR) / 3.5) for k in range(len(muzik))], dtype=np.float32)
yerlestir(muzik * zarf[:, None], T_MENU, 1.0)

tepe = float(np.max(np.abs(mix)))
if tepe > 0.97: mix *= 0.97 / tepe
pcm = (np.clip(mix, -1, 1) * 32767.0).astype("<i2")
with wave.open(cikti, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes(pcm.tobytes())
rms = 20 * np.log10(np.sqrt(np.mean(mix ** 2)) + 1e-9)
print(f"video suresi {sure:.2f} sn ({n_kare} kare), z0={z0:.3f}, tepe {20*np.log10(tepe+1e-9):.1f} dBFS, rms {rms:.1f} dBFS")
