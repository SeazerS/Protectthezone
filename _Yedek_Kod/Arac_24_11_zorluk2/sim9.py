# 24.11 aksam: Z sozlugu Zorluk.cs ile esit (ZOR kitlik hafif + cagri 26; KABUS hasar / boss 1.12, cagri 3)
# 24.11 sim9 = sim8 + 24.11 eklenenler: boss evre centiginde sersemlik (SERSEM: yurumez / vurmaz, evre ve cagri sersemlik bitince,
# kukreme bekler), Karantina patlayicilari (PATLAYICI: zombi seridinde 8 patlama noktasi, iki zincir ciftli; oyuncu 3+ zombi biriken
# noktayi vurur; dalga basinda yenilenir), jenerator destegi soku (jeneratorde vuran zombi vurulunca 0.6 sn sendeler).
# 23.11: ZOR / KABUS carpanlari Zorluk.cs ile birlikte yumusatildi (Arac_23_11_zorluk), KAFA AVI modeli eklendi
# 20.11 sim8 = sim7 + 19-20.11 eklenenler: kosu yorgunlugu (kutu yolu uzar), boss Sehir'de 145 m'den, boss kukremesi (2.2 sn durur, 35 m icindeki
# zombiler 6 sn x1.45 kudurur, oyuncu korkusu 4 sn atis gucu x0.8), dalga arasi onarim (onarimDalga), tablo SEHIR_18 (18.11 gece son hal).
# 18.11 dalga simulasyonu (zamana bagli): jenerator baskisi, boss evreleri / cagrilari, bombaci, ciglikci, kutu / kit / bomba akisi
# (ikmal hatti hasarliysa yavaslar), oyuncunun hedef secimi ve mermisi. Butce modeli (butce2.py) sadece toplam mermi / can oraniydi;
# kullanici Sehir ORTA 6. dalgada elinde 138 keles + 38 magnum + 17 sniper varken kaybetti -> kayip mermiden degil zamandan / baskidan.
# Sayilar oyun kodundan (DengeKurulum.cs, Zorluk.cs, prefablar, GameManager / BossZombi / Dusman); oyuncu becerisi kullanicinin kaydina
# gore ayarlanir (kalibre.py). Mutlak yuzdeler kaba, haritalar / dalgalar / zorluklar arasi KARSILASTIRMA icin.
import random, math

DT = 0.25
IZCI, KADIN, POLIS, ASKER, PARAZIT, DEV = range(6)
CAN = [80, 100, 120, 160, 300, 1500]
GUC = [0.06, 0.08, 0.08, 0.10, 0.12, 0.15]
YELEK = 80.0
BOSS_CAN, BOSS_GUC, BOSS_BOMBA, DEV_BOMBA = 11000.0, 0.035, 600.0, 850.0
BOSS_ESIK = 800.0
GECE_CAN, GECE_HIZ = 1.075, 1.05   # gece agirligi ortalama (GeceCan 1.15, GeceHiz 1.10)

Z = {
 "KOLAY": dict(adet=0.75, guclu=0.6, dogum=1.3, azami=0.8, can=0.8, hiz=0.95, hasar=0.55, kutuMermi=1.45, kutuAraligi=0.75, kitAraligi=0.75,
               bombaAraligi=0.75, basMermi=1.35, basBomba=2, bossCan=0.6, bossBomba=1.6, devBomba=1.3, cagri=[1,1,2,1], cagriAraligi=45, yanki=0.45,
               dalgaArasi=30, onarim=0.40, onarimSure=2.6, destek=1.25),
 "ORTA":  dict(adet=1, guclu=1, dogum=1, azami=1, can=1, hiz=1, hasar=0.85, kutuMermi=1, kutuAraligi=1, kitAraligi=1, bombaAraligi=1, basMermi=1,
               basBomba=0, bossCan=1, bossBomba=1, devBomba=1, cagri=[2,3,4,2], cagriAraligi=35, yanki=0.33, dalgaArasi=24, onarim=0.30, onarimSure=3.2, destek=1.2),
 "ZOR":   dict(adet=1.2, guclu=1.05, dogum=0.9, azami=1.05, can=1.06, hiz=1.03, hasar=1.05, kutuMermi=0.95, kutuAraligi=1.1, kitAraligi=1.1,
               bombaAraligi=1.1, basMermi=0.95, basBomba=0, bossCan=1.0, bossBomba=0.9, devBomba=1, cagri=[3,4,5,2], cagriAraligi=26, yanki=0.28,
               dalgaArasi=18, onarim=0.25, onarimSure=3.6, destek=1.15),
 "KABUS": dict(adet=1.3, guclu=1.05, dogum=0.88, azami=1.05, can=1.08, hiz=1.05, hasar=1.12, kutuMermi=0.85, kutuAraligi=1.2, kitAraligi=1.25,
               bombaAraligi=1.25, basMermi=0.85, basBomba=-1, bossCan=1.12, bossBomba=0.8, devBomba=0.9, cagri=[3,5,6,3], cagriAraligi=26, yanki=0.2,
               dalgaArasi=12, onarim=0.18, onarimSure=4.0, destek=1.12, kafaAvi=3),
}

# harita: zombi yollari (m, dogma -> jenerator; OKU 83 / 30.10), dogum / hasar carpani (DengeKurulum), gorus mesafesi, yon sayisi
HARITA = {
 "karantina": dict(yol=[146, 150, 155, 163], dogum=1.0, hasar=1.0, gorus=85.0, yon=1, kutuYol=7.0 + 1.2),
 "sehir":     dict(yol=[96, 117, 77, 106, 82, 76], dogum=1.1, hasar=0.6, gorus=50.0, yon=3, kutuYol=6.0 + 1.2, bossYol=145),
}
# kukreme: ilk 12 sn, aralik 24 x zorluk (KOLAY 1.35, ZOR 0.85, KABUS 0.72) x evre (ofke 0.8, son guc 0.65)
KUKREME = dict(ilk=12.0, aralik=24.0, sure=2.2, menzil=35.0, kudurSure=6.0, kudurHiz=1.45, korkuSure=4.0, korkuCarpan=0.8,
               zorluk={"KOLAY": 1.35, "ORTA": 1.0, "ZOR": 0.85, "KABUS": 0.72}, acik=True)
# 24.11 boss sersemligi (BossSersemleme.sureler) ve acik / kapali
SERSEM = dict(sure={"KOLAY": 4.5, "ORTA": 3.5, "ZOR": 3.0, "KABUS": 2.5}, acik=True)
# 24.11 Karantina patlayicilari (PatlayiciYerlesim): jeneratore uzaklik (m, serit boyunca), cift = zincir (varil + tup). PatlayanVaril:
# yaricap 4.5, 2 m icinde olur, disinda 220 -> 70 + yanma; boss bomba hasarinin x0.6'si
PATLAYICI = dict(noktalar=[(2.0, 0, False), (2.0, 1, False), (9.0, -1, False), (17.0, -1, False), (26.0, -1, True), (33.0, -1, False),
                           (40.0, -1, True), (58.0, -1, False)], yaricap=4.5, olum=2.0, yanma=50.0, en_az=3, acik=True, haritalar=("karantina",))
# 24.11 jenerator destegi soku: destekteyken vurulan zombi bu olasilikla 0.6 sn sendeler (en cok 1.4 sn'de bir)
SOK = dict(sans=0.5, sure=0.6, aralik=1.4, acik=True)
# dalga gecisinde jeneratore eklenen pay (14.11'den beri 0)
ONARIM_DALGA = {"KOLAY": 0.0, "ORTA": 0.0, "ZOR": 0.0, "KABUS": 0.0}

def W(ad, adet, aralik, grup, sinir, can, hiz, hasar, mermi, kutu, kit, iyi, bomba, boss=False, bossOran=1.0, karartma=False, bossCan=1.0, bossHasar=1.0):
    return dict(ad=ad, adet=adet, aralik=aralik, grup=grup, sinir=sinir, can=can, hiz=hiz, hasar=hasar, mermi=mermi, kutu=kutu, kit=kit,
                iyi=iyi, bomba=bomba, boss=boss, bossOran=bossOran, karartma=karartma, bossCan=bossCan, bossHasar=bossHasar)

KARANTINA = [
 W("ILK TEMAS",       [10,4,5,1,0,0],  3.6, 1, 14, 1.10, 1.04, .47, 30, .90, 56, .14, 60),
 W("KARANTINA IHLALI",[9,7,7,4,1,0],   3.0, 1, 17, 1.20, 1.08, .50, 28, 1.00, 52, .14, 54),
 W("PARAZIT SALGINI", [9,8,8,6,3,0],   4.4, 2, 20, 1.30, 1.11, .53, 26, 1.10, 48, .15, 48),
 W("KIZIL ALARM",     [9,10,9,8,5,2],  3.8, 2, 23, 1.38, 1.14, .56, 24, 1.30, 44, .15, 42),
 W("SON SAVUNMA",     [10,10,9,8,6,3], 3.2, 2, 26, 1.45, 1.17, .60, 20, 1.45, 40, .17, 32, True, 1.0),
]
SEHIR_17 = [
 W("KARSILAMA",     [8,5,6,2,0,0],   3.4, 1, 14, 1.10, 1.04, .47, 30, .90, 56, .14, 60),
 W("CEVIK KUVVET",  [4,8,10,4,0,0],  3.0, 1, 17, 1.18, 1.07, .50, 28, 1.00, 52, .14, 54),
 W("KARARTMA",      [6,12,6,4,2,0],  4.2, 2, 19, 1.26, 1.10, .53, 26, 1.10, 48, .15, 48, karartma=True),
 W("KAYIP DEVRIYE", [6,7,8,10,3,0],  3.8, 2, 21, 1.32, 1.13, .55, 24, 1.20, 44, .15, 42),
 W("KIZIL YAGMUR",  [8,8,8,7,4,2],   3.8, 2, 21, 1.40, 1.16, .57, 21, 1.40, 38, .16, 32),
 W("SON DURAK",     [9,9,9,8,5,3],   3.4, 2, 23, 1.48, 1.18, .58, 18, 1.60, 34, .18, 26, True, 0.8),
]
# 18.11 gece son hal (DengeKurulum.SehirAsamalari): 6. dalga 38 zombi, dev 2, aralik 3.6, sinir 21, kutu 16/30/22, boss %80, can 1.0, yumruk x0.75
SEHIR_18 = [dict(w) for w in SEHIR_17]
SEHIR_18[5] = W("SON DURAK",  [8,8,8,7,5,2],   3.6, 2, 21, 1.48, 1.18, .58, 16, 1.60, 30, .18, 22, True, 0.8, bossCan=1.0, bossHasar=0.75)

# oyuncu: isabet orani, kafa payi, hedef bulma (sn), yon degistirme cezasi (sn), buyuk hedefte (dev / boss) surekli hasar / sn
def oyuncu(beceri):
    b = beceri
    return dict(isabet=min(0.95, 0.45 + 0.35 * b), kafa=min(0.6, 0.15 + 0.3 * b), bul=max(0.25, 0.9 - 0.45 * b), yonCeza=max(0.3, 1.3 - 0.6 * b),
                buyukDps=60.0 + 70.0 * b)

class Zombi:
    __slots__ = ("tur", "can", "azami", "hiz", "kalan", "yolu", "vuruyor", "vurusSaati", "jen", "yon", "boss", "dokunulmaz", "ozel", "guc", "kosu", "yelek", "yolda", "biriken",
                 "durgun", "kudur", "kukre", "sersemBitis", "sonSok")

def _adetler(w, z):
    return [max(1, round(a * (z['guclu'] if k >= 4 else z['adet']))) if a > 0 else 0 for k, a in enumerate(w['adet'])]

def _sira(adet, rnd):
    # DogumSirasiniKur: parazit ilk %20'de, dev ilk %40'ta gelmez
    n = sum(adet)
    liste = []
    for t, a in enumerate(adet): liste += [t] * a
    rnd.shuffle(liste)
    erken = {PARAZIT: 0.2, DEV: 0.4}
    for _ in range(200):
        bozuk = [i for i, t in enumerate(liste) if t in erken and i < erken[t] * n]
        if not bozuk: break
        i = bozuk[0]
        j = rnd.randrange(int(erken[liste[i]] * n) + 1, n) if int(erken[liste[i]] * n) + 1 < n else n - 1
        liste[i], liste[j] = liste[j], liste[i]
    return liste

def vurus_suresi(rnd, dev):
    c = rnd.uniform(0.85, 1.2)
    klip = 2.038 if dev else (1.15 if rnd.random() < 0.5 else 2.45)
    return klip / c + 0.25 + rnd.uniform(0, 0.35)

class Oyun:
    def __init__(self, harita, tablo, seviye, beceri, rnd, kayit=False):
        self.h = HARITA[harita]; self.tablo = tablo; self.z = Z[seviye]; self.p = oyuncu(beceri); self.rnd = rnd
        self.seviye = seviye; self.korku = 0.0
        self.harita = harita; self.t = 0.0; self.patlayici = []; self.patlayan = 0; self.beceri = beceri
        self.hasar = [0.0, 0.0]          # A (isik), B (ikmal) jeneratorlerinin hasari (bar orani)
        self.kayit = kayit
        self.bas_kaynak()

    def bas_kaynak(self):
        z = self.z
        self.mermi = dict(ak=round(150 * z['basMermi']), pompali=round(18 * z['basMermi']), magnum=round(18 * z['basMermi']), sniper=round(10 * z['basMermi']))
        self.kit = 1
        self.bomba = max(0, min(5, 2 + z['basBomba']))

    @property
    def bar(self): return 1.0 - self.hasar[0] - self.hasar[1]
    def ikmal_hizi(self):
        kendi = max(0.0, 1.0 - self.hasar[1] * 2)
        return 0.3 + 0.7 * kendi

    def vur(self, jen, miktar):
        self.hasar[jen] += miktar

    # beklenen mermi basina hasar (normal zombi, ak)
    def ak_atis(self):
        p = self.p
        return 20.0 * p['isabet'] * (1 + p['kafa']) * self.destek

    def mermi_hasari(self):
        p = self.p
        return (self.mermi['ak'] * self.ak_atis() + self.mermi['pompali'] * 6 * 25 * 0.55 + self.mermi['magnum'] * 60 * p['isabet'] * (1 + 2 * p['kafa'])
                + self.mermi['sniper'] * 160 * min(0.95, p['isabet'] + 0.15) * (1 + 0.5 * p['kafa']))

    def harca(self, hasar):
        # once keles, bitince diger silahlar (beklenen hasar ile)
        ak = self.ak_atis()
        gerek = hasar / ak
        if self.mermi['ak'] >= gerek: self.mermi['ak'] -= gerek; return True
        hasar -= self.mermi['ak'] * ak; self.mermi['ak'] = 0
        p = self.p
        for ad, birim in (("magnum", 60 * p['isabet'] * (1 + 2 * p['kafa'])), ("sniper", 160 * min(0.95, p['isabet'] + 0.15) * (1 + 0.5 * p['kafa'])), ("pompali", 6 * 25 * 0.55)):
            g = hasar / birim
            if self.mermi[ad] >= g: self.mermi[ad] -= g; return True
            hasar -= self.mermi[ad] * birim; self.mermi[ad] = 0
        return False

    def kutu_icerik(self, w):
        azami = dict(ak=300, pompali=36, magnum=48, sniper=25)
        taban = dict(ak=60, pompali=6, magnum=15, sniper=5)
        ag = {k: 0.15 + max(0.0, 1 - self.mermi[k] / azami[k]) ** 2 for k in azami}
        r = self.rnd.random() * sum(ag.values())
        for k, a in ag.items():
            r -= a
            if r <= 0: break
        self.mermi[k] = min(azami[k], self.mermi[k] + max(1, round(taban[k] * w['kutu'] * self.z['kutuMermi'])))

    def zombi(self, tur, w, boss=False, cagri=False):
        z, rnd = self.z, self.rnd
        o = Zombi()
        o.tur = tur; o.boss = boss
        if boss:
            o.can = BOSS_CAN * z['bossCan'] * w['bossCan']
            o.hiz = 1.3 * rnd.uniform(0.95, 1.05) * w['hiz'] * z['hiz']
            o.guc = BOSS_GUC * z['hasar'] * self.h['hasar'] * w['bossHasar']
        else:
            o.can = CAN[tur] * w['can'] * z['can'] * GECE_CAN
            hiz = {IZCI: 1.5, KADIN: 2.0, POLIS: 1.5, ASKER: 1.5, PARAZIT: 1.5 * rnd.uniform(2, 3), DEV: 1.3 * rnd.uniform(1, 1.2)}[tur]
            o.hiz = hiz * w['hiz'] * z['hiz'] * GECE_HIZ
            o.guc = GUC[tur] * w['hasar'] * z['hasar'] * self.h['hasar']
        o.azami = o.can
        o.yelek = YELEK * (1 - self.p['kafa']) if tur == POLIS else 0.0
        # boss kendi noktasindan (Sehir 18.11: kuzeyin ortasi, 145 m)
        o.yolu = (self.h['bossYol'] if boss and self.h.get('bossYol') else rnd.choice(self.h['yol'])) / 0.9
        o.kalan = o.yolu
        o.vuruyor = False; o.vurusSaati = 0.0
        o.jen = rnd.randrange(2); o.yon = rnd.randrange(self.h['yon'])
        o.dokunulmaz = 0.0; o.ozel = 0; o.kosu = 1.0; o.biriken = 0.0
        o.durgun = 0.0; o.kudur = 0.0; o.kukre = -1.0
        o.sersemBitis = -1.0; o.sonSok = -9.0
        return o

    # ---------------------------------------------------------------- tek dalga
    def dalga(self, wi, mola=True):
        w = self.tablo[wi]; z = self.z; h = self.h; rnd = self.rnd; p = self.p
        self.destek = 1.0 + (z['destek'] - 1.0) * 0.6
        # 23.11: KAFA AVI (kabus): kafadan olduren atis keles mermisi iade eder (Zorluk.kafaAvi); sim kafa payiyla olasiliksal
        self.kafaAvi = z.get('kafaAvi', 0)
        self.yanki = 1.0 + (z['yanki'] * 0.5 if wi > 0 else 0.0)
        adet = _adetler(w, z)
        sira = _sira(adet, rnd)
        toplam = len(sira)
        aralik = w['aralik'] * h['dogum'] * z['dogum']
        sinir = max(1, round(w['sinir'] * z['azami']))
        mermiAr = w['mermi'] * z['kutuAraligi']; kitAr = w['kit'] * z['kitAraligi']; bombaAr = w['bomba'] * z['bombaAraligi']
        # kutular: 3 mermi yuvasi + kit + bomba (alininca sure baslar, ikmal hattiyla akar). Mola kutulari doldurur.
        if not hasattr(self, 'kutular') or self.kutular is None:
            self.kutular = [min(mermiAr, 5.0)] * 3; self.kitKutu = kitAr; self.bombaKutu = bombaAr
        t = 0.0
        if mola:
            # dalga gecisi onarimi: en hasarlidan baslayarak
            od = ONARIM_DALGA.get(self.seviye, 0.0) if wi > 0 else 0.0
            while od > 1e-6 and max(self.hasar) > 0:
                j = 0 if self.hasar[0] >= self.hasar[1] else 1
                e = min(od, self.hasar[j]); self.hasar[j] -= e; od -= e
            # mola: kutu toplama + onarim (yeni dalga basinda zaman akar ama zombi yok)
            m = z['dalgaArasi'] if wi > 0 else 6.0
            self.kutu_ilerlet(m, mermiAr, kitAr, bombaAr)
            self.topla(w, mermiAr, kitAr, bombaAr, mola=True)
            while self.kit > 0 and max(self.hasar) > 0.05 and m > z['onarimSure']:
                j = 0 if self.hasar[0] >= self.hasar[1] else 1
                self.hasar[j] = max(0.0, self.hasar[j] - z['onarim']); self.kit -= 1; m -= z['onarimSure']
        # 24.11: patlayicilar dalga basinda yenilenir
        P = PATLAYICI
        self.patlayici = [[pos, jen, cift, True] for pos, jen, cift in P['noktalar']] if P['acik'] and self.harita in P['haritalar'] else []
        zombiler = []
        dogan = 0; sonrakiDogum = aralik; bossBekliyor = w['boss']; boss = None
        cagriAsama = 0; sonrakiCagri = -1.0; olen = 0
        mesgul = 0.0; hedef = None; sonYon = 0; dilim = 0.0
        sure_sinir = 900.0
        while True:
            t += DT
            self.t = t
            if t > sure_sinir: return False, t
            # sersemken boss'un duzenli cagri sayaci durur
            if boss is not None and boss.sersemBitis > t and sonrakiCagri > 0: sonrakiCagri += DT
            # dogum
            if t >= sonrakiDogum:
                sonrakiDogum += aralik
                k = 0
                while dogan < toplam and k < w['grup'] and sum(1 for o in zombiler if not o.boss) < sinir:
                    zombiler.append(self.zombi(sira[dogan], w)); dogan += 1; k += 1
                if bossBekliyor and dogan >= toplam * w['bossOran']:
                    bossBekliyor = False; boss = self.zombi(-1, w, boss=True); zombiler.append(boss)
                    boss.kukre = t + KUKREME['ilk']
            # kukreme: boss yururken ve oyuncuya 60 m'den yakinken (jeneratorde vururken ertelenir)
            K = KUKREME
            if self.korku > 0: self.korku -= DT
            if K['acik'] and boss is not None and boss.can > 0 and boss.kukre > 0 and t >= boss.kukre:
                if boss.vuruyor or boss.kalan > 60 or boss.dokunulmaz > 0 or boss.durgun > 0:
                    boss.kukre = t + 1.0
                else:
                    e = self._evre(boss)
                    boss.durgun = K['sure']
                    boss.kukre = t + K['sure'] + K['aralik'] * K['zorluk'][self.seviye] * (0.65 if e >= 3 else 0.8 if e >= 2 else 1.0)
                    for o in zombiler:
                        # uc yonden geliyorlar: yol farki menzilin ~%70'i icindekiler bossun yaninda sayilir
                        if o is not boss and o.can > 0 and not o.vuruyor and abs(o.kalan - boss.kalan) < K['menzil'] * 0.7: o.kudur = K['kudurSure']
                    if boss.kalan <= 45: self.korku = K['korkuSure']
            # zombiler yurur / vurur
            for o in zombiler:
                if o.dokunulmaz > 0: o.dokunulmaz -= DT
                if o.kudur > 0: o.kudur -= DT
                if o.durgun > 0:
                    o.durgun -= DT
                    if o.vuruyor: o.vurusSaati = max(o.vurusSaati, t + DT)
                    continue
                if not o.vuruyor:
                    if o.ozel == 2 and o.dokunulmaz > 0: continue  # pim cekiyor / ciglik
                    o.kalan -= o.hiz * o.kosu * (K['kudurHiz'] if o.kudur > 0 else 1.0) * DT
                    if o.kalan <= 0:
                        o.kalan = 0; o.vuruyor = True
                        if o.tur == ASKER and o.ozel == 3:
                            # pimi cekip kosan bombaci dibine birakti
                            self.vur(o.jen, o.guc * 3.0); o.can = 0; continue
                        o.vurusSaati = t + 0.5 + rnd.uniform(0, 0.45)
                elif t >= o.vurusSaati:
                    if o.boss:
                        evre = self._evre(o)
                        carp = 1.6 if evre >= 3 else 1.3 if evre >= 2 else 1.0
                        hiz = 1.5 if evre >= 3 else 1.25 if evre >= 2 else 1.0
                        if o.dokunulmaz <= 0: self.vur(o.jen, o.guc * carp)
                        o.vurusSaati = t + 1.6 / hiz
                    else:
                        self.vur(o.jen, o.guc)
                        o.vurusSaati = t + vurus_suresi(rnd, o.tur == DEV)
            if self.kayit and abs(t / 10 - round(t / 10)) < 1e-6:
                vb = [o for o in zombiler if o.can > 0]
                bs = [o for o in vb if o.boss]
                print(f"  t{t:5.0f} bar {self.bar:4.2f} (A {self.hasar[0]:.2f} B {self.hasar[1]:.2f}) dogan {dogan}/{toplam} canli {len(vb)} vuran {sum(o.vuruyor for o in vb)} "
                      f"boss {('%.0f' % bs[0].can + (' JEN' if bs[0].vuruyor else ' %.0fm' % bs[0].kalan)) if bs else '-'} | ak {self.mermi['ak']:.0f} pom {self.mermi['pompali']:.0f} mag {self.mermi['magnum']:.0f} sni {self.mermi['sniper']:.0f} kit {self.kit} bomba {self.bomba} kutu {sum(k <= 0 for k in self.kutular)}")
            if self.bar <= 0: return False, t
            # boss duzenli cagri
            if boss is not None and boss.can > 0 and sonrakiCagri > 0 and t >= sonrakiCagri:
                sonrakiCagri = t + z['cagriAraligi']
                for _ in range(z['cagri'][3] + (1 if self._evre(boss) >= 3 else 0)): zombiler.append(self.cagri(w))
            # kutular
            self.kutu_ilerlet(DT, mermiAr, kitAr, bombaAr)
            # oyuncu
            if mesgul > 0:
                mesgul -= DT
                if hedef is not None and hedef.can > 0 and mesgul <= dilim:
                    # atis: dilim boyunca hasar
                    self.ates(hedef, DT)
                if hedef is not None and hedef.can <= 0 and dilim >= 0: mesgul = 0.0
            else:
                onceki = hedef
                hedef = None
                eylem = self.karar(zombiler, w, mermiAr, kitAr, bombaAr)
                if eylem[0] == "hedef":
                    hedef = eylem[1]
                    gecikme = 0.0 if hedef is onceki else p['bul'] + (p['yonCeza'] if (h['yon'] > 1 and hedef.yon != sonYon) else 0.0)
                    if w['karartma'] and hedef.tur == KADIN and hedef is not onceki: gecikme += 0.6
                    sonYon = hedef.yon
                    # buyuk hedefte dilim dilim (yeniden karar), kucukte olene kadar
                    dilim_s = 1.5 if (hedef.boss or hedef.tur == DEV) else self.olum_suresi(hedef)
                    mesgul = gecikme + dilim_s; dilim = dilim_s
                else:
                    mesgul = eylem[1]; dilim = -1
            # olen zombiler / evreler
            for o in zombiler:
                if o.can <= 0: continue
                if o.boss:
                    evre = self._evre(o)
                    if evre > cagriAsama and SERSEM['acik']:
                        # 24.11: centikte once sersemlik (yurumez, vurmaz), evre / cagri / ofke sersemlik bitince; sersemken gecilen centik
                        # yeni sersemlik acmaz
                        if o.sersemBitis < 0 and o.ozel == 0:
                            S = SERSEM['sure'][self.seviye]
                            o.sersemBitis = t + S; o.durgun = max(o.durgun, S); o.ozel = 1
                            continue
                        if t < o.sersemBitis: continue
                        o.sersemBitis = -1.0; o.ozel = 0
                    if evre > cagriAsama:
                        n = sum(z['cagri'][i] for i in range(cagriAsama, evre))
                        if evre >= 2 and cagriAsama < 2: o.dokunulmaz = 3.0  # ofke kukremesi
                        cagriAsama = evre
                        for _ in range(n): zombiler.append(self.cagri(w))
                        if sonrakiCagri < 0: sonrakiCagri = t + z['cagriAraligi']
                elif o.tur == ASKER and o.ozel == 0 and o.can < o.azami * 0.5:
                    o.ozel = 3; o.dokunulmaz = 0.0; o.kosu = 2.3; o.kalan += o.hiz * 1.0  # pim (1 sn duruyor), sonra jeneratore kosu
                elif o.tur == IZCI and o.ozel == 0 and o.can < o.azami * 0.6:
                    o.ozel = 2; o.dokunulmaz = 2.0; o.kosu = 1.8
            once = len(zombiler)
            zombiler = [o for o in zombiler if o.can > 0]
            olen += once - len(zombiler)
            if dogan >= toplam and not bossBekliyor and not zombiler:
                return True, t

    def _evre(self, o):
        r = o.can / o.azami
        return 3 if r < 0.25 else 2 if r < 0.5 else 1 if r < 0.75 else 0

    def cagri(self, w):
        tur = self.rnd.choice([IZCI, KADIN, POLIS, ASKER])
        return self.zombi(tur, w)

    def olum_suresi(self, o):
        p = self.p
        dps = 20.0 * 10 * p['isabet'] * (1 + p['kafa']) * self.destek * self.yanki * 0.62
        return max(0.4, (o.can + o.yelek) / dps)

    def ates(self, o, dt):
        p = self.p
        if o.boss or o.tur == DEV:
            dps = p['buyukDps'] * self.destek * self.yanki
        else:
            dps = 20.0 * 10 * p['isabet'] * (1 + p['kafa']) * self.destek * self.yanki * 0.62
        if self.korku > 0: dps *= KUKREME['korkuCarpan']
        hasar = dps * dt
        if self.mermi_hasari() <= 1:
            # mermi bitti: jeneratordekine balta (sol tik 34, ~0.6 sn)
            if not o.vuruyor: return
            hasar = 45.0 * dt
        else:
            self.harca(hasar / self.yanki)
        if o.dokunulmaz > 0 and (o.boss or o.ozel == 2): return
        # 24.11 jenerator destegi soku: jeneratorde vuran (iri olmayan) zombi vurulunca sendeler, yumrugu gecikir (destek zamanin ~%60'i)
        if SOK['acik'] and o.vuruyor and not o.boss and o.tur != DEV and self.t - o.sonSok >= SOK['aralik'] and self.rnd.random() < SOK['sans'] * 0.6 * dt / 0.25:
            o.sonSok = self.t; o.vurusSaati += SOK['sure']
        if o.yelek > 0:
            e = min(o.yelek, hasar * 0.75); o.yelek -= e; hasar -= e
        o.can -= hasar
        if o.can <= 0 and self.kafaAvi > 0 and not o.boss and o.tur != DEV and self.rnd.random() < p['kafa']: self.mermi['ak'] += self.kafaAvi
        if o.boss:
            o.biriken += hasar
            if o.biriken >= BOSS_ESIK:
                o.biriken = 0.0
                if o.vuruyor: o.vurusSaati += 1.2   # sarsilma: yumruk kesilir

    # PatlayanVaril.Carp: 2 m icinde olur, 4.5 m'ye kadar 220 -> 70 + yanma; boss / dev bomba hasarinin x0.6'si (1 -> 0.4); zincir cifti
    # 3 m arayla iki patlama
    def patlat(self, i, canli):
        P = PATLAYICI
        pos, jen, cift, _ = self.patlayici[i]
        self.patlayici[i][3] = False; self.patlayan += 1
        merkezler = [pos - 1.5, pos + 1.5] if cift else [pos]
        for m in merkezler:
            for o in canli:
                if o.can <= 0 or (jen >= 0 and o.jen != jen): continue
                d = math.hypot(o.kalan - m, 1.0)
                if d >= P['yaricap']: continue
                u = max(0.0, (d - P['olum']) / (P['yaricap'] - P['olum']))
                if o.boss or o.tur == DEV:
                    if o.dokunulmaz > 0 and o.boss: continue
                    taban = BOSS_BOMBA * self.z['bossBomba'] if o.boss else DEV_BOMBA * self.z['devBomba']
                    o.can -= taban * 0.6 * (1.0 - 0.6 * u)
                elif u <= 0.0:
                    o.can = 0
                else:
                    o.can -= 220.0 - 150.0 * u + P['yanma']

    def kutu_ilerlet(self, dt, mermiAr, kitAr, bombaAr):
        hz = self.ikmal_hizi()
        self.kutular = [max(0.0, k - dt * hz) for k in self.kutular]
        self.kitKutu = max(0.0, self.kitKutu - dt * hz); self.bombaKutu = max(0.0, self.bombaKutu - dt * hz)

    def topla(self, w, mermiAr, kitAr, bombaAr, mola=False):
        alinan = 0
        for i, k in enumerate(self.kutular):
            if k <= 0 and (self.mermi['ak'] < 270 or self.mermi['sniper'] < 20):
                self.kutu_icerik(w); self.kutular[i] = mermiAr; alinan += 1
        if self.kitKutu <= 0 and self.kit < 3: self.kit += 1; self.kitKutu = kitAr; alinan += 1
        if self.bombaKutu <= 0 and self.bomba < 5: self.bomba += 1; self.bombaKutu = bombaAr; alinan += 1
        return alinan

    def karar(self, zombiler, w, mermiAr, kitAr, bombaAr):
        z, h, p = self.z, self.h, self.p
        canli = [o for o in zombiler if o.can > 0]
        vuranlar = [o for o in canli if o.vuruyor]
        # bomba: jeneratorde 3+ normal ya da yaklasan dev / boss
        if self.bomba > 0:
            for j in (0, 1):
                kume = [o for o in vuranlar if o.jen == j and not o.boss and o.tur != DEV]
                if len(kume) >= 3:
                    for o in kume: o.can = 0
                    self.bomba -= 1
                    return ("bomba", 1.2)
            devler = [o for o in canli if o.tur == DEV and o.kalan < 25]
            if devler:
                d = min(devler, key=lambda o: o.kalan)
                d.can -= DEV_BOMBA * z['devBomba']; self.bomba -= 1
                return ("bomba", 1.2)
            bosslar = [o for o in canli if o.boss and o.kalan < 20]
            gelecekDev = any(o.tur == DEV for o in canli)
            if bosslar and (self.bomba >= 2 or not gelecekDev):
                bosslar[0].can -= BOSS_BOMBA * z['bossBomba']; self.bomba -= 1
                return ("bomba", 1.2)
        # 24.11 patlayici: 3+ zombi biriken (ya da boss / dev yaninda zombi olan) noktayi vurur; FIRSAT isaretini gorme payi beceriyle
        if self.patlayici:
            P = PATLAYICI
            en = None
            for i, (pos, jen, cift, var) in enumerate(self.patlayici):
                if not var: continue
                R = P['yaricap'] + (1.5 if cift else 0.0)
                yakin = [o for o in canli if not o.boss and o.tur != DEV and abs(o.kalan - pos) < R and (jen < 0 or o.jen == jen)]
                iri = [o for o in canli if (o.boss or o.tur == DEV) and abs(o.kalan - pos) < R and (jen < 0 or o.jen == jen)]
                if len(yakin) >= P['en_az'] or (iri and len(yakin) >= 1):
                    if en is None or len(yakin) + 2 * len(iri) > en[0]: en = (len(yakin) + 2 * len(iri), i)
            if en is not None and self.rnd.random() < min(1.0, 0.35 + 0.35 * self.beceri):
                self.patlat(en[1], canli)
                return ("patlayici", 0.35 + p['bul'] * 0.6)
        # boss / dev uzaktan görünür ve görününce hep tehdittir (oyuncu kutuya gitmez, ona ateş eder)
        tehdit = [o for o in canli if o.kalan / max(0.1, o.hiz * o.kosu) < 14 or o.vuruyor or ((o.boss or o.tur == DEV) and o.kalan <= h['gorus'] * 1.3)]
        # mermi bitti: kutuya (jeneratörde boss dışında vuran yoksa keleş bitince de koşar)
        kutuVar = any(k <= 0 for k in self.kutular)
        if kutuVar and (self.mermi_hasari() < 150 or (self.mermi['ak'] < 30 and all(o.boss for o in vuranlar))):
            self.topla(w, mermiAr, kitAr, bombaAr); return ("kutu", h['kutuYol'])
        # sakin an: onarim, kutu
        if not tehdit:
            if self.kit > 0 and max(self.hasar) > 0.1:
                j = 0 if self.hasar[0] >= self.hasar[1] else 1
                self.hasar[j] = max(0.0, self.hasar[j] - z['onarim']); self.kit -= 1
                return ("onarim", z['onarimSure'])
            ihtiyac = (self.mermi['ak'] < 150 and any(k <= 0 for k in self.kutular)) or (self.kit < 3 and self.kitKutu <= 0) or (self.bomba < 5 and self.bombaKutu <= 0)
            if ihtiyac:
                self.topla(w, mermiAr, kitAr, bombaAr); return ("kutu", h['kutuYol'])
        # acil onarim: cubuk dusuk, jeneratorde vuran yok
        if self.kit > 0 and self.bar < 0.3 and not vuranlar:
            j = 0 if self.hasar[0] >= self.hasar[1] else 1
            self.hasar[j] = max(0.0, self.hasar[j] - z['onarim']); self.kit -= 1
            return ("onarim", z['onarimSure'])
        gorunen = [o for o in canli if o.vuruyor or o.kalan <= h['gorus'] * (1.3 if (o.boss or o.tur == DEV) else 1.0)]
        if not gorunen: return ("bekle", 0.5)
        # oncelik: jeneratorde vuranlardan saniyede en cok cubuk yiyip en cabuk olen (bar orani / olum suresi), sonra varisa en yakin
        def oncelik(o):
            if o.vuruyor:
                if o.boss:
                    e = self._evre(o); oran = o.guc * (1.6 * 1.5 if e >= 3 else 1.3 * 1.25 if e >= 2 else 1.0) / 1.6
                    ttk = o.can / (p['buyukDps'] * self.destek * self.yanki)
                elif o.tur == DEV:
                    oran = o.guc / 2.4; ttk = o.can / (p['buyukDps'] * self.destek * self.yanki)
                else:
                    oran = o.guc / 2.2; ttk = self.olum_suresi(o)
                return -1000.0 * oran / max(0.3, ttk) - 50.0
            sure = o.kalan / max(0.1, o.hiz * o.kosu)
            if o.boss: sure *= 0.6
            if o.tur == ASKER and o.ozel == 3: sure -= 6.0
            return sure
        return ("hedef", min(gorunen, key=oncelik))

# ---------------------------------------------------------------- koşu / tekrar
def kosu(harita, tablo, seviye, beceri, rnd, deneme=3):
    """Bastan sona: kaybedilen dalga en cok 'deneme' kez tekrar (TEKRAR OYNA: dolu cubuk, baslangic kaynaklari)."""
    o = Oyun(harita, tablo, seviye, beceri, rnd)
    kayip = []
    for wi in range(len(tablo)):
        for d in range(deneme):
            if d > 0:
                o.hasar = [0.0, 0.0]; o.bas_kaynak(); o.kutular = None
            ok, _ = o.dalga(wi, mola=True)
            if ok: break
            kayip.append(wi)
        else:
            return False, wi, kayip
    return True, len(tablo), kayip

def dalga_tekrar(harita, tablo, seviye, beceri, wi, rnd):
    """TEKRAR OYNA ile dalgaya dolu cubuk + baslangic kaynaklariyla girildiginde gecme."""
    o = Oyun(harita, tablo, seviye, beceri, rnd)
    o.kutular = None
    ok, t = o.dalga(wi, mola=True)
    return ok, o.bar, t
