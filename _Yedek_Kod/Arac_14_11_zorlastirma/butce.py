# kaba hasar / ikmal butcesi (ORTA, Karantina, gece 1.075): dalga basina zombi cani vs oyuncunun mermi kaynagi
CAN = [80, 100, 120, 160, 300, 1500]
ESKI = dict(adet=[[8,3,5,2,0,0],[7,6,7,5,1,0],[7,7,7,5,3,0],[6,8,7,7,5,2],[5,7,7,7,5,3]], can=[1.10,1.20,1.28,1.36,1.42],
            mermi=[26,24,22,20,18], kutu=[0.85,1.0,1.12,1.26,1.40], kutuSayisi=4, boss=6000, bossBomba=450, cagri=7, dev=700)
YENI = dict(adet=[[10,4,5,1,0,0],[9,7,7,4,1,0],[9,8,8,6,3,0],[9,10,9,8,5,2],[10,10,9,9,6,3]], can=[1.10,1.20,1.30,1.38,1.45],
            mermi=[32,30,28,26,22], kutu=[0.85,0.95,1.05,1.25,1.40], kutuSayisi=2, boss=12000, bossBomba=600, cagri=9+2*6, dev=850)
KUTU_HAM = 60*20*0.45 + 7*25*6*0.25 + 15*60*0.15 + 5*160*0.15   # kutu basina ortalama ham hasar (keles/pompali/magnum/sniper dagilimi)
ETKI = 0.7       # isabet + kafa payi
SEYAHAT = 10.0   # kutuya gidis (sn)
BASLANGIC = (150*20 + 18*25*6 + 18*60 + 10*160) * ETKI
def hesapla(d, ad):
    print(f"--- {ad}: kutu basina ham {KUTU_HAM:.0f}, baslangic etkili {BASLANGIC:.0f}")
    toplamCan = 0; toplamIkmal = 0
    for i in range(5):
        can = sum(a*c for a, c in zip(d['adet'][i], CAN)) * d['can'][i] * 1.075
        devler = d['adet'][i][5]
        if i == 4: can += d['boss'] + d['cagri'] * 170 * d['can'][i]
        # dalga suresi: zombi sayisi / (oyuncu ~0.12 zombi/sn) ama en az dogma suresi; kaba 150-360 sn
        n = sum(d['adet'][i]); sure = max(120, n * 7.5) + (210 if i == 4 else 0)
        kutuDak = d['kutuSayisi'] / (d['mermi'][i] + SEYAHAT) * 60 * 0.8   # toplama verimi 0.8
        ikmal = kutuDak * sure / 60 * KUTU_HAM * d['kutu'][i] * ETKI
        bomba = (2 if i == 0 else 0) + sure / (60 if i < 2 else 45)
        bombaHasar = bomba * (min(devler, 1) and d['dev'] or 400)
        toplamCan += can; toplamIkmal += ikmal + bombaHasar
        print(f"d{i+1}: zombi {n:2d} can {can:6.0f} | sure ~{sure:3.0f} sn kutu {kutuDak:.1f}/dk ikmal {ikmal:6.0f} bomba {bombaHasar:5.0f} | oran {(ikmal+bombaHasar)/can:4.2f}")
    print(f"toplam can {toplamCan:.0f}, ikmal {toplamIkmal:.0f} + baslangic {BASLANGIC:.0f} = {toplamIkmal+BASLANGIC:.0f}; oran {(toplamIkmal+BASLANGIC)/toplamCan:.2f}")
hesapla(ESKI, "ESKI"); hesapla(YENI, "YENI")
