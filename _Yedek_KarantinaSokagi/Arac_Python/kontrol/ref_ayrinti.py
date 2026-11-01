# Bir dosyanin gercek ve kopya surumu arasinda azalan/artan GUID'ler (asset yollariyla) ve "- {fileID: 0}" baglamlari.
# Kullanim: ref_ayrinti.py <kopya_kok> <gercek_kok> <Assets/...>
import sys, os, re, collections

kopya, gercek, rel = sys.argv[1], sys.argv[2], sys.argv[3]
GUID = re.compile(r'guid: ([0-9a-f]{32})')

guid_yol = {}
for kok_ad in (gercek, kopya):
    for kok, _, ds in os.walk(os.path.join(kok_ad, 'Assets')):
        for d in ds:
            if d.endswith('.meta'):
                p = os.path.join(kok, d)
                try:
                    m = GUID.search(open(p, encoding='utf-8', errors='replace').read(2000))
                except OSError:
                    continue
                if m and m.group(1) not in guid_yol:
                    guid_yol[m.group(1)] = os.path.relpath(p, kok_ad)[:-5]


def ad(g):
    return guid_yol.get(g, '(paket/yerlesik ' + g[:8] + ')')


tg = open(os.path.join(gercek, rel), encoding='utf-8', errors='replace').read()
tk = open(os.path.join(kopya, rel), encoding='utf-8', errors='replace').read()
cg, ck = collections.Counter(GUID.findall(tg)), collections.Counter(GUID.findall(tk))
print('== AZALAN (gercekte var, kopyada az):')
for x in sorted(set(cg) | set(ck), key=lambda x: ad(x)):
    if cg[x] > ck[x]:
        print(f'   -{cg[x] - ck[x]}  {ad(x)}')
print('== ARTAN:')
for x in sorted(set(cg) | set(ck), key=lambda x: ad(x)):
    if ck[x] > cg[x]:
        print(f'   +{ck[x] - cg[x]}  {ad(x)}')


def baglam(t, etiket):
    satir = t.split('\n')
    n = 0
    for i, s in enumerate(satir):
        if re.match(r'\s*- \{fileID: 0\}', s):
            # en yakin ustteki alan adi
            j = i
            while j > 0 and re.match(r'\s*- ', satir[j]):
                j -= 1
            # en yakin ust nesne basligi
            k = j
            while k > 0 and not satir[k].startswith('--- !u!'):
                k -= 1
            tur = satir[k + 1].strip() if k + 1 < len(satir) else '?'
            if n < 30:
                print(f'   [{etiket}] satir {i + 1}: alan "{satir[j].strip()}" nesne {satir[k].strip()} {tur}')
            n += 1
    print(f'   [{etiket}] toplam {n}')


print('== "- {fileID: 0}" baglamlari:')
baglam(tg, 'gercek')
baglam(tk, 'kopya')
