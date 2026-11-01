# Son esitlemeden (kopyanin o anki MD5 anlik goruntusu) bu yana GERCEK projede degisen / eklenen / silinen dosyalar
# (kullanicinin kendi calismasi - ustune yazilmamali). Kullanim: kullanici_degisiklik.py <gercek_kok> <bazi.json>
import sys, os, json, hashlib

kok, js = sys.argv[1], sys.argv[2]
bazi = json.load(open(js, encoding='utf-8'))


def md5(p):
    h = hashlib.md5()
    with open(p, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''):
            h.update(b)
    return h.hexdigest()


degisen, yeni = [], []
simdi = set()
for r, _, ds in os.walk(os.path.join(kok, 'Assets')):
    for d in ds:
        p = os.path.join(r, d)
        rel = os.path.relpath(p, kok)
        simdi.add(rel)
        if rel in bazi:
            if md5(p) != bazi[rel]:
                degisen.append(rel)
        else:
            yeni.append(rel)
silinen = [k for k in bazi if k not in simdi and not k.replace('\\', '/').startswith('Assets/POLYGON city pack/')]
print(f'degisen {len(degisen)}, yeni {len(yeni)}, silinen {len(silinen)}')
for e, l in (('DEGISEN', degisen), ('YENI', yeni), ('SILINEN', silinen)):
    for k in sorted(l)[:60]:
        print(f'  {e}: {k}')
