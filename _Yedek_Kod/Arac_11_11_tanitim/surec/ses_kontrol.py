"""muzik kontrolu: bant enerjileri (sub/bas/orta/tiz), saniyelik seviye egrisi, vurus zamanlarinin kesmelere uyumu"""
import sys, wave, numpy as np
w = wave.open(sys.argv[1], "rb"); SR = w.getframerate()
x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float32) / 32768.0
x = x.reshape(-1, 2).mean(axis=1)
N = len(x)
X = np.abs(np.fft.rfft(x)) ** 2
f = np.fft.rfftfreq(N, 1 / SR)
top = X.sum()
for a, b, ad in ((0, 60, "sub <60"), (60, 150, "bas 60-150"), (150, 500, "alt-orta"), (500, 2000, "orta"), (2000, 20000, "tiz")):
    print("%-12s %5.1f %%" % (ad, 100 * X[(f >= a) & (f < b)].sum() / top))
# saniyelik rms
print("saniye: rms dBFS")
s = []
for i in range(int(N / SR)):
    seg = x[i * SR:(i + 1) * SR]
    s.append(20 * np.log10(np.sqrt(np.mean(seg ** 2)) + 1e-9))
print(" ".join("%d:%.0f" % (i, v) for i, v in enumerate(s)))
# darbe tespiti: 10 ms pencere enerji zarfi, ani yukselisler
pen = int(0.01 * SR)
env = np.array([np.sqrt(np.mean(x[i:i + pen] ** 2)) for i in range(0, N - pen, pen)])
d = np.diff(env)
tep = [i * 0.01 for i in range(1, len(d)) if d[i - 1] > 0.045 and d[i - 1] == max(d[max(0, i - 8):i + 8])]
print("darbe sayisi", len(tep))
print("ilk 60 darbe (sn):", " ".join("%.2f" % t for t in tep[:60]))
