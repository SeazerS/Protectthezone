# Kopyada eksik olan malzemeler yuzunden, kopyada kaydedilen sahne/prefab'larda referans kopmus mu?
# Kullanim: ref_kontrol.py <kopya_kok> <gercek_kok>
import sys, os, re, collections

kopya, gercek = sys.argv[1], sys.argv[2]
GUID = re.compile(r'guid: ([0-9a-f]{32})')

# 1) gercekte olup kopyada olmayan asset'lerin GUID'leri
eksik = {}
for kok, _, ds in os.walk(os.path.join(gercek, 'Assets')):
    for d in ds:
        if not d.endswith('.meta'):
            continue
        g = os.path.join(kok, d)
        rel = os.path.relpath(g, gercek)
        asset_rel = rel[:-5]
        if not os.path.exists(os.path.join(kopya, asset_rel)):
            m = GUID.search(open(g, encoding='utf-8', errors='replace').read())
            if m:
                eksik[m.group(1)] = asset_rel
print(f'kopyada eksik asset: {len(eksik)}')


def oku(p):
    with open(p, encoding='utf-8', errors='replace') as f:
        return f.read()


# 2) esitlenecek metin dosyalari: kopya vs gercek GUID sayimlari
UZ = ('.unity', '.prefab', '.asset', '.controller', '.anim', '.mat', '.overrideController')
for kok, _, ds in os.walk(os.path.join(kopya, 'Assets')):
    for d in ds:
        if not d.endswith(UZ):
            continue
        k = os.path.join(kok, d)
        rel = os.path.relpath(k, kopya)
        g = os.path.join(gercek, rel)
        tk = oku(k)
        ck = collections.Counter(GUID.findall(tk))
        eksik_ref = {x: n for x, n in ck.items() if x in eksik}
        if not os.path.exists(g):
            if eksik_ref:
                print(f'[YENI] {rel}: kopyada eksik asset referansi {sum(eksik_ref.values())}')
            continue
        tg = oku(g)
        if tg == tk:
            continue
        cg = collections.Counter(GUID.findall(tg))
        kayip = {x: cg[x] - ck.get(x, 0) for x in cg if cg[x] > ck.get(x, 0)}
        artan = {x: ck[x] - cg.get(x, 0) for x in ck if ck[x] > cg.get(x, 0)}
        kayip_eksik = {x: n for x, n in kayip.items() if x in eksik}
        print(f'[DEGISEN] {rel}: guid ref {sum(cg.values())} -> {sum(ck.values())}; azalan {sum(kayip.values())} (eksik-asset kaynakli {sum(kayip_eksik.values())}), artan {sum(artan.values())}')
        for x, n in sorted(kayip_eksik.items(), key=lambda t: -t[1])[:8]:
            print(f'      KAYIP {n}x {eksik[x]}')
        if rel.endswith(('.unity', '.prefab')):
            # fileID: 0 olan (bos) malzeme referanslari artmis mi?
            bos_g = len(re.findall(r'- \{fileID: 0\}', tg))
            bos_k = len(re.findall(r'- \{fileID: 0\}', tk))
            print(f'      bos dizi referansi (- {{fileID: 0}}): {bos_g} -> {bos_k}')
