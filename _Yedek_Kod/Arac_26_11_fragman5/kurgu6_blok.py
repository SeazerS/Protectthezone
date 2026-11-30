# ================================================================== KURGU
# 6. surum (27.11): kullanici "fragmanlar cok uzun geldi; ortalama, kisa ve oz, etkisi yuksek, anlasilir dille; vurgu noktalarini unutma".
# ~70 sn: kanca -> kisa acil yayin (TAKVIYE GELMEYECEK) -> guvenlik kamerasinda yanki -> YANKI (kayit, geri sar, oyunun karti, dogus,
# bolunmus ekran, tele, yan yana, kayip) -> hizli oyun montaji -> boss (TAKVIYE YOK. YANKIN VAR.) -> dusus -> son mermi -> baslik -> KAYIT.
# Cikanlar (5. surume gore): ikinci terminal, projektor, kam02, oyunun dalga 1 karti, omuz, mudahale, inceleme/bomba yazilari, magnum,
# inceleme baltasi, vinc, GERI CEKILMEK YOK karti. Yazilar sade: yalniz Yanki aciklamasi, bolum / tehdit kartlari, baslik.
S6 = os.path.join(OUT7, "sehir6")
YK2 = os.path.join(OUT7, "yeni_k2")
Y7B = os.path.join(OUT7, "yanki7boss")
KF = {
    "y_kanca": "seg:oynat_yanyana+129", "y_cctv": "seg:oynat_omuz+0", "y_kayit": "seg:kayit+14", "y_geri": "seg:kayit+110", "y_kart2": "seg:kart2+22",
    "y_dogus": "seg:oynat_profil+0", "bolunmus_t": 1.25, "odak_sol": 0.5, "odak_sag": 0.62, "y_tele": "seg:oynat_tele+70", "y_yanyana": "seg:oynat_yanyana+0",
    "y_kayip": "seg:kayip+40", "y_boss": "seg:boss_yanki+16", "y_yanyana_c": "seg:oynat_tele+215",
    "kanca_dev": 1597, "kanca_pompali": "ev:cift+0", "keles": 75, "balta": "ev:balta_istek+47", "suru": "seg:suru+40",
    "inc_magnum": "seg:inceleme_magnum+37", "firsat": "seg:firsat+80", "bomba_patlama": "seg:bomba_pisir+129",
}
T1 = olay_zamani(Y7, "kayit_bas")
T2P = olay_zamani(Y7, "oynat_bas_profil")
T2O = olay_zamani(Y7, "oynat_bas_omuz")
MAVI_FLAS = (0.35, 0.8, 1.0)
GOLGE_DESEN = [0.03, 0.03, 0.02, 0.03, 0.02, 0.02, 1.3, 0.12, 0.05, 1.15, 0.5, 1.05]
BOSS_KIRP = (0.0, 0.0, 0.94, 0.94)
UST = BAR + 96
# --- 0) studyo
SIYAH(0.2, "bas")
V(MRK, 34, 2.6, stil="temiz", etiket="marka", vurus=0.0, crt_kapanis=8)
SIYAH(0.2, "marka_sonrasi")
# --- 1) kanca: dev, pompali, KATLIAM, aciklamasiz yanki, patlama, yuz, sessizlik
V(K6, KF["kanca_dev"], 0.6, stil="gun", vurus=1.2, etiket="kanca_ilk", crt=8, isik=1.1)
V(K6, KF["kanca_pompali"], 0.4, stil="gun", vurus=1.0, sars=0.6, etiket="kanca_pompali", isik=1.7, zoom=1.08, odak=(0.45, 0.5))
V(YK2, KF["bomba_patlama"], 0.6, stil="sicak", vurus=1.1, sars=0.8, etiket="kanca_katliam", isik=1.15)
V(Y7, KF["y_kanca"], 0.6, stil="gece", isik=1.35, vurus=0.8, etiket="kanca_yanki", flas=0.25, flas_renk=MAVI_FLAS)
V(F1, "cekim:patlama+47", 0.5, hiz=1.2, stil="sicak", flas=0.5, sars=1.0, vurus=1.5, etiket="kanca_patlama", ses=False)
V(ACI, "t:11.6", 0.23, stil="ham", etiket="yuz", vurus=1.3, flas=0.2, sars=0.5, ca=6)
SIYAH(0.4, "kanca_son")
# --- 2) kisa acil yayin: cit yikildi, kamera, TAKVIYE GELMEYECEK -> guvenlik kamerasinda isiktan asker
V(ACI, "t:2.2", 1.4, stil="ham", etiket="terminal1", glit=3)
V(F1, "seg:fragman+16", 0.8, stil="gece", girisKarart=3, vurus=0.35, etiket="lamba", zoom=1.06, ses=False, titre=0.7)
V(ACI, "t:5.15", 0.5, stil="kayit", sars=0.2, etiket="kam04", zoom=1.04, titre=0.4)
V(ACI, "t:9.6", 1.3, stil="ham", etiket="terminal3", glit=3)      # sonunda ekran siliniyordu: 0.3 sn erken
V(Y7, KF["y_cctv"], 1.3, hiz=0.8, stil="kayit", isik=1.35, etiket="y_cctv", ust=("cctv", 0.0), glit=4, ca=2, titre=0.3, ses=False, vurus=0.3, cikisKarart=3)
# --- 3) YANKI PROTOKOLU
SIYAH(0.2, "yanki_oncesi")
HOLO("YANKI PROTOKOLÜ", 1.7, "HER DALGA KAYDEDİLİR.", 0.45, etiket="kart_yanki", vurus=0.8, ust="kayit")
V(Y7, KF["y_kayit"], 2.4, stil="gece", isik=1.3, etiket="y_kayit", ust=("kayit", T1), vurus=0.4,
  alt=[("HER ADIMIN.", 0.25, BEYAZ), ("HER ATIŞIN.", 0.85, KIRMIZI)])
V(Y7, KF["y_geri"], 0.6, hiz=-5.0, stil="gece", isik=1.25, etiket="y_geri", vhs=True, ust=("geri", T1), ses=False, vurus=0.0)
V(Y7, KF["y_kart2"], 1.6, stil="gece", isik=1.25, zoom=2.2, zoom0=1.6, odak=(0.5, 0.36), etiket="y_kart2", vurus=0.5)
V(Y7, KF["y_dogus"], 2.6, hiz=1.3, stil="gece", isik=1.3, etiket="y_dogus", ust=("oynat", T2P), vurus=0.0, flas=0.25, flas_renk=MAVI_FLAS,
  alt=[("SONRAKİ DALGADA", 0.35, BEYAZ), ("YANINDA SAVAŞIR.", 1.0, MAVI)])
BOLUNMUS(Y7, T1 + KF["bolunmus_t"], T2O + KF["bolunmus_t"], 3.0, (T1, T2O), odak_sol=KF["odak_sol"], odak_sag=KF["odak_sag"], etiket="y_bolunmus",
         vurus=0.7, stil="gece", isik=1.3)
V(Y7, KF["y_tele"], 2.2, stil="gece", isik=1.3, etiket="y_tele", vurus=0.6)
V(Y7, KF["y_yanyana"], 2.6, stil="gece", isik=1.25, etiket="y_yanyana", vurus=0.5, alt_y=UST,
  alt=[("YAKININDA SAVAŞ:", 0.3, BEYAZ), ("YANKIN DAHA SERT VURUR.", 0.9, MAVI)])
V(Y7, KF["y_kayip"], 2.2, stil="gece", isik=1.3, etiket="y_kayip", vurus=0.6, titre=0.2, cikisKarart=5, flas=0.3, flas_renk=(1.0, 0.25, 0.2),
  alt=[("KAYBETTİĞİN DENEME BİLE", 0.3, BEYAZ), ("GERİ DÖNER.", 0.9, KIRMIZI)])
HOLO("GEÇMİŞİN", 1.7, "SENİNLE SAVAŞIR.", 0.4, etiket="kart_yanki2", vurus=1.0)
# --- 4) hizli oyun montaji: silahlar, patlayici, bomba; Sehir (yagmur, karartma, golge kadin, dev); zorluk
KART("SON JENERATÖRÜ", 1.2, "KORU.", 0.4, px=84, etiket="kart_jen", vurus=1.0, braam=True)
V(K6, KF["keles"], 1.0, stil="gun", vurus=0.6, etiket="keles")
V(K6, KF["balta"], 0.7, stil="gun", vurus=0.9, etiket="balta", isik=1.45)
V(YK2, KF["inc_magnum"], 1.3, stil="gece", isik=1.15, zoom=1.7, odak=(0.66, 0.6), vurus=0.4, etiket="inc_magnum")
V(YK2, "seg:firsat+76", 0.6, stil="gece", isik=1.25, vurus=0.5, etiket="firsat")
V(YK2, "seg:firsat+114", 0.6, stil="sicak", isik=1.1, vurus=1.2, flas=0.8, sars=0.8, etiket="firsat_patlama")
V(YK2, "seg:bomba_pisir+78", 0.9, stil="gece", isik=1.3, vurus=0.4, etiket="bomba_nisan")
V(YK2, "seg:bomba_hava+58", 0.8, stil="sicak", vurus=1.1, sars=0.7, etiket="bomba_hava", isik=1.1)
KART("BÖLÜM 2", 1.1, "ŞEHİR MERKEZİ.", 0.35, px=84, etiket="kart3", vurus=1.0, braam=True, vurgu=AMBER)
V(S6, "seg:karartma+30", 0.9, stil="yagmur", vurus=0.6, etiket="karartma", ca=1, titre=0.5, bilinc=[(18, 2, S4, 360, 3.0, (0.51, 0.25))])
V(S6, "ev:fener+6", 1.4, stil="yagmur", vurus=0.0, etiket="golge", isik=1.1, nabiz=True, titre=0.2, desen=GOLGE_DESEN, darbe=1.0, darbe_j=6)
V(S6, "seg:polis+67", 0.6, stil="yagmur", vurus=0.6, etiket="polis", isik=1.7)
V(S6, "seg:dev+124", 1.0, stil="yagmur", flas=0.4, vurus=0.7, etiket="dev_simsek", zoom=1.1, odak=(0.5, 0.42), darbe=0.7)
KART("DÖRT ZORLUK.", 1.1, "KÂBUS SENİ BEKLİYOR.", 0.35, px=78, etiket="kart4", vurus=0.9, vurgu=KIRMIZI, cikis=3)
# --- 5) boss: oyunun giris sinematigi, sonra yanki CELLAT'a ates eder
SIYAH(0.3, "boss_oncesi", bilinc=[(3, 2, BK, 200, 2.3, (0.5, 0.36))])
V(BK, "seg:basla+29", 1.6, stil="gece", etiket="boss_vurus", sars=0.4, kirp=BOSS_KIRP, titre=0.3)
V(BK, "seg:basla+127", 1.5, stil="gece", etiket="boss_soz", isik=1.06, kirp=BOSS_KIRP, titre=0.2)
V(BK, "seg:basla+188", 0.8, stil="gece", vurus=0.9, etiket="boss_kukreme", sars=0.35, ca=2, kirp=BOSS_KIRP, darbe=0.8)
V(Y7B, KF["y_boss"], 2.4, stil="gece", isik=1.45, etiket="y_boss", vurus=0.9, braam=True, alt_y=UST,
  alt=[("TAKVİYE YOK.", 0.3, BEYAZ), ("YANKIN VAR.", 0.9, MAVI)])
# --- 6) dusus
KART("ONLAR DURMUYOR.", 0.8, px=84, etiket="kart6", vurus=1.0, flas=0.3, whoosh=False, bilinc=[(14, 1, S4, 950, 2.6, (0.47, 0.17))])
V(K6, KF["suru"], 1.2, stil="gun", vurus=1.0, ca=2, etiket="suru", zoom=1.05, odak=(0.5, 0.45), sars=0.25)
V(S6, "seg:kosu+40", 0.5, stil="yagmur", vurus=0.8, etiket="keles2", isik=1.3)
V(F1, "cekim:dev+8", 0.5, stil="gece", vurus=0.5, etiket="dev", zoom=1.08, ses=False, titre=0.4, isik=1.45)
V(Y7, KF["y_yanyana_c"], 1.0, stil="gece", isik=1.25, vurus=0.8, etiket="y_yanyana_c", cikisKarart=3)
# --- 7) son mermi
KART("SON MERMİ.", 0.8, px=84, etiket="kart8", vurus=1.0, braam=True, whoosh=False)
V(KIL, 24, 0.6, stil="kil", etiket="kil_ates", vurus=0.0)
V(KIL, 42, 1.4, stil="kil", etiket="kil_ucus")
V(KIL, 120, 1.4, stil="kil", etiket="kil_olum", isik=1.6, zoom=1.12, odak=(0.5, 0.36))
V(KIL, 186, 1.2, stil="kil", etiket="kil_zafer", cikisKarart=6, isik=1.35)
SIYAH(0.4, "sessizlik")
BASLIK(5.2, 2.5, 3.3, 4.4)
# --- 8) KAYIT isigi, dugme
SIYAH(1.3, "son_sessiz", rec=True, rec_bas=0.2)
V(S4, 349, 0.37, stil="yagmur", etiket="buton", zoom=2.9, zoom0=1.7, odak=(0.51, 0.25), ses=False, glit=2, ca=3, sars=0.7, titre=0.5, isik=0.85, darbe=1.0)
SIYAH(0.6, "son")
