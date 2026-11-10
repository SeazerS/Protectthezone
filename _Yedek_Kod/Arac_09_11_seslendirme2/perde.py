# ses dosyalarinin temel perde (F0) dagilimi: otokorelasyon, sesli kareler. ses calmaz.
import sys, os, glob
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from asr import oku_wav

sys.stdout.reconfigure(encoding="utf-8")


def f0(x, sr):
    n = int(0.04 * sr); hop = int(0.01 * sr)
    sonuc = []
    esik = 0.1 * np.max(np.abs(x))
    for i in range(0, len(x) - n, hop):
        k = x[i:i + n] * np.hanning(n)
        if np.max(np.abs(k)) < esik: continue
        r = np.correlate(k, k, "full")[n - 1:]
        lo, hi = int(sr / 400), int(sr / 60)
        j = lo + int(np.argmax(r[lo:hi]))
        if r[j] > 0.45 * r[0]: sonuc.append(sr / j)
    return np.array(sonuc)


for desen in sys.argv[1:]:
    for yol in sorted(glob.glob(desen)):
        x, sr = oku_wav(yol)
        f = f0(x, sr)
        if len(f):
            print(f"{os.path.basename(yol):32s} F0 medyan {np.median(f):6.1f} Hz  (%10-%90: {np.percentile(f,10):5.0f}-{np.percentile(f,90):5.0f})  sesli kare {len(f)}")
