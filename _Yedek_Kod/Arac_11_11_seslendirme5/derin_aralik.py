# perde hareketi carpani taramasi (efektsiz): python derin_aralik.py <aday> <rapor.json> <karakter> <medyan> <formant> <carpan ...>
import json, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import drama, derin

aday, rapor = sys.argv[1], json.load(open(sys.argv[2], encoding="utf-8"))
kar, med, fo, carpanlar = sys.argv[3], float(sys.argv[4]), float(sys.argv[5]), [float(c) for c in sys.argv[6:]]
sat = {c: [] for c in carpanlar}
ham = []
for ad, r in rapor.items():
    if r["karakter"] != kar: continue
    x, sr = drama.oku(os.path.join(aday, ad, f"{ad}__{r['secilen']}.wav"))
    h = drama.harf_sayisi(r["metin"])
    a = drama.olc(x, sr, h); ham.append(a)
    satir = [f"{ad:18s} ham {a['f0_aralik_st']:5.1f}/{a['yon_degisim_sn']:.1f}"]
    for c in carpanlar:
        try:
            b = drama.olc(derin.derin(x, sr, med, fo, c), sr, h)
        except Exception as e:
            satir.append(f"x{c}: HATA {str(e)[:40]}"); continue
        sat[c].append(b); satir.append(f"x{c}: {b['f0_med']:3d}Hz {b['f0_aralik_st']:5.1f}/{b['yon_degisim_sn']:.1f}")
    print(" | ".join(satir))
print("ORT ham aralik %.1f yon/sn %.2f" % (np.mean([a["f0_aralik_st"] for a in ham]), np.mean([a["yon_degisim_sn"] for a in ham])))
for c in carpanlar:
    print("ORT x%s aralik %.1f yon/sn %.2f f0 %.0f" % (c, np.mean([b["f0_aralik_st"] for b in sat[c]]), np.mean([b["yon_degisim_sn"] for b in sat[c]]), np.median([b["f0_med"] for b in sat[c]])))
