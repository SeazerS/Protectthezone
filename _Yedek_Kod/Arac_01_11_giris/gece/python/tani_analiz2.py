import sys, csv, collections
import numpy as np

kok = sys.argv[1]
for harita in sys.argv[2:]:
    rows = list(csv.DictReader(open(f"{kok}/{harita}/kayit.csv"), delimiter=";"))
    by = collections.defaultdict(list)
    for r in rows:
        by[int(r["i"])].append(r)
    print(f"===== {harita}  aktor={len(by)}")
    for i, rs in sorted(by.items()):
        t = np.array([float(r["t"]) for r in rs])
        d = np.array([float(r["dKok"]) for r in rs])
        x = np.array([float(r["x"]) for r in rs]); z = np.array([float(r["z"]) for r in rs])
        kal = np.array([float(r["kaldirma"]) for r in rs])
        sol = np.array([float(r["solHiz"]) for r in rs]); sag = np.array([float(r["sagHiz"]) for r in rs])
        solY = np.array([float(r["solY"]) for r in rs]); sagY = np.array([float(r["sagY"]) for r in rs])
        govde = np.array([float(r["govdeHiz"]) for r in rs])
        parca = [r["durum"].split("|") for r in rs]
        dur = [p[0] for p in parca]; hiz = np.array([float(p[1]) for p in parca]); bay = [p[2] for p in parca]; sik = np.array([float(p[3]) for p in parca])
        med = np.array([np.median(d[max(0, k - 5):k + 6]) for k in range(len(d))])
        sic = [(t[k], d[k], med[k]) for k in range(2, len(d)) if d[k] > 0.12 and d[k] > 3 * med[k] + 0.05 and "O" not in bay[k]]
        bas = np.where(solY < sagY, sol, sag)
        yuru = [k for k in range(10, len(d)) if dur[k] in ("Walk", "Run") and govde[k] > 0.2 and "V" not in bay[k] and "O" not in bay[k]]
        kayma = np.median(bas[yuru]) if yuru else float("nan")
        gv = np.median(govde[yuru]) if yuru else float("nan")
        varis = next((t[k] for k in range(len(t)) if "V" in bay[k]), None)
        olum = next((t[k] for k in range(len(t)) if "O" in bay[k]), None)
        print(f"[{i:2d}] {rs[0]['ad'][:20]:20s} bas=({x[0]:6.1f},{z[0]:6.1f}) t12=({x[min(len(x)-1,360)]:6.1f},{z[min(len(z)-1,360)]:6.1f}) son=({x[-1]:6.1f},{z[-1]:6.1f}) govde~{gv:.2f} ayak~{kayma:.2f} kokHiz~{np.median(hiz[10:]):.2f} sik_min={sik.min():.2f} kald={kal.min():+.2f}/{kal.max():+.2f} varis={varis} olum={olum} sicrama={len(sic)}")
        for s in sic[:4]:
            print(f"      t={s[0]:.2f} adim={s[1]:.3f} komsu={s[2]:.3f}")
