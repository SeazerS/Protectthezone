import sys, csv, collections
import numpy as np

for harita in sys.argv[1:]:
    rows = list(csv.DictReader(open(f"X:/giris/tani/{harita}/kayit.csv"), delimiter=";"))
    by = collections.defaultdict(list)
    for r in rows:
        by[int(r["i"])].append(r)
    print(f"===== {harita}  aktor={len(by)} satir={len(rows)}")
    for i, rs in sorted(by.items()):
        t = np.array([float(r["t"]) for r in rs])
        d = np.array([float(r["dKok"]) for r in rs])
        dy = np.diff(np.array([float(r["y"]) for r in rs]), prepend=float(rs[0]["y"]))
        kal = np.array([float(r["kaldirma"]) for r in rs])
        govde = np.array([float(r["govdeHiz"]) for r in rs])
        sol = np.array([float(r["solHiz"]) for r in rs]); sag = np.array([float(r["sagHiz"]) for r in rs])
        solY = np.array([float(r["solY"]) for r in rs]); sagY = np.array([float(r["sagY"]) for r in rs])
        ah = np.array([float(r["animHiz"]) for r in rs])
        dur = [r["durum"] for r in rs]
        # sicrama: adim, komsu adimlarin medyaninin 3 kati ve 0.15 m ustu
        med = np.array([np.median(d[max(0, k - 5):k + 6]) for k in range(len(d))])
        sic = [(t[k], d[k], med[k], dy[k]) for k in range(1, len(d)) if d[k] > 0.15 and d[k] > 3 * med[k] + 0.05]
        # ayak kaymasi: yere basan ayak (alcak olan) yatay hizi / govde hizi, yururken
        bas = np.where(solY < sagY, sol, sag)
        yuru = [k for k in range(5, len(d)) if dur[k] == "Walk" and govde[k] > 0.3]
        kayma = np.median(bas[yuru]) if yuru else float("nan")
        gv = np.median(govde[yuru]) if yuru else float("nan")
        print(f"[{i:2d}] {rs[0]['ad'][:22]:22s} sicrama={len(sic):3d} kaldirma[min/max]={kal.min():+.2f}/{kal.max():+.2f} govde~{gv:.2f} basanAyak~{kayma:.2f} animHiz~{np.median(ah):.2f}")
        for s in sic[:6]:
            print(f"      t={s[0]:.2f} adim={s[1]:.3f} komsu={s[2]:.3f} dy={s[3]:+.3f}")
