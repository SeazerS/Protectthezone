# Protectthezone denge simulasyonu (2. surum, 30.10.2026) - 0.25 sn adimli Monte Carlo.
# Amac: yeni denge sisteminin (DengeKurulum.cs ile ayni sayilar) dalga dalga gecilebilirligini olcmek:
# ortalama / zayif / iyi oyuncu, iki harita (Karantina Sokagi: yol ~135 m, kosu 9 m/s; Sehir: yol ~175 m, kosu 50 m/s).
# Oyun kaybedilince ayni dalga, kaynaklar sifirlanmis olarak tekrar oynanir (GameManager.RestartGame) -> "oyunu bitirme"
# olasiligi = her dalgayi en fazla N denemede gecme olasiligi.
import random, math, statistics, sys, json, copy

# ---------------- SILAHLAR (dalgadan bagimsiz) ----------------
SILAH = {
    #           hasar  aralik  sarjor  dolum   isabet(<=15 m)  kafa olasiligi  etkili menzil
    'Keles':   dict(hasar=20,  aralik=0.10, sarjor=30, dolum=1.93, isabet=0.50, kafa=0.12, menzil=70),
    'Pompali': dict(hasar=25,  aralik=0.60, sarjor=6,  dolum=2.83, isabet=None, kafa=0.10, menzil=22, sacma=6),
    'Magnum':  dict(hasar=60,  aralik=0.50, sarjor=6,  dolum=2.75, isabet=0.62, kafa=0.20, menzil=50),
    'Sniper':  dict(hasar=160, aralik=1.50, sarjor=5,  dolum=4.65, isabet=0.80, kafa=0.35, menzil=150),
}
KUTU_MERMI = {'Keles': 60, 'Pompali': 6, 'Magnum': 15, 'Sniper': 5}
BASLANGIC = {'Keles': 150, 'Pompali': 18, 'Magnum': 18, 'Sniper': 10}
BASLANGIC_BOMBA = 3
BASLANGIC_SAGLIK = 1
BOMBA_BOSS = 800.0
BOMBA_DEV = 800.0
YANKI_GUC = 0.35
YANKI_ISABET = 0.5
ONARIM = (0.10, 0.20, 0.5)
BOMBA_YARICAP = 5.0

# ---------------- ZOMBILER (prefab taban degerleri) ----------------
ZOMBI = {
    #             can   hasar  hiz   ozel
    'Girlscout': dict(can=80,   hasar=0.06, hiz=1.5, ciglik=2.5),      # %60 altinda ciglik + 2.5x kosu
    'Zgirl':     dict(can=100,  hasar=0.08, hiz=2.0),
    'cop':       dict(can=120,  hasar=0.08, hiz=1.5),
    'War':       dict(can=160,  hasar=0.10, hiz=1.5),
    'Parasite':  dict(can=300,  hasar=0.12, hiz=1.5, hizAralik=(2.0, 3.0)),
    'Pump':      dict(can=1500, hasar=0.25, hiz=1.3, hizAralik=(1.0, 1.2)),
    'Boss':      dict(can=4000, hasar=0.05, hiz=1.3, yumruk=1.6, ofke=2.0),
}

# ---------------- DALGALAR ----------------
def dalgalar():
    return [
        dict(tur={'Girlscout': 6, 'cop': 4, 'War': 2}, aralik=5.0, grup=1, sinir=10,
             can=1.00, hiz=1.00, hasar=1.00, mermi=12, mermiCarpani=1.00, saglik=20, iyilesme=0.25, bomba=24),
        dict(tur={'Girlscout': 5, 'Zgirl': 5, 'cop': 5, 'War': 3}, aralik=4.4, grup=1, sinir=12,
             can=1.08, hiz=1.03, hasar=1.10, mermi=11, mermiCarpani=1.15, saglik=20, iyilesme=0.25, bomba=22),
        dict(tur={'Girlscout': 5, 'Zgirl': 6, 'cop': 5, 'War': 5, 'Parasite': 3}, aralik=4.0, grup=2, sinir=14,
             can=1.16, hiz=1.06, hasar=1.20, mermi=10, mermiCarpani=1.30, saglik=18, iyilesme=0.30, bomba=20),
        dict(tur={'Girlscout': 5, 'Zgirl': 7, 'cop': 6, 'War': 6, 'Parasite': 4, 'Pump': 2}, aralik=3.6, grup=2, sinir=16,
             can=1.24, hiz=1.09, hasar=1.30, mermi=9, mermiCarpani=1.45, saglik=18, iyilesme=0.30, bomba=18),
        dict(tur={'Girlscout': 5, 'Zgirl': 8, 'cop': 7, 'War': 7, 'Parasite': 6, 'Pump': 3}, aralik=3.2, grup=2, sinir=18,
             can=1.32, hiz=1.12, hasar=1.40, mermi=8, mermiCarpani=1.60, saglik=16, iyilesme=0.35, bomba=15,
             boss=True, bossOran=0.5),
    ]

EN_ERKEN = {'Parasite': 0.2, 'Pump': 0.4}   # dalganin bu oranindan once gelmez
GECE_CAN, GECE_HIZ = 1.15, 1.10
GUN_SURESI = 120.0   # 2 dk; 06-19 gunduz, basla 08:00

HARITA = {
    'Karantina': dict(yol=135.0, yolSapma=12.0, kutuMesafe=35.0, kosu=9.0, gorus=60.0, kutuSayisi=4),
    'Sehir':     dict(yol=175.0, yolSapma=15.0, kutuMesafe=60.0, kosu=25.0, gorus=70.0, kutuSayisi=3),  # kosu 50 ama donusler/duvar: etkin 25
}

# isabet: silah isabet carpani; tepki: yeni hedefe donme (sn); kutuIstek: bos anda kutuya gitme olasiligi (1/sn);
# bombaAkli: bomba firsatini kullanma olasiligi; verim: zombi gorunurken gercekten ates ettigi zaman orani
# (etrafa bakma, yer degistirme, panik).
OYUNCU = {
    'zayif': dict(isabet=0.80, tepki=0.7, kutuIstek=0.04, bombaAkli=0.6, verim=0.60),
    'orta':  dict(isabet=1.00, tepki=0.45, kutuIstek=0.05, bombaAkli=0.8, verim=0.72),
    'iyi':   dict(isabet=1.20, tepki=0.3, kutuIstek=0.06, bombaAkli=0.95, verim=0.85),
}
AZAMI_BOMBA = 5
AZAMI_KIT = 3
MERMI_KAPASITE = {'Keles': 300, 'Pompali': 36, 'Magnum': 48, 'Sniper': 25}

DT = 0.25


def gece_agirligi(t):
    saat = (8.0 + t / GUN_SURESI * 24.0) % 24.0
    # 06-19 gunduz; alacakaranlik ~ +-0.5 saat
    if 6.5 <= saat <= 18.5:
        return 0.0
    if saat < 5.5 or saat > 19.5:
        return 1.0
    if saat < 6.5:
        return (6.5 - saat)
    return (saat - 18.5)


def pompali_sacma_isabet(d):
    return max(0.08, min(1.0, 1.15 - d / 22.0))


class Zombi:
    __slots__ = ('tur', 'can', 'maxCan', 'mesafe', 'hiz', 'hasar', 'ciglik', 'ofke', 'duvar', 'intro')

    def __init__(self, tur, can, mesafe, hiz, hasar):
        self.tur = tur; self.can = can; self.maxCan = can; self.mesafe = mesafe; self.hiz = hiz; self.hasar = hasar
        self.ciglik = False; self.ofke = False; self.duvar = -1.0; self.intro = 2.8 if tur == 'Boss' else 0.0


def kuyruk(rnd, tur):
    liste = [k for k, n in tur.items() for _ in range(n)]
    rnd.shuffle(liste)
    n = len(liste)
    # en erken oran kisiti: erken konumdaki elit, sonradaki uygun bir normal ile yer degistirir
    for i in range(n):
        k = liste[i]
        if k in EN_ERKEN and i < EN_ERKEN[k] * n:
            for j in range(n - 1, i, -1):
                if liste[j] not in EN_ERKEN or j >= EN_ERKEN[liste[j]] * n and j >= EN_ERKEN[k] * n:
                    if liste[j] not in EN_ERKEN:
                        liste[i], liste[j] = liste[j], liste[i]
                        break
    return liste


def dalga_oyna(ai, a, harita, oyuncu, rnd, t0, ayrinti=None):
    """Tek dalga; kaynaklar sifirdan (RestartGame mantigi: her dalga ayni kaynaklarla da baslayabilir,
    ama normalde onceki dalgadan devreden kaynakla). Donus: (gecti, sure, durum sozlugu)."""
    return None


def oyun(harita_adi, oyuncu_adi, tohum, azamiDeneme=3, ayrinti=False, dalga_tablosu=None):
    rnd = random.Random(tohum)
    H = HARITA[harita_adi]; O = OYUNCU[oyuncu_adi]
    tablo = dalga_tablosu or dalgalar()
    mermi = dict(BASLANGIC); sarjor = {k: SILAH[k]['sarjor'] for k in SILAH}
    bomba = BASLANGIC_BOMBA; kit = BASLANGIC_SAGLIK
    t = 0.0
    rapor = []
    toplamDeneme = 0
    bar = 1.0; yanki = None
    for ai, a in enumerate(tablo):
        deneme = 0
        while True:
            deneme += 1; toplamDeneme += 1
            if deneme > 1:
                # RestartGame: kaynaklar sifirlanir, cubuk dolu
                mermi = dict(BASLANGIC); sarjor = {k: SILAH[k]['sarjor'] for k in SILAH}
                bomba = BASLANGIC_BOMBA; kit = BASLANGIC_SAGLIK; bar = 1.0
            sonuc = dalga(ai, a, H, O, rnd, mermi, sarjor, bomba, kit, t, bar, yanki if YANKI_GUC > 0 else None)
            bomba, kit = sonuc['bomba'], sonuc['kit']
            t += sonuc['sure'] + 6.0
            sonuc['deneme'] = deneme; sonuc['dalga'] = ai
            rapor.append(sonuc)
            if sonuc['gecti']:
                b = sonuc['bar']; bar = min(1.0, b + (ONARIM[1] if b < ONARIM[2] else ONARIM[0]))
                mermiSay = sum(n * (SILAH[w].get('sacma', 1)) for w, n in sonuc['harcanan'].items())
                if mermiSay > 0:
                    ort = sum(n * SILAH[w].get('sacma', 1) * SILAH[w]['hasar'] for w, n in sonuc['harcanan'].items()) / mermiSay
                    yanki = dict(sure=sonuc['sure'], oran=mermiSay / max(1.0, sonuc['sure']), hasar=YANKI_GUC * ort)
                break
            if deneme >= azamiDeneme:
                return rapor, False, toplamDeneme
    return rapor, True, toplamDeneme


def dalga(ai, a, H, O, rnd, mermi, sarjor, bomba, kit, t0, bar0=1.0, yanki=None):
    can_c, hiz_c, hasar_c = a['can'], a['hiz'], a['hasar']
    sira = kuyruk(rnd, a['tur'])
    toplam = len(sira)
    bossVar = a.get('boss', False); bossGeldi = False
    dogan = 0
    zombiler = []
    bar = bar0
    t = 0.0
    yankiBirikim = 0.0
    spawnSayac = a['aralik']
    # kutular
    kutuHaritada = 0; kutuBekleyen = [a['mermi'] * (i + 1) for i in range(H['kutuSayisi'])]  # InitialFill
    saglikHazir = False; saglikSayac = a['saglik']
    bombaHazir = False; bombaSayac = a['bomba']
    # oyuncu
    silah = 'Keles'; dolum = {k: 0.0 for k in SILAH}; gecis = 0.0; yolculuk = 0.0; atisBirikim = 0.0
    hedef = None; tepki = 0.0; bombaSuresi = 0.0
    harcanan = {k: 0 for k in SILAH}; bombaHarcanan = 0; kutuAlinan = 0; sizinti = 0; oldurme = 0
    enDusukBar = 1.0; kitAlinan = 0; kitKullanilan = 0
    while t < 1500:
        t += DT
        gece = gece_agirligi(t0 + t)
        # ---- dogma ----
        spawnSayac -= DT
        if spawnSayac <= 0 and dogan < toplam:
            spawnSayac = a['aralik'] * H.get('dogumCarpani', 1.0)
            canli = len([z for z in zombiler if z.tur != 'Boss'])
            for _ in range(a['grup']):
                if dogan >= toplam or canli >= a['sinir']:
                    break
                tur = sira[dogan]; z = ZOMBI[tur]
                hiz = z['hiz'] * hiz_c * (1 + (GECE_HIZ - 1) * gece)
                if 'hizAralik' in z:
                    hiz *= rnd.uniform(*z['hizAralik'])
                else:
                    hiz *= rnd.uniform(0.85, 1.15)
                zombiler.append(Zombi(tur, z['can'] * can_c * (1 + (GECE_CAN - 1) * gece),
                                      H['yol'] + rnd.uniform(-H['yolSapma'], H['yolSapma']), hiz, z['hasar'] * hasar_c))
                dogan += 1; canli += 1
        if bossVar and not bossGeldi and dogan >= toplam * a['bossOran']:
            bossGeldi = True
            z = ZOMBI['Boss']
            zombiler.append(Zombi('Boss', z['can'], H['yol'], z['hiz'] * hiz_c, z['hasar']))
        # ---- kutular ----
        for i in range(len(kutuBekleyen) - 1, -1, -1):
            kutuBekleyen[i] -= DT
            if kutuBekleyen[i] <= 0:
                kutuBekleyen.pop(i); kutuHaritada += 1
        if not saglikHazir:
            saglikSayac -= DT
            if saglikSayac <= 0: saglikHazir = True
        if not bombaHazir:
            bombaSayac -= DT
            if bombaSayac <= 0: bombaHazir = True
        # ---- zombi hareketi ----
        for z in zombiler:
            if z.intro > 0:
                z.intro -= DT; continue
            if z.mesafe > 0:
                h = z.hiz
                if z.tur == 'Girlscout' and z.ciglik: h *= ZOMBI['Girlscout']['ciglik']
                if z.tur == 'Boss' and z.ofke: h *= ZOMBI['Boss']['ofke']
                z.mesafe -= h * DT
                if z.mesafe <= 0: z.duvar = 0.0
            else:
                z.duvar += DT
                if z.tur == 'Boss':
                    if z.duvar >= ZOMBI['Boss']['yumruk']:
                        z.duvar = 0.0; bar -= z.hasar
                elif z.duvar >= 1.3:   # govdeye yurume + vurus animasyonu
                    bar -= z.hasar; sizinti += 1; z.can = -1
        if yanki and t <= yanki['sure']:
            yankiBirikim += yanki['oran'] * DT
            while yankiBirikim >= 1.0:
                yankiBirikim -= 1.0
                gor = [z for z in zombiler if z.intro <= 0 and z.mesafe < H['gorus'] and z.can > 0]
                if gor and rnd.random() < YANKI_ISABET:
                    zz = min(gor, key=lambda q: q.mesafe); zz.can -= yanki['hasar']
                    if zz.can <= 0: oldurme += 1
        zombiler = [z for z in zombiler if z.can > 0]
        enDusukBar = min(enDusukBar, bar)
        # ---- iyilesme (Y): bar %50 alti ----
        if bar < 0.5 and kit > 0:
            kit -= 1; kitKullanilan += 1; bar = min(1.0, bar + a['iyilesme'])
        if bar <= 0:
            return dict(gecti=False, sure=t, bar=0.0, sizinti=sizinti, bomba=bomba, kit=kit, harcanan=harcanan,
                        bombaHarcanan=bombaHarcanan, kutu=kutuAlinan, oldurme=oldurme, dogan=dogan, enDusukBar=0.0,
                        kitAlinan=kitAlinan, kitKullanilan=kitKullanilan, mermi={k: mermi[k] + sarjor[k] for k in mermi})
        if dogan >= toplam and not zombiler and (not bossVar or bossGeldi):
            return dict(gecti=True, sure=t, bar=bar, sizinti=sizinti, bomba=bomba, kit=kit, harcanan=harcanan,
                        bombaHarcanan=bombaHarcanan, kutu=kutuAlinan, oldurme=oldurme, dogan=dogan, enDusukBar=enDusukBar,
                        kitAlinan=kitAlinan, kitKullanilan=kitKullanilan, mermi={k: mermi[k] + sarjor[k] for k in mermi})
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
                    # akilli kutu (GameManager.MermiKutusuIcerigi): agirlik = 0.15 + eksik^2, eksik = 1 - yedek/azami
                    ag = {k: 0.15 + max(0.0, 1 - mermi[k] / MERMI_KAPASITE[k]) ** 2 for k in KUTU_MERMI}
                    tur = rnd.choices(list(ag), weights=list(ag.values()))[0]
                    mermi[tur] = min(MERMI_KAPASITE[tur], mermi[tur] + max(1, round(KUTU_MERMI[tur] * a['mermiCarpani'])))
                if bombaHazir and bomba < AZAMI_BOMBA and rnd.random() < 0.7:
                    bombaHazir = False; bombaSayac = a['bomba']; bomba += 1
                if saglikHazir and kit < AZAMI_KIT and rnd.random() < 0.6:
                    saglikHazir = False; saglikSayac = a['saglik']; kit += 1; kitAlinan += 1
            continue
        if rnd.random() > O['verim']:
            continue
        gorunen = [z for z in zombiler if z.intro <= 0 and z.mesafe < H['gorus']]
        enYakin = min((z.mesafe for z in zombiler if z.intro <= 0), default=999.0)
        toplamMermi = sum(mermi.values()) + sum(sarjor.values())
        # kutuya gitme karari
        kutuVar = kutuHaritada > 0
        acil = toplamMermi < 40 or (bar < 0.6 and kit == 0 and saglikHazir)
        if (kutuVar or (bombaHazir and bomba == 0)) and ((enYakin > 45 and rnd.random() < O['kutuIstek'] * DT) or (acil and (kutuVar or saglikHazir) and rnd.random() < 0.3 * DT)):
            yolculuk = 2 * H['kutuMesafe'] / H['kosu'] + 1.0
            continue
        if not gorunen:
            continue
        # hedef: boss > en yakin
        yeniHedef = min(gorunen, key=lambda z: (0 if z.tur == 'Boss' and z.mesafe < 40 else 1, z.mesafe))
        if yeniHedef is not hedef:
            hedef = yeniHedef; tepki = O['tepki']
        if tepki > 0: tepki -= DT; continue
        d = max(0.0, hedef.mesafe)
        # bomba: balkabagi / boss 35 m icinde, ya da 4+ kume
        if bomba > 0 and rnd.random() < O['bombaAkli']:
            kume = [z for z in gorunen if abs(z.mesafe - hedef.mesafe) < 4.0]
            if (hedef.tur in ('Pump', 'Boss') and d < 35) or (len(kume) >= 4 and d < 30 and d > 8):
                bomba -= 1; bombaHarcanan += 1; bombaSuresi = 1.1 + 1.5  # atis + ucus
                for z in zombiler:
                    if abs(z.mesafe - hedef.mesafe) < BOMBA_YARICAP * 0.8 and rnd.random() < 0.8:
                        if z.tur == 'Boss': z.can -= BOMBA_BOSS
                        elif z.tur == 'Pump': z.can -= BOMBA_DEV
                        else: z.can = -1
                continue
        # silah secimi
        secim = None
        aday = []
        if d < 12: aday.append('Pompali')
        if hedef.can > 250 and d > 25: aday.append('Sniper')
        aday += ['Keles', 'Magnum', 'Sniper', 'Pompali']
        for ad in aday:
            if mermi[ad] + sarjor[ad] > 0 and d <= SILAH[ad]['menzil'] * 1.3:
                secim = ad; break
        if secim is None:
            continue
        if secim != silah:
            silah = secim; gecis = 0.4; continue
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
            else:
                p = min(0.95, s['isabet'] * O['isabet'] * falloff)
                vurus = s['hasar'] * (2 if rnd.random() < s['kafa'] else 1) if rnd.random() < p else 0.0
            if vurus > 0:
                hedef.can -= vurus
                if hedef.tur == 'Girlscout' and not hedef.ciglik and hedef.can < hedef.maxCan * 0.6:
                    hedef.ciglik = True; hedef.intro = 1.6   # ciglik animasyonu: zarar gormez, durur
                if hedef.tur == 'Boss' and not hedef.ofke and hedef.can < hedef.maxCan * 0.5:
                    hedef.ofke = True
                if hedef.can <= 0:
                    oldurme += 1
        if hedef.can <= 0:
            zombiler = [z for z in zombiler if z.can > 0]; hedef = None; atisBirikim = 0.0
    return dict(gecti=False, sure=t, bar=bar, sizinti=sizinti, bomba=bomba, kit=kit, harcanan=harcanan,
                bombaHarcanan=bombaHarcanan, kutu=kutuAlinan, oldurme=oldurme, dogan=dogan, enDusukBar=enDusukBar,
                kitAlinan=kitAlinan, kitKullanilan=kitKullanilan, mermi={k: mermi[k] + sarjor[k] for k in mermi}, zaman=True)


def degerlendir(harita, oyuncu, deneme=300, azamiDeneme=3, tablo=None, yaz=True):
    kazanan = 0; denemeler = []; sureler = []
    dalgaGecme = [[0, 0] for _ in range(5)]   # [ilk denemede gecti, toplam ilk deneme]
    dalgaBar = [[] for _ in range(5)]; dalgaMermi = [[] for _ in range(5)]; dalgaKutu = [[] for _ in range(5)]
    dalgaBomba = [[] for _ in range(5)]; dalgaSizinti = [[] for _ in range(5)]; dalgaSure = [[] for _ in range(5)]
    dalgaKit = [[] for _ in range(5)]; dalgaEnDusuk = [[] for _ in range(5)]
    harcananToplam = {k: 0 for k in SILAH}; bombaToplam = 0; kayipDalga = [0] * 5
    for i in range(deneme):
        rapor, ok, nd = oyun(harita, oyuncu, i, azamiDeneme, dalga_tablosu=tablo)
        if ok: kazanan += 1; denemeler.append(nd); sureler.append(sum(r['sure'] for r in rapor))
        else: kayipDalga[rapor[-1]['dalga']] += 1
        for r in rapor:
            k = r['dalga']
            if r['deneme'] == 1:
                dalgaGecme[k][1] += 1
                if r['gecti']: dalgaGecme[k][0] += 1
            if r['gecti']:
                dalgaBar[k].append(r['bar']); dalgaMermi[k].append(sum(r['mermi'].values())); dalgaKutu[k].append(r['kutu'])
                dalgaBomba[k].append(r['bomba']); dalgaSizinti[k].append(r['sizinti']); dalgaSure[k].append(r['sure'])
                dalgaKit[k].append(r['kitKullanilan']); dalgaEnDusuk[k].append(r['enDusukBar'])
                for w in SILAH: harcananToplam[w] += r['harcanan'][w]
                bombaToplam += r['bombaHarcanan']
    if yaz:
        print(f"{harita:10s} {oyuncu:6s}: oyunu bitirme (dalga basina en fazla {azamiDeneme} deneme) %{100 * kazanan / deneme:.0f}; "
              f"ort. toplam deneme {statistics.mean(denemeler) if denemeler else 0:.2f}; sure {statistics.mean(sureler) / 60 if sureler else 0:.1f} dk; "
              f"bitiremeyenler dalga {kayipDalga}")
        for k in range(5):
            g = dalgaGecme[k]
            if g[1] == 0: continue
            m = lambda L, f='.1f': (f"{statistics.mean(L):{f}}" if L else '-')
            print(f"   dalga {k + 1}: ilk denemede gecme %{100 * g[0] / g[1]:.0f}  bar son {m(dalgaBar[k], '.2f')} en dusuk {m(dalgaEnDusuk[k], '.2f')}  "
                  f"sizinti {m(dalgaSizinti[k])}  kit {m(dalgaKit[k])}  sure {m([x / 60 for x in dalgaSure[k]])} dk  "
                  f"kutu {m(dalgaKutu[k])}  mermi {m(dalgaMermi[k], '.0f')}  bomba {m(dalgaBomba[k])}")
        n = max(1, kazanan)
        print('   harcanan (kazanilan oyun basina):', {k: round(v / n) for k, v in harcananToplam.items()}, 'bomba', round(bombaToplam / n, 1))
    return kazanan / deneme, [g[0] / g[1] if g[1] else 0 for g in dalgaGecme]


def varyant(**degisiklik):
    """dalgalar() tablosunun kopyasi; degisiklik: {'5': {'aralik': 3.5, 'tur': {...}}, 'boss': {...}}"""
    tablo = dalgalar()
    for k, v in degisiklik.items():
        if k.isdigit():
            tablo[int(k) - 1].update(v)
    return tablo


if __name__ == '__main__':
    n = int(sys.argv[1]) if len(sys.argv) > 1 else 200
    secim = sys.argv[2] if len(sys.argv) > 2 else 'temel'
    if secim == 'temel':
        for harita in HARITA:
            for oyuncu in OYUNCU:
                degerlendir(harita, oyuncu, n)
    else:
        # hizli deneme: sadece Karantina orta + zayif, json ile tablo / sabit degisiklikleri
        ayar = json.load(open(secim, encoding='utf-8')) if secim.endswith('.json') else json.loads(secim)
        print('### ' + ayar.get('ad', secim))
        for k, v in ayar.get('sabit', {}).items():
            globals()[k] = v if not isinstance(globals().get(k), dict) else {**globals()[k], **v}
        if 'ZOMBI' in ayar:
            for z, d in ayar['ZOMBI'].items(): ZOMBI[z].update(d)
        tablo = varyant(**ayar.get('dalga', {}))
        for harita in ayar.get('haritalar', ['Karantina']):
            for oyuncu in ayar.get('oyuncular', ['zayif', 'orta', 'iyi']):
                degerlendir(harita, oyuncu, n, tablo=tablo)
