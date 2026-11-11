import json, glob, os, sys
sys.stdout.reconfigure(encoding="utf-8")
kok = sys.argv[1]
top = dogru = 0
for d in sorted(glob.glob(os.path.join(kok, "*", "olcum.json"))):
    o = json.load(open(d, encoding="utf-8")); ad = os.path.basename(os.path.dirname(d))
    n0 = sum(1 for r in o.values() if r["hata"] == 0)
    top += len(o); dogru += n0
    en = max((r["puan"] for r in o.values() if r["hata"] == 0), default=None)
    print(f"{ad:18s} hatasiz {n0:2d}/{len(o):2d}  en iyi vurgu puani {en if en is not None else '-'}")
print(f"TOPLAM hatasiz {dogru}/{top}")
