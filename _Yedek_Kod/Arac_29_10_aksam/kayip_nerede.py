# Cozulemeyen guid'lere baglanan bilesenlerin nesne yolu. Kullanim: python -I kayip_nerede.py <kok> <sahne> guid1,guid2,...
import sys, os, re

kok, dosya, guidler = sys.argv[1], sys.argv[2], sys.argv[3].split(',')
t = open(os.path.join(kok, dosya), encoding='utf-8', errors='replace').read()
bloklar = {}
for m in re.finditer(r'--- !u!(\d+) &(-?\d+)( stripped)?[^\n]*\n(.*?)(?=\n--- !u!|\Z)', t, re.S):
    bloklar[m.group(2)] = (m.group(1), m.group(4), bool(m.group(3)))
go_ad, go_tr, tr_go, tr_eb, go_akt = {}, {}, {}, {}, {}
for k, (tur, g, s) in bloklar.items():
    if tur == '1' and not s:
        m = re.search(r'm_Name: (.*)', g)
        go_ad[k] = m.group(1).strip() if m else '?'
        a = re.search(r'm_IsActive: (\d)', g)
        go_akt[k] = a.group(1) if a else '?'
    if tur in ('4', '224') and not s:
        m = re.search(r'm_GameObject: \{fileID: (-?\d+)', g)
        if m:
            tr_go[k] = m.group(1); go_tr[m.group(1)] = k
        p = re.search(r'm_Father: \{fileID: (-?\d+)', g)
        tr_eb[k] = p.group(1) if p else '0'


def yol(go):
    parca = []
    tr = go_tr.get(go)
    while tr and tr != '0':
        g = tr_go.get(tr)
        if g is None:
            parca.append('<prefab>'); break
        parca.append(go_ad.get(g, '?') + ('' if go_akt.get(g) == '1' else '[pasif]'))
        tr = tr_eb.get(tr, '0')
    return '/'.join(reversed(parca))

TUR = {'23': 'MeshRenderer', '33': 'MeshFilter', '64': 'MeshCollider', '82': 'AudioSource', '1': 'GameObject',
       '1001': 'PrefabInstance', '137': 'SkinnedMR', '114': 'MonoBehaviour', '198': 'Particle', '199': 'PSRenderer'}
for gu in guidler:
    print('==', gu)
    for k, (tur, g, s) in bloklar.items():
        if gu in g:
            m = re.search(r'm_GameObject: \{fileID: (-?\d+)', g)
            y = yol(m.group(1)) if m else (go_ad.get(k) or re.search(r'm_Name\n\s+value: (.*)', g) and re.search(r'm_Name\n\s+value: (.*)', g).group(1) or '?')
            print('   ', TUR.get(tur, tur), '|', y)
