# wav listesi: whisper yazisi, sure, perde (f0 medyan / yayilim, yarim ton), ses calmaz.
# kullanim: python -I olc.py <wav ...>
import os, sys, glob
import numpy as np
sys.path.insert(0, r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\arac")
import asr

sys.stdout.reconfigure(encoding="utf-8")


def perde(x, sr):
    # basit otokorelasyon f0 (50-400 hz), 40 ms pencere, 10 ms adim; sesli kareler
    x = asr.ornekle(x, sr, 16000); sr = 16000
    n, h = 640, 160
    f0 = []
    for i in range(0, len(x) - n, h):
        w = x[i:i + n] * np.hanning(n)
        if np.sqrt(np.mean(w ** 2)) < 0.02 * np.max(np.abs(x)): continue
        r = np.correlate(w, w, "full")[n - 1:]
        lo, hi = sr // 400, sr // 50
        k = lo + np.argmax(r[lo:hi])
        if r[k] > 0.45 * r[0]: f0.append(sr / k)
    f0 = np.array(f0)
    if len(f0) < 5: return 0, 0
    yt = 12 * np.log2(f0 / np.median(f0))
    return float(np.median(f0)), float(np.std(yt))


if __name__ == "__main__":
    dosyalar = [d for a in sys.argv[1:] for d in sorted(glob.glob(a))]
    t = asr.Tanima(os.path.join(os.path.dirname(asr.__file__), "..", "modeller", "whisper"))
    for d in dosyalar:
        x, sr = asr.oku_wav(d)
        metin, lp = t.yaz(x, sr)
        f, ys = perde(x, sr)
        print(f"{os.path.basename(d):28s} {len(x)/sr:5.2f}s f0 {f:5.0f} Hz yayilim {ys:4.1f} yt  lp {lp:6.3f}  | {metin}")
