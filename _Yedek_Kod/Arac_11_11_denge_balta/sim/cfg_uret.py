"""sim6 icin ayar json'u uretir: zorluk seviyeleri x balta politikalari.
kullanim: python cfg_uret.py cikti.json [ayar_degisim.json]
ayar_degisim.json: {"balta": {...}, "zombi_etki": {...}, "zorluk_balta": {"KOLAY":1.2,...}, "ad_eki": ""} (adaylar icin)
"""
import json, sys, copy

yeni = json.load(open(r'C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\denge11\yeni.json', encoding='utf-8-sig'))
Z = {v['ad']: v['z'] for v in yeni['varyantlar'] if v['ad'] in ('KOLAY', 'ORTA', 'ZOR')}

POLITIKA = {
    'yok':     dict(aktif=False),
    'yedek':   dict(aktif=True, tercih=0.0, yedekEsik=0),
    'karma':   dict(aktif=True, tercih=0.6, yedekEsik=30),
    'baltaci': dict(aktif=True, tercih=1.0, yedekEsik=60),
    'sadece':  dict(aktif=True, tercih=1.0, agirlara=True, yedekEsik=99999, silahYok=True),
}


def uret(degisim=None, politikalar=('yok', 'yedek', 'karma', 'baltaci'), seviyeler=('KOLAY', 'ORTA', 'ZOR'), oyuncular=('iyi', 'usta', 'elit')):
    degisim = degisim or {}
    taban = copy.deepcopy(yeni['taban'])
    varyantlar = []
    for sv in seviyeler:
        for p in politikalar:
            z = copy.deepcopy(Z[sv])
            z['balta'] = degisim.get('zorluk_balta', {}).get(sv, 1.0)
            b = dict(POLITIKA[p])
            b.update(degisim.get('balta', {}))
            if p == 'yok': b['aktif'] = False
            if 'zombi_etki' in degisim: b['etki'] = degisim['zombi_etki']
            varyantlar.append({'ad': f"{sv}/{p}{degisim.get('ad_eki', '')}", 'z': z, 'taban': {'balta': b}})
    return {'oyuncular': list(oyuncular), 'taban': taban, 'varyantlar': varyantlar}


if __name__ == '__main__':
    deg = json.load(open(sys.argv[2], encoding='utf-8-sig')) if len(sys.argv) > 2 else None
    json.dump(uret(deg), open(sys.argv[1], 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    print('yazildi', sys.argv[1])

