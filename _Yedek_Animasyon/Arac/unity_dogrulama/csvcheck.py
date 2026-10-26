"""Unity'nin gercek Animator ciktisindan (CSV, kamera uzayi mm) kare-basi sicrama ve genlik karsilastirmasi."""
import csv
import math
import sys

D = sys.argv[1]
jobs = sys.argv[2:] or ["ak_idle", "ak_reload", "po_idle", "po_fire", "po_reload"]


def load(path):
    rows = list(csv.reader(open(path, encoding="utf-8")))
    head, data = rows[0], rows[1:]
    nodes = [h[:-2] for h in head[3::3]]
    out = []
    for r in data:
        t = float(r[0])
        pts = [tuple(float(x) for x in r[3 + 3 * i: 6 + 3 * i]) for i in range(len(nodes))]
        out.append((t, r[1], float(r[2]), pts))
    return nodes, out


def dist(a, b):
    return math.sqrt(sum((x - y) ** 2 for x, y in zip(a, b)))


for j in jobs:
    print("=" * 100)
    print(j)
    res = {}
    for tag in ("orig", "new"):
        nodes, data = load("%s/%s_%s.csv" % (D, j, tag))
        res[tag] = (nodes, data)
    nodes = res["orig"][0]
    for ni, n in enumerate(nodes):
        line = "  %-38s" % n.split("/")[-1]
        for tag in ("orig", "new"):
            data = res[tag][1]
            steps = [(dist(data[i][3][ni], data[i - 1][3][ni]), data[i][0], data[i][1]) for i in range(1, len(data))]
            steps.sort(reverse=True)
            p0 = data[0][3][ni]
            ext = max(dist(d[3][ni], p0) for d in data)
            top = steps[0]
            line += "  %s: en buyuk kare-adimi %6.1f mm @%.3f[%s], sapma %6.1f mm |" % (tag, top[0], top[1], top[2], ext)
        print(line)
