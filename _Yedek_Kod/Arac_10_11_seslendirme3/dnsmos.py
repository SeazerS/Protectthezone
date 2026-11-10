# DNSMOS P.835 (Microsoft DNS-Challenge, sig_bak_ovr.onnx): konusma sinyali kalitesi (SIG), arka plan (BAK), genel (OVRL), 1-5.
# dnsmos_local.py'deki on isleme + kisisel olmayan polinom. Turler arasi karsilastirma icin (robotik / metalik bozulma SIG'i dusurur).
# kullanim: python -I dnsmos.py <etiket> <wav ...>   -> ortalamalar. ses calmaz.
import os, sys
import numpy as np
import onnxruntime as ort
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr

KOK = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "modeller", "dnsmos")
_s = None


def puan(x, sr):
    global _s
    if _s is None: _s = ort.InferenceSession(os.path.join(KOK, "sig_bak_ovr.onnx"), providers=["CPUExecutionProvider"])
    x = asr.ornekle(np.asarray(x, dtype=np.float64), sr, 16000)
    n = int(9.01 * 16000)
    while len(x) < n: x = np.append(x, x)
    hops = int(np.floor(len(x) / 16000) - 9.01) + 1
    s = []
    for i in range(hops):
        seg = x[i * 16000:i * 16000 + n]
        if len(seg) < n: continue
        s.append(_s.run(None, {"input_1": seg.astype(np.float32)[None]})[0][0])
    sig, bak, ovr = np.mean(s, axis=0)
    p_ovr = np.poly1d([-0.06766283, 1.11546468, 0.04602535])
    p_sig = np.poly1d([-0.08397278, 1.22083953, 0.0052439])
    p_bak = np.poly1d([-0.13166888, 1.60915514, -0.39604546])
    return float(p_sig(sig)), float(p_bak(bak)), float(p_ovr(ovr))


if __name__ == "__main__":
    sys.stdout.reconfigure(encoding="utf-8")
    etiket = sys.argv[1]
    P = []
    for yol in sys.argv[2:]:
        x, sr = asr.oku_wav(yol)
        P.append(puan(x, sr))
    P = np.array(P)
    print(f"{etiket:34s} n={len(P):2d}  SIG {P[:,0].mean():.2f}  BAK {P[:,1].mean():.2f}  OVRL {P[:,2].mean():.2f}   (SIG en dusuk {P[:,0].min():.2f})")
