# glTF malzeme tanimlarini Unity tarafinin okuyacagi sade bir JSON'a cevirir + ozet basar.
# python malzeme_ozet.py <ph_klasoru>
import json, os, sys
from PIL import Image

kok = sys.argv[1]
man = json.load(open(os.path.join(kok, 'manifest.json'), encoding='utf-8'))
cikti = {}
for ad, bilgi in man['modeller'].items():
    g = json.load(open(os.path.join(kok, 'modeller', ad, bilgi['gltf']), encoding='utf-8'))
    def uri(tex):
        if tex is None: return None
        return g['images'][g['textures'][tex['index']]['source']]['uri']
    mats = []
    for m in g.get('materials', []):
        p = m.get('pbrMetallicRoughness', {})
        d = {
            'ad': m['name'],
            'base': uri(p.get('baseColorTexture')),
            'baseFactor': p.get('baseColorFactor', [1, 1, 1, 1]),
            'mr': uri(p.get('metallicRoughnessTexture')),
            'metal': p.get('metallicFactor', 1.0),
            'rough': p.get('roughnessFactor', 1.0),
            'normal': uri(m.get('normalTexture')),
            'occ': uri(m.get('occlusionTexture')),
            'emis': uri(m.get('emissiveTexture')),
            'emisFactor': m.get('emissiveFactor', [0, 0, 0]),
            'alpha': m.get('alphaMode', 'OPAQUE'),
            'cutoff': m.get('alphaCutoff', 0.5),
            'cift': m.get('doubleSided', False),
        }
        # baz dokuda gercekten alfa var mi?
        if d['base']:
            yol = os.path.join(kok, 'modeller', ad, d['base'].replace('/', os.sep))
            try:
                im = Image.open(yol)
                d['baseAlfaVar'] = im.mode in ('RGBA', 'LA') or ('transparency' in im.info)
                d['boyut'] = im.size
            except Exception as e:
                d['baseAlfaVar'] = False
        mats.append(d)
    # dugum (parca) sayisi ve ucgen
    tri = 0
    for me in g['meshes']:
        for pr in me['primitives']:
            if 'indices' in pr: tri += g['accessors'][pr['indices']]['count'] // 3
    cikti[ad] = {'res': bilgi['res'], 'malzemeler': mats, 'dugum': len(g['nodes']), 'ucgen': tri}
json.dump(cikti, open(os.path.join(kok, 'malzemeler.json'), 'w', encoding='utf-8'), indent=1)
for ad, v in cikti.items():
    boy = sum(os.path.getsize(os.path.join(r, f)) for r, _, fs in os.walk(os.path.join(kok, 'modeller', ad)) for f in fs)
    print('%-34s %s %6.1fMB dugum=%-4d ucgen=%-7d %s' % (ad, v['res'], boy / 1e6, v['dugum'], v['ucgen'],
          ' | '.join('%s[%s%s%s]' % (m['ad'].replace(ad + '_', '').replace(ad, '*')[:22], m['alpha'][0], 'a' if m.get('baseAlfaVar') else '', 'e' if m['emis'] else '') for m in v['malzemeler'])))
