# Protectthezone denge simulasyonu 4 (04.11.2026): sim3 + bugunku kurallar + tek yanki (rezonans) + boss ofkesi/cagrisi
# + zorluk carpanlari (Kolay / Orta / Zor). 0.25 sn adimli Monte Carlo, Karantina Sokagi.
# sim6 (11.11.2026): + BALTA (5. silah; sadece duvardaki zombiye, mermisiz, 3 hedefe kadar kesme) ve oyuncu balta politikasi
import random, statistics, sys, json, copy, math

SILAH = {
    'Keles':   dict(hasar=20,  aralik=0.10, sarjor=30, dolum=1.93, isabet=0.50, kafa=0.12, menzil=70),
    'Pompali': dict(hasar=25,  aralik=0.60, sarjor=6,  dolum=2.83, isabet=None, kafa=0.10, menzil=22, sacma=6),
    'Magnum':  dict(hasar=60,  aralik=0.50, sarjor=6,  dolum=2.75, isabet=0.62, kafa=0.20, menzil=50),
    'Sniper':  dict(hasar=160, aralik=1.50, sarjor=5,  dolum=4.65, isabet=0.80, kafa=0.35, menzil=150),
}
SIRA = ['Keles', 'Pompali', 'Magnum', 'Sniper']

# taban (bugunku DengeKurulum)
TABAN = dict(
    zombi={
        'Girlscout': dict(can=80,   hasar=0.06, hiz=1.5, ciglik=2.5),
        'Zgirl':     dict(can=100,  hasar=0.08, hiz=2.0),
        'cop':       dict(can=120,  hasar=0.08, hiz=1.5),
        'War':       dict(can=160,  hasar=0.10, hiz=1.5),
        'Parasite':  dict(can=300,  hasar=0.12, hiz=1.5, hizAralik=(2.0, 3.0)),
        'Pump':      dict(can=1500, hasar=0.15, hiz=1.3, hizAralik=(1.0, 1.2), bomba=800.0),
    },
    boss=dict(can=3000, hasar=0.05, hiz=1.3, yumruk=1.6, ofke=2.0, bomba=1000.0, cagri=[]),
    dalgalar=[
        dict(adet=[6, 0, 4, 2, 0, 0], aralik=5.0, grup=1, sinir=10, can=1.00, hiz=1.00, hasar=1.00, mermi=12, kutu=1.00, saglik=22, iyilesme=0.15, bomba=24),
        dict(adet=[5, 5, 5, 3, 0, 0], aralik=4.4, grup=1, sinir=12, can=1.08, hiz=1.03, hasar=1.08, mermi=11, kutu=1.15, saglik=22, iyilesme=0.15, bomba=22),
        dict(adet=[5, 6, 5, 4, 2, 0], aralik=6.0, grup=2, sinir=14, can=1.15, hiz=1.06, hasar=1.15, mermi=10, kutu=1.30, saglik=20, iyilesme=0.18, bomba=20),
        dict(adet=[5, 6, 6, 5, 4, 2], aralik=4.8, grup=2, sinir=16, can=1.22, hiz=1.09, hasar=1.22, mermi=9, kutu=1.45, saglik=18, iyilesme=0.18, bomba=16),
        dict(adet=[4, 6, 6, 6, 4, 2], aralik=4.2, grup=2, sinir=18, can=1.30, hiz=1.12, hasar=1.30, mermi=8, kutu=1.60, saglik=14, iyilesme=0.20, bomba=12, boss=True),
    ],
    baslangic=dict(mermi=[150, 18, 18, 10], kit=1, bomba=3),
    azami=dict(mermi=[300, 36, 48, 25], kit=3, bomba=5),
    kutuMermi=[60, 6, 15, 5],
    onarim=(0.10, 0.20, 0.5),
    yanki=dict(kural='eski', carpan=0.35, rezonans=1.5),
    balta=None,
)
TURLER = ['Girlscout', 'Zgirl', 'cop', 'War', 'Parasite', 'Pump']
HAFIF_TURLER = ('Girlscout', 'Zgirl', 'cop', 'War')
# balta: Balta.cs Darbe tablosundan (sol tik 34 / sag tik 110, kafa x1.6 / x2); sure = tiklama ritminde bir vurusun toplam suresi (zincir + isabet donmasi)
BALTA = dict(hafif=34.0, agir=110.0, hafifSure=0.42, agirSure=0.95, kafaHafif=1.6, kafaAgir=2.0, kafaOlasilik=0.12,
             etki=dict(Girlscout=1.0, Zgirl=1.0, cop=1.0, War=1.0, Parasite=1.0, Pump=1.0, Boss=1.0), carpan=1.0,
             aktif=True,        # balta hic kullanilmasin diye False
             tercih=0.0,        # duvardaki sıradan zombiye balta tercih olasiligi (mermi varken)
             agirlara=False,    # parazit / dev / boss'a da balta (mermi varken)
             yedekEsik=0,       # toplam mermi bunun altindaysa duvardakine balta (0: sadece mermi bitince)
             komsu=0.7)         # duvarda yan yana olan zombinin kesme menzilinde olma olasiligi
TABAN['balta'] = BALTA
EN_ERKEN = {'Parasite': 0.2, 'Pump': 0.4}
GECE_CAN, GECE_HIZ = 1.15, 1.10
GUN_SURESI = 120.0
HARITA = dict(yol=135.0, yolSapma=12.0, kutuMesafe=35.0, kosu=9.0, gorus=60.0, kutuSayisi=4)

OYUNCU = {
    'zayif': dict(baltaIsabet=0.82, isabet=0.80, tepki=0.7, kutuIstek=0.04, bombaAkli=0.6, verim=0.60),
    'orta':  dict(baltaIsabet=0.88, isabet=1.00, tepki=0.45, kutuIstek=0.05, bombaAkli=0.8, verim=0.72),
    'iyi':   dict(baltaIsabet=0.93, isabet=1.20, tepki=0.3, kutuIstek=0.06, bombaAkli=0.95, verim=0.85),
    'usta':  dict(baltaIsabet=0.96, isabet=1.40, tepki=0.22, kutuIstek=0.07, bombaAkli=0.97, verim=0.92),
    # kullanici ZOR'u 'cok rahat' gecti (04.11): sim bu profili de rahat gecmeli
    'elit':  dict(baltaIsabet=0.98, isabet=1.65, tepki=0.12, kutuIstek=0.09, bombaAkli=1.0, verim=0.98),
}
P_REZONANS = 0.5     # yankinin 7 m yakininda savasma orani (oyuncu jeneratorun dibinde bekliyor, yanki da)
P_HEDEF = 0.85       # yankinin kayittaki yone yakin gorunur zombi bulma olasiligi
DT = 0.25
VURUS_ARALIGI = 1.8


def gece_agirligi(t):
    saat = (8.0 + t / GUN_SURESI * 24.0) % 24.0
    if 6.5 <= saat <= 18.5: return 0.0
    if saat < 5.5 or saat > 19.5: return 1.0
    if saat < 6.5: return 6.5 - saat
    return saat - 18.5


def pompali_sacma_isabet(d):
    return max(0.08, min(1.0, 1.15 - d / 22.0))


class Zombi:
    __slots__ = ('tur', 'can', 'maxCan', 'mesafe', 'hiz', 'hasar', 'ciglik', 'ofke', 'duvar', 'intro', 'cagri', 'vurdu', 'sonCagri')

    def __init__(self, tur, can, mesafe, hiz, hasar):
        self.tur = tur; self.can = can; self.maxCan = can; self.mesafe = mesafe; self.hiz = hiz; self.hasar = hasar
        self.ciglik = False; self.ofke = False; self.duvar = -1.0; self.intro = 2.8 if tur == 'Boss' else 0.0; self.cagri = 0; self.vurdu = 0; self.sonCagri = 0.0


def kuyruk(rnd, adet):
    liste = [TURLER[i] for i, n in enumerate(adet) for _ in range(n)]
    rnd.shuffle(liste)
    n = len(liste)
    for i in range(n):
        k = liste[i]
        if k in EN_ERKEN and i < EN_ERKEN[k] * n:
            for j in range(n - 1, i, -1):
                if liste[j] not in EN_ERKEN:
                    liste[i], liste[j] = liste[j], liste[i]
                    break
    return liste


def oyun(C, oyuncu_adi, tohum, azamiDeneme=3):
    rnd = random.Random(tohum)
    O = OYUNCU[oyuncu_adi]
    bas = C['baslangic']
    mermi = dict(zip(SIRA, bas['mermi'])); sarjor = {k: SILAH[k]['sarjor'] for k in SILAH}
    bomba = bas['bomba']; kit = bas['kit']
    t = 0.0; rapor = []; toplamDeneme = 0; bar = 1.0; yanki = None; kayipYanki = None
    for ai, a in enumerate(C['dalgalar']):
        deneme = 0
        while True:
            deneme += 1; toplamDeneme += 1
            if deneme > 1:
                mermi = dict(zip(SIRA, bas['mermi'])); sarjor = {k: SILAH[k]['sarjor'] for k in SILAH}
                bomba = bas['bomba']; kit = bas['kit']; bar = 1.0
            y = yanki if yanki is not None else kayipYanki
            sonuc = dalga(C, ai, a, O, rnd, mermi, sarjor, bomba, kit, t, bar, y)
            bomba, kit = sonuc['bomba'], sonuc['kit']
            t += sonuc['sure'] + 6.0
            sonuc['deneme'] = deneme; sonuc['dalga'] = ai
            rapor.append(sonuc)
            if sonuc['gecti']:
                b = sonuc['bar']; on = C['onarim']; bar = min(1.0, b + (on[1] if b < on[2] else on[0]))
                yanki = sonuc['kayit']; kayipYanki = None
                break
            kayipYanki = sonuc['kayit'] if ai == 0 else None
            if deneme >= azamiDeneme:
                return rapor, False, toplamDeneme
    return rapor, True, toplamDeneme


def dalga(C, ai, a, O, rnd, mermi, sarjor, bomba, kit, t0, bar0, yanki):
    Z = C['zombi']; B = C['boss']; Y = C['yanki']
    sira = kuyruk(rnd, a['adet'])
    toplam = len(sira)
    bossVar = a.get('boss', False); bossGeldi = False
    dogan = 0; zombiler = []; bar = bar0; t = 0.0
    spawnSayac = a['aralik']
    kutuHaritada = 0; kutuBekleyen = [a['mermi'] * (i + 1) for i in range(HARITA['kutuSayisi'])]
    saglikHazir = False; saglikSayac = a['saglik']
    bombaHazir = False; bombaSayac = a['bomba']
    silah = 'Keles'; dolum = {k: 0.0 for k in SILAH}; gecis = 0.0; yolculuk = 0.0; atisBirikim = 0.0
    hedef = None; tepki = 0.0; bombaSuresi = 0.0
    harcanan = {k: 0 for k in SILAH}; bombaHarcanan = 0; kutuAlinan = 0; sizinti = 0; oldurme = 0; yankiOldurme = 0
    enDusukBar = 1.0; kitKullanilan = 0
    kayit = dict(atis=0, nominal=0.0, etkili=0.0, isabetli=0, bomba=[], sure=0.0)
    yankiBirikim = 0.0; yankiBombaSira = 0
    ekKuyruk = []
    bossOldu = False
    B_ = C['balta']; baltaOld = 0; baltaVurus = 0; baltaKarari = False; baltaBirikim = 0.0; baltaSure = 0.0

    def can_carp(z):
        return z['can'] * a['can'] * (1 + (GECE_CAN - 1) * gece_agirligi(t0 + t))

    while t < 1500:
        t += DT
        gece = gece_agirligi(t0 + t)
        spawnSayac -= DT
        if spawnSayac <= 0 and (dogan < toplam or ekKuyruk):
            spawnSayac = a['aralik']
            canli = len([z for z in zombiler if z.tur != 'Boss'])
            for _ in range(a['grup']):
                if canli >= a['sinir']: break
                if dogan < toplam:
                    tur = sira[dogan]; dogan += 1
                elif ekKuyruk:
                    tur = ekKuyruk.pop()
                else:
                    break
                z = Z[tur]
                hiz = z['hiz'] * a['hiz'] * (1 + (GECE_HIZ - 1) * gece)
                hiz *= rnd.uniform(*z['hizAralik']) if 'hizAralik' in z else rnd.uniform(0.85, 1.15)
                zombiler.append(Zombi(tur, can_carp(z), HARITA['yol'] + rnd.uniform(-HARITA['yolSapma'], HARITA['yolSapma']), hiz, z['hasar'] * a['hasar']))
                canli += 1
        if bossVar and not bossGeldi and dogan >= toplam:
            bossGeldi = True
            zombiler.append(Zombi('Boss', B['can'], HARITA['yol'], B['hiz'] * a['hiz'], B['hasar'] * C.get('bossHasar', 1.0)))
        for i in range(len(kutuBekleyen) - 1, -1, -1):
            kutuBekleyen[i] -= DT
            if kutuBekleyen[i] <= 0: kutuBekleyen.pop(i); kutuHaritada += 1
        if not saglikHazir:
            saglikSayac -= DT
            if saglikSayac <= 0: saglikHazir = True
        if not bombaHazir:
            bombaSayac -= DT
            if bombaSayac <= 0: bombaHazir = True
        for z in zombiler:
            if z.intro > 0:
                z.intro -= DT; continue
            if z.mesafe > 0:
                h = z.hiz
                if z.tur == 'Girlscout' and z.ciglik: h *= Z['Girlscout']['ciglik']
                if z.tur == 'Boss' and z.ofke: h *= B['ofke']
                z.mesafe -= h * DT
                if z.mesafe <= 0: z.duvar = 0.0
            else:
                z.duvar += DT
                if z.tur == 'Boss':
                    # ofke: %50 altinda daha sik ve sert, %25 altinda daha da (BossZombi evreleri)
                    ev = 2 if z.cagri >= 1 else (1 if z.ofke else 0)
                    if z.duvar >= B['yumruk'] * (1.0, 0.8, 0.65)[ev]: z.duvar = 0.0; bar -= z.hasar * (1.0, 1.3, 1.6)[ev]
                else:
                    # duvarda kalip vurmaya devam eder (04.11): ilk darbe 0.7 sn sonra, sonra her VURUS_ARALIGI
                    if z.duvar >= (0.7 if z.vurdu == 0 else VURUS_ARALIGI):
                        z.duvar = 0.0; bar -= z.hasar * C.get('vurusPayi', 1.0); z.vurdu += 1
                        if z.vurdu == 1: sizinti += 1
        # ---- yanki ----
        if yanki and t <= yanki['sure'] and yanki['atis'] > 0:
            guc = 0.55 + 0.45 * max(0.0, min(1.0, bar))
            yankiBirikim += yanki['atis'] / max(1.0, yanki['sure']) * DT
            while yankiBirikim >= 1.0:
                yankiBirikim -= 1.0
                gor = [z for z in zombiler if z.intro <= 0 and z.mesafe < HARITA['gorus'] and z.can > 0]
                if not gor or rnd.random() > P_HEDEF: continue
                rez = Y['rezonans'] if rnd.random() < P_REZONANS else 1.0
                if Y['kural'] == 'eski':
                    hasar = yanki['nominal'] / yanki['atis'] * Y['carpan'] * guc * rez
                else:
                    if rnd.random() > yanki['isabetli'] / yanki['atis']: continue
                    hasar = yanki['etkili'] / max(1, yanki['isabetli']) * Y['carpan'] * guc * rez
                zz = min(gor, key=lambda q: q.mesafe)
                zz.can -= hasar
                if zz.can <= 0: yankiOldurme += 1
            while yankiBombaSira < len(yanki['bomba']) and yanki['bomba'][yankiBombaSira] <= t:
                yankiBombaSira += 1
                gor = [z for z in zombiler if z.intro <= 0 and z.mesafe < 35 and z.can > 0]
                if not gor: continue
                mer = rnd.choice(gor).mesafe
                carp = Y['carpan'] / 0.35 * (0.55 + 0.45 * max(0.0, min(1.0, bar)))
                for z in gor:
                    if abs(z.mesafe - mer) < 3.5 and rnd.random() < 0.7:
                        if z.tur == 'Boss': z.can -= B['bomba'] * 0.5 * carp
                        elif z.tur == 'Pump': z.can -= Z['Pump']['bomba'] * 0.5 * carp
                        else: z.can -= 170 * carp
                        if z.can <= 0: yankiOldurme += 1
        # boss olumu / ofke kontrolu (yanki da vurmus olabilir)
        for z in zombiler:
            if z.tur == 'Boss' and z.can > 0 and not z.ofke and z.can < z.maxCan * 0.5:
                z.ofke = True; z.intro = max(z.intro, 3.0)
                for _ in range(B['cagri'][0] if B['cagri'] else 0): ekKuyruk.append(rnd.choice(['Girlscout', 'Zgirl', 'cop', 'War']))
            if z.tur == 'Boss' and z.can > 0 and len(B['cagri']) > 1 and z.cagri == 0 and z.can < z.maxCan * 0.25:
                z.cagri = 1; z.sonCagri = t
                for _ in range(B['cagri'][1]): ekKuyruk.append(rnd.choice(['Girlscout', 'Zgirl', 'cop', 'War', 'Parasite']))
            # son evrede her 15 sn 'cagri[2]' zombi daha
            if z.tur == 'Boss' and z.can > 0 and z.cagri >= 1 and len(B['cagri']) > 2 and B['cagri'][2] > 0 and t - z.sonCagri >= 15.0:
                z.sonCagri = t
                for _ in range(B['cagri'][2]): ekKuyruk.append(rnd.choice(['Girlscout', 'Zgirl', 'cop', 'War']))
        zombiler = [z for z in zombiler if z.can > 0]
        enDusukBar = min(enDusukBar, bar)
        if bar < 0.5 and kit > 0:
            kit -= 1; kitKullanilan += 1; bar = min(1.0, bar + a['iyilesme'])
        bitti = bar <= 0 or (dogan >= toplam and not zombiler and not ekKuyruk and (not bossVar or bossGeldi))
        if bitti or t >= 1499:
            kayit['sure'] = t
            bz = [z for z in zombiler if z.tur == 'Boss']
            bossKalan = (bz[0].can / bz[0].maxCan if bz else (0.0 if bossGeldi else None)) if bossVar else None
            return dict(gecti=bar > 0 and bitti, sure=t, bar=max(0.0, bar), sizinti=sizinti, bomba=bomba, kit=kit, harcanan=harcanan,
                        bossKalan=bossKalan, kalanZombi=len([z for z in zombiler if z.tur != 'Boss']) + (toplam - dogan),
                        mermiSon=sum(mermi.values()) + sum(sarjor.values()),
                        bombaHarcanan=bombaHarcanan, kutu=kutuAlinan, oldurme=oldurme, yankiOldurme=yankiOldurme, baltaOld=baltaOld, baltaVurus=baltaVurus, enDusukBar=max(0.0, enDusukBar),
                        kitKullanilan=kitKullanilan, mermi={k: mermi[k] + sarjor[k] for k in mermi}, kayit=kayit)
        # ---- oyuncu ----
        for k in dolum:
            if dolum[k] > 0: dolum[k] -= DT
        if gecis > 0: gecis -= DT; continue
        if bombaSuresi > 0: bombaSuresi -= DT; continue
        if yolculuk > 0:
            yolculuk -= DT
            if yolculuk <= 0:
                if kutuHaritada > 0:
                    kutuHaritada -= 1; kutuBekleyen.append(a['mermi']); kutuAlinan += 1
                    ag = {k: 0.15 + max(0.0, 1 - mermi[k] / C['azami']['mermi'][i]) ** 2 for i, k in enumerate(SIRA)}
                    tur = rnd.choices(list(ag), weights=list(ag.values()))[0]
                    i = SIRA.index(tur)
                    mermi[tur] = min(C['azami']['mermi'][i], mermi[tur] + max(1, round(C['kutuMermi'][i] * a['kutu'])))
                if bombaHazir and bomba < C['azami']['bomba'] and rnd.random() < 0.7:
                    bombaHazir = False; bombaSayac = a['bomba']; bomba += 1
                if saglikHazir and kit < C['azami']['kit'] and rnd.random() < 0.6:
                    saglikHazir = False; saglikSayac = a['saglik']; kit += 1
            continue
        if rnd.random() > O['verim']: continue
        gorunen = [z for z in zombiler if z.intro <= 0 and z.mesafe < HARITA['gorus']]
        enYakin = min((z.mesafe for z in zombiler if z.intro <= 0), default=999.0)
        toplamMermi = sum(mermi.values()) + sum(sarjor.values())
        kutuVar = kutuHaritada > 0
        acil = toplamMermi < 40 or (bar < 0.6 and kit == 0 and saglikHazir)
        if (kutuVar or (bombaHazir and bomba == 0)) and ((enYakin > 45 and rnd.random() < O['kutuIstek'] * DT) or (acil and (kutuVar or saglikHazir) and rnd.random() < 0.3 * DT)):
            yolculuk = 2 * HARITA['kutuMesafe'] / HARITA['kosu'] + 1.0
            continue
        if not gorunen: continue
        yeniHedef = min(gorunen, key=lambda z: (0 if z.tur == 'Boss' and z.mesafe < 40 else 1, z.mesafe))
        if yeniHedef is not hedef:
            hedef = yeniHedef; tepki = O['tepki']
            baltaKarari = (B_['tercih'] > 0 and rnd.random() < B_['tercih'])
        if tepki > 0: tepki -= DT; continue
        d = max(0.0, hedef.mesafe)
        if bomba > 0 and rnd.random() < O['bombaAkli']:
            kume = [z for z in gorunen if abs(z.mesafe - hedef.mesafe) < 4.0]
            if (hedef.tur in ('Pump', 'Boss') and d < 35) or (len(kume) >= 4 and 8 < d < 30):
                bomba -= 1; bombaHarcanan += 1; bombaSuresi = 1.1 + 1.5
                kayit['bomba'].append(t)
                for z in zombiler:
                    if abs(z.mesafe - hedef.mesafe) < 4.0 and rnd.random() < 0.8:
                        if z.tur == 'Boss':
                            if z.intro <= 0 or not z.ofke: z.can -= B['bomba']
                        elif z.tur == 'Pump': z.can -= Z['Pump']['bomba']
                        else: z.can = -1
                        if z.can <= 0: oldurme += 1
                continue
        secim = None
        aday = []
        if d < 12: aday.append('Pompali')
        if hedef.can > 250 and d > 25: aday.append('Sniper')
        aday += ['Keles', 'Magnum', 'Sniper', 'Pompali']
        for ad in aday:
            if mermi[ad] + sarjor[ad] > 0 and d <= SILAH[ad]['menzil'] * 1.3:
                secim = ad; break
        if B_.get('silahYok'): secim = None   # sadece balta (+ bomba) senaryosu
        # balta: sadece duvardaki (vurmakta olan) zombiye yetisir
        duvarda = hedef.mesafe <= B_.get('menzil', 0.0) and hedef.intro <= 0
        agirHedef = hedef.tur not in HAFIF_TURLER
        if duvarda and B_['aktif']:
            if secim is None: secim = 'Balta'
            elif baltaKarari and (not agirHedef or B_['agirlara']): secim = 'Balta'
            elif B_['yedekEsik'] > 0 and toplamMermi < B_['yedekEsik']: secim = 'Balta'
        if secim is None: continue
        if secim != silah:
            silah = secim; gecis = 0.4; continue
        if silah == 'Balta':
            mult = B_['etki'][hedef.tur] * B_['carpan']
            hs = math.ceil(max(hedef.can, 1) / (B_['hafif'] * mult)) * B_['hafifSure']
            ags = math.ceil(max(hedef.can, 1) / (B_['agir'] * mult)) * B_['agirSure']
            agir = ags < hs
            baltaBirikim += DT / (B_['agirSure'] if agir else B_['hafifSure'])
            while baltaBirikim >= 1.0 and hedef.can > 0:
                baltaBirikim -= 1.0
                hedefler = [hedef]
                yanlar = [z for z in zombiler if z is not hedef and z.mesafe <= B_.get('menzil', 0.0) and z.can > 0 and z.intro <= 0]
                rnd.shuffle(yanlar)
                for z in yanlar:
                    if len(hedefler) >= (2 if agir else 3): break
                    if rnd.random() < B_['komsu']: hedefler.append(z)
                paylar = (1.0, 0.5) if agir else (1.0, 0.75, 0.55)
                kayit['atis'] += 1; baltaVurus += 1
                topNominal = 0.0; topEtkili = 0.0
                for pay, z in zip(paylar, hedefler):
                    hs_ = (B_['agir'] if agir else B_['hafif']) * B_['carpan'] * B_['etki'][z.tur] * pay
                    topNominal += hs_
                    if rnd.random() > O['baltaIsabet']: continue
                    if rnd.random() < B_['kafaOlasilik']: hs_ *= (B_['kafaAgir'] if agir else B_['kafaHafif'])
                    if z.intro > 0 and z.tur in ('Girlscout', 'Boss'): continue
                    z.can -= hs_; topEtkili += hs_
                    if z.tur == 'Girlscout' and not z.ciglik and z.can > 0 and z.can < z.maxCan * 0.6:
                        z.ciglik = True; z.intro = 1.6
                    if z.can <= 0: oldurme += 1; baltaOld += 1
                kayit['nominal'] += topNominal
                if topEtkili > 0: kayit['isabetli'] += 1; kayit['etkili'] += topEtkili
            if hedef.can <= 0:
                hedef = None; atisBirikim = 0.0; baltaBirikim = 0.0
            continue
        s = SILAH[silah]
        if dolum[silah] > 0: continue
        if sarjor[silah] <= 0:
            al = min(s['sarjor'], mermi[silah])
            if al <= 0: continue
            mermi[silah] -= al; sarjor[silah] += al; dolum[silah] = s['dolum']; continue
        atisBirikim += DT / s['aralik']
        while atisBirikim >= 1.0 and sarjor[silah] > 0 and hedef.can > 0:
            atisBirikim -= 1.0; sarjor[silah] -= 1; harcanan[silah] += 1
            falloff = max(0.4, 1.0 - 0.5 * d / s['menzil'])
            if silah == 'Pompali':
                vurus = 0.0
                for _ in range(s['sacma']):
                    if rnd.random() < pompali_sacma_isabet(d) * min(1.0, O['isabet']):
                        vurus += s['hasar'] * (2 if rnd.random() < s['kafa'] else 1)
                kayit['nominal'] += s['hasar'] * s['sacma'] * max(0.25, min(0.8, 0.8 - (d - 6) / 19 * 0.55))
            else:
                p = min(0.97, s['isabet'] * O['isabet'] * falloff)
                vurus = s['hasar'] * (2 if rnd.random() < s['kafa'] else 1) if rnd.random() < p else 0.0
                kayit['nominal'] += s['hasar']
            # ciglik / boss ofke animasyonunda zarar gormez
            if hedef.intro > 0 and (hedef.tur == 'Girlscout' or hedef.tur == 'Boss'): vurus = 0.0
            kayit['atis'] += 1
            if vurus > 0:
                kayit['isabetli'] += 1; kayit['etkili'] += vurus
                hedef.can -= vurus
                if hedef.tur == 'Girlscout' and not hedef.ciglik and hedef.can < hedef.maxCan * 0.6:
                    hedef.ciglik = True; hedef.intro = 1.6
                if hedef.can <= 0: oldurme += 1
        if hedef.can <= 0:
            hedef = None; atisBirikim = 0.0
    return None


def degerlendir(C, oyuncu, n=300, azamiDeneme=3, yaz=True, ad=''):
    kazanan = 0; ilkTamam = 0; denemeler = []; sureler = []
    dg = [[0, 0] for _ in range(5)]
    sizinti = [[] for _ in range(5)]; dbar = [[] for _ in range(5)]; dsure = [[] for _ in range(5)]
    yo = [[] for _ in range(5)]; oo = [[] for _ in range(5)]; bomb = [[] for _ in range(5)]; bo = [[] for _ in range(5)]
    kayip = [0] * 5
    kayipBoss = []; kayipKalan = [[] for _ in range(5)]; kayipMermi = [[] for _ in range(5)]
    for i in range(n):
        rapor, ok, nd = oyun(C, oyuncu, i, azamiDeneme)
        for r in rapor:
            if not r['gecti'] and r['deneme'] == 1:
                kayipKalan[r['dalga']].append(r['kalanZombi']); kayipMermi[r['dalga']].append(r['mermiSon'])
                if r['bossKalan'] is not None: kayipBoss.append(r['bossKalan'])
        if ok:
            kazanan += 1; denemeler.append(nd); sureler.append(sum(r['sure'] for r in rapor) + 6 * (len(rapor) - 1))
            if nd == 5: ilkTamam += 1
        else:
            kayip[rapor[-1]['dalga']] += 1
        for r in rapor:
            k = r['dalga']
            if r['deneme'] == 1:
                dg[k][1] += 1
                if r['gecti']: dg[k][0] += 1
            if r['gecti']:
                sizinti[k].append(r['sizinti']); dbar[k].append(r['bar']); dsure[k].append(r['sure'])
                yo[k].append(r['yankiOldurme']); oo[k].append(r['oldurme']); bomb[k].append(r['bombaHarcanan']); bo[k].append(r['baltaOld'])
    m = lambda L, f='.1f': (f"{statistics.mean(L):{f}}" if L else '-')
    if yaz:
        print(f"{ad:8s} {oyuncu:6s}: bitirme %{100 * kazanan / n:3.0f}  ilk denemede hepsi %{100 * ilkTamam / n:3.0f}  "
              f"ort deneme {m(denemeler, '.2f')}  sure {m([x / 60 for x in sureler])} dk  kayip dalga {kayip}")
        for k in range(5):
            g = dg[k]
            if g[1] == 0: continue
            print(f"     d{k + 1}: ilk %{100 * g[0] / g[1]:3.0f}  sizinti {m(sizinti[k])}  bar {m(dbar[k], '.2f')}  sure {m([x / 60 for x in dsure[k]])} dk  "
                  f"oyuncu {m(oo[k], '.0f')} (balta {m(bo[k], '.0f')}) yanki {m(yo[k], '.0f')}  bomba {m(bomb[k])}"
                  + (f"   | kayipta kalan zombi {m(kayipKalan[k])} mermi {m(kayipMermi[k], '.0f')}" if kayipKalan[k] else "")
                  + (f" boss can %{100 * statistics.mean(kayipBoss):.0f}" if k == 4 and kayipBoss else ""))
    return dict(bitirme=kazanan / n, ilk=ilkTamam / n, dalga=[g[0] / g[1] if g[1] else 0 for g in dg], sizinti=[statistics.mean(x) if x else None for x in sizinti], bar=[statistics.mean(x) if x else None for x in dbar])


# ---------------- zorluk ----------------
def uygula(taban, z):
    """taban: TABAN gibi; z: carpanlar (Orta icin 1.0). Donus: simulasyon icin kurulu tablo."""
    C = copy.deepcopy(taban)
    for a in C['dalgalar']:
        a['adet'] = [max(0, round(n * z.get('adet', 1.0))) if i < 4 else max(0, round(n * z.get('elit', 1.0))) for i, n in enumerate(a['adet'])]
        a['aralik'] *= z.get('aralik', 1.0)
        a['grup'] += z.get('grupEk', 0)
        a['sinir'] = round(a['sinir'] * z.get('sinir', 1.0))
        a['can'] *= z.get('can', 1.0); a['hiz'] *= z.get('hiz', 1.0); a['hasar'] *= z.get('hasar', 1.0)
        a['mermi'] *= z.get('kutuAralik', 1.0); a['kutu'] *= z.get('kutuMermi', 1.0)
        a['saglik'] *= z.get('kitAralik', 1.0); a['iyilesme'] *= z.get('kitOran', 1.0)
        a['bomba'] *= z.get('bombaAralik', 1.0)
    C['baslangic']['mermi'] = [round(x * z.get('basMermi', 1.0)) for x in C['baslangic']['mermi']]
    C['baslangic']['kit'] += z.get('basKit', 0); C['baslangic']['bomba'] += z.get('basBomba', 0)
    C['azami']['bomba'] += z.get('azBomba', 0)
    C['boss']['can'] *= z.get('bossCan', 1.0); C['boss']['bomba'] *= z.get('bossBomba', 1.0)
    if 'cagri' in z: C['boss']['cagri'] = z['cagri']
    C['zombi']['Pump']['bomba'] *= z.get('devBomba', 1.0)
    C['bossHasar'] = z.get('hasar', 1.0)
    C['balta']['carpan'] *= z.get('balta', 1.0)
    C['vurusPayi'] = z.get('vurusPayi', C.get('vurusPayi', 1.0))
    C['onarim'] = (C['onarim'][0] * z.get('onarim', 1.0), C['onarim'][1] * z.get('onarim', 1.0), C['onarim'][2])
    C['yanki']['carpan'] = z.get('yanki', C['yanki']['carpan'])
    C['yanki']['kural'] = z.get('yankiKural', C['yanki']['kural'])
    return C


def taban_kur(ayar_taban, taban=None):
    taban = copy.deepcopy(taban or TABAN)
    for k, v in (ayar_taban or {}).items():
        if k == 'dalgalar':
            for i, d in v.items(): taban['dalgalar'][int(i) - 1].update(d)
        elif k == 'zombi':
            for zt, d in v.items(): taban['zombi'][zt].update(d)
        elif k == 'balta':
            for bk, bv in v.items():
                if bk == 'etki': taban['balta']['etki'].update(bv)
                else: taban['balta'][bk] = bv
        elif isinstance(taban.get(k), dict): taban[k].update(v)
        else: taban[k] = v
    return taban


def _is(arg):
    taban_ayar, va, o, n = arg
    import io, contextlib
    taban = taban_kur(va.get('taban'), taban_kur(taban_ayar))
    C = uygula(taban, va.get('z', {}))
    f = io.StringIO()
    with contextlib.redirect_stdout(f):
        degerlendir(C, o, n, ad=va['ad'])
    return f.getvalue()


if __name__ == '__main__':
    from multiprocessing import Pool
    n = int(sys.argv[2]) if len(sys.argv) > 2 else 200
    ayar = json.load(open(sys.argv[1], encoding='utf-8-sig'))
    isler = []
    for va in ayar['varyantlar']:
        for o in va.get('oyuncular', ayar.get('oyuncular', ['orta', 'iyi', 'usta'])):
            isler.append((ayar.get('taban'), va, o, n))
    with Pool(26) as p:
        sonuclar = p.map(_is, isler)
    onceki = None
    for (tb, va, o, _), s in zip(isler, sonuclar):
        if va['ad'] != onceki:
            print('\n### ' + va['ad']); onceki = va['ad']
        print(s, end='')







