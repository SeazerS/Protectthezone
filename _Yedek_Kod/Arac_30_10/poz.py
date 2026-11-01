# BombaKollari poz tablosu -> JsonUtility JSON (onizleme) ve C# dizi kodu. Kullanim: poz.py <cikti.json> [cs]
# Kamera uzayi (metre): x sag, y yukari, z ileri. Gorunur alan (FOV 40, 16:9): |x/z| < 0.647, |y/z| < 0.364.
import json, sys

# t, dur, sag(bilek ucu), sagDirsek, sagBilek(burulma, bukme, sapma), sol, solDirsek, solBilek, govde, govdeAci
P = [
    (0.00, False, (0.22, -0.42, 0.36), (1, -1, -0.2), (0, 0, 0),   (-0.05, -0.40, 0.34), (-1, -1, 0), (0, 0, 0),   (0, 0, 0), (0, 0, 0)),
    (0.18, True,  (0.16, -0.135, 0.42), (1, -1, -0.2), (0, 0, 0),  (-0.04, -0.12, 0.45), (-1, -1, 0), (0, 0, 0),   (0, 0, 0), (0, 0, 0)),
    (0.30, False, (0.17, -0.13, 0.42), (1, -1, -0.3), (0, 0, 0),   (-0.16, -0.16, 0.42), (-1, -1, 0), (-60, 0, 0), (0, 0, 0), (0, 0, 0)),
    (0.40, False, (0.27, -0.11, 0.37), (1, -0.8, -0.4), (0, 0, 0), (-0.11, -0.14, 0.52), (-1, -1, 0), (-70, 0, 0), (0.005, 0, -0.01), (0, 3, -1)),
    (0.50, True,  (0.30, -0.01, 0.31), (1, -0.6, -0.5), (0, 0, 0), (-0.08, -0.12, 0.58), (-1, -1, 0), (-70, 0, 0), (0.01, 0, -0.02), (0, 5, -2)),
    (0.585, False,(0.16, -0.01, 0.52), (0.8, -1, -0.2), (0, 0, 0), (-0.12, -0.20, 0.50), (-1, -1, 0), (0, 0, 0),   (0, 0, 0.01), (0, 0, 0)),
    (0.64, False, (0.04, -0.10, 0.60), (0.5, -1, 0), (0, 0, 0),    (-0.16, -0.30, 0.42), (-1, -1, 0), (0, 0, 0),   (-0.01, -0.01, 0.02), (2, -5, 2)),
    (0.80, False, (-0.02, -0.33, 0.48), (0.3, -1, 0), (0, 0, 0),   (-0.12, -0.45, 0.36), (-1, -1, 0), (0, 0, 0),   (0, -0.01, 0.01), (1, -3, 1)),
    (1.00, False, (0.12, -0.48, 0.38), (1, -1, 0), (0, 0, 0),      (-0.06, -0.46, 0.34), (-1, -1, 0), (0, 0, 0),   (0, 0, 0), (0, 0, 0)),
]

V = lambda v: {"x": v[0], "y": v[1], "z": v[2]}
ad = ["sag", "sagDirsek", "sagBilek", "sol", "solDirsek", "solBilek", "govde", "govdeAci"]
pozlar = []
for p in P:
    d = {"t": p[0], "dur": p[1]}
    for i, a in enumerate(ad):
        d[a] = V(p[2 + i])
    pozlar.append(d)
json.dump({"pozlar": pozlar}, open(sys.argv[1], "w"), indent=1)

if len(sys.argv) > 2:
    f = lambda v: "new Vector3(%sf, %sf, %sf)" % tuple(("%g" % c) for c in v)
    for p in P:
        parca = ["t = %gf" % p[0]] + (["dur = true"] if p[1] else [])
        for i, a in enumerate(ad):
            if any(p[2 + i]) or a in ("sag", "sol", "sagDirsek", "solDirsek"):
                parca.append("%s = %s" % (a, f(p[2 + i])))
        print("        new Poz { " + ", ".join(parca) + " },")
