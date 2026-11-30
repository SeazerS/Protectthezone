# street_lamp SokakLambasi: parlayan renderer'in malzemeleri ve parlayanSira
import re, sys, os, glob
kok, guid, sahne = sys.argv[1], sys.argv[2], sys.argv[3]
guid_ad = {}
for p in glob.glob(os.path.join(kok, "Assets", "**", "*.mat.meta"), recursive=True):
    m = re.search(r"guid: (\w+)", open(p, encoding="utf-8", errors="ignore").read())
    if m: guid_ad[m.group(1)] = os.path.basename(p)[:-5]
t = open(sahne, encoding="utf-8", errors="ignore").read()
bl = t.split("\n--- !u!")
idx = {}
for b in bl:
    m = re.match(r"(\d+) &(\d+)", b)
    if m: idx[m.group(2)] = b
say = 0
for b in bl:
    if not b.startswith("114 &") or guid not in b: continue
    pm = re.search(r"parlayanlar:(.*?)\n  parlayanSira:(.*?)\n  parlamaRengi", b, re.S)
    if not pm: continue
    ids = re.findall(r"fileID: (\d+)", pm.group(1))
    sira = pm.group(2).strip()
    for i in ids:
        r = idx.get(i)
        if r is None: print("renderer bulunamadi", i, "(prefab ici)"); continue
        mats = re.findall(r"- \{fileID: \d+, guid: (\w+)", re.search(r"m_Materials:(.*?)\n  m_", r, re.S).group(1)) if "m_Materials" in r else []
        go = re.search(r"m_GameObject: \{fileID: (\d+)\}", r).group(1)
        ad = re.search(r"m_Name: (.*)", idx.get(go, "m_Name: ?")).group(1)
        print(ad, "| sira", sira, "| malzemeler", [guid_ad.get(g, g[:8]) for g in mats])
    say += 1
    if say > 6: break
