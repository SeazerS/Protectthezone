import json, sys
sys.stdout.reconfigure(encoding="utf-8")
R = json.load(open(sys.argv[1], encoding="utf-8"))
aday = []
for k, r in R.items():
    if not (85 <= r["f0"] <= 128): continue
    if r["eskiye_benzer"] >= 0.78: continue
    if r["temiz"] < 30 or r["sure"] < 4.5: continue
    p = 1.0 * r["vurgu"] + 0.15 * r["aralik"] + 0.5 * r["yon"] + 0.03 * min(r["temiz"], 60) + 0.04 * r["enerji"]
    aday.append((p, k, r))
aday.sort(reverse=True)
print(f"uygun: {len(aday)}")
for p, k, r in aday[:22]:
    print(f"{p:5.2f} {k}  f0 {r['f0']:3d} aralik {r['aralik']:4.1f} vurgu {r['vurgu']:4.2f} yon {r['yon']:4.2f} enerji {r['enerji']:4.1f} temiz {r['temiz']:5.1f} eskiye {r['eskiye_benzer']:.2f} kume {r['kume']} sure {r['sure']} | {r['metin'][:60]}")
