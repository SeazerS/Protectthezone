# sesi derinlestirir / perde hareketini buyutur (Praat "Change gender": PSOLA, sure korunur). ses calmaz.
# modul: derin(x, sr, medyan_hz, formant, aralik) -> numpy ;  cli: python derin.py <girdi.wav> <cikti.wav> <medyan_hz> <formant> <aralik>
import sys, wave
import numpy as np
import parselmouth
from parselmouth.praat import call


def derin(x, sr, medyan_hz, formant=0.9, aralik=1.2, taban=70, tavan=400):
    snd = parselmouth.Sound(np.asarray(x, dtype=np.float64), sampling_frequency=sr)
    out = call(snd, "Change gender", taban, tavan, formant, medyan_hz, aralik, 1.0)
    return out.values.reshape(-1)


if __name__ == "__main__":
    sys.path.insert(0, __import__("os").path.dirname(__import__("os").path.abspath(__file__)))
    import drama
    x, sr = drama.oku(sys.argv[1])
    y = derin(x, sr, float(sys.argv[3]), float(sys.argv[4]), float(sys.argv[5]))
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.89
    with wave.open(sys.argv[2], "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
