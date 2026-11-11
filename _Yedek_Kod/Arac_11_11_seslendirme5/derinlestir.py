# referansi derinlestirir: ornekleme hizi degistirilir (perde + biçimlendirici birlikte iner, yapay faz izi yok; konusma biraz yavaslar). ses calmaz.
# kullanim: python derinlestir.py <girdi.wav> <cikti.wav> <yarim_ton (negatif: derin)>
import sys, wave
import numpy as np, librosa
sys.path.insert(0, __import__("os").path.dirname(__import__("os").path.abspath(__file__)))
import drama

girdi, cikti, st = sys.argv[1], sys.argv[2], float(sys.argv[3])
x, sr = drama.oku(girdi)
f = 2.0 ** (-st / 12.0)          # st < 0 -> f > 1: ornek sayisi artar, ayni hizda calinca daha derin ve yavas
y = librosa.resample(x.astype(np.float32), orig_sr=sr, target_sr=sr * f)
y = y / (np.max(np.abs(y)) + 1e-9) * 0.89
with wave.open(cikti, "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
    w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
print(cikti, "%.2f sn -> %.2f sn" % (len(x) / sr, len(y) / sr))
