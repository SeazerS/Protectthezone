# SampleScene: AttackPoint ornekleri, kutu noktalarinin donus/yukseklikleri, oyuncu nesnesi.
import re, sys, pathlib

KOK = pathlib.Path(sys.argv[1])
t = (KOK / 'Assets/Scenes/SampleScene.unity').read_text(encoding='utf-8', errors='replace')
docs = re.split(r'(?m)^(?=--- !u!)', t)
idx = {}
for d in docs:
    m = re.match(r'--- !u!(\d+) &(-?\d+)', d)
    if m:
        idx[m.group(2)] = (m.group(1), d)

def guid(p):
    return re.search(r'guid: (\w+)', (KOK / (p + '.meta')).read_text(encoding='utf-8')).group(1)

ap = guid('Assets/Prefab/Other/AttackPoint.prefab')
print('AttackPoint prefab ornekleri:')
for k, (tur, d) in idx.items():
    if tur == '1001' and ap in d:
        ad = re.search(r'propertyPath: m_Name\n\s+value: (.*)', d)
        pos = {a: re.search(r'propertyPath: m_LocalPosition\.' + a + r'\n\s+value: (\S+)', d) for a in 'xyz'}
        print('  PI', k, ad.group(1) if ad else '?', {a: (v.group(1) if v else '-') for a, v in pos.items()})

def go_ad(go_id):
    d = idx.get(go_id, ('', ''))[1]
    m = re.search(r'm_Name: (.*)', d)
    return m.group(1) if m else '?'

def transform_of(go_id):
    for k, (tur, d) in idx.items():
        if tur == '4' and re.search(r'm_GameObject: \{fileID: ' + go_id + r'\}', d):
            return k, d
    return None, None

for kok_ad in ['MermiYerleri', 'HealBoxPoint', 'GranatePoint']:
    go = next((k for k, (tur, d) in idx.items() if tur == '1' and re.search(r'm_Name: ' + kok_ad + r'\n', d)), None)
    if not go:
        print(kok_ad, 'yok'); continue
    tid, td = transform_of(go)
    print(kok_ad, 'kok konum', re.search(r'm_LocalPosition: (.*)', td).group(1), 'donus', re.search(r'm_LocalRotation: (.*)', td).group(1))
    cocuklar = re.findall(r'- \{fileID: (-?\d+)\}', td.split('m_Children:')[1].split('m_Father')[0])
    for c in cocuklar:
        tur, cd = idx.get(c, ('', ''))
        go_c = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', cd)
        print('   ', go_ad(go_c.group(1)) if go_c else '?', re.search(r'm_LocalPosition: (.*)', cd).group(1),
              'rot', re.search(r'm_LocalRotation: (.*)', cd).group(1), 'olcek', re.search(r'm_LocalScale: (.*)', cd).group(1))

# oyuncu: FirstPersonController guid
fpc = guid('Assets/StarterAssets/FirstPersonController/Scripts/FirstPersonController.cs')
for k, (tur, d) in idx.items():
    if tur == '114' and fpc in d:
        go = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', d).group(1)
        print('FirstPersonController nesnesi:', go_ad(go), go)
