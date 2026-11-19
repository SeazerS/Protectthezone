import sys, wave
import numpy as np
w = wave.open(sys.argv[1], "rb"); sr = w.getframerate(); ch = w.getnchannels()
x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float64).reshape(-1, ch) / 32768.0
m = x.mean(axis=1)
def db(v): return 20 * np.log10(v + 1e-9)
def rms(a, b): seg = m[int(a * sr):int(b * sr)]; return db(np.sqrt(np.mean(seg ** 2))) if len(seg) else -99
print("nan:", np.isnan(x).any(), "dc:", f"{m.mean():.4f}", "sure:", f"{len(m)/sr:.2f}")
for ad, ta in [("Le pop", 2.0), ("Ld pop", 3.5), ("Lc pop", 5.1), ("Lb pop", 6.8), ("DuvarSag pop", 7.95), ("DuvarSol pop", 8.9), ("La pop", 10.1), ("ProjSol pop", 11.4), ("ProjSag pop", 12.6), ("Arka pop", 13.3), ("kivilcim", 14.0), ("mars", 15.58), ("isik", 15.78), ("saldiri hirilti", 16.3), ("carpma", 16.8), ("surgu ac", 18.03), ("surgu kapa", 18.33)]:
    print(f"{ad:16s} {ta:5.2f}: once {rms(ta-0.3, ta-0.05):6.1f}  olay {rms(ta, ta+0.12):6.1f}  sonra {rms(ta+0.4, ta+0.7):6.1f}")
# spektral agirlik merkezi saniye saniye
for s in range(0, 19, 2):
    seg = m[int(s*sr):int((s+1)*sr)]; S = np.abs(np.fft.rfft(seg)); f = np.fft.rfftfreq(len(seg), 1/sr)
    print(f"sn {s:2d}: rms {rms(s, s+1):6.1f} merkez {np.sum(f*S)/np.sum(S):7.0f} Hz")
