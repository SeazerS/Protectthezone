import sys, os, re

# kullanim: python varlik_duzelt.py <proje_koku>
k = sys.argv[1]

def oku(yol):
    b = open(yol, 'rb').read()
    bom = b.startswith(b'\xef\xbb\xbf')
    t = b.decode('utf-8-sig')
    return t, bom

def yaz(yol, t, bom):
    open(yol, 'wb').write((b'\xef\xbb\xbf' if bom else b'') + t.encode('utf-8'))

# 1) Hulk.controller: Walk / Saldiri2 (Mixamo klipleri) durumlarinda Foot IK; Saldiri (kodla uretilen Zombi_Vurus) ayaklari gomuyor
yol = os.path.join(k, 'Assets', 'Animasyon', 'Hulk', 'Hulk.controller')
t, bom = oku(yol)
bloklar = re.split(r'(?m)^(?=--- !u!)', t)
n = 0
for i, b in enumerate(bloklar):
    if not b.startswith('--- !u!1102 '):
        continue
    m = re.search(r'(?m)^  m_Name: (.*)$', b)
    if m and m.group(1).strip() in ('Walk', 'Saldiri2'):
        yeni = re.sub(r'(?m)^  m_IKOnFeet: 0$', '  m_IKOnFeet: 1', b)
        if yeni != b:
            n += 1
        bloklar[i] = yeni
yaz(yol, ''.join(bloklar), bom)
print('Hulk.controller footIK acilan durum:', n)

# 2) AttackPoint.prefab: savunma noktasi adi
yol = os.path.join(k, 'Assets', 'Prefab', 'Other', 'AttackPoint.prefab')
t, bom = oku(yol)
eski = 'ad: "ELEKTR\\u0130K KUTUSU"'
print('AttackPoint ad:', t.count(eski))
t = t.replace(eski, 'ad: TRAFO')
yaz(yol, t, bom)

# 3) SampleScene: gorev / savunma etiketi
yol = os.path.join(k, 'Assets', 'Scenes', 'SampleScene.unity')
t, bom = oku(yol)
a1 = 'gorevMetni: "ELEKTR\\u0130K KUTULARINI KORU"'
a2 = 'savunmaEtiketi: "ELEKTR\\u0130K KUTULARI"'
print('SampleScene:', t.count(a1), t.count(a2))
t = t.replace(a1, 'gorevMetni: TRAFOLARI KORU').replace(a2, 'savunmaEtiketi: TRAFOLAR')
yaz(yol, t, bom)

# 4) kurulum araci yeniden calisinca eski adi geri yazmasin
yol = os.path.join(k, 'Assets', 'Editor', 'OyunMenuKurulumu.cs')
t, bom = oku(yol)
r = [('sn.ad = "ELEKTRİK KUTUSU";', 'sn.ad = "TRAFO";'),
     ('L("AttackPoint.prefab: ad = ELEKTRIK KUTUSU");', 'L("AttackPoint.prefab: ad = TRAFO");'),
     ('OyunUiDuzenle(gorsel, "ELEKTRİK KUTULARINI KORU", "ELEKTRİK KUTULARI");', 'OyunUiDuzenle(gorsel, "TRAFOLARI KORU", "TRAFOLAR");')]
for a, b in r:
    print('OyunMenuKurulumu:', t.count(a))
    t = t.replace(a, b)
yaz(yol, t, bom)
