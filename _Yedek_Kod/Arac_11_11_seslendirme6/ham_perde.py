import json, os, sys
import numpy as np
sys.stdout.reconfigure(encoding="utf-8")
r = json.load(open(os.path.join(sys.argv[1], "rapor.json"), encoding="utf-8"))
for k in ("spiker", "komuta"):
    f = [(ad, x["ham"]["drama"]["f0_med"], x["ham"]["vurgu"]["tepe_std_db"], x["ham"]["drama"]["f0_aralik_st"], x["ham"]["drama"]["konusma_sure"]) for ad, x in r.items() if x["karakter"] == k and ad != "kafadan"]
    print(k, "ham perde medyani:", " ".join(f"{a}:{h}" for a, h, *_ in f))
    print(f"   ORT ham: f0 {np.mean([q[1] for q in f]):.0f} Hz (medyan {np.median([q[1] for q in f]):.0f}), tepe_std {np.mean([q[2] for q in f]):.2f} dB, aralik {np.mean([q[3] for q in f]):.1f} yt")