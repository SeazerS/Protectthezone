import re, sys
from collections import Counter

old_p, new_p = sys.argv[1], sys.argv[2]


def load(p):
    text = open(p, encoding="utf-8").read()
    parts = re.split(r"^--- !u!(\d+) &(-?\d+)( stripped)?\s*$", text, flags=re.M)
    docs = {}
    for i in range(1, len(parts), 4):
        docs[parts[i + 1]] = (int(parts[i]), parts[i + 3])
    return text, docs


ot, od = load(old_p)
nt, nd = load(new_p)
print("belge sayisi: eski %d, yeni %d" % (len(od), len(nd)))
removed = [f for f in od if f not in nd]
added = [f for f in nd if f not in od]
changed = [f for f in od if f in nd and od[f][1] != nd[f][1]]
print("silinen:", len(removed), " eklenen:", len(added), " degisen:", len(changed))
print("degisen belge turleri:", Counter(od[f][0] for f in changed).most_common())
print("eklenen belge turleri:", Counter(nd[f][0] for f in added).most_common())
print("silinen belge turleri:", Counter(od[f][0] for f in removed).most_common())
# Canvas alt agaci disinda kalan degisiklikler: UI sinifi olmayanlari goster
UI = {224, 222, 223, 114, 1, 225}
other = [f for f in changed if od[f][0] not in UI]
print("UI-disi sinifta degisen belgeler:", [(f, od[f][0]) for f in other][:20])
# 114 (MonoBehaviour) degisenler: hangi scriptler
def script_of(body):
    m = re.search(r"m_Script: \{fileID: \d+, guid: (\w+)", body)
    return m.group(1) if m else None
print("degisen MonoBehaviour script guid'leri:", Counter(script_of(od[f][1]) for f in changed if od[f][0] == 114).most_common(10))
print("scene root/ayar belgeleri (RenderSettings/Lightmap vb.) degisti mi:", [(f, od[f][0]) for f in changed if od[f][0] in (104, 157, 108, 196, 1001)][:10])
