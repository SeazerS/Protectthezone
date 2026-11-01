# SampleScene'deki silah prefab orneklerini ve degerlerini (prefab varsayilani + sahne override) listeler.
import re, sys, pathlib

KOK = pathlib.Path(sys.argv[1])
sahne_yolu = KOK / (sys.argv[2] if len(sys.argv) > 2 else 'Assets/Scenes/SampleScene.unity')

def oku(p):
    return pathlib.Path(p).read_text(encoding='utf-8', errors='replace')

def coz(s):
    return s.encode('ascii', 'backslashreplace').decode().replace('\\\\u', '\\u')

silahlar = {}
for p in (KOK / 'Assets/Prefab/Weapons').glob('*.prefab'):
    guid = re.search(r'guid: (\w+)', oku(str(p) + '.meta')).group(1)
    t = oku(p)
    d = {}
    for m in re.finditer(r'(?m)^  ("?[^:\s]+"?): (.*)$', t):
        d.setdefault(m.group(1).strip('"'), m.group(2).strip())
    silahlar[guid] = (p.stem, d)

t = oku(sahne_yolu)
belgeler = re.split(r'(?m)^(?=--- !u!)', t)
for b in belgeler:
    if 'PrefabInstance:' not in b[:80]:
        continue
    kaynak = re.search(r'm_SourcePrefab: \{fileID: \d+, guid: (\w+)', b)
    if not kaynak or kaynak.group(1) not in silahlar:
        continue
    ad, varsayilan = silahlar[kaynak.group(1)]
    ov = {}
    for m in re.finditer(r'propertyPath: (\S+)\n\s+value: (.*)\n\s+objectReference: (.*)', b):
        ov[m.group(1).strip('"')] = m.group(2).strip() or m.group(3).strip()
    isim = ov.get('m_Name', '?')
    pid = re.match(r'--- !u!1001 &(\d+)', b).group(1)
    print(f'PI {pid} kaynak={coz(ad)} ad={coz(isim)}')
    for alan in ['power', r'dısarıdaAtesSıklıgı', 'sarjorMermi', r'SilahAdı', 'pelletCount', 'menzil', 'kafaCarpani']:
        deger = ov.get(alan, varsayilan.get(alan, '(yok)'))
        kaynakTur = 'sahne' if alan in ov else 'prefab'
        print(f'    {alan:40s} {deger}  [{kaynakTur}]')
