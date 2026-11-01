import sys, re
def oku(y):
    d = {}; ad = None
    for s in open(y, encoding='utf-8-sig'):
        if s.startswith('## '): ad = s.split()[1]; d[ad] = {'kok': s.strip()}; continue
        if s.startswith('  ') and ad:
            p = [x.strip() for x in s.strip().split(' | ')]
            d[ad][p[0]] = s.strip()
    return d
a, b = oku(sys.argv[1]), oku(sys.argv[2])
for m in ['modular_urban_apartments_facade', 'modular_factory_facade', 'concrete_road_barrier', 'street_lamp_01', 'fire_hydrant', 'exterior_aircon_unit', 'wooden_military_crate']:
    print('##', m)
    print('  ESKI', a[m]['kok'][len(m)+3:][:150]); print('  YENI', b[m]['kok'][len(m)+3:][:150])
    for k in ['wall_standard_standard_01', 'window_centered_large_01', 'crown_standard_standard_01', 'concrete_road_barrier', 'street_lamp_01', 'fire_hydrant', 'exterior_aircon_unit', 'wooden_military_crate']:
        if k in a[m] and k in b[m]:
            def kisa(s): return re.sub(r'\| mats=.*', '', s)[:250]
            print('   E', kisa(a[m][k])); print('   Y', kisa(b[m][k]))
