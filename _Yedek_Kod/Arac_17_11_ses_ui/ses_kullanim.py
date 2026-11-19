# hangi ses dosyasi hicbir sahne / prefab / varlik / kodda kullanilmiyor: GUID taramasi (yaml) + dosya adi taramasi (cs, Resources.Load)
# python ses_kullanim.py <proje kok>
import os, re, sys
kok = sys.argv[1]
assets = os.path.join(kok, 'Assets')
sesler = {}
for d, _, fs in os.walk(os.path.join(assets, 'Audio')):
    for f in fs:
        if f.lower().endswith(('.wav', '.mp3', '.ogg')):
            m = open(os.path.join(d, f + '.meta'), encoding='utf-8', errors='ignore').read()
            g = re.search(r'^guid: (\w+)', m, re.M).group(1)
            sesler[g] = os.path.relpath(os.path.join(d, f), assets)
kullanan = {g: [] for g in sesler}
yaml_uz = ('.unity', '.prefab', '.asset', '.mat', '.controller', '.anim', '.mixer', '.overrideController')
cs_metin = []
for d, _, fs in os.walk(assets):
    for f in fs:
        yol = os.path.join(d, f)
        if f.lower().endswith(yaml_uz):
            try: ic = open(yol, encoding='utf-8', errors='ignore').read()
            except Exception: continue
            for g in sesler:
                if g in ic: kullanan[g].append(os.path.relpath(yol, assets))
        elif f.endswith('.cs'):
            cs_metin.append(open(yol, encoding='utf-8', errors='ignore').read())
tum_cs = '\n'.join(cs_metin)
bos = []
for g, ad in sorted(sesler.items(), key=lambda kv: kv[1]):
    ad_siz = os.path.splitext(os.path.basename(ad))[0]
    if not kullanan[g] and ad_siz not in tum_cs:
        bos.append(ad)
print(f'{len(sesler)} ses dosyasi, hicbir yerde kullanilmayan {len(bos)}:')
for b in bos: print('  ', b)
