# spiker (seri sunucusu) kliplerinin sureleri: ham / konusma / islenmis; tur3 ile karsilastirma; bir satirin uygun adaylari.
import json, os, sys
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
sys.stdout.reconfigure(encoding="utf-8")
R = json.load(open(os.path.join(B, "ses4", "son", "rapor.json"), encoding="utf-8"))
for ad, r in R.items():
    if r["karakter"] != "spiker": continue
    d = r["ham"]["drama"]
    print(f"{ad:18s} #{r['secilen']:>3} ham {r['ham']['sure']:.2f}s konusma {d['konusma_sure']:.2f}s hiz {d['hiz']} islenmis {r['sure']:.1f}s")
print("--- tur3 spiker:")
T = json.load(open(os.path.join(B, "ses3", "son3", "rapor.json"), encoding="utf-8"))
for ad, r in T.items():
    if r["karakter"] == "spiker": print(f"{ad:18s} ham {r['ham']['sure']:.2f}s islenmis {r['sure']:.1f}s")
for ad in sys.argv[1:]:
    print(f"--- {ad} uygun adaylar:")
    O = json.load(open(os.path.join(B, "ses4", "aday", ad, "olcum.json"), encoding="utf-8"))
    for n, r in sorted(O.items(), key=lambda kv: int(kv[0])):
        if r["hata"] == 0 and "sentez" in r:
            d = r["drama"]; print(f"  #{n:>3} sure {r['sure']:.2f} konusma {d['konusma_sure']:.2f} hiz {d['hiz']} aralik {d['f0_aralik_st']} yon {d['yon_degisim_sn']} enerji {d['enerji_aralik_db']} sentez {r['sentez']}")
