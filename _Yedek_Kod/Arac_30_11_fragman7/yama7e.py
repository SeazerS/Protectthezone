# -*- coding: utf-8 -*-
# 4. tur = 8. surum (kullanici: "mekanikleri, vuruslari, hissiyati on plana koy; baltayi daha islevsel kullan"): gorev kartindan sonra ~17 sn
# HIS montaji (his8 cekimi: HUD geri bildirimi acik, zombiler yakin, vurus anlari agir cekim: keles, pompali cift, magnum kafa, balta agir / hafif /
# agir, sniper durbun, seri; + bomba pisirme / hava, FIRSAT, SOK). Eski kisa silah montaji cikti; diger bolumler kisaldi (90-100 sn).
# python yama7e.py  (yama7.py'yi gunceller; sonra yama7.py)
import io, os
p = os.path.join(os.path.dirname(os.path.abspath(__file__)), "yama7.py")
s = io.open(p, encoding="utf-8").read()


def degis(a, b):
    global s
    assert s.count(a) == 1, (a[:70], s.count(a))
    s = s.replace(a, b)


degis('Y8 = os.path.join(OUT8, "yanki8")', 'Y8 = os.path.join(OUT8, "yanki8")\nH8 = os.path.join(OUT8, "his8")')
# --- KF: his8 referanslari (cekimden sonra ayarlanir)
degis('"keles": 75, "pompali": "ev:cift+0", "magnum": "seg:magnum+42", "balta": "ev:balta_istek+47", "suru": "seg:suru+40", "bombaci": "ev:bombaci_vardi-14",',
      '"suru": "seg:suru+40", "bombaci": "ev:bombaci_vardi-14",\n'
      '    "h_keles": "seg:keles+73", "h_keles_yavas": "seg:keles+150", "h_pompali": "ev:cift-12", "h_magnum": "seg:magnum+36", "h_magnum_yavas": "seg:magnum+68",\n'
      '    "h_balta": "seg:balta+96", "h_balta_hafif": "seg:balta+236", "h_balta2": "seg:balta+372", "h_sniper": "seg:sniper+45", "h_seri": "seg:seri+12",')
# --- eski silah montaji -> HIS montaji
eski = '''V(SN8, KF["jen_yakin"], 1.8, stil="gece", isik=1.35, etiket="jen_yakin", vurus=0.5, sars=0.15)
V(K6, KF["keles"], 1.0, stil="gun", vurus=0.6, etiket="keles")
V(K6, KF["pompali"], 0.5, stil="gun", vurus=1.0, sars=0.6, etiket="pompali", isik=1.7, zoom=1.08, odak=(0.45, 0.5))
V(K6, KF["magnum"], 0.8, stil="gun", vurus=0.7, etiket="magnum", isik=1.2)
V(K6, KF["balta"], 0.7, stil="gun", vurus=0.9, etiket="balta", isik=1.45)
V(YK2, "seg:bomba_hava+58", 0.8, stil="sicak", vurus=1.1, sars=0.7, etiket="bomba_hava", isik=1.1)
V(YK2, "seg:firsat+114", 0.6, stil="sicak", isik=1.1, vurus=1.2, flas=0.8, sars=0.8, etiket="firsat_patlama")
'''
yeni = '''V(SN8, KF["jen_yakin"], 1.6, stil="gece", isik=1.35, etiket="jen_yakin", vurus=0.5, sars=0.15)
# HIS montaji: her silahin vurus ani, HUD geri bildirimi (hasar sayisi, KAFADAN, seri) gorunur; agir cekim anlarinda darbe
V(H8, KF["h_keles"], 2.0, stil="gece", isik=1.25, vurus=0.7, etiket="keles", ca=1)
V(H8, KF["h_keles_yavas"], 1.0, stil="gece", isik=1.3, vurus=1.0, etiket="keles_yavas", sars=0.3)
V(H8, KF["h_pompali"], 1.6, stil="gece", isik=1.4, vurus=1.2, sars=0.7, etiket="pompali", zoom=1.06, odak=(0.5, 0.5))
V(H8, KF["h_magnum"], 1.1, stil="gece", isik=1.25, vurus=0.8, etiket="magnum")
V(H8, KF["h_magnum_yavas"], 1.1, stil="gece", isik=1.3, vurus=1.1, sars=0.4, etiket="magnum_yavas")
V(H8, KF["h_balta"], 2.0, stil="gece", isik=1.35, vurus=1.2, sars=0.5, etiket="balta_agir", zoom=1.05, odak=(0.5, 0.52))
V(H8, KF["h_balta_hafif"], 1.2, stil="gece", isik=1.3, vurus=0.8, etiket="balta_hafif")
V(H8, KF["h_balta2"], 1.5, stil="gece", isik=1.35, vurus=1.2, sars=0.5, etiket="balta_agir2")
V(YK2, "seg:bomba_pisir+78", 0.9, stil="gece", isik=1.3, vurus=0.4, etiket="bomba_nisan")
V(YK2, "seg:bomba_hava+58", 0.8, stil="sicak", vurus=1.1, sars=0.7, etiket="bomba_hava", isik=1.1)
V(YK2, "seg:firsat+114", 0.6, stil="sicak", isik=1.1, vurus=1.2, flas=0.8, sars=0.8, etiket="firsat_patlama")
V(YK2, "seg:sok+100", 1.0, stil="gece", isik=1.3, vurus=0.9, etiket="sok", ca=1)
V(H8, KF["h_sniper"], 1.4, stil="gece", isik=1.2, vurus=0.9, etiket="sniper")
V(H8, KF["h_seri"], 1.6, stil="gece", isik=1.25, vurus=0.9, etiket="seri", ca=1)
'''
degis(eski, yeni)
# --- diger bolumler kisalir (toplam 90-100 sn)
degis('V(SN8, KF["sokak"], 6.0, stil="gece", isik=1.25,', 'V(SN8, KF["sokak"], 5.0, stil="gece", isik=1.25,')
degis('V(SN8, KF["siluet"], 3.5,', 'V(SN8, KF["siluet"], 3.0,')
degis('V(Y8, KF["y_dusuk"], 3.6,', 'V(Y8, KF["y_dusuk"], 3.2,')
degis('V(Y8, KF["y_teleyakin"], 3.4,', 'V(Y8, KF["y_teleyakin"], 2.8,')
degis('V(Y7, KF["y_kayip"], 2.2,', 'V(Y7, KF["y_kayip"], 1.8,')
degis('V(Y7, KF["y_mudahale"], 2.0,', 'V(Y7, KF["y_mudahale"], 1.6,')
degis('V(S6, "ev:fener+6", 1.6, stil="yagmur",', 'V(S6, "ev:fener+6", 1.3, stil="yagmur",')
degis('V(SN8, KF["suru_kosu"], 2.9,', 'V(SN8, KF["suru_kosu"], 2.4,')
degis('V(B8, "seg:yuz+8", 2.3,', 'V(B8, "seg:yuz+8", 2.0,')
degis('V(Y7B, KF["y_boss"], 2.1,', 'V(Y7B, KF["y_boss"], 1.9,')
degis('KART("ONLAR DURMUYOR.", 1.0, px=84, etiket="kart6", vurus=1.0, flas=0.3, whoosh=False)\nV(K6, KF["suru"], 1.5, stil="gun", vurus=1.0, ca=2, etiket="suru", zoom=1.05, odak=(0.5, 0.45), sars=0.25)\n',
      'KART("ONLAR DURMUYOR.", 0.9, px=84, etiket="kart6", vurus=1.0, flas=0.3, whoosh=False)\n')
degis('V(Y7, KF["y_tele"], 1.0, stil="gece", isik=1.25, vurus=0.8, etiket="y_yanyana_c", cikisKarart=3)\n', '')
# --- ses: agir cekim / darbe anlarinda alt gumleme + muzik kisilmasi; suru etiketi yoksa ciglik suru_yavas'a
degis('oyun_sesi("Scream", T["suru"] + 0.2, 0.5, p=0.82)', 'oyun_sesi("Scream", T["suru_yavas"] + 0.1, 0.5, p=0.82)')
degis('# --- 3) YANKI PROTOKOLU: kendi muzigi', '''# HIS montaji: agir cekim / darbe anlarinda alt gumleme, muzik bir an kisilir
for ad_ in ("keles_yavas", "pompali", "magnum_yavas", "balta_agir", "balta_agir2", "sok"):
    if ad_ in T:
        ekle(kuru, boom(1.0, 60, 27, 2.0), T[ad_] + 0.05); duck_zaman.append((T[ad_] + 0.05, 0.8))
oyun_sesi("ui_onay", T["seri"] + 0.9, 0.0)
# --- 3) YANKI PROTOKOLU: kendi muzigi''')
io.open(p, "w", encoding="utf-8").write(s)
print("yama7.py guncellendi (8. surum)")
