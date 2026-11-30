# Her .cs icin: meta guid'i sahne/prefab/asset'lerde geciyor mu, sinif adi baska .cs'lerde geciyor mu
import os, re, sys
kok = sys.argv[1]
assets = os.path.join(kok, "Assets")
cslar = []
yaml_dosyalar = []
for d, _, fs in os.walk(assets):
    for f in fs:
        p = os.path.join(d, f)
        if f.endswith(".cs"):
            cslar.append(p)
        elif f.endswith((".unity", ".prefab", ".asset", ".controller", ".mat", ".playable", ".overrideController")):
            yaml_dosyalar.append(p)
ps = os.path.join(kok, "ProjectSettings")
for f in os.listdir(ps):
    yaml_dosyalar.append(os.path.join(ps, f))

guid_re = re.compile(r"guid: ([0-9a-f]{32})")
kullanilan_guid = set()
for p in yaml_dosyalar:
    try:
        with open(p, "r", encoding="utf-8", errors="ignore") as fh:
            for m in guid_re.finditer(fh.read()):
                kullanilan_guid.add(m.group(1))
    except Exception:
        pass

kaynak = {}
for p in cslar:
    with open(p, "r", encoding="utf-8", errors="ignore") as fh:
        kaynak[p] = fh.read()

def siniflar(txt):
    return re.findall(r"\b(?:class|struct|enum|interface)\s+([A-Za-z_][A-Za-z0-9_]*)", txt)

sonuc = []
for p in cslar:
    if os.sep + "Editor" + os.sep in p:
        continue
    meta = p + ".meta"
    guid = None
    if os.path.exists(meta):
        m = guid_re.search(open(meta, encoding="utf-8", errors="ignore").read())
        guid = m.group(1) if m else None
    sahnede = guid in kullanilan_guid
    adlar = siniflar(kaynak[p])
    kodda = False
    for ad in adlar:
        r = re.compile(r"\b" + re.escape(ad) + r"\b")
        for q, t in kaynak.items():
            if q == p:
                continue
            if r.search(t):
                kodda = True
                break
        if kodda:
            break
    if not sahnede and not kodda:
        sonuc.append(os.path.relpath(p, kok) + "  siniflar=" + ",".join(adlar[:4]))
print("\n".join(sorted(sonuc)))
print("TOPLAM", len(sonuc))
