# Unity model raporunu JSON'a cevirir ve istenen parcalari pivota gore sinirlarla basar.
# python rapor_oku.py <modeller.txt> <model> [parca_onek1,parca_onek2,...]
import re, sys, json
yol, model = sys.argv[1], sys.argv[2]
onekler = sys.argv[3].split(',') if len(sys.argv) > 3 else None
V = r'\((-?[\d.]+),(-?[\d.]+),(-?[\d.]+)\)'
def v(s): return tuple(float(x) for x in re.match(V, s).groups())
modeller = {}
ad = None
for satir in open(yol, encoding='utf-8-sig'):
    satir = satir.rstrip('\n')
    if satir.startswith('## '):
        ad = satir.split()[1]; modeller[ad] = {'kok': satir, 'dugumler': []}
        continue
    if not satir.startswith('  ') or ad is None: continue
    parcalar = [p.strip() for p in satir.strip().split(' | ')]
    d = {'yol': parcalar[0]}
    for p in parcalar[1:]:
        for k, val in re.findall(r'(\w+)=(\([^)]*\)|[^ ]+)', p):
            d[k] = val
    modeller[ad]['dugumler'].append(d)
json.dump(modeller, open(yol.replace('.txt', '.json'), 'w', encoding='utf-8'), indent=0)
m = modeller[model]
print(m['kok'])
for d in m['dugumler']:
    if onekler and not any(d['yol'].split('/')[-1].startswith(o) for o in onekler): continue
    if 'dunyaMin' not in d:
        print('  %-40s (mesh yok) p=%s r=%s s=%s' % (d['yol'], d.get('p'), d.get('r'), d.get('s'))); continue
    p = v(d['p']); lo = v(d['dunyaMin']); hi = v(d['dunyaMax'])
    print('  %-44s pivotaGore min=(%6.2f,%6.2f,%6.2f) max=(%6.2f,%6.2f,%6.2f) r=%s tri=%s mats=%s' % (
        d['yol'], lo[0]-p[0], lo[1]-p[1], lo[2]-p[2], hi[0]-p[0], hi[1]-p[1], hi[2]-p[2], d['r'], d.get('ucgen'), d.get('mats', '')[:70]))
