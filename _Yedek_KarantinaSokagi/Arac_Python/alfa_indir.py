# Alfa/opaklik haritalarini indirir (glTF JPG'lerinde alfa yok). python alfa_indir.py <ph_klasoru>
import json, os, sys, urllib.request
kok = sys.argv[1]
man = json.load(open(os.path.join(kok, 'manifest.json'), encoding='utf-8'))
UA = {'User-Agent': 'Mozilla/5.0 (Protectthezone sahne hazirlama)'}
sonuc = {}
for ad, bilgi in man['modeller'].items():
    res = bilgi['res']
    req = urllib.request.Request('https://api.polyhaven.com/files/' + ad, headers=UA)
    j = json.loads(urllib.request.urlopen(req, timeout=60).read().decode('utf-8'))
    anahtarlar = [k for k in j if ('alpha' in k.lower() or 'opacity' in k.lower())]
    for k in anahtarlar:
        e = j[k].get(res) or j[k].get('1k')
        if not e: continue
        v = e.get('png') or e.get('jpg') or next(iter(e.values()))
        uz = os.path.splitext(v['url'])[1]
        yol = os.path.join(kok, 'modeller', ad, 'textures', '%s__%s%s' % (ad, k, uz))
        if not os.path.exists(yol):
            r = urllib.request.urlopen(urllib.request.Request(v['url'], headers=UA), timeout=120).read()
            open(yol, 'wb').write(r)
        sonuc.setdefault(ad, {})[k] = os.path.basename(yol)
json.dump(sonuc, open(os.path.join(kok, 'alfalar.json'), 'w', encoding='utf-8'), indent=1)
for a, v in sonuc.items(): print(a, v)
