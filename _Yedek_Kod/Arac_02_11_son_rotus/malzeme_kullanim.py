import os, re, sys

kok = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone\Assets"
# builtin Standard = fileID 46 guid 0000000000000000f000000000000000 ; legacy shaders = other fileIDs with same guid
std = {}
for d, _, fs in os.walk(kok):
    for f in fs:
        if not f.endswith(".mat"):
            continue
        p = os.path.join(d, f)
        try:
            t = open(p, encoding="utf-8", errors="ignore").read()
        except Exception:
            continue
        m = re.search(r"m_Shader: \{fileID: (-?\d+), guid: ([0-9a-f]{32})", t)
        if not m:
            continue
        fid, g = m.group(1), m.group(2)
        if g == "0000000000000000f000000000000000" and fid != "4" and fid != "6" and fid != "7":  # Standard(46) / Legacy
            mp = p + ".meta"
            if os.path.exists(mp):
                mg = re.search(r"guid: ([0-9a-f]{32})", open(mp, encoding="utf-8", errors="ignore").read())
                if mg:
                    std[mg.group(1)] = (os.path.relpath(p, kok), fid)

print("builtin shader malzeme sayisi:", len(std))
# used by scenes / prefabs (reachable from scenes approximated: scenes + all prefabs + fbx (model importer materials ignored))
kullanilan = {}
hedefler = []
for d, _, fs in os.walk(kok):
    for f in fs:
        if f.endswith((".unity", ".prefab")):
            hedefler.append(os.path.join(d, f))
for p in hedefler:
    t = open(p, encoding="utf-8", errors="ignore").read()
    for g in std:
        if g in t:
            kullanilan.setdefault(g, []).append(os.path.relpath(p, kok))
print("sahne/prefab icinde gecen:", len(kullanilan))
for g, yerler in sorted(kullanilan.items(), key=lambda x: std[x[0]][0]):
    print(f"  {std[g][0]} (fileID {std[g][1]}) <- {', '.join(sorted(set(yerler))[:6])}")

# RocketTrailParticle
for d, _, fs in os.walk(kok):
    for f in fs:
        if f == "RocketTrailParticle.mat.meta":
            g = re.search(r"guid: ([0-9a-f]{32})", open(os.path.join(d, f)).read()).group(1)
            print("RocketTrailParticle guid", g)
            for p in hedefler:
                if g in open(p, encoding="utf-8", errors="ignore").read():
                    print("   kullanan:", os.path.relpath(p, kok))
