import json, os, sys, glob
import numpy as np
sys.path.insert(0, r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\ses6")
import drama, vurgu
sys.stdout.reconfigure(encoding="utf-8")
kok6 = sys.argv[1]; kok5 = sys.argv[2]
r6 = json.load(open(os.path.join(kok6, "rapor.json"), encoding="utf-8"))
def olc(yol):
    x, sr = drama.oku(yol)
    return drama.olc(x, sr), vurgu.olc(x, sr)
satir = []
for ad, r in r6.items():
    if ad == "kafadan": continue   # oyunda kafadan_b kullanilacak
    oyun_ad = "kafadan" if ad == "kafadan_b" else ad
    d6, v6 = olc(os.path.join(kok6, ad + ".wav"))
    y5 = os.path.join(kok5, oyun_ad + ".wav")
    d5, v5 = olc(y5) if os.path.exists(y5) else (None, None)
    sentez = r["ham"].get("sentez")
    satir.append((oyun_ad, r["karakter"], d6, v6, d5, v5, sentez, r.get("onnx", {}).get("hata"), r["islenmis"]["hata"]))
print(f"{'klip':18s} {'kar':6s} | 6.tur: f0  tepe_std aralik  sentez | 5.tur: f0 tepe_std aralik | whisper gpu/onnx")
for ad, k, d6, v6, d5, v5, s, oh, gh in satir:
    t5 = f"{d5['f0_med']:4d} {v5['tepe_std_db']:5.1f} {d5['f0_aralik_st']:6.1f}" if d5 else "   -"
    print(f"{ad:18s} {k:6s} | {d6['f0_med']:4d} {v6['tepe_std_db']:7.1f} {d6['f0_aralik_st']:6.1f}  {s if s is not None else '-':>6} | {t5} | {gh}/{oh}")
for k in ("spiker", "komuta"):
    a = [x for x in satir if x[1] == k]
    m6 = lambda f, g: np.mean([g(x) for x in a])
    print(f"ORT {k}: 6.tur f0 {m6(0, lambda x: x[2]['f0_med']):.0f} Hz, tepe_std {m6(0, lambda x: x[3]['tepe_std_db']):.2f} dB, aralik {m6(0, lambda x: x[2]['f0_aralik_st']):.1f} yt, sentez {np.mean([x[6] for x in a if x[6] is not None]):.3f}"
          + f" | 5.tur f0 {np.mean([x[4]['f0_med'] for x in a if x[4]]):.0f} Hz, tepe_std {np.mean([x[5]['tepe_std_db'] for x in a if x[5]]):.2f} dB, aralik {np.mean([x[4]['f0_aralik_st'] for x in a if x[4]]):.1f} yt")