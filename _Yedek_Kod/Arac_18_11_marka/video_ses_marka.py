"""marka karti videosu icin ses: marka_ses.wav oyun zamani 0'da (0.9), kare zamanlarina (zaman.txt) gore hizalanir.
kullanim: python video_ses_marka.py <kare klasoru> <cikti.wav> <marka_ses.wav>
"""
import sys, os, wave
import numpy as np

SR = 44100
kare_klasoru, cikti, ses_yolu = sys.argv[1], sys.argv[2], sys.argv[3]
FPS = 30.0


def oku(yol):
    w = wave.open(yol, "rb"); ch = w.getnchannels(); sr = w.getframerate()
    x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float32) / 32768.0
    w.close(); x = x.reshape(-1, ch)
    if ch == 1: x = np.repeat(x, 2, axis=1)
    assert sr == SR, (yol, sr); return x


z = [float(s.replace(",", ".")) for s in open(os.path.join(kare_klasoru, "zaman.txt"), encoding="utf-8").read().split()]
z0 = z[0]; n_kare = len(z); sure = n_kare / FPS; N = int(round(sure * SR))
mix = np.zeros((N, 2), dtype=np.float32)
x = oku(ses_yolu) * 0.9
i = int(round(-z0 * SR)); a = max(0, -i); j = min(N, i + len(x) - a)
mix[max(i, 0):j] += x[a:a + (j - max(i, 0))]
pcm = (np.clip(mix, -1, 1) * 32767.0).astype("<i2")
with wave.open(cikti, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(pcm.tobytes())
print(f"video suresi {sure:.2f} sn ({n_kare} kare), z0={z0:.3f}")
