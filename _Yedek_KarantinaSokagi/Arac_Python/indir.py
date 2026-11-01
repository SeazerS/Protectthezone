# Poly Haven indirici: modeller (FBX geometri + glTF malzeme tanimi + JPG/PNG dokular), zemin dokulari, HDRI.
# python indir.py <hedef_klasor>
import json, os, sys, urllib.request, concurrent.futures as cf

HEDEF = sys.argv[1]
UA = {'User-Agent': 'Mozilla/5.0 (Protectthezone sahne hazirlama)'}

MODELLER = {
    # 2k: buyuk / sik bakilan
    'modular_urban_apartments_facade': '2k', 'modular_factory_facade': '2k', 'modular_fire_escape': '2k',
    'covered_car': '2k', 'concrete_road_barrier': '2k', 'concrete_road_barrier_02': '2k',
    'modular_chainlink_fence': '2k', 'portable_generator': '2k', 'tree_small_02': '2k', 'street_lamp_01': '2k',
    # 1k: kucuk esyalar
    'street_lamp_02': '1k', 'rollershutter_door': '1k', 'rollershutter_window_01': '1k', 'utility_box_01': '1k',
    'utility_box_02': '1k', 'power_box_01': '1k', 'fire_hydrant': '1k', 'metal_trash_can': '1k', 'barrel_stove': '1k',
    'Barrel_01': '1k', 'barrel_03': '1k', 'Barrel_02': '1k', 'old_military_crate': '1k', 'wooden_military_crate': '1k',
    'ammo_box': '1k', 'wooden_crate_01': '1k', 'wooden_crate_02': '1k', 'cardboard_box_01': '1k', 'old_tyre': '1k',
    'rusted_wheel_rim_01': '1k', 'exterior_aircon_unit': '1k', 'security_light': '1k', 'water_manhole_cover': '1k',
    'metal_jerrycan': '1k', 'propane_tank': '1k', 'weed_plant_02': '1k', 'grass_medium_01': '1k', 'nettle_plant': '1k',
    'shrub_02': '1k',
}
DOKULAR = {'asphalt_02': '2k', 'concrete_pavement': '2k', 'concrete_floor_worn_001': '2k', 'concrete_debris': '2k',
           'brown_mud_leaves_01': '2k'}
HDRILER = {'kloofendal_overcast_puresky': '4k', 'kloppenheim_07_puresky': '4k'}

def getjson(url):
    req = urllib.request.Request(url, headers=UA)
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.loads(r.read().decode('utf-8'))

def indir(url, yol):
    if os.path.exists(yol) and os.path.getsize(yol) > 0:
        return os.path.getsize(yol)
    os.makedirs(os.path.dirname(yol), exist_ok=True)
    gecici = yol + '.part'
    req = urllib.request.Request(url, headers=UA)
    with urllib.request.urlopen(req, timeout=180) as r, open(gecici, 'wb') as f:
        while True:
            b = r.read(1 << 20)
            if not b: break
            f.write(b)
    os.replace(gecici, yol)
    return os.path.getsize(yol)

isler = []   # (url, yerel yol)
manifest = {'modeller': {}, 'dokular': {}, 'hdri': {}}
for ad, res in MODELLER.items():
    j = getjson('https://api.polyhaven.com/files/' + ad)
    fbx = j['fbx'][res]['fbx']
    gl = j['gltf'][res]['gltf']
    kok = os.path.join(HEDEF, 'modeller', ad)
    isler.append((fbx['url'], os.path.join(kok, ad + '.fbx')))
    isler.append((gl['url'], os.path.join(kok, ad + '.gltf')))
    dokular = []
    for yolad, v in gl.get('include', {}).items():
        if yolad.endswith('.bin'): continue
        isler.append((v['url'], os.path.join(kok, yolad.replace('/', os.sep))))
        dokular.append(yolad)
    manifest['modeller'][ad] = {'res': res, 'fbx': ad + '.fbx', 'gltf': ad + '.gltf', 'dokular': dokular}
for ad, res in DOKULAR.items():
    j = getjson('https://api.polyhaven.com/files/' + ad)
    kok = os.path.join(HEDEF, 'dokular', ad)
    kayit = {}
    for anahtar, tur in (('Diffuse', 'diff'), ('nor_gl', 'nor_gl'), ('arm', 'arm'), ('AO', 'ao'), ('Rough', 'rough')):
        if anahtar in j and res in j[anahtar]:
            e = j[anahtar][res]
            v = e.get('jpg') or e.get('png')
            if not v: continue
            uz = os.path.splitext(v['url'])[1]
            isler.append((v['url'], os.path.join(kok, '%s_%s_%s%s' % (ad, tur, res, uz))))
            kayit[tur] = '%s_%s_%s%s' % (ad, tur, res, uz)
    manifest['dokular'][ad] = kayit
for ad, res in HDRILER.items():
    j = getjson('https://api.polyhaven.com/files/' + ad)
    v = j['hdri'][res]['hdr']
    yol = os.path.join(HEDEF, 'hdri', '%s_%s.hdr' % (ad, res))
    isler.append((v['url'], yol))
    manifest['hdri'][ad] = os.path.basename(yol)

toplam = 0
hatalar = []
with cf.ThreadPoolExecutor(max_workers=8) as ex:
    fut = {ex.submit(indir, u, y): (u, y) for u, y in isler}
    for f in cf.as_completed(fut):
        u, y = fut[f]
        try:
            toplam += f.result()
        except Exception as e:
            hatalar.append((u, str(e)))
json.dump(manifest, open(os.path.join(HEDEF, 'manifest.json'), 'w', encoding='utf-8'), indent=1)
print('dosya: %d  toplam: %.1f MB  hata: %d' % (len(isler), toplam / 1e6, len(hatalar)))
for h in hatalar[:20]: print('HATA', h)
