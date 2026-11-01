# Sahnedeki prefab orneklerinin (verilen guid) DUNYA konumunu yazar (ust nesne zinciri dahil).
# Kullanim: prefab_ornek_konum.py <sahne> <guid>
import re, sys
metin = open(sys.argv[1], encoding='utf-8', errors='replace').read()
guid = sys.argv[2]
tr = {}
for m in re.finditer(r'^--- !u!4 &(\d+)\n(.*?)(?=^--- !u!)', metin, re.M | re.S):
    govde = m.group(2)
    p = re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', govde)
    if p is None:
        continue
    f = re.search(r'm_Father: \{fileID: (\d+)\}', govde).group(1)
    r = re.search(r'm_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}', govde)
    s = re.search(r'm_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', govde)
    tr[m.group(1)] = dict(father=f, pos=[float(v) for v in p.groups()], rot=[float(v) for v in r.groups()], scale=[float(v) for v in s.groups()])


def qmul(a, b):
    x1, y1, z1, w1 = a; x2, y2, z2, w2 = b
    return [w1 * x2 + x1 * w2 + y1 * z2 - z1 * y2, w1 * y2 - x1 * z2 + y1 * w2 + z1 * x2,
            w1 * z2 + x1 * y2 - y1 * x2 + z1 * w2, w1 * w2 - x1 * x2 - y1 * y2 - z1 * z2]


def qrot(q, v):
    x, y, z, w = q
    r = qmul(qmul(q, [v[0], v[1], v[2], 0.0]), [-x, -y, -z, w])
    return r[:3]


def dunya(pos, f):
    while f != '0' and f in tr:
        p = tr[f]
        pos = [pos[i] * p['scale'][i] for i in range(3)]
        pos = qrot(p['rot'], pos)
        pos = [pos[i] + p['pos'][i] for i in range(3)]
        f = p['father']
    return pos


for m in re.finditer(r'^--- !u!1001 &(\d+)\n(.*?)(?=^--- !u!)', metin, re.M | re.S):
    govde = m.group(2)
    if guid not in govde:
        continue
    konum = {'x': 0.0, 'y': 0.0, 'z': 0.0}
    ad = '?'
    for d in re.finditer(r'propertyPath: (m_LocalPosition\.[xyz]|m_Name)\n\s+value: ([^\n]*)', govde):
        if d.group(1) == 'm_Name':
            ad = d.group(2).strip()
        else:
            konum[d.group(1)[-1]] = float(d.group(2))
    ust = re.search(r'm_TransformParent: \{fileID: (\d+)\}', govde)
    f = ust.group(1) if ust else '0'
    w = dunya([konum['x'], konum['y'], konum['z']], f)
    print(m.group(1), ad, 'yerel', konum, 'dunya', [round(v, 1) for v in w])
