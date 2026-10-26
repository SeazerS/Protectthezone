"""python traj.py <dir> <job> <t0> <t1> <dugum_index> - orijinal/yeni yorungeyi yan yana yazar (kamera uzayi mm, ilk konuma gore)."""
import csv
import sys

D, job, t0, t1, ni = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4]), int(sys.argv[5])
rows = {}
for tag in ("orig", "new"):
    r = list(csv.reader(open("%s/%s_%s.csv" % (D, job, tag), encoding="utf-8")))
    rows[tag] = [(float(x[0]), x[1], [float(v) for v in x[3 + 3 * ni: 6 + 3 * ni]]) for x in r[1:]]
base = {tag: rows[tag][0][2] for tag in rows}
print(" t      durum(o/n)          ORIJINAL dy dz (mm)      YENI dy dz (mm)")
for (to, so, po), (tn, sn, pn) in zip(rows["orig"], rows["new"]):
    if t0 <= to <= t1:
        print("%.3f  %-10s/%-10s   %7.1f %7.1f        %7.1f %7.1f" % (to, so[:10], sn[:10], po[1] - base["orig"][1], po[2] - base["orig"][2], pn[1] - base["new"][1], pn[2] - base["new"][2]))
