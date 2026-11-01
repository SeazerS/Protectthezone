# denge_adaylar.json'daki C egrisinden turetilmis adaylari denge_adaylar2.json'a yazar.
import json, copy, sys

a = json.load(open(r'X:\araclar\denge_adaylar.json', encoding='utf-8'))
C = a['C (yumusak)']['tablo']
tur1 = {'Girlscout': 2, 'cop': 2, 'War': 2, 'Zgirl': 2, 'Parasite': 1, 'Pump': 1}

D = copy.deepcopy(C)
D[3]['tur'] = dict(tur1)
D[4]['tur'] = dict(tur1)

G = copy.deepcopy(D)
for i, s in enumerate(G):
    s['mermiCarpani'] = [1.0, 1.1, 1.2, 1.35, 1.5][i]
G[3]['bomba'] = 18
G[4].update(bomba=15, bossCan=0.7, bossHasar=0.9)

# Zombi artik tetikleyiciye girince durup olmuyor: jeneratore kadar ~2 m daha yuruyup vurus hazirligi yapiyor
# (~1.5 sn) - oyuncuya son bir firsat. Bunu yol uzamasi olarak modelliyoruz.
G_vurus = copy.deepcopy(G)

yeni = {
    'D (C + 4-5. dalgada parazit/balkabagi agirligi 1)': {'tablo': D},
    'G (D + boss can 0.7 hasar 0.9, mermi 1-1.5)': {'tablo': G},
    'G + yeni saldiri (2.5 m ek yol)': {'tablo': G_vurus, 'oyuncu': {'ekYol': 2.5}},
}
json.dump(yeni, open(r'X:\araclar\denge_adaylar2.json', 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print('yazildi', list(yeni))
