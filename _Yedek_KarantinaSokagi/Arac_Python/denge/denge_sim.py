# Protectthezone dalga dengesi simulasyonu (1 sn adimli, Monte Carlo).
# Amac: mermi/bomba arzi ile zombi can havuzunu karsilastirip StageData degerlerini secmek.
# Varsayimlar bilincli olarak "ortalama oyuncu" icin; sonuc yon gostericidir, kesin degil.
import random, math, statistics, sys, json

# ---- silahlar (sahne degerleri: SampleScene override + prefab) ----
SILAH = {
    #          guc  atis_araligi sarjor dolum_sn  isabet  menzil
    'Keles':   dict(guc=15,  aralik=0.10, sarjor=20, dolum=2.2, isabet=0.55, menzil=90),
    'Pompali': dict(guc=50,  aralik=0.60, sarjor=4,  dolum=3.0, isabet=None, menzil=25, sacma=6),
    'Magnum':  dict(guc=20,  aralik=0.70, sarjor=9,  dolum=3.0, isabet=0.65, menzil=60),
    'Sniper':  dict(guc=100, aralik=1.50, sarjor=5,  dolum=3.2, isabet=0.80, menzil=200),
}
KUTU_MERMI = {'Keles': 30, 'Pompali': 10, 'Magnum': 15, 'Sniper': 5}
BASLANGIC = {'Keles': 120, 'Pompali': 30, 'Magnum': 28, 'Sniper': 20}
KAFA_ORANI = {'Keles': 0.12, 'Pompali': 0.10, 'Magnum': 0.2, 'Sniper': 0.35}

# ---- zombiler (prefab degerleri) ----
ZOMBI = {
    'Girlscout': dict(can=90,  guc=0.05, hiz=1.5),
    'cop':       dict(can=120, guc=0.09, hiz=1.5),
    'War':       dict(can=130, guc=0.10, hiz=1.5),
    'Zgirl':     dict(can=110, guc=0.10, hiz=2.0),
    'Parasite':  dict(can=350, guc=0.15, hiz=1.5 * 2.5),   # prefab: hiz 1.5 x rastgele 2-3 carpan
    'Pump':      dict(can=2000, guc=0.20, hiz=1.3 * 1.1, bomba_oldurur=True),
    'Boss':      dict(can=6000, guc=0.06, hiz=1.3, bomba=600, yumruk_sn=1.6),
}

def asamalar(p):
    """p: ayarlanabilir parametreler sozlugu (mermiCarpani, bomba araliklari vs.)."""
    if 'tablo' in p:
        return [dict(a) for a in p['tablo']]
    taban = [
        dict(n=14, aralik=4.5, kac=1, sinir=8,  can=1.00, hiz=1.00, hasar=1.00,
             tur={'Girlscout': 3, 'cop': 2, 'War': 1}, saglik=18, mermi=12, bomba=26),
        dict(n=22, aralik=3.6, kac=1, sinir=12, can=1.12, hiz=1.04, hasar=1.10,
             tur={'Girlscout': 2, 'cop': 2, 'War': 2, 'Zgirl': 2}, saglik=20, mermi=12, bomba=26),
        dict(n=30, aralik=3.8, kac=2, sinir=16, can=1.25, hiz=1.08, hasar=1.20,
             tur={'Girlscout': 2, 'cop': 2, 'War': 2, 'Zgirl': 2, 'Parasite': 1}, saglik=20, mermi=11, bomba=24),
        dict(n=40, aralik=3.6, kac=2, sinir=20, can=1.40, hiz=1.12, hasar=1.30,
             tur={'Girlscout': 2, 'cop': 2, 'War': 2, 'Zgirl': 2, 'Parasite': 2, 'Pump': 1}, saglik=22, mermi=10, bomba=22),
        dict(n=52, aralik=3.4, kac=3, sinir=26, can=1.55, hiz=1.16, hasar=1.40,
             tur={'Girlscout': 2, 'cop': 2, 'War': 2, 'Zgirl': 2, 'Parasite': 2, 'Pump': 2}, saglik=22, mermi=9, bomba=20,
             boss=True, bossCan=1.0, bossHasar=None),
    ]
    for i, a in enumerate(taban):
        a['mermiCarpani'] = p['mermiCarpani'][i]
        a['bomba'] = p['bomba'][i]
        a['mermi'] = p['mermiAralik'][i]
        if 'tur5' in p and i == 4:
            a['tur'] = p['tur5']
        if i == 4:
            a['bossCan'] = p['bossCan']
            a['bossHasar'] = p['bossHasar']
    return taban

YOL = 135.0          # dogma -> savunma hatti ortalama yol (m), NavMesh olcumu 123-148
KUTU_UZAKLIK = None  # parametreden

def pompali_isabet(mesafe):
    # 6 sacma, 3 derece sapma: 5 m'de hepsi, 25 m'de ~1/4'u
    return max(0.15, min(1.0, 1.15 - mesafe / 22.0))

def simule(p, tohum, ayrinti=False):
    rnd = random.Random(tohum)
    mermi = dict(BASLANGIC)
    sarjor = {k: SILAH[k]['sarjor'] for k in SILAH}
    bomba = 5
    saglik_kiti = 1
    bar = 1.0
    sonuc = []
    t_toplam = 0.0
    for ai, a in enumerate(asamalar(p)):
        gece = p['gece']  # ortalama gece agirligi
        can_c = a['can'] * (1 + 0.25 * gece)
        hiz_c = a['hiz'] * (1 + 0.15 * gece)
        zombiler = []   # [kalan_can, mesafe, hiz, guc, tur]
        kalan = a['n']
        spawn_saati = 0.0
        t = 0.0
        tur_liste = [k for k, w in a['tur'].items() for _ in range(w)]
        boss_bekliyor = a.get('boss', False)
        dogan = 0
        bar = 1.0  # her dalga tam bar (GameManager.LoadStage)
        kutular_haritada = min(p['maxKutu'], 9)
        kutu_bekleyen = []  # yeniden dogma zamanlari
        bomba_kutusu_hazir = False
        bomba_sayac = a['bomba']
        saglik_kutusu_hazir = False
        saglik_sayac = a['saglik']
        yolculuk = 0.0
        sizinti = 0
        mermi_alinan = 0
        harcanan = {k: 0 for k in SILAH}
        bomba_harcanan = 0
        dolum_kalan = {k: 0.0 for k in SILAH}
        bitti = False
        olen = 0
        hedef_toplam = a['n'] + (1 if a.get('boss') else 0)
        while not bitti and t < 1200:
            dt = 1.0
            t += dt
            # --- dogma ---
            spawn_saati += dt
            if spawn_saati >= a['aralik'] and kalan > 0:
                spawn_saati = 0.0
                for _ in range(a['kac']):
                    if kalan <= 0 or len(zombiler) >= a['sinir']:
                        break
                    tur = rnd.choice(tur_liste)
                    z = ZOMBI[tur]
                    zombiler.append([z['can'] * can_c, YOL + p.get('ekYol', 0) + rnd.uniform(-12, 12), z['hiz'] * hiz_c * rnd.uniform(0.85, 1.15),
                                     z['guc'] * a['hasar'], tur, 0.0])
                    kalan -= 1
                    dogan += 1
                if boss_bekliyor and dogan >= a['n'] * 0.5:
                    boss_bekliyor = False
                    z = ZOMBI['Boss']
                    bh = a['bossHasar'] if a['bossHasar'] is not None else a['hasar']
                    zombiler.append([z['can'] * a['bossCan'] * (1 + 0.25 * gece), YOL, z['hiz'] * hiz_c, z['guc'] * bh, 'Boss', 2.8])
            # --- kutular ---
            for i in range(len(kutu_bekleyen) - 1, -1, -1):
                kutu_bekleyen[i] -= dt
                if kutu_bekleyen[i] <= 0:
                    kutu_bekleyen.pop(i)
                    kutular_haritada += 1
            if not bomba_kutusu_hazir:
                bomba_sayac -= dt
                if bomba_sayac <= 0:
                    bomba_kutusu_hazir = True
            if not saglik_kutusu_hazir:
                saglik_sayac -= dt
                if saglik_sayac <= 0:
                    saglik_kutusu_hazir = True
            # --- zombi hareketi / saldiri ---
            for z in zombiler:
                if z[4] == 'Boss' and z[5] > 0:
                    z[5] -= dt
                    continue
                if z[1] > 0:
                    hiz = z[2] * (2.0 if z[4] == 'Boss' and z[0] < ZOMBI['Boss']['can'] * a['bossCan'] * 0.5 else 1.0)
                    z[1] -= hiz * dt
                if z[1] <= 0:
                    if z[4] == 'Boss':
                        z[5] = -1
                        # yumruk: bossHasar etkisi; saldiri klibi 1.6 sn (animator.speed=1 duzeltmesiyle)
                        if rnd.random() < dt / p['bossYumrukSn']:
                            bar -= z[3]
                            HASAR_TUR['Boss'] = HASAR_TUR.get('Boss', 0) + z[3]
                    else:
                        bar -= z[3]
                        z[0] = -1
                        sizinti += 1
                        HASAR_TUR[z[4]] = HASAR_TUR.get(z[4], 0) + z[3]
            zombiler_once = len(zombiler)
            zombiler = [z for z in zombiler if z[0] > 0]
            olen += zombiler_once - len(zombiler)
            # saglik kiti: bar %60 alti
            if bar < 0.6 and saglik_kiti > 0:
                saglik_kiti -= 1
                bar = min(1.0, bar + 0.195)
            if bar <= 0:
                sonuc.append(dict(asama=ai + 1, durum='KAYBETTI', t=t, sizinti=sizinti))
                return sonuc, False
            # --- oyuncu ---
            if yolculuk > 0:
                yolculuk -= dt
                if yolculuk <= 0:
                    # kutu alindi
                    if kutular_haritada > 0:
                        kutular_haritada -= 1
                        kutu_bekleyen.append(a['mermi'])
                        tur = rnd.choice(list(KUTU_MERMI))
                        ek = max(1, round(KUTU_MERMI[tur] * a['mermiCarpani']))
                        mermi[tur] += ek
                        mermi_alinan += 1
                    if bomba_kutusu_hazir and rnd.random() < p['bombaKutuAlmaOlas']:
                        bomba_kutusu_hazir = False
                        bomba_sayac = a['bomba']
                        bomba += 1
                    if saglik_kutusu_hazir and rnd.random() < 0.5:
                        saglik_kutusu_hazir = False
                        saglik_sayac = a['saglik']
                        saglik_kiti += 1
                continue
            yakin = [z for z in zombiler if z[1] < 90]
            en_yakin = min((z[1] for z in zombiler), default=999)
            toplam_mermi = sum(mermi.values()) + sum(sarjor.values())
            kutu_var = kutular_haritada > 0
            # kutuya gitme karari: yakin tehlike yoksa ya da mermi bitmek uzereyse
            if kutu_var and ((en_yakin > p['gitmeEsigi'] and rnd.random() < p['gitmeIstegi']) or toplam_mermi < 25):
                yolculuk = 2 * p['kutuUzaklik'] / p['kosu'] + 1.0
                continue
            if bomba_kutusu_hazir and en_yakin > 60 and rnd.random() < 0.15:
                yolculuk = 2 * p['kutuUzaklik'] / p['kosu'] + 1.0
                continue
            if not yakin:
                continue
            hedef = min(yakin, key=lambda z: z[1])
            # bomba: balkabagi ya da 3+ kume, 35 m icinde
            if bomba > 0:
                pump = [z for z in yakin if z[4] == 'Pump' and z[1] < 35]
                kume = [z for z in yakin if z[1] < 30]
                if pump or len(kume) >= 4:
                    bomba -= 1
                    bomba_harcanan += 1
                    merkez = pump[0][1] if pump else kume[0][1]
                    for z in zombiler:
                        if abs(z[1] - merkez) < 4.0 and rnd.random() < 0.7:
                            if z[4] == 'Boss':
                                z[0] -= ZOMBI['Boss']['bomba']
                            else:
                                z[0] = -1
                    continue
            # silah secimi
            secim = None
            boss_hedef = hedef[4] == 'Boss'
            for ad in (['Pompali'] if hedef[1] < 14 else []) + (['Sniper'] if hedef[0] > 250 and hedef[1] > 20 else []) + ['Keles', 'Sniper', 'Pompali', 'Magnum']:
                if mermi[ad] + sarjor[ad] > 0 and hedef[1] <= SILAH[ad]['menzil']:
                    secim = ad
                    break
            if secim is None:
                continue
            s = SILAH[secim]
            if dolum_kalan[secim] > 0:
                dolum_kalan[secim] -= dt
                continue
            sure = dt
            while sure > 0 and hedef[0] > 0:
                if sarjor[secim] <= 0:
                    al = min(s['sarjor'], mermi[secim])
                    if al <= 0:
                        break
                    mermi[secim] -= al
                    sarjor[secim] += al
                    dolum_kalan[secim] = s['dolum'] - sure
                    break
                sarjor[secim] -= 1
                harcanan[secim] += 1
                sure -= s['aralik']
                if secim == 'Pompali':
                    vurus = s['guc'] * s['sacma'] * pompali_isabet(hedef[1])
                else:
                    vurus = s['guc'] if rnd.random() < s['isabet'] else 0
                if vurus and rnd.random() < KAFA_ORANI[secim]:
                    vurus *= 2
                hedef[0] -= vurus
            zombiler_once = len(zombiler)
            zombiler = [z for z in zombiler if z[0] > 0]
            olen += zombiler_once - len(zombiler)
            if kalan == 0 and not zombiler and not boss_bekliyor:
                bitti = True
        if not bitti:
            sonuc.append(dict(asama=ai + 1, durum='ZAMAN', t=t))
            return sonuc, False
        t_toplam += t + 6
        sonuc.append(dict(asama=ai + 1, durum='GECTI', t=round(t), bar=round(bar, 2), sizinti=sizinti,
                          kutu=mermi_alinan, bomba=bomba, bomba_harcanan=bomba_harcanan,
                          mermi={k: mermi[k] + sarjor[k] for k in mermi}, harcanan=harcanan))
    return sonuc, True

HASAR_TUR = {}

def degerlendir(p, deneme=400, ayrinti=False):
    HASAR_TUR.clear()
    kazanan = 0
    kayip_asama = [0] * 6
    bitis_mermi = []
    sureler = []
    asama_bar = [[] for _ in range(5)]
    asama_mermi = [[] for _ in range(5)]
    for i in range(deneme):
        s, ok = simule(p, i)
        if ok:
            kazanan += 1
            sureler.append(sum(x['t'] for x in s))
        else:
            kayip_asama[s[-1]['asama']] += 1
        for x in s:
            if x['durum'] == 'GECTI':
                asama_bar[x['asama'] - 1].append(x['bar'])
                asama_mermi[x['asama'] - 1].append(sum(x['mermi'].values()))
    print(f"  kazanma %{100 * kazanan / deneme:.0f}  kaybedilen asama dagilimi {kayip_asama[1:]}  "
          f"ort. oyun suresi {statistics.mean(sureler) / 60 if sureler else 0:.1f} dk")
    print('    bar hasari (tur basina, deneme ortalamasi):', {k: round(v / deneme, 2) for k, v in sorted(HASAR_TUR.items(), key=lambda x: -x[1])})
    for i in range(5):
        if asama_bar[i]:
            print(f"    asama {i + 1}: bitiste bar ort {statistics.mean(asama_bar[i]):.2f}  elde kalan mermi ort {statistics.mean(asama_mermi[i]):.0f}")
    return kazanan / deneme

if __name__ == '__main__':
    temel = dict(mermiCarpani=[1, 1, 1, 1, 1], bomba=[26, 26, 24, 22, 20], mermiAralik=[12, 12, 11, 10, 9],
                 bossCan=1.0, bossHasar=None, bossYumrukSn=1.25, gece=0.5, maxKutu=3,
                 kutuUzaklik=70, kosu=9.0, gitmeEsigi=55, gitmeIstegi=0.35, bombaKutuAlmaOlas=0.8)
    senaryolar = {
        'MEVCUT (yeni hizlar 5.5/9, kutular ~70 m)': dict(temel),
        'mermi carpani + kutular ~40 m + 4 kutu': dict(temel, mermiCarpani=[1, 1.15, 1.3, 1.5, 1.75], kutuUzaklik=40, maxKutu=4),
        '+ bomba araliklari kisa': dict(temel, mermiCarpani=[1, 1.15, 1.3, 1.5, 1.75], kutuUzaklik=40, maxKutu=4, bomba=[26, 24, 20, 16, 14]),
        '+ boss can 0.85 hasar 1.0, yumruk 1.6 sn': dict(temel, mermiCarpani=[1, 1.15, 1.3, 1.5, 1.75], kutuUzaklik=40, maxKutu=4,
                                                         bomba=[26, 24, 20, 16, 14], bossCan=0.85, bossHasar=1.0, bossYumrukSn=1.6),
        '+ 5. dalga balkabagi agirligi 1': dict(temel, mermiCarpani=[1, 1.15, 1.3, 1.5, 1.75], kutuUzaklik=40, maxKutu=4,
                                                bomba=[26, 24, 20, 16, 14], bossCan=0.85, bossHasar=1.0, bossYumrukSn=1.6,
                                                tur5={'Girlscout': 2, 'cop': 2, 'War': 2, 'Zgirl': 2, 'Parasite': 2, 'Pump': 1}),
    }
    secim = sys.argv[1] if len(sys.argv) > 1 else 'eski'
    if secim == 'eski':
        for ad, p in senaryolar.items():
            print(ad)
            degerlendir(p)
    else:
        # Yeni egri adaylari: json dosyasindan (tablo + oyuncu parametreleri)
        adaylar = json.load(open(secim, encoding='utf-8'))
        for ad, aday in adaylar.items():
            p = dict(temel, kutuUzaklik=40, maxKutu=4, bossYumrukSn=1.6)
            p.update(aday.get('oyuncu', {}))
            p['tablo'] = aday['tablo']
            print(ad)
            degerlendir(p)
            # guclu ve zayif oyuncu varyantlari (isabet +/-)
            for etiket, carpan in (('  zayif oyuncu', 0.8), ('  iyi oyuncu', 1.2)):
                eski = {k: dict(v) for k, v in SILAH.items()}
                for k in SILAH:
                    if SILAH[k]['isabet'] is not None:
                        SILAH[k]['isabet'] = min(0.95, SILAH[k]['isabet'] * carpan)
                print(etiket, end='')
                degerlendir(p, deneme=200)
                SILAH.clear(); SILAH.update(eski)
