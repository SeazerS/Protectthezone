# 17.11 iki harita / dort zorluk dalga dalga butce modeli (butce_zorluk.py'nin genellemesi: Sehir'in 6 dalgasi da var).
# Ciktilar: dalga basina toplam can, ikmal / can ORANI (yuksek = kolay), spawn suresi, "HIZ" = can / spawn suresi (HP/sn) ve
# SIKISMA = alive siniri yuzunden birikme. Sadece SIRALAMA / BIRBIRINE GORE; mutlak deger kaba (04.11 dersi: sim kullaniciyi kucumsuyor).
# python butce2.py [karantina|sehir] [KOLAY ORTA ZOR KABUS]   -> tablo
import sys, json

CAN = [80, 100, 120, 160, 300, 1500]
KUTU_HAM = 60*20*0.45 + 7*25*6*0.25 + 15*60*0.15 + 5*160*0.15
ETKI = 0.7
SEYAHAT = 10.0
BASLANGIC_HAM = 150*20 + 18*25*6 + 18*60 + 10*160
KUTU_SAYISI = 3
BOSS_CAN = 11000; BOSS_BOMBA = 600; DEV_BOMBA = 850

# Z: Zorluk.cs ile ayni
Z = {
 "KOLAY": dict(adet=0.75, guclu=0.6, can=0.8, hasar=0.55, kutuMermi=1.45, kutuAraligi=0.75, bombaAraligi=0.75, basMermi=1.35, basBomba=2,
               bossCan=0.6, bossBomba=1.6, devBomba=1.3, cagri=[1,1,2], duzenli=(1,45), dogum=1.3, azami=0.8, yanki=0.45, yelek=64),
 "ORTA":  dict(adet=1, guclu=1, can=1, hasar=0.85, kutuMermi=1, kutuAraligi=1, bombaAraligi=1, basMermi=1, basBomba=0,
               bossCan=1, bossBomba=1, devBomba=1, cagri=[2,3,4], duzenli=(2,35), dogum=1, azami=1, yanki=0.33, yelek=80),
 "ZOR":   dict(adet=1.25, guclu=1.35, can=1.15, hasar=1.25, kutuMermi=0.8, kutuAraligi=1.2, bombaAraligi=1.3, basMermi=0.8, basBomba=0,
               bossCan=1.35, bossBomba=0.8, devBomba=1, cagri=[4,5,6], duzenli=(3,20), dogum=0.8, azami=1.3, yanki=0.25, yelek=92),
 "KABUS": dict(adet=1.4, guclu=1.5, can=1.25, hasar=1.4, kutuMermi=0.75, kutuAraligi=1.3, bombaAraligi=1.4, basMermi=0.75, basBomba=0,
               bossCan=1.5, bossBomba=0.8, devBomba=0.9, cagri=[4,6,7], duzenli=(3,18), dogum=0.75, azami=1.4, yanki=0.2, yelek=100),
}

# dalga tablolari (DengeKurulum.cs ile ayni alanlar): adet[6], can, hiz, hasar, aralik, grup, sinir, mermiAralik, kutu, bombaAralik, boss, bossOran
def W(adet, can, hasar, aralik, grup, sinir, mermi, kutu, bomba, boss=False, bossOran=1.0):
    return dict(adet=adet, can=can, hasar=hasar, aralik=aralik, grup=grup, sinir=sinir, mermi=mermi, kutu=kutu, bomba=bomba, boss=boss, bossOran=bossOran)

KARANTINA = [
 W([10,4,5,1,0,0], 1.10, .47, 3.6, 1, 14, 30, .90, 60),
 W([9,7,7,4,1,0], 1.20, .50, 3.0, 1, 17, 28, 1.00, 54),
 W([9,8,8,6,3,0], 1.30, .53, 4.4, 2, 20, 26, 1.10, 48),
 W([9,10,9,8,5,2], 1.38, .56, 3.8, 2, 23, 24, 1.30, 42),
 W([10,10,9,8,6,3], 1.45, .60, 3.2, 2, 26, 20, 1.45, 32, True, 1.0),
]
SEHIR_ESKI = [
 W([8,5,6,2,0,0], 1.10, .47, 3.4, 1, 14, 30, .90, 60),
 W([4,6,12,4,0,0], 1.18, .50, 3.0, 1, 17, 28, 1.00, 54),
 W([6,12,6,4,2,0], 1.26, .53, 4.2, 2, 19, 26, 1.10, 48),
 W([6,6,8,12,4,0], 1.34, .56, 3.8, 2, 22, 24, 1.20, 42),
 W([8,8,8,8,5,3], 1.42, .58, 3.6, 2, 24, 22, 1.35, 36),
 W([10,10,9,9,6,3], 1.50, .60, 3.2, 2, 26, 20, 1.50, 30, True, 0.5),
]
HARITA = {"karantina": dict(dogum=1.0, hasar=1.0), "sehir": dict(dogum=1.1, hasar=0.6)}

def hesapla(tablo, z, harita, yaz=True, ad=""):
    h = HARITA[harita]
    n_dalga = len(tablo)
    baslangic = BASLANGIC_HAM * z['basMermi'] * ETKI
    sonuc = []
    toplam_can = toplam_ikmal = 0.0
    for i, w in enumerate(tablo):
        adet = [max(1, round(a * (z['guclu'] if k >= 4 else z['adet']))) if a > 0 else 0 for k, a in enumerate(w['adet'])]
        n = sum(adet)
        can = sum(a*c for a, c in zip(adet, CAN)) * w['can'] * z['can'] * 1.075
        # polis yelegi: gövde atışlarını yutar (puan = Zorluk polisYelegi); atışların ~%60'ı gövdeye gider -> etkili ek can
        can += adet[2] * z.get('yelek', 80) * 0.6
        devler = adet[5]
        cagri = 0.0
        if w['boss']:
            cagri = sum(z['cagri']) + z['duzenli'][0] * (210 / z['duzenli'][1])
            can += BOSS_CAN * z['bossCan'] + cagri * 170 * w['can'] * z['can']
        dogum = w['aralik'] * h['dogum'] * z['dogum']
        spawn = (n / w['grup']) * dogum
        sure = max(120, n * 7.5, spawn) + (210 if w['boss'] else 0)
        mermi_aralik = w['mermi'] * z['kutuAraligi']
        kutu_dk = KUTU_SAYISI / (mermi_aralik + SEYAHAT) * 60 * 0.8
        ikmal = kutu_dk * sure / 60 * KUTU_HAM * w['kutu'] * z['kutuMermi'] * ETKI
        bomba = (2 + z['basBomba'] if i == 0 else 0) + sure / (w['bomba'] * z['bombaAraligi'] * (z.get('bombaK', 1)))
        bomba_hasar = bomba * ((DEV_BOMBA * z['devBomba']) if devler > 0 else 400)
        if w['boss']: bomba_hasar += min(bomba, 3) * (600 * z['bossBomba'] - 400)
        yanki = 0 if i == 0 else can * 0.2 * z['yanki']
        oran = (ikmal + bomba_hasar + yanki + (baslangic if i == 0 else 0)) / can
        hiz = can / max(spawn, 1)                   # HP/sn dogus hizi
        sinir = max(1, round(w['sinir'] * z['azami']))
        # ayni anda yasayabilecek zombi sayisi sinirinda ortalama can (birikme yukunun kaba olcusu)
        ort_can = can / (n + (cagri if w['boss'] else 0))
        yuk = min(n, sinir) * ort_can               # sahnedeki en yuksek canli HP
        baski = (n / max(spawn, 1)) * w['hasar'] * h['hasar'] * z['hasar'] / 0.85   # savunma baskisi (ORTA ~ referans)
        sonuc.append(dict(dalga=i+1, n=n, cagri=cagri, can=can, spawn=spawn, sure=sure, oran=oran, hiz=hiz, yuk=yuk, baski=baski))
        toplam_can += can; toplam_ikmal += ikmal + bomba_hasar + yanki
    if yaz:
        print(f"--- {ad}")
        for s in sonuc:
            print(f"  d{s['dalga']}: zombi {s['n']:3d}{('+' + str(round(s['cagri']))) if s['cagri'] else '':>4} can {s['can']:6.0f} spawn {s['spawn']:4.0f}sn "
                  f"HP/sn {s['hiz']:5.1f} yuk {s['yuk']:6.0f} baski {s['baski']:5.2f} | oran {s['oran']:4.2f}")
        print(f"  toplam can {toplam_can:.0f}; ORAN {(toplam_ikmal + baslangic) / toplam_can:.2f}")
    return sonuc

if __name__ == "__main__":
    harita = sys.argv[1] if len(sys.argv) > 1 else "sehir"
    tablo = KARANTINA if harita == "karantina" else SEHIR_ESKI
    for ad in (sys.argv[2:] or ["KOLAY", "ORTA", "ZOR", "KABUS"]):
        hesapla(tablo, Z[ad], harita, True, f"{harita.upper()} {ad}")
