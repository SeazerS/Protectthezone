"""Sol elin sahnede (FOV 40, 16:9) gorunur olup olmadigi: ilk karelerde konum + ekran icinde mi."""
import csv
import math
import sys

D, job, t0, t1 = sys.argv[1], sys.argv[2], float(sys.argv[3]), float(sys.argv[4])
fov = float(sys.argv[5]) if len(sys.argv) > 5 else 40.0
ty = math.tan(math.radians(fov / 2))
tx = ty * 16 / 9
r = list(csv.reader(open("%s/%s.csv" % (D, job), encoding="utf-8")))
for row in r[1:]:
    t = float(row[0])
    if t0 <= t <= t1:
        out = ["%.3f %-12s" % (t, row[1][:12])]
        for ni, name in enumerate(["hand_l", "hand_r", "silah"]):
            x, y, z = [float(v) for v in row[3 + 3 * ni: 6 + 3 * ni]]
            inside = z > 0 and abs(x / z) < tx and abs(y / z) < ty
            out.append("%s (%6.0f,%6.0f,%6.0f) %s" % (name, x, y, z, "GORUNUR" if inside else "kadraj disi"))
        print("  ".join(out))
