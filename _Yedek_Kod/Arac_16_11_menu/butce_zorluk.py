# kaba hasar / ikmal butcesi, zorluk carpanlariyla (Zorluk.cs tablosu); ORTA = 14.11 sabah tablosu (Denge_Tablosu.txt, 3 kutu).
# Oran = (kutulardan gelen etkili hasar + bombalar + baslangic) / toplam zombi cani. Sadece SIRALAMA icin; mutlak deger kaba.
# python butce_zorluk.py [kafaAvi_kesri]  -> kafa avi: kafadan olduren atis mermi iade eder (KABUS); kesir = kafadan olen zombi payi
import sys
CAN = [80, 100, 120, 160, 300, 1500]
ORTA = dict(adet=[[10,4,5,1,0,0],[9,7,7,4,1,0],[9,8,8,6,3,0],[9,10,9,8,5,2],[10,10,9,8,6,3]], can=[1.10,1.20,1.30,1.38,1.45],
            mermi=[30,28,26,24,20], kutu=[0.9,1.0,1.1,1.3,1.45], kutuSayisi=3, boss=11000, bossBomba=600, dev=850,
            bombaAralik=[60,54,48,42,32], hasar=[0.47,0.50,0.53,0.56,0.60], dogum=[3.6,3.0,2.2,1.9,1.6])
KUTU_HAM = 60*20*0.45 + 7*25*6*0.25 + 15*60*0.15 + 5*160*0.15   # kutu basina ortalama ham hasar
ETKI = 0.7       # isabet + kafa payi
SEYAHAT = 10.0   # kutuya gidis (sn)
BASLANGIC_HAM = 150*20 + 18*25*6 + 18*60 + 10*160
# Zorluk.cs: adet, gucluAdet, can, hasar, kutuMermi, kutuAraligi, bombaAraligi, baslangicMermi, baslangicBomba, bossCan, bossBomba, devBomba,
# bossCagri[0..2] + duzenli (adet / sn), dogumAraligi, yanki, kafaAvi (KABUS: kafadan olduren atis bu kadar keles mermisi iade eder)
Z = {
 "KOLAY": dict(adet=0.75, guclu=0.6, can=0.8, hasar=0.55, kutuMermi=1.45, kutuAraligi=0.75, bombaAraligi=0.75, basMermi=1.35, basBomba=2,
               bossCan=0.6, bossBomba=1.6, devBomba=1.3, cagri=[1,1,2], duzenli=(1,45), dogum=1.3, yanki=0.45, kafaAvi=0),
 "ORTA":  dict(adet=1, guclu=1, can=1, hasar=0.85, kutuMermi=1, kutuAraligi=1, bombaAraligi=1, basMermi=1, basBomba=0,
               bossCan=1, bossBomba=1, devBomba=1, cagri=[2,3,4], duzenli=(2,35), dogum=1, yanki=0.33, kafaAvi=0),
 "ZOR":   dict(adet=1.25, guclu=1.35, can=1.15, hasar=1.25, kutuMermi=0.8, kutuAraligi=1.2, bombaAraligi=1.3, basMermi=0.8, basBomba=0,
               bossCan=1.35, bossBomba=0.8, devBomba=1, cagri=[4,5,6], duzenli=(3,20), dogum=0.8, yanki=0.25, kafaAvi=0),
}
def ekle(ad, **k): Z[ad] = k
# aday KABUS'lar komut satirindan degil, dosyanin altinda tanimli
def hesapla(ad, z, kafaKesri=0.0, yaz=True):
    d = ORTA
    toplamCan = 0; toplamIkmal = 0; satir = []
    baslangic = BASLANGIC_HAM * z['basMermi'] * ETKI
    for i in range(5):
        adet = [max(1, round(a * (z['guclu'] if k >= 4 else z['adet']))) if a > 0 else 0 for k, a in enumerate(d['adet'][i])]
        n = sum(adet)
        can = sum(a*c for a, c in zip(adet, CAN)) * d['can'][i] * z['can'] * 1.075
        devler = adet[5]
        cagri = 0
        if i == 4:
            cagri = sum(z['cagri']) + z['duzenli'][0] * (210 / z['duzenli'][1])
            can += d['boss'] * z['bossCan'] + cagri * 170 * d['can'][i] * z['can']
        # dalga suresi: dogum hizi ve oyuncu kill hizi; dogum araligi zorlukla kisalir
        dogumSure = n / 2 * d['dogum'][i] * z['dogum'] if i >= 2 else n * d['dogum'][i] * z['dogum']
        sure = max(120, n * 7.5, dogumSure) + (210 if i == 4 else 0)
        mermiAralik = d['mermi'][i] * z['kutuAraligi']
        kutuDak = d['kutuSayisi'] / (mermiAralik + SEYAHAT) * 60 * 0.8
        ikmal = kutuDak * sure / 60 * KUTU_HAM * d['kutu'][i] * z['kutuMermi'] * ETKI
        bomba = (2 + z['basBomba'] if i == 0 else 0) + sure / (d['bombaAralik'][i] * z['bombaAraligi'])
        bombaHasar = bomba * ((d['dev'] * z['devBomba']) if devler > 0 else 400)
        if i == 4: bombaHasar += min(bomba, 3) * (d['boss'] * 0 + 600 * z['bossBomba'] - 400)   # bossa atilan bombalar
        # kafa avi: kafadan olen zombi basina iade (keles mermisi cinsinden), olen sayisinin kafaKesri'si
        kafa = (n + cagri) * kafaKesri * z['kafaAvi'] * 20 * ETKI
        # yanki: onceki dalga kaydinin isabetli hasarinin payi (kaba: dalganin %20'si kadar isabet) -> ilk dalgada yok
        yanki = 0 if i == 0 else can * 0.2 * z['yanki']
        toplamCan += can; toplamIkmal += ikmal + bombaHasar + kafa + yanki
        oran = (ikmal + bombaHasar + kafa + yanki + (baslangic if i == 0 else 0)) / can
        satir.append(f"  d{i+1}: zombi {n:3d}{'+'+str(round(cagri)) if cagri else '':>4} can {can:6.0f} | sure ~{sure:3.0f} sn kutu {kutuDak:.1f}/dk ikmal {ikmal:6.0f} bomba {bombaHasar:5.0f} kafa {kafa:5.0f} yanki {yanki:5.0f} | oran {oran:4.2f}")
    toplamOran = (toplamIkmal + baslangic) / toplamCan
    if yaz:
        print(f"--- {ad}{' (kafa avi %' + str(int(kafaKesri*100)) + ')' if kafaKesri else ''}: baslangic etkili {baslangic:.0f}")
        for s in satir: print(s)
        print(f"  toplam can {toplamCan:.0f}, ikmal {toplamIkmal:.0f} + baslangic {baslangic:.0f}; ORAN {toplamOran:.2f}")
    return toplamOran

# baskı: savunmaya varan zombinin vurus basina hasari x varis hizi (dogum araligi) -> ORTA'ya gore
def baski(z):
    return z['hasar'] / 0.85 * z['adet'] / z['dogum']

ekle("KABUS_eski", adet=1.45, guclu=1.6, can=1.3, hasar=1.5, kutuMermi=0.7, kutuAraligi=1.35, bombaAraligi=1.5, basMermi=0.7, basBomba=-1,
     bossCan=1.6, bossBomba=0.7, devBomba=0.85, cagri=[5,6,8], duzenli=(4,15), dogum=0.7, yanki=0.18, kafaAvi=0)
# KABUS (Zorluk.cs, 16.11 gece 2): ikmal / can ZOR'un ~%83'u, baski ZOR x1.35; kafa avi kafadan olduren atisa 3 keles mermisi
ekle("KABUS", adet=1.4, guclu=1.5, can=1.25, hasar=1.4, kutuMermi=0.75, kutuAraligi=1.3, bombaAraligi=1.4, basMermi=0.75, basBomba=0,
     bossCan=1.5, bossBomba=0.8, devBomba=0.9, cagri=[4,6,7], duzenli=(3,18), dogum=0.75, yanki=0.2, kafaAvi=3)
kafa = float(sys.argv[1]) if len(sys.argv) > 1 else 0.4
sonuc = {}
for ad, z in Z.items():
    sonuc[ad] = hesapla(ad, z)
    if z['kafaAvi']: sonuc[ad + "+kafa"] = hesapla(ad, z, kafa)
print()
print("OZET (oran = ikmal / can; baski = ORTA'ya gore savunma baskisi)")
for ad, z in Z.items():
    ek = f"  kafa avi %{int(kafa*100)} ile {sonuc[ad + '+kafa']:.2f}" if z['kafaAvi'] else ""
    print(f"  {ad:11s} oran {sonuc[ad]:.2f}  (ZOR'a gore {sonuc[ad]/sonuc['ZOR']:.2f}){ek}   baski x{baski(z):.2f}")
