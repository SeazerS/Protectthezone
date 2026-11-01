# Sahne YAML'indan dogma noktalari (DogmaNoktasi), kutu noktasi gruplari ve oyuncu ayarlarini okur.
# Kullanim: nokta_oku.py <proje_kok> <sahne_yolu>
import sys, os, re

kok, sahne = sys.argv[1], sys.argv[2]
t = open(os.path.join(kok, sahne), encoding='utf-8').read()
bloklar = {}
for m in re.finditer(r'--- !u!(\d+) &(-?\d+)[^\n]*\n(.*?)(?=\n--- !u!|\Z)', t, re.S):
    bloklar[m.group(2)] = (m.group(1), m.group(3))


def guid(yol):
    return re.search(r'guid: (\w+)', open(os.path.join(kok, yol + '.meta'), encoding='utf-8').read()).group(1)


def alan(govde, ad):
    m = re.search(r'\n\s*' + re.escape(ad) + r': (.*)', '\n' + govde)
    return m.group(1).strip() if m else None


go_ad = {k: alan(g, 'm_Name') for k, (tur, g) in bloklar.items() if tur == '1'}
tr = {}   # gameobject -> transform blogu
for k, (tur, g) in bloklar.items():
    m = re.search(r'm_GameObject: \{fileID: (-?\d+)', g) if tur == '4' else None
    if m and 'm_LocalPosition' in g:   # prefab orneklerinin "stripped" donusumleri atlanir
        tr[m.group(1)] = (k, g)
tr_go = {v[0]: k for k, v in tr.items()}


def dunya(goid):
    # sadece konum + ebeveyn konumlari (donus/olcek varsayilan kabul edilir; kontrol icin yeterli)
    x = y = z = 0.0
    yol = []
    while goid:
        k, g = tr[goid]
        p = re.search(r'm_LocalPosition: \{x: (\S+), y: (\S+), z: (\S+)\}', g)
        x += float(p.group(1)); y += float(p.group(2)); z += float(p.group(3).rstrip('}'))
        yol.append(go_ad.get(goid, '?'))
        ust = re.search(r'm_Father: \{fileID: (-?\d+)', g).group(1)
        goid = tr_go.get(ust)
    return (x, y, z), '/'.join(reversed(yol))


dg = guid('Assets/Script/DogmaNoktasi.cs')
print('== DogmaNoktasi:')
for k, (tur, g) in bloklar.items():
    if tur == '114' and dg in g:
        goid = re.search(r'm_GameObject: \{fileID: (-?\d+)', g).group(1)
        p, yol = dunya(goid)
        print(f'   {yol}  ({p[0]:.1f}, {p[1]:.2f}, {p[2]:.1f})  azamiBoy={alan(g, "azamiBoy")}')
print('== Kutu noktasi gruplari:')
for goid, ad in go_ad.items():
    if ad in ('MermiYerleri', 'HealBoxPoint', 'GranatePoint', 'EnemySpawnPoint', 'EnemyAttackPoint'):
        k, g = tr[goid]
        cocuk = re.search(r'm_Children:(.*?)\n  m_Father', g, re.S)
        n = len(re.findall(r'fileID', cocuk.group(1))) if cocuk else 0
        print(f'   {ad}: {n} cocuk')
