# Kopya -> gercek proje esitleme (Assets altinda). Gelistirme/test araclari haric.
# Kullanim: esitle.py <kopya_kok> <gercek_kok> [--uygula] [--yedek-ortak <klasor>] [--yedek-karantina <klasor>] [--sil "a;b"]
#  - Gercekte olup kopyada olmayan dosyalara DOKUNMAZ (kopyada eksik POLYGON malzemeleri vardi); sadece --sil listesi silinir.
#  - Uzerine yazilacak her dosyanin gercek surumu, yedekte yoksa once yedeklenir (ortak dosyalar -> --yedek-ortak,
#    KarantinaSokagi -> --yedek-karantina; proje kokune gore); MD5'i yedek klasorundeki MD5_liste.txt'ye eklenir.
import sys, os, hashlib, shutil

kopya, gercek = sys.argv[1], sys.argv[2]
uygula = '--uygula' in sys.argv
GELISTIRME = {'KarantinaOnizleme', 'KarantinaOyunOnizleme', 'KarantinaPerf', 'KarantinaZombiTest', 'KarantinaYenidenBaslaTest',
              'KarantinaKutuTest', 'KarantinaSeviyeDengesi', 'KarantinaVurusOnizleme', 'KarantinaKasOlcum', 'KarantinaOlcu',
              'KarantinaYukTesti', 'KarantinaSesTesti', 'KarantinaDumanTest', 'KarantinaSahneKarsilastir', 'KarantinaCesetTest', 'KarantinaUiOnizleme', 'KarantinaMenuTest', 'KarantinaSavunmaTest',
              'KarantinaMenuGorsel'}


def secenek(ad, varsayilan):
    return sys.argv[sys.argv.index(ad) + 1] if ad in sys.argv else varsayilan


# Silinecekler sadece acik liste: --sil "yol1;yol2" (3. turda Assets/KarantinaSokagi/Prefab/Mermiler_Sabit.prefab(.meta))
SIL = [y for y in secenek('--sil', '').split(';') if y]
YEDEK_ORTAK = os.path.join(gercek, secenek('--yedek-ortak', os.path.join('_Yedek_Kod', 'once_13_madde')))
YEDEK_KARANTINA = os.path.join(gercek, secenek('--yedek-karantina', os.path.join('_Yedek_KarantinaSokagi', 'once_3_tur')))


def gelistirme_mi(rel):
    taban = os.path.basename(rel).split('.')[0]
    return rel.replace('\\', '/').startswith('Assets/KarantinaSokagi/Editor/') and taban in GELISTIRME


def md5(p):
    h = hashlib.md5()
    with open(p, 'rb') as f:
        for b in iter(lambda: f.read(1 << 20), b''):
            h.update(b)
    return h.hexdigest().upper()


def yedek_klasoru(rel):
    return YEDEK_KARANTINA if rel.replace('\\', '/').startswith('Assets/KarantinaSokagi/') else YEDEK_ORTAK


yeni, degisen = [], []
for kok, _, dosyalar in os.walk(os.path.join(kopya, 'Assets')):
    for d in dosyalar:
        k = os.path.join(kok, d)
        rel = os.path.relpath(k, kopya)
        if gelistirme_mi(rel):
            continue
        g = os.path.join(gercek, rel)
        if not os.path.exists(g):
            yeni.append(rel)
        elif os.path.getsize(g) != os.path.getsize(k) or md5(g) != md5(k):
            degisen.append(rel)

# Yedek MD5 listesine gore: yedeklendikten sonra gercek projede degismis dosya var mi (kullanici degisikligi)?
for yk in (YEDEK_ORTAK, YEDEK_KARANTINA):
    liste = os.path.join(yk, 'MD5_liste.txt')
    if not os.path.exists(liste):
        continue
    for satir in open(liste, encoding='utf-8-sig'):
        parca = satir.strip().split(None, 1)
        if len(parca) != 2:
            continue
        h, rel = parca
        g = os.path.join(gercek, rel)
        if os.path.exists(g) and md5(g) != h.upper():
            print(f'!! YEDEKTEN SONRA GERCEKTE DEGISMIS: {rel}')

yedeklenecek = [r for r in degisen if not os.path.exists(os.path.join(yedek_klasoru(r), r))]


def ozet(etiket, liste):
    print(f'== {etiket}: {len(liste)}')
    klasorler = {}
    for r in liste:
        klasorler.setdefault(os.path.dirname(r), []).append(os.path.basename(r))
    for kl, ds in sorted(klasorler.items()):
        if len(ds) > 6:
            print(f'   {kl}\\ ({len(ds)} dosya)')
        else:
            for d in ds:
                print(f'   {os.path.join(kl, d)}')


ozet('YENI', yeni)
ozet('DEGISEN', degisen)
ozet('ONCE YEDEKLENECEK (yedekte yok)', yedeklenecek)
print(f'== SILINECEK (sadece liste): {[r for r in SIL if os.path.exists(os.path.join(gercek, r))]}')
if uygula:
    for rel in yedeklenecek:
        yk = yedek_klasoru(rel)
        hedef = os.path.join(yk, rel)
        os.makedirs(os.path.dirname(hedef), exist_ok=True)
        shutil.copy2(os.path.join(gercek, rel), hedef)
        meta = os.path.join(gercek, rel + '.meta')
        if os.path.exists(meta) and not os.path.exists(hedef + '.meta'):
            shutil.copy2(meta, hedef + '.meta')
        with open(os.path.join(yk, 'MD5_liste.txt'), 'a', encoding='utf-8') as f:
            f.write(f'{md5(os.path.join(gercek, rel))}  {rel}\n')
    for rel in SIL:
        g = os.path.join(gercek, rel)
        if os.path.exists(g):
            yk = yedek_klasoru(rel)
            hedef = os.path.join(yk, rel)
            os.makedirs(os.path.dirname(hedef), exist_ok=True)
            shutil.copy2(g, hedef)
    for rel in yeni + degisen:
        hedef = os.path.join(gercek, rel)
        os.makedirs(os.path.dirname(hedef), exist_ok=True)
        shutil.copy2(os.path.join(kopya, rel), hedef)
    for rel in SIL:
        g = os.path.join(gercek, rel)
        if os.path.exists(g):
            os.remove(g)
    # dogrulama
    hatali = [r for r in yeni + degisen if md5(os.path.join(gercek, r)) != md5(os.path.join(kopya, r))]
    print(f'UYGULANDI: {len(yedeklenecek)} yedeklendi, {len(yeni)} yeni + {len(degisen)} degisen kopyalandi, '
          f'{sum(1 for r in SIL if not os.path.exists(os.path.join(gercek, r)))} silindi; MD5 uyusmayan: {len(hatali)}')
