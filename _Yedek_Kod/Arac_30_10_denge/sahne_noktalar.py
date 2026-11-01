# Sahne YAML'indan GameManager'in dogma / saldiri / kutu noktalarinin dunya konumlarini cikarir.
# Kullanim: sahne_noktalar.py <sahne.unity>
import re, sys, math

yol = sys.argv[1]
metin = open(yol, encoding='utf-8', errors='replace').read()
bloklar = re.split(r'^--- !u!(\d+) &(\d+)', metin, flags=re.M)
# bloklar: [onsoz, tip, id, govde, tip, id, govde, ...]
go = {}       # gameobject id -> name
tr = {}       # transform id -> dict(go, father, pos, rot, scale)
go2tr = {}
mono = []     # (id, govde)
for i in range(1, len(bloklar), 3):
    tip, oid, govde = int(bloklar[i]), bloklar[i + 1], bloklar[i + 2]
    if tip == 1:
        m = re.search(r'^  m_Name: (.*)$', govde, re.M)
        go[oid] = m.group(1).strip() if m else '?'
    elif tip == 4:
        gm_ = re.search(r'm_GameObject: \{fileID: (\d+)\}', govde)
        p = re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', govde)
        if gm_ is None or p is None:
            continue   # stripped (prefab ornegi) transform
        g = gm_.group(1)
        f = re.search(r'm_Father: \{fileID: (\d+)\}', govde).group(1)
        r = re.search(r'm_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}', govde)
        s = re.search(r'm_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', govde)
        tr[oid] = dict(go=g, father=f, pos=[float(v) for v in p.groups()], rot=[float(v) for v in r.groups()], scale=[float(v) for v in s.groups()])
        go2tr[g] = oid
    elif tip == 114:
        mono.append((oid, govde))


def qmul(a, b):
    x1, y1, z1, w1 = a; x2, y2, z2, w2 = b
    return [w1 * x2 + x1 * w2 + y1 * z2 - z1 * y2, w1 * y2 - x1 * z2 + y1 * w2 + z1 * x2,
            w1 * z2 + x1 * y2 - y1 * x2 + z1 * w2, w1 * w2 - x1 * x2 - y1 * y2 - z1 * z2]


def qrot(q, v):
    x, y, z, w = q
    qv = [v[0], v[1], v[2], 0.0]
    r = qmul(qmul(q, qv), [-x, -y, -z, w])
    return r[:3]


def dunya(tid):
    t = tr[tid]
    pos, rot, sc = list(t['pos']), list(t['rot']), list(t['scale'])
    f = t['father']
    while f != '0' and f in tr:
        p = tr[f]
        pos = [pos[i] * p['scale'][i] for i in range(3)]
        pos = qrot(p['rot'], pos)
        pos = [pos[i] + p['pos'][i] for i in range(3)]
        rot = qmul(p['rot'], rot)
        f = p['father']
    return pos


def liste(govde, alan):
    m = re.search(r'^  ' + alan + r':\n((?:  - \{fileID: \d+\}\n)+)', govde, re.M)
    if not m:
        return []
    return re.findall(r'fileID: (\d+)', m.group(1))


for oid, govde in mono:
    if 'EnemySpawnPoint:' in govde and 'EnemyAttackPoint:' in govde:
        print('GameManager', oid)
        for alan in ('EnemySpawnPoint', 'EnemyAttackPoint'):
            for g in liste(govde, alan):
                if g in go2tr:
                    p = dunya(go2tr[g])
                    print(f'  {alan} {go.get(g, "?")} ({p[0]:.1f}, {p[1]:.1f}, {p[2]:.1f})')
                else:
                    print(f'  {alan} fileID {g}: sahnede dogrudan GameObject degil (prefab ornegi?)')
    for alan in ('Point', 'HealBoxPoint', 'GranateBoxPoint'):
        if re.search(r'^  ' + alan + r':\n  - \{fileID', govde, re.M) and ('OlusanObje' in govde or 'HealBox:' in govde or 'GranateBox:' in govde):
            print(alan, oid)
            for g in liste(govde, alan):
                if g in go2tr:
                    p = dunya(go2tr[g])
                    print(f'  {go.get(g, "?")} ({p[0]:.1f}, {p[1]:.1f}, {p[2]:.1f})')
# oyuncu
for g, ad in go.items():
    if ad in ('PlayerCapsule', 'Player', 'Capsule') and g in go2tr:
        p = dunya(go2tr[g])
        print(f'Oyuncu {ad} ({p[0]:.1f}, {p[1]:.1f}, {p[2]:.1f})')
