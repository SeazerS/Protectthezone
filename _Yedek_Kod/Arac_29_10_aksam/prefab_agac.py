# Prefab hiyerarsisi: her nesnenin bilesen turleri (script adlariyla) + collider trigger durumu.
# Kullanim: python -I prefab_agac.py <kok> <prefab>
import sys, os, re

kok, dosya = sys.argv[1], sys.argv[2]
guid_ad = {}
for r, _, ds in os.walk(os.path.join(kok, 'Assets')):
    for d in ds:
        if d.endswith('.cs.meta') or d.endswith('.prefab.meta'):
            g = re.search(r'guid: (\w+)', open(os.path.join(r, d), encoding='utf-8', errors='replace').read(400))
            if g:
                guid_ad[g.group(1)] = d[:-5]
t = open(os.path.join(kok, dosya), encoding='utf-8', errors='replace').read()
bl = {}
for m in re.finditer(r'--- !u!(\d+) &(-?\d+)( stripped)?[^\n]*\n(.*?)(?=\n--- !u!|\Z)', t, re.S):
    bl[m.group(2)] = (m.group(1), m.group(4), bool(m.group(3)))
TUR = {'4': 'Transform', '65': 'BoxCollider', '135': 'SphereCollider', '136': 'CapsuleCollider', '64': 'MeshCollider',
       '54': 'Rigidbody', '95': 'Animator', '23': 'MeshRenderer', '33': 'MeshFilter', '82': 'AudioSource'}
for k, (tur, g, s) in bl.items():
    if tur == '1' and not s:
        ad = re.search(r'm_Name: (.*)', g).group(1)
        ozet = []
        for c in re.findall(r'component: \{fileID: (-?\d+)\}', g):
            ct, cg, cs = bl.get(c, ('?', '', False))
            if ct == '114':
                sg = re.search(r'm_Script: \{fileID: \d+, guid: (\w+)', cg)
                ozet.append(guid_ad.get(sg.group(1), '?') if sg else 'MB?')
            else:
                nm = TUR.get(ct, ct)
                tr = re.search(r'm_IsTrigger: (\d)', cg)
                ozet.append(nm + ('(trigger)' if tr and tr.group(1) == '1' else ''))
        print(ad, '|', ', '.join(ozet))
    if tur == '1001':
        src = re.search(r'm_SourcePrefab: \{fileID: \d+, guid: (\w+)', g)
        print('  [ic ice prefab]', guid_ad.get(src.group(1), src.group(1)) if src else '?')
