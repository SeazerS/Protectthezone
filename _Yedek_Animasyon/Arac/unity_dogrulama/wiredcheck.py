"""Kurulu controller ile alinan CSV'ler = override ile alinan 'new' CSV'lerle ayni mi? + dizi (seq) sicrama olcumu."""
import csv
import math
import sys

A, B = sys.argv[1], sys.argv[2]   # frames2 (override), frames3 (kurulu)


def load(p):
    r = list(csv.reader(open(p, encoding="utf-8")))
    return [[float(x) for x in row[3:]] for row in r[1:]], [row[1] for row in r[1:]], [float(row[0]) for row in r[1:]]


for j in ("ak_idle", "ak_reload", "po_idle", "po_fire", "po_reload"):
    a, _, _ = load("%s/%s_new.csv" % (A, j))
    b, _, _ = load("%s/%s_wired.csv" % (B, j))
    n = min(len(a), len(b))
    md = max(abs(x - y) for i in range(n) for x, y in zip(a[i], b[i]))
    print("%-10s  override'li 'new' ile kurulu controller arasi en buyuk fark: %.3f mm  (%d kare)" % (j, md, n))

print()
for j in ("po_seq_wired", "ak_seq_wired"):
    rows, st, ts = load("%s/%s.csv" % (B, j))
    print(j)
    for ni, name in enumerate(["hand_l", "hand_r", "silah"]):
        steps = []
        for i in range(1, len(rows)):
            p, q = rows[i][3 * ni:3 * ni + 3], rows[i - 1][3 * ni:3 * ni + 3]
            steps.append((math.dist(p, q), ts[i], st[i]))
        steps.sort(reverse=True)
        print("   %-7s en buyuk 3 kare-adimi: %s" % (name, "  ".join("%.1f mm @%.3f[%s]" % s for s in steps[:3])))
