# Assets altindaki tum dosyalarin MD5 anlik goruntusu / karsilastirmasi.
# Kullanim: md5_anlik.py al <kok> <json>   |   md5_anlik.py karsilastir <kok> <json>
import sys, os, json, hashlib
mod, kok, js = sys.argv[1], sys.argv[2], sys.argv[3]
def md5(p):
    h = hashlib.md5()
    with open(p, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''):
            h.update(b)
    return h.hexdigest()
simdi = {}
for r, _, ds in os.walk(os.path.join(kok, 'Assets')):
    for d in ds:
        p = os.path.join(r, d)
        simdi[os.path.relpath(p, kok)] = md5(p)
if mod == 'al':
    json.dump(simdi, open(js, 'w', encoding='utf-8'))
    print('dosya:', len(simdi))
else:
    once = json.load(open(js, encoding='utf-8'))
    deg = [k for k in simdi if k in once and once[k] != simdi[k]]
    yeni = [k for k in simdi if k not in once]
    sil = [k for k in once if k not in simdi]
    print(f'degisen {len(deg)}, yeni {len(yeni)}, silinen {len(sil)}')
    for etiket, l in (('DEGISEN', deg), ('YENI', yeni), ('SILINEN', sil)):
        for k in sorted(l)[:40]:
            print(f'  {etiket}: {k}')
