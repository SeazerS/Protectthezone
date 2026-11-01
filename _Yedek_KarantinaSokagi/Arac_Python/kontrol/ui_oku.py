# Sahne YAML'indan Canvas agacini listeler: aktiflik, Image sprite'i, TMP yazisi, Button onClick hedefleri.
# Kullanim: ui_oku.py <proje_kok> <sahne> [kok_adi=Canvas] [derinlik=5]
import sys, os, re

kok, sahne = sys.argv[1], sys.argv[2]
kok_ad = sys.argv[3] if len(sys.argv) > 3 else 'Canvas'
derin = int(sys.argv[4]) if len(sys.argv) > 4 else 5
t = open(os.path.join(kok, sahne), encoding='utf-8').read()
bloklar = {}
for m in re.finditer(r'--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!|\Z)', t, re.S):
    bloklar[m.group(2)] = (m.group(1), m.group(3))

guid_yol = {}
for r, _, ds in os.walk(os.path.join(kok, 'Assets')):
    for d in ds:
        if d.endswith('.meta'):
            try:
                g = re.search(r'guid: (\w+)', open(os.path.join(r, d), encoding='utf-8', errors='replace').read(600))
            except OSError:
                continue
            if g:
                guid_yol[g.group(1)] = os.path.relpath(os.path.join(r, d), kok)[:-5].replace('\\', '/')


def coz(s):
    s = s.strip()
    if s.startswith('"') and s.endswith('"'):
        s = s[1:-1].encode('latin-1', 'backslashreplace').decode('unicode_escape')
    return s


go = {}
for k, (tur, g) in bloklar.items():
    if tur == '1':
        ad = re.search(r'm_Name: (.*)', g)
        akt = re.search(r'm_IsActive: (\d)', g)
        go[k] = {'ad': coz(ad.group(1)) if ad else '?', 'aktif': akt and akt.group(1) == '1', 'bil': []}
tr = {}
for k, (tur, g) in bloklar.items():
    if tur in ('4', '224'):
        m = re.search(r'm_GameObject: \{fileID: (-?\d+)', g)
        if m and m.group(1) in go:
            cocuk = re.findall(r'- \{fileID: (-?\d+)\}', (re.search(r'm_Children:(.*?)\n  m_Father', g, re.S) or re.search('()', '')).group(1))
            tr[k] = (m.group(1), cocuk)
            go[m.group(1)]['tr'] = k
for k, (tur, g) in bloklar.items():
    if tur != '114':
        continue
    m = re.search(r'm_GameObject: \{fileID: (-?\d+)', g)
    if not m or m.group(1) not in go:
        continue
    o = go[m.group(1)]
    sc = re.search(r'm_Script: \{fileID: \d+, guid: (\w+)', g)
    scad = os.path.basename(guid_yol.get(sc.group(1), sc.group(1)[:8])) if sc else '?'
    if 'm_OnClick:' in g:
        hedefler = re.findall(r'm_Target: \{fileID: (-?\d+)\}.*?m_MethodName: (\S*)', g, re.S)
        ac = []
        for hid, met in hedefler:
            hg = bloklar.get(hid)
            hedef_ad = '?'
            if hg:
                mm = re.search(r'm_GameObject: \{fileID: (-?\d+)', hg[1])
                hedef_ad = go.get(mm.group(1), {}).get('ad', '?') if mm else go.get(hid, {}).get('ad', '?')
            ac.append(f'{hedef_ad}.{met}')
        o['bil'].append('Button[' + (', '.join(ac) if ac else 'BOS') + ']')
    elif 'm_Sprite:' in g:
        sp = re.search(r'm_Sprite: \{fileID: (-?\d+)(?:, guid: (\w+))?', g)
        renk = re.search(r'm_Color: \{r: (\S+), g: (\S+), b: (\S+), a: (\S+)\}', g)
        dolum = re.search(r'm_FillAmount: (\S+)', g)
        tip = re.search(r'm_Type: (\d)', g)
        ad = os.path.basename(guid_yol.get(sp.group(2), 'yerlesik/' + sp.group(1))) if sp and sp.group(2) else ('yok' if sp and sp.group(1) == '0' else '?')
        rk = '#%02X%02X%02X' % tuple(int(float(renk.group(i).rstrip('}')) * 255) for i in (1, 2, 3)) if renk else ''
        o['bil'].append(f'Image[{ad} {rk}' + (f' fill={dolum.group(1)}' if tip and tip.group(1) == '3' else '') + ']')
    elif 'm_text:' in g:
        tx = re.search(r'm_text: (.*)', g)
        o['bil'].append('TMP["' + coz(tx.group(1))[:40].replace('\n', ' / ') + '"]')
    else:
        o['bil'].append(scad)


def yaz(goid, d, on):
    o = go[goid]
    print(f'{"  " * d}{o["ad"]}{"" if o["aktif"] else " [pasif]"}  {" ".join(o["bil"])}')
    if d >= derin:
        return
    for c in tr.get(o.get('tr'), (None, []))[1]:
        if c in tr:
            yaz(tr[c][0], d + 1, on)


for k, o in go.items():
    if o['ad'] == kok_ad and 'tr' in o:
        baba = re.search(r'm_Father: \{fileID: (-?\d+)', bloklar[o['tr']][1])
        if baba and baba.group(1) == '0':
            yaz(k, 0, '')
