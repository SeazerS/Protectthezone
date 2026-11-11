import json, sys
from collections import defaultdict
sys.stdout.reconfigure(encoding="utf-8")
R = json.load(open(sys.argv[1], encoding="utf-8"))
eski_kume = {R[e]["kume"] for e in ("9440291734787576132", "3490740693686601995") if e in R}
kume = defaultdict(list)
for k, r in R.items(): kume[r["kume"]].append((k, r))
print("kume sayisi", len(kume), "eski kumeler", eski_kume)
satir = []
for c, uyeler in kume.items():
    import statistics as s
    f0 = s.median([r["f0"] for _, r in uyeler if r["f0"]] or [0])
    ar = s.mean([r["aralik"] for _, r in uyeler]); vu = s.mean([r["vurgu"] for _, r in uyeler]); en = s.mean([r["enerji"] for _, r in uyeler])
    te = s.mean([r["temiz"] for _, r in uyeler]); es = max(r["eskiye_benzer"] for _, r in uyeler); yon = s.mean([r["yon"] for _, r in uyeler])
    satir.append((c, len(uyeler), f0, ar, vu, en, te, es, yon))
print(f"{'kume':>4} {'n':>3} {'f0':>5} {'aralik':>6} {'vurgu':>5} {'enerji':>6} {'temiz':>5} {'eskiye':>6} {'yon':>4}")
for c, n, f0, ar, vu, en, te, es, yon in sorted(satir, key=lambda q: q[2]):
    isaret = " <- 5. tur" if c in eski_kume else ""
    print(f"{c:>4} {n:>3} {f0:>5.0f} {ar:>6.1f} {vu:>5.2f} {en:>6.1f} {te:>5.1f} {es:>6.2f} {yon:>4.2f}{isaret}")
