# referans sesi hazirla: bas/son sessizligi kirp, tepe -1 dBFS, 16 bit wav. ses calmaz.
# kullanim: python -I ref_hazirla.py <kaynak.wav> <hedef.wav>
import os, sys, wave
import numpy as np
sys.path.insert(0, r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\balta_ses")
import ses_sinifla

x, sr, _ = ses_sinifla.wav_oku(sys.argv[1])
x = x - np.mean(x)
k = int(0.02 * sr)
r = np.sqrt(np.convolve(x ** 2, np.ones(k) / k, "same"))
ac = np.nonzero(r > r.max() * 0.01)[0]
x = x[max(0, ac[0] - int(0.05 * sr)):min(len(x), ac[-1] + int(0.1 * sr))]
x = x / np.max(np.abs(x)) * 10 ** (-1 / 20)
os.makedirs(os.path.dirname(sys.argv[2]), exist_ok=True)
with wave.open(sys.argv[2], "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
    w.writeframes((x * 32767).astype("<i2").tobytes())
print(sys.argv[2], f"{len(x)/sr:.2f} sn, {sr} Hz")
