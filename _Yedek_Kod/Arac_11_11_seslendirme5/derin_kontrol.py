# secilen ham adaylarin derinlestirme oncesi / sonrasi perdesi (efektsiz): python derin_kontrol.py <aday klasoru> <rapor.json> [karakter]
import json, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import drama, derin, isle5

aday, rapor = sys.argv[1], json.load(open(sys.argv[2], encoding="utf-8"))
kar = sys.argv[3] if len(sys.argv) > 3 else "spiker"
for ad, r in rapor.items():
    if r["karakter"] != kar: continue
    x, sr = drama.oku(os.path.join(aday, ad, f"{ad}__{r['secilen']}.wav"))
    med, fo, ar = isle5.DERIN[kar]
    y = derin.derin(x, sr, med, fo, ar)
    h = drama.harf_sayisi(r["metin"])
    a, b = drama.olc(x, sr, h), drama.olc(y, sr, h)
    print(f"{ad:18s} ham f0 {a['f0_med']:3d} aralik {a['f0_aralik_st']:5.1f} yon/sn {a['yon_degisim_sn']:.2f} | derin f0 {b['f0_med']:3d} aralik {b['f0_aralik_st']:5.1f} yon/sn {b['yon_degisim_sn']:.2f} | sure {a['sure']} -> {b['sure']}")
