# Iki sahne surumunun anlamsal farki (fileID'ler farkli olsa da): nesneler yol + kardes sirasiyla eslesir; Transform
# yerel degerleri, GameObject aktiflik, MonoBehaviour / bilesen alanlari (ust duzey skaler satirlar) karsilastirilir.
# Kullanim: sahne_fark.py <A.unity> <B.unity> [en_cok_satir]
import sys, re, collections

A, B = sys.argv[1], sys.argv[2]
SINIR = int(sys.argv[3]) if len(sys.argv) > 3 else 400


def oku(yol):
    t = open(yol, encoding='utf-8').read()
    bl = {}
    for m in re.finditer(r'--- !u!(\d+) &(-?\d+)( stripped)?[^\n]*\n(\w+):\n(.*?)(?=\n--- !u!|\Z)', t, re.S):
        bl[m.group(2)] = (m.group(1), m.group(4), m.group(5), bool(m.group(3)))
    go, tr, baba, cocuk, bil = {}, {}, {}, collections.defaultdict(list), collections.defaultdict(list)
    for k, (tur, sinif, g, st) in bl.items():
        if sinif == 'GameObject' and not st:
            ad = re.search(r'm_Name: (.*)', g)
            go[k] = ad.group(1).strip() if ad else '?'
    for k, (tur, sinif, g, st) in bl.items():
        if st:
            continue
        m = re.search(r'm_GameObject: \{fileID: (-?\d+)', g)
        if not m:
            continue
        sahip = m.group(1)
        if sinif in ('Transform', 'RectTransform'):
            tr[sahip] = (k, g)
            f = re.search(r'm_Father: \{fileID: (-?\d+)', g)
            baba[k] = f.group(1) if f else '0'
        else:
            bil[sahip].append((sinif, k, g))
    tr_go = {v[0]: kk for kk, v in tr.items()}
    for kk, (tk, g) in tr.items():
        cocuk[baba.get(tk, '0')].append(tk)
    yollar = {}

    def yol(gid, derin=0):
        if gid in yollar:
            return yollar[gid]
        tk, g = tr[gid]
        f = baba.get(tk, '0')
        ust = tr_go.get(f)
        ad = go.get(gid, '?')
        if ust is None:
            kardes = [tr_go[c] for c in cocuk['0'] if c in tr_go]
            on = ''
        else:
            kardes = [tr_go[c] for c in cocuk[f] if c in tr_go]
            on = yol(ust, derin + 1) + '/'
        ayni = [x for x in kardes if go.get(x) == ad]
        sira = ayni.index(gid) if gid in ayni else 0
        p = on + ad + (f'[{sira}]' if len(ayni) > 1 else '')
        yollar[gid] = p
        return p

    sonuc = {}
    for gid in tr:
        if gid not in go:
            continue
        try:
            p = yol(gid)
        except RecursionError:
            continue
        tk, g = tr[gid]
        aktif = re.search(r'm_IsActive: (\d)', bl[gid][2])
        alanlar = {'aktif': aktif.group(1) if aktif else '?'}
        for a in ('m_LocalPosition', 'm_LocalRotation', 'm_LocalScale'):
            m = re.search(a + r': (\{[^}]*\})', g)
            if m:
                alanlar[a] = m.group(1)
        for sinif, k, bg in bil[gid]:
            sc = re.search(r'm_Script: \{fileID: -?\d+, guid: (\w+)', bg)
            anahtar = sinif + (':' + sc.group(1)[:8] if sc else '')
            for satir in bg.split('\n'):
                m = re.match(r'  (\w+): (.+)$', satir)
                if m and m.group(1) not in ('m_GameObject', 'm_Script', 'm_ObjectHideFlags', 'm_CorrespondingSourceObject', 'm_PrefabInstance', 'm_PrefabAsset'):
                    alanlar[anahtar + '.' + m.group(1)] = m.group(2).strip()
        sonuc[p] = alanlar
    return sonuc


def sayi_esit(x, y):
    sx = re.findall(r'-?\d+\.?\d*(?:e-?\d+)?', x)
    sy = re.findall(r'-?\d+\.?\d*(?:e-?\d+)?', y)
    if len(sx) != len(sy) or re.sub(r'-?\d+\.?\d*(?:e-?\d+)?', '#', x) != re.sub(r'-?\d+\.?\d*(?:e-?\d+)?', '#', y):
        return False
    return all(abs(float(a) - float(b)) < 1e-3 for a, b in zip(sx, sy))


a, b = oku(A), oku(B)
yalnizA = sorted(set(a) - set(b))
yalnizB = sorted(set(b) - set(a))
print(f'A nesne {len(a)}, B nesne {len(b)}, yalniz A {len(yalnizA)}, yalniz B {len(yalnizB)}')
n = 0
for p in sorted(set(a) & set(b)):
    for k in sorted(set(a[p]) | set(b[p])):
        va, vb = a[p].get(k), b[p].get(k)
        if va == vb or (va is not None and vb is not None and sayi_esit(va, vb)):
            continue
        if 'fileID' in (va or '') and 'fileID' in (vb or '') and 'guid' not in (va or '') + (vb or ''):
            continue   # sahne ici referans (fileID farkli) - icerik ayni olabilir
        print(f'FARK {p} :: {k}: A={va} | B={vb}')
        n += 1
        if n >= SINIR:
            break
    if n >= SINIR:
        print('... (sinir)')
        break
print('--- yalniz A (ilk 40):')
for p in yalnizA[:40]:
    print('  ' + p)
print('--- yalniz B (ilk 40):')
for p in yalnizB[:40]:
    print('  ' + p)
