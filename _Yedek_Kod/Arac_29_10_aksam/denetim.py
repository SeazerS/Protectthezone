# Sahne/prefab denetimi: kayip script, kayip asset referansi, verilen scriptleri tasiyan nesnelerin aktiflik zinciri.
# Kullanim: python -I denetim.py <proje_kok> <dosya.unity|.prefab> [script_adi1,script_adi2,...]
import sys, os, re, collections

kok, dosya = sys.argv[1], sys.argv[2]
aranan = sys.argv[3].split(',') if len(sys.argv) > 3 else []

guid_yol = {}
for ana in ('Assets', os.path.join('Library', 'PackageCache'), 'Packages'):
    for r, _, ds in os.walk(os.path.join(kok, ana)):
        for d in ds:
            if d.endswith('.meta'):
                try:
                    g = re.search(r'guid: (\w+)', open(os.path.join(r, d), encoding='utf-8', errors='replace').read(600))
                except OSError:
                    continue
                if g:
                    guid_yol[g.group(1)] = os.path.relpath(os.path.join(r, d), kok)[:-5].replace('\\', '/')
ad_guid = {os.path.splitext(os.path.basename(p))[0]: g for g, p in guid_yol.items() if p.endswith('.cs')}

t = open(os.path.join(kok, dosya), encoding='utf-8', errors='replace').read()
bloklar = {}
for m in re.finditer(r'--- !u!(\d+) &(-?\d+)( stripped)?[^\n]*\n(.*?)(?=\n--- !u!|\Z)', t, re.S):
    bloklar[m.group(2)] = (m.group(1), m.group(4), bool(m.group(3)))

go_ad, go_aktif, go_tr = {}, {}, {}
tr_go, tr_ebeveyn = {}, {}
for k, (tur, g, s) in bloklar.items():
    if tur == '1' and not s:
        m = re.search(r'm_Name: (.*)', g)
        go_ad[k] = m.group(1).strip() if m else '?'
        a = re.search(r'm_IsActive: (\d)', g)
        go_aktif[k] = a is None or a.group(1) == '1'
    if tur in ('4', '224') and not s:
        m = re.search(r'm_GameObject: \{fileID: (-?\d+)', g)
        if m:
            tr_go[k] = m.group(1)
            go_tr[m.group(1)] = k
        p = re.search(r'm_Father: \{fileID: (-?\d+)', g)
        tr_ebeveyn[k] = p.group(1) if p else '0'


def yol(go):
    parca, aktif = [], True
    tr = go_tr.get(go)
    while tr and tr != '0':
        g = tr_go.get(tr)
        if g is None:
            parca.append('<prefab>')
            break
        parca.append(go_ad.get(g, '?'))
        aktif = aktif and go_aktif.get(g, True)
        tr = tr_ebeveyn.get(tr, '0')
    return '/'.join(reversed(parca)), aktif


bilinmeyen = collections.Counter()
kayip_script = []
for k, (tur, g, s) in bloklar.items():
    for m in re.finditer(r'guid: (\w{32})', g):
        gu = m.group(1)
        if gu.startswith('0000000000000000') or gu in guid_yol:
            continue
        bilinmeyen[gu] += 1
    if tur == '114' and not s:
        sm = re.search(r'm_Script: \{fileID: (-?\d+)(?:, guid: (\w+))?', g)
        go = re.search(r'm_GameObject: \{fileID: (-?\d+)', g).group(1)
        if sm and (sm.group(1) == '0' or (sm.group(2) and sm.group(2) not in guid_yol)):
            kayip_script.append((yol(go)[0], sm.group(0)))

print('==', dosya)
print('kayip script:', len(kayip_script))
for y, s in kayip_script[:30]:
    print('   ', y, '|', s)
print('cozulemeyen guid:', len(bilinmeyen))
for gu, n in bilinmeyen.most_common(30):
    print('   ', gu, n)

for ad in aranan:
    gu = ad_guid.get(ad)
    if not gu:
        print('script yok:', ad)
        continue
    for k, (tur, g, s) in bloklar.items():
        if tur == '114' and ('guid: ' + gu) in g:
            m = re.search(r'm_GameObject: \{fileID: (-?\d+)', g)
            en = re.search(r'm_Enabled: (\d)', g)
            y, akt = yol(m.group(1)) if m else ('?', '?')
            print(f'{ad}: {y}  (zincir aktif={akt}, bilesen enabled={en.group(1) if en else "?"})')
