# ham adaylarda tik / ani tepe arar: tepe/rms orani, tepenin yeri, cevresindeki enerji. ses calmaz.
import sys, os, json
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr

sys.stdout.reconfigure(encoding="utf-8")
kok = sys.argv[1]
sec = json.load(open(os.path.join(kok, "secim.json"), encoding="utf-8"))
for ad in sys.argv[2:]:
    for a in sec[ad]["adaylar"]:
        x, sr = asr.oku_wav(os.path.join(kok, "ham", f"{ad}__{a['n']}.wav"))
        k = int(0.01 * sr); r = np.sqrt(np.convolve(x ** 2, np.ones(k) / k, "same"))
        rms = np.sqrt(np.mean(x[r > r.max() * 0.1] ** 2)); i = int(np.argmax(np.abs(x)))
        w = x[max(0, i - int(0.01 * sr)):i + int(0.01 * sr)]
        # tek ornek sicramasi: komsu ornek farkinin en buyugu / rms
        d = np.abs(np.diff(x)); j = int(np.argmax(d))
        print(f"{ad:18s} #{a['n']} tepe/rms {20*np.log10(np.abs(x).max()/rms):5.1f} dB  tepe @{i/sr:5.3f}/{len(x)/sr:4.2f} sn  "
              f"yerel(20ms) rms/tepe {20*np.log10(np.sqrt(np.mean(w**2))/np.abs(x).max()):5.1f} dB  en buyuk sicrama {20*np.log10(d[j]/rms):5.1f} dB @{j/sr:5.3f}")
