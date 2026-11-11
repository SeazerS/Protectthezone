# stil referansi: secilen stil orneklerini 0.25 sn arayla birlestirir (en fazla 10 sn), konusmaci kimligini json'a yazar. ses calmaz.
# kullanim: python -I ref_birlestir.py <cikti.wav> <konusmaci_id> <ornek.wav ...>
import json, os, sys, wave
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import drama

cikti, kimlik = sys.argv[1], sys.argv[2]
parcalar, toplam, sr, kullanilan = [], 0.0, None, []
for y in sys.argv[3:]:
    x, sr = drama.oku(y)
    k = int(0.02 * sr); r = np.sqrt(np.convolve(x ** 2, np.ones(k) / k, "same")); ac = np.nonzero(r > r.max() * 0.01)[0]
    x = x[max(0, ac[0] - int(0.05 * sr)):min(len(x), ac[-1] + int(0.12 * sr))]
    if toplam + len(x) / sr > 10.0 and parcalar: break
    parcalar += [x, np.zeros(int(0.25 * sr))]; toplam += len(x) / sr + 0.25; kullanilan.append(os.path.basename(y))
y = np.concatenate(parcalar[:-1])
y = y / (np.max(np.abs(y)) + 1e-9) * 0.89
with wave.open(cikti, "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
    w.writeframes((y * 32767).astype("<i2").tobytes())
json.dump(dict(konusmaci=kimlik, ornekler=kullanilan, sure=round(len(y) / sr, 2)), open(cikti[:-4] + ".json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
print(cikti, f"{len(y)/sr:.2f} sn", kullanilan)
