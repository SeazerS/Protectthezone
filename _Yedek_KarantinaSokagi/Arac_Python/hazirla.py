# Indirilen Poly Haven dosyalarini Unity projesine (KOPYA) hazirlar.
#  - ARM (R=AO, G=puruz, B=metal) -> URP Lit maskesi _ms.png (R=metal, G=AO, A=duzgunluk); Metallic ve Occlusion slotlarina ayni doku verilir
#  - alfa haritasi olan doku setleri -> _rgba.png (renk + alfa)
#  - kurulum.json: Unity tarafindaki malzeme kurucusu icin tek kaynak
# python hazirla.py <ph_klasoru> <proje_kopyasi>
import json, os, shutil, sys
import numpy as np
from PIL import Image

ph, proje = sys.argv[1], sys.argv[2]
HEDEF = os.path.join(proje, 'Assets', 'KarantinaSokagi')
man = json.load(open(os.path.join(ph, 'manifest.json'), encoding='utf-8'))
mats = json.load(open(os.path.join(ph, 'malzemeler.json'), encoding='utf-8'))
alfalar = json.load(open(os.path.join(ph, 'alfalar.json'), encoding='utf-8'))
ATLA = {'tree_small_02'}  # 2 milyon ucgen - oyun icin cok agir

def set_adi(uri):
    ad = os.path.basename(uri)
    for anahtar in ('_diff_', '_nor_gl_', '_arm_'):
        if anahtar in ad:
            return ad.split(anahtar)[0]
    return os.path.splitext(ad)[0]

def maske_yaz(arm_yol, cikti, metal_f, puruz_f, azami=None):
    im = Image.open(arm_yol).convert('RGB')
    if azami and max(im.size) > azami:
        im = im.resize((azami, azami * im.size[1] // im.size[0]), Image.LANCZOS)
    a = np.asarray(im).astype(np.float32) / 255.0
    ao, puruz, metal = a[..., 0], a[..., 1] * puruz_f, a[..., 2] * metal_f
    # Bazi Poly Haven varliklarinda (cop kutusu, yangin merdiveni, varil sobasi...) R kanali bos: AO yok demek.
    # Bos AO'yu oldugu gibi kullanmak yuzeyi golgede kapkara yapar.
    if ao.mean() < 30.0 / 255.0:
        ao = np.ones_like(ao)
    m = np.zeros(a.shape[:2] + (4,), np.float32)
    m[..., 0] = metal
    m[..., 1] = ao
    m[..., 2] = 0.0
    m[..., 3] = 1.0 - np.clip(puruz, 0, 1)
    Image.fromarray((np.clip(m, 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA').save(cikti, optimize=True)

def rgba_yaz(diff_yol, alfa_yol, cikti):
    d = Image.open(diff_yol).convert('RGB')
    al = Image.open(alfa_yol).convert('L').resize(d.size, Image.BILINEAR)
    r = d.copy(); r.putalpha(al)
    r.save(cikti, optimize=True)
    a = np.asarray(al).astype(np.float32) / 255.0
    return float((a < 0.5).mean())

kurulum = {'modeller': {}, 'zemin': {}, 'hdri': {}}
for ad, bilgi in man['modeller'].items():
    if ad in ATLA: continue
    kaynak = os.path.join(ph, 'modeller', ad)
    hedef = os.path.join(HEDEF, 'Modeller', ad)
    os.makedirs(hedef, exist_ok=True)
    shutil.copy2(os.path.join(kaynak, bilgi['fbx']), os.path.join(hedef, ad + '.fbx'))
    dok = os.path.join(HEDEF, 'Dokular', ad)
    os.makedirs(dok, exist_ok=True)
    al = alfalar.get(ad, {})
    setler = {}
    kayitlar = []
    for m in mats[ad]['malzemeler']:
        s = set_adi(m['base']) if m['base'] else None
        sonek = s[len(ad):].lstrip('_') if s and s.startswith(ad) else (s or '')
        # alfa: once set son ekine gore, sonra tek-setli varliklarda genel ad
        alfa_dosya = None
        for k in ([sonek + '_alpha', sonek + '_opacity'] if sonek else []) + (['Alpha', 'opacity', 'alpha'] if not sonek else []):
            if k in al: alfa_dosya = al[k]; break
        anahtar = (s, alfa_dosya is not None)
        if s and anahtar not in setler:
            kayit = {}
            diff = os.path.join(kaynak, m['base'].replace('/', os.sep))
            if alfa_dosya:
                cikti = '%s_rgba.png' % s
                oran = rgba_yaz(diff, os.path.join(kaynak, 'textures', alfa_dosya), os.path.join(dok, cikti))
                kayit['base'] = cikti; kayit['alfaOran'] = oran
            else:
                shutil.copy2(diff, os.path.join(dok, os.path.basename(diff)))
                kayit['base'] = os.path.basename(diff)
            if m['normal']:
                nyol = os.path.join(kaynak, m['normal'].replace('/', os.sep))
                if not os.path.exists(os.path.join(dok, os.path.basename(nyol))):
                    shutil.copy2(nyol, os.path.join(dok, os.path.basename(nyol)))
                kayit['normal'] = os.path.basename(nyol)
            if m['mr']:
                cikti = '%s_ms_m%d_r%d.png' % (s, round(m['metal'] * 100), round(m['rough'] * 100))
                maske_yaz(os.path.join(kaynak, m['mr'].replace('/', os.sep)), os.path.join(dok, cikti), m['metal'], m['rough'], 1024)
                kayit['mask'] = cikti
            setler[anahtar] = kayit
        k = dict(setler.get(anahtar, {}))
        k.update({'ad': m['ad'], 'alpha': m['alpha'], 'cutoff': m['cutoff'], 'cift': m['cift'],
                  'baseFactor': m['baseFactor'], 'metal': m['metal'], 'rough': m['rough'], 'set': s})
        kayitlar.append(k)
    kurulum['modeller'][ad] = {'fbx': 'Assets/KarantinaSokagi/Modeller/%s/%s.fbx' % (ad, ad),
                               'dokuKlasoru': 'Assets/KarantinaSokagi/Dokular/' + ad, 'malzemeler': kayitlar,
                               'ucgen': mats[ad]['ucgen']}
for ad, dosyalar in man['dokular'].items():
    kaynak = os.path.join(ph, 'dokular', ad)
    hedef = os.path.join(HEDEF, 'Zemin', ad)
    os.makedirs(hedef, exist_ok=True)
    k = {}
    shutil.copy2(os.path.join(kaynak, dosyalar['diff']), os.path.join(hedef, dosyalar['diff'])); k['base'] = dosyalar['diff']
    shutil.copy2(os.path.join(kaynak, dosyalar['nor_gl']), os.path.join(hedef, dosyalar['nor_gl'])); k['normal'] = dosyalar['nor_gl']
    cikti = '%s_ms.png' % ad
    maske_yaz(os.path.join(kaynak, dosyalar['arm']), os.path.join(hedef, cikti), 0.0, 1.0); k['mask'] = cikti
    kurulum['zemin'][ad] = dict(k, klasor='Assets/KarantinaSokagi/Zemin/' + ad)
os.makedirs(os.path.join(HEDEF, 'Gokyuzu'), exist_ok=True)
for ad, dosya in man['hdri'].items():
    shutil.copy2(os.path.join(ph, 'hdri', dosya), os.path.join(HEDEF, 'Gokyuzu', dosya))
    kurulum['hdri'][ad] = 'Assets/KarantinaSokagi/Gokyuzu/' + dosya
# Unity JsonUtility sozluk okuyamaz: dizi bicimi
unity = {'modeller': [dict(v, ad=k) for k, v in kurulum['modeller'].items()],
         'zemin': [dict(v, ad=k) for k, v in kurulum['zemin'].items()],
         'hdri': [{'ad': k, 'yol': v} for k, v in kurulum['hdri'].items()]}
os.makedirs(os.path.join(HEDEF, 'Editor'), exist_ok=True)
json.dump(unity, open(os.path.join(HEDEF, 'Editor', 'kurulum.json'), 'w', encoding='utf-8'), indent=1, ensure_ascii=False)
eski = os.path.join(HEDEF, 'Editor_kurulum.json')
if os.path.exists(eski): os.remove(eski)
# Ozet
for ad, v in kurulum['modeller'].items():
    print('%-34s %s' % (ad, ' | '.join('%s:%s%s%s' % (m['ad'].replace(ad, '*')[:24], m['alpha'][0], '+A%.2f' % m['alfaOran'] if 'alfaOran' in m else '', '' if 'mask' in m else ' (maske yok)') for m in v['malzemeler'])))
boy = sum(os.path.getsize(os.path.join(r, f)) for r, _, fs in os.walk(HEDEF) for f in fs)
print('KarantinaSokagi toplam: %.1f MB' % (boy / 1e6))
