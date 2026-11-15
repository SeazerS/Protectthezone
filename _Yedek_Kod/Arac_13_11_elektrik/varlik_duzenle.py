# sahne / prefab / stage asset metin alanlarini degistir (Unity YAML): hedefler argumanla
import sys, io, re
kok = sys.argv[1]
def degistir(yol, cift):
    t = io.open(yol, encoding='utf-8').read()
    n = 0
    for eski, yeni in cift:
        if eski not in t:
            print('BULUNAMADI', yol, eski.strip()); continue
        if t.count(eski) != 1:
            print('BIRDEN FAZLA', yol, eski.strip(), t.count(eski)); continue
        t = t.replace(eski, yeni); n += 1
    io.open(yol, 'w', encoding='utf-8', newline='\n').write(t)
    print(yol, n, 'degisiklik')

# Karantina gece-gunduz: gun 7-16.5 (9.5 saat, 14.5 saat gece), bir gun 2.4 dk (gece ~87 sn, gunduz ~57 sn), baslangic 15.5 (aksama yakin)
degistir(kok + '/Assets/Scenes/KarantinaSokagi.unity', [
    ('  gununSuresi: 2\n  baslangicSaati: 8\n  gunDogumu: 6\n  gunBatimi: 19\n', '  gununSuresi: 2.4\n  baslangicSaati: 15.5\n  gunDogumu: 7\n  gunBatimi: 16.5\n'),
])
# sniper kalcadan sapma
degistir(kok + '/Assets/Prefab/Weapons/Sniper.prefab', [
    ('  unscopedSpread: 1.2\n', '  unscopedSpread: 4\n'),
    ('  unscopedHareketCezasi: 1.8\n', '  unscopedHareketCezasi: 3\n'),
])
# balta kutu onarimi
degistir(kok + '/Assets/Resources/Balta.prefab', [('  kutuOnarimi: 0.3\n', '  kutuOnarimi: 0.15\n')])
# kutu araliklari (DengeKurulum tablosuyla ayni)
tablo = {1: (27, 14, 31, 45, 26, 48), 2: (27, 13, 29, 42, 24, 44), 3: (25, 12, 26, 40, 22, 40), 4: (23, 11, 22, 36, 20, 34), 5: (20, 10, 17, 32, 18, 28)}
for i, (h0, a0, g0, h1, a1, g1) in tablo.items():
    degistir(kok + '/Assets/Data/Stage_%d.asset' % i, [
        ('  healBoxInterval: %d\n' % h0, '  healBoxInterval: %d\n' % h1),
        ('  ammoBoxInterval: %d\n' % a0, '  ammoBoxInterval: %d\n' % a1),
        ('  granateBoxInterval: %d\n' % g0, '  granateBoxInterval: %d\n' % g1),
    ])
