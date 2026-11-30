# Prefab / sahne YAML'inden bir nesnenin alt agacini (ad, yerel konum, bilesenler) basar. Kullanim: python -I agac.py <kok> <dosya> <nesne adi> [derinlik]
import sys, os, re

kok, dosya, hedef = sys.argv[1], sys.argv[2], sys.argv[3]
azami = int(sys.argv[4]) if len(sys.argv) > 4 else 12
guid_ad = {}
for r, _, ds in os.walk(os.path.join(kok, 'Assets')):
    for d in ds:
        if d.endswith('.cs.meta'):
            g = re.search(r'guid: (\w+)', open(os.path.join(r, d), encoding='utf-8', errors='replace').read(400))
            if g: guid_ad[g.group(1)] = d[:-8]
t = open(os.path.join(kok, dosya), encoding='utf-8', errors='replace').read()
bl = {}
for m in re.finditer(r'--- !u!(\d+) &(-?\d+)( stripped)?[^\n]*\n(.*?)(?=\n--- !u!|\Z)', t, re.S):
    bl[m.group(2)] = (m.group(1), m.group(4), bool(m.group(3)))
TUR = {'4': 'Transform', '65': 'BoxCollider', '135': 'SphereCollider', '136': 'CapsuleCollider', '64': 'MeshCollider', '54': 'Rigidbody',
       '95': 'Animator', '23': 'MeshRenderer', '33': 'MeshFilter', '82': 'AudioSource', '137': 'SkinnedMeshRenderer', '198': 'ParticleSystem', '108': 'Light'}
go_of_tr = {}
tr = {}
for k, (tur, g, s) in bl.items():
    if tur in ('4', '224'):
        go = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', g)
        father = re.search(r'm_Father: \{fileID: (-?\d+)\}', g)
        kids = re.findall(r'- \{fileID: (-?\d+)\}', g.split('m_Children:')[1].split('m_Father')[0]) if 'm_Children:' in g else []
        pos = re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', g)
        rot = re.search(r'm_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}', g)
        sc = re.search(r'm_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', g)
        tr[k] = (go.group(1) if go else None, father.group(1) if father else None, kids,
                 pos.groups() if pos else None, rot.groups() if rot else None, sc.groups() if sc else None)
        if go: go_of_tr[go.group(1)] = k

def ad(goid):
    b = bl.get(goid)
    if not b: return '?'
    m = re.search(r'm_Name: (.*)', b[1])
    return m.group(1) if m else '?'

def bilesenler(goid):
    b = bl.get(goid)
    if not b: return ''
    out = []
    for c in re.findall(r'component: \{fileID: (-?\d+)\}', b[1]):
        ct, cg, cs = bl.get(c, ('?', '', False))
        if ct == '114':
            sg = re.search(r'm_Script: \{fileID: \d+, guid: (\w+)', cg)
            out.append(guid_ad.get(sg.group(1), '?') if sg else 'MB?')
        elif ct not in ('4', '224'):
            out.append(TUR.get(ct, ct))
    return ', '.join(out)

def yaz(trid, derinlik):
    if derinlik > azami: return
    goid, father, kids, pos, rot, sc = tr[trid]
    p = ' '.join('%.3f' % float(v) for v in pos) if pos else '?'
    s = ''
    if sc and any(abs(float(v) - 1) > 1e-4 for v in sc): s = ' olcek(' + ' '.join('%.3f' % float(v) for v in sc) + ')'
    print('  ' * derinlik + ad(goid) + '  [' + p + ']' + s + '  {' + bilesenler(goid) + '}')
    for c in kids:
        if c in tr: yaz(c, derinlik + 1)

bulundu = False
for trid, (goid, father, kids, pos, rot, sc) in tr.items():
    if goid and ad(goid) == hedef:
        bulundu = True
        yaz(trid, 0)
if not bulundu: print('bulunamadi:', hedef, ' | adlar:', sorted(set(ad(g) for g in go_of_tr))[:80])
