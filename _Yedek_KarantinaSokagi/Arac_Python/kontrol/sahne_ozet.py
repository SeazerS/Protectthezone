# Sahne YAML'inin anlamsal ozeti: kok nesneler (alt sayisi), adlari verilen nesnelerin yerel konum/donus/olcek ve
# aktiflik durumu. Iki surumu karsilastirmak icin. Kullanim: sahne_ozet.py <sahne.unity> [ad1,ad2,...]
import sys, re

yol = sys.argv[1]
adlar = sys.argv[2].split(',') if len(sys.argv) > 2 else []
t = open(yol, encoding='utf-8').read()
bloklar = {}
for m in re.finditer(r'--- !u!(\d+) &(-?\d+)( stripped)?[^\n]*\n(.*?)(?=\n--- !u!|\Z)', t, re.S):
    bloklar[m.group(2)] = (m.group(1), m.group(4), bool(m.group(3)))


def coz(s):
    s = s.strip()
    if s.startswith('"') and s.endswith('"'):
        s = s[1:-1].encode('latin-1', 'backslashreplace').decode('unicode_escape')
    return s


go = {k: (coz(re.search(r'm_Name: (.*)', g).group(1)), re.search(r'm_IsActive: (\d)', g).group(1) == '1')
      for k, (tur, g, s) in bloklar.items() if tur == '1' and not s and re.search(r'm_Name: (.*)', g)}
tr = {}
for k, (tur, g, s) in bloklar.items():
    if tur in ('4', '224') and not s:
        m = re.search(r'm_GameObject: \{fileID: (-?\d+)', g)
        if m:
            tr[m.group(1)] = g
print('nesne sayisi:', len(go), ' blok:', len(bloklar))
koks = []
for gid, g in tr.items():
    if re.search(r'm_Father: \{fileID: 0\}', g) and gid in go:
        n = len(re.findall(r'- \{fileID', (re.search(r'm_Children:(.*?)\n  m_Father', g, re.S) or re.search('()', '')).group(1)))
        koks.append(f'{go[gid][0]}({n})')
print('kokler:', ', '.join(sorted(koks)))
for ad in adlar:
    for gid, (n, aktif) in go.items():
        if n == ad and gid in tr:
            g = tr[gid]
            p = re.search(r'm_LocalPosition: (\{[^}]*\})', g).group(1)
            r = re.search(r'm_LocalRotation: (\{[^}]*\})', g).group(1)
            s = re.search(r'm_LocalScale: (\{[^}]*\})', g).group(1)
            print(f'  {ad}{"" if aktif else " [pasif]"}: konum {p} donus {r} olcek {s}')
