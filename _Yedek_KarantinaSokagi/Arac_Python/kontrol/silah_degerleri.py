# Silah prefablarindan + SampleScene overridelerinden silah degerlerini cikarir (denge hesabi icin).
import re, sys, pathlib

KOK = pathlib.Path(sys.argv[1])
ALANLAR = ['dısarıdaAtesSıklıgı', 'sarjorMermi', 'power', 'menzil', 'SilahAdı', 'kafaCarpani']

def oku(p):
    return p.read_text(encoding='utf-8', errors='replace')

prefablar = {
    'FPS-AK47': '61e674', 'Pompalı': '029051', 'Magnum': '7e35e3', 'Sniper': 'c5fe74'
}
guidler = {}
for ad in prefablar:
    p = KOK / 'Assets/Prefab/Weapons' / (ad + '.prefab')
    meta = oku(pathlib.Path(str(p) + '.meta'))
    guidler[ad] = re.search(r'guid: (\w+)', meta).group(1)
    t = oku(p)
    degerler = {}
    for a in ALANLAR + ['sacmaSayisi', 'sacmaAcisi', 'sapma\\w*', 'mermiBasinaSacma']:
        for m in re.finditer(r'(?m)^\s+(' + a + r'): (.*)$', t):
            degerler.setdefault(m.group(1), m.group(2).strip())
    print(ad, guidler[ad][:6], degerler)

sahne = oku(KOK / 'Assets/Scenes/SampleScene.unity').splitlines()
print('--- sahne overrideleri')
for i, s in enumerate(sahne):
    m = re.match(r'\s+propertyPath: (\S+)$', s)
    if not m:
        continue
    alan = m.group(1)
    if alan.split('.')[0] in ALANLAR + ['MoveSpeed', 'SprintSpeed', 'sacmaSayisi']:
        g = re.search(r'guid: (\w+)', sahne[i - 1])
        sahip = next((k for k, v in guidler.items() if g and v == g.group(1)), g.group(1)[:6] if g else '?')
        print(f'  {sahip}: {alan} = {sahne[i + 1].strip()[7:]}')
