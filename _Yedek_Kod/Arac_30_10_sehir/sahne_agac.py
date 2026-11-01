# Sahne agaci: kok nesneler, alt nesne sayilari, 2 seviye isimler + prefab ornegi kaynaklari (guid -> yol).
# Kullanim: sahne_agac.py <proje_kok> <sahne.unity> [derinlik]
import re, sys, pathlib, collections

kok = pathlib.Path(sys.argv[1])
sahne = kok / sys.argv[2]
derinlik = int(sys.argv[3]) if len(sys.argv) > 3 else 2
metin = sahne.read_text(encoding='utf-8', errors='replace')

# guid -> yol
guidyol = {}
for meta in (kok / 'Assets').rglob('*.meta'):
    try:
        t = meta.read_text(encoding='utf-8', errors='replace')
    except Exception:
        continue
    m = re.search(r'^guid: (\w+)', t, re.M)
    if m:
        guidyol[m.group(1)] = str(meta.relative_to(kok))[:-5].replace('\\', '/')

bloklar = {}
for m in re.finditer(r'^--- !u!(\d+) &(-?\d+)( stripped)?[^\n]*\n(.*?)(?=^--- !u!|\Z)', metin, re.S | re.M):
    bloklar[m.group(2)] = (int(m.group(1)), m.group(4), bool(m.group(3)))

ad = {}
for k, (t, g, s) in bloklar.items():
    if t == 1 and not s:
        n = re.search(r'm_Name: (.*)', g)
        aktif = re.search(r'm_IsActive: (\d)', g)
        ad[k] = (n.group(1).strip().strip('"') if n else '?', aktif.group(1) == '1' if aktif else True)

tr = {}      # transform id -> dict(go, father, children, pos, scale)
go2tr = {}
for k, (t, g, s) in bloklar.items():
    if t == 4 and not s:
        go = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', g)
        if not go:
            continue
        father = re.search(r'm_Father: \{fileID: (-?\d+)\}', g).group(1)
        ch = re.findall(r'- \{fileID: (-?\d+)\}', (re.search(r'm_Children:(.*?)\n  m_Father', g, re.S) or re.search('()', '')).group(1))
        pos = re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', g)
        sc = re.search(r'm_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', g)
        tr[k] = dict(go=go.group(1), father=father, children=ch, pos=[float(v) for v in pos.groups()], scale=[float(v) for v in sc.groups()])
        go2tr[go.group(1)] = k

# prefab ornekleri: transform parent
pi = collections.defaultdict(list)
pi_parent = {}
for k, (t, g, s) in bloklar.items():
    if t == 1001:
        src = re.search(r'm_SourcePrefab: \{fileID: \d+, guid: (\w+)', g)
        par = re.search(r'm_TransformParent: \{fileID: (-?\d+)\}', g)
        nm = re.search(r'propertyPath: m_Name\n\s+value: (.*)', g)
        yol = guidyol.get(src.group(1), src.group(1)) if src else '?'
        pi[par.group(1) if par else '0'].append((nm.group(1).strip().strip('"') if nm else '?', yol, k))

print('GameObject:', len(ad), ' blok:', len(bloklar), ' prefab ornegi:', sum(len(v) for v in pi.values()))
sayac = collections.Counter()
for par, lst in pi.items():
    for nm, yol, k in lst:
        sayac[yol] += 1
print('--- prefab kaynaklari (ornek sayisi) ---')
for yol, n in sayac.most_common(60):
    print(f'  {n:4d}  {yol}')


def say(tid):
    n = 0
    for c in tr[tid]['children']:
        n += 1
        if c in tr:
            n += say(c)
    return n


def yaz(tid, d, girinti):
    t = tr[tid]
    isim, aktif = ad.get(t['go'], ('?', True))
    ek = len(pi.get(tid, []))
    print(f"{'  ' * girinti}{isim}{'' if aktif else ' [PASIF]'} ({len(t['children'])} cocuk, toplam {say(tid)}, +{ek} prefab) pos {t['pos']}")
    if d > 0:
        for c in t['children'][:60]:
            if c in tr:
                yaz(c, d - 1, girinti + 1)
        if d - 1 >= 0:
            for nm, yol, k in pi.get(tid, [])[:40]:
                print(f"{'  ' * (girinti + 1)}[prefab] {nm} <- {yol}")


print('--- agac ---')
for tid, t in tr.items():
    if t['father'] == '0':
        yaz(tid, derinlik, 0)
for par, lst in pi.items():
    if par == '0':
        for nm, yol, k in lst:
            print(f'[kok prefab] {nm} <- {yol}')
