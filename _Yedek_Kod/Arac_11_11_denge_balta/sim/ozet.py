"""sim6 ciktisini kisa tabloya cevirir. python ozet.py sonuc.txt [filtre]"""
import re, sys, io

metin = io.open(sys.argv[1], encoding='utf-8-sig').read()
filtre = sys.argv[2] if len(sys.argv) > 2 else ''
satirlar = metin.splitlines()
mevcut = None
tablo = []
for s in satirlar:
    m = re.match(r'^(\S+)\s+(\w+)\s*: bitirme %\s*(\d+)\s+ilk denemede hepsi %\s*(\d+)\s+ort deneme (\S+)', s)
    if m:
        mevcut = dict(ad=m.group(1), oyuncu=m.group(2), bitirme=int(m.group(3)), ilkHepsi=int(m.group(4)), deneme=m.group(5), dalga={}, balta={})
        tablo.append(mevcut); continue
    m = re.match(r'^\s+d(\d): ilk %\s*(\d+)\s+sizinti (\S+)\s+bar (\S+)\s+sure (\S+) dk\s+oyuncu (\S+) \(balta (\S+)\)', s)
    if m and mevcut is not None:
        mevcut['dalga'][int(m.group(1))] = (int(m.group(2)), m.group(4), m.group(7))
if filtre:
    tablo = [t for t in tablo if filtre in t['ad']]
print(f"{'varyant':22s} {'oyuncu':6s} {'bitir':>5s} {'ilkH':>4s} | " + " | ".join(f"d{i} ilk% bar balta" for i in range(1, 6)))
for t in tablo:
    hucre = []
    for i in range(1, 6):
        v = t['dalga'].get(i)
        hucre.append(f"{v[0]:4d} {v[1]:>4s} {v[2]:>5s}" if v else "  -     -     -")
    print(f"{t['ad']:22s} {t['oyuncu']:6s} {t['bitirme']:5d} {t['ilkHepsi']:4d} | " + " | ".join(hucre))
