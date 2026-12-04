# -*- coding: utf-8 -*-
# fragman_surum6.py -> fragman_surum7.py: 7. surum (30.11, 90-100 sn, LinkedIn tanitimi). Motor (efektler, kartlar, ses uretecleri, miks)
# 6. surumden; KURGU blogu ve etiketli muzik / ses blogu yeniden; yeni kaynaklar E:\ptz_out\fragman8 (sinema8b, yanki8, boss8).
# python yama7.py
import io, os, re
K = os.path.dirname(os.path.abspath(__file__))
kaynak = os.path.join(K, "..", "Arac_26_11_fragman5", "fragman_surum6.py")
hedef = os.path.join(K, "fragman_surum7.py")
s = io.open(kaynak, encoding="utf-8").read()


def degis(a, b, say=1):
    global s
    assert s.count(a) == say, (a[:70], s.count(a))
    s = s.replace(a, b)


# --- baslik / yollar
degis('"""FRAGMAN 6. SURUM (27.11)', '"""FRAGMAN 7. SURUM (30.11): kullanici "fragmani begenmedim, cok daha iyisini yap; 90-100 sn; LinkedIn tanitimi; Yanki protokolu\n'
      'temel ayrim; sinirlarini zorla". Yeni sinematik cekimler (TanitimCek8: serbest kamera, dolly, alcak aci, tele), yeni boss sozu, yeniden kurgu.\n'
      'Asagisi 6. surumun aciklamasi:\nFRAGMAN 6. SURUM (27.11)')
degis('KARE = os.path.join(OUT7, "fragman_kare6")', 'OUT8 = r"E:\\ptz_out\\fragman8"\nKARE = os.path.join(OUT8, "fragman_kare7")')
degis('ESKI_KARE = os.path.join(OUT7, "fragman_kare5")', 'ESKI_KARE = os.path.join(OUT7, "fragman_kare6")')
degis('os.path.join(OUT7, "kontak6.jpg")', 'os.path.join(OUT8, "kontak7.jpg")', 2)
degis('os.path.join(OUT7, "ornek6.jpg")', 'os.path.join(OUT8, "ornek7.jpg")', 2)
degis('sesyol = os.path.join(OUT7, "fragman6_ses.wav")', 'sesyol = os.path.join(OUT8, "fragman7_ses.wav")')

# --- KURGU blogu
i0 = s.index("# ================================================================== KURGU")
i1 = s.index("# ------------------------------------------------------------------ yerlesim")
KURGU = r'''# ================================================================== KURGU
# 7. surum (30.11): kullanici "fragmani begenmedim, cok daha iyisini yap; 90-100 sn; LinkedIn tanitimi, Yanki protokolune onem ver; sinirlarini zorla".
# 6. surumun sorunlari: hep ayni sokak ve goz hizasi, zombiler kucuk ve uzak, HUD yazisi kalabaligi, 70 sn'de 60 kesit. Simdi: sinematik kamera
# (TanitimCek8: sokak dolly, yere yakin siluetler, fenerde yuz + hamle, jenerator, ustune kosan suru; yanki dusuk aci dogus, tele yakin;
# boss sinematigi yeni canavar sozuyle + yuz yakin plani), uzun soguk acilis, az ama vurucu yazi, Yanki perdesi ~31 sn.
S6 = os.path.join(OUT7, "sehir6")
YK2 = os.path.join(OUT7, "yeni_k2")
Y7B = os.path.join(OUT7, "yanki7boss")
SN8 = os.path.join(OUT8, "sinema8b")
Y8 = os.path.join(OUT8, "yanki8")
H8 = os.path.join(OUT8, "his8")
S8 = os.path.join(OUT8, "sniper8")                      # 5. tur: durbun cekimi (HUD tam, ilk 100 karede gorev karti durbune biniyor -> +62'den)
B8 = os.path.join(OUT8, "boss8")                        # 3. tur: yeni replik "KARANTINA BITTI... INFAZ BASLIYOR." ile cekim (boss8d: onceki replik)
if not os.path.isdir(B8): B8 = BK                      # boss8 cekimi yoksa (yeni soz hazirlanana kadar) eski bosskuzey
KF = {
    "y_kayit": "seg:kayit+14", "y_geri": "seg:kayit+110", "bolunmus_t": 1.25, "odak_sol": 0.5, "odak_sag": 0.62, "y_tele": "seg:oynat_tele+70",
    "y_yanyana": "seg:oynat_yanyana+0", "y_kayip": "seg:kayip+40", "y_mudahale": "seg:mudahale+70", "y_boss": "seg:boss_yanki+95", "y_yanyana_c": "seg:oynat_tele+215",
    "sokak": "seg:sokak_dolly+12", "siluet": "seg:siluet+45", "fener_yuz": "seg:fener_yuz+2", "jen_yakin": "seg:jen_yakin+112", "suru_kosu": "seg:suru_kosu+40",
    "suru_yavas": "seg:suru_kosu+150", "y_dusuk": "seg:oynat_dusuk+6", "y_teleyakin": "seg:oynat_teleyakin+12",
    "suru": "seg:suru+40", "bombaci": "ev:bombaci_vardi-14",
    "h_keles": "seg:keles+73", "h_keles_yavas": "seg:keles+150", "h_pompali": "ev:cift-12", "h_magnum": "seg:magnum+36", "h_magnum_yavas": "seg:magnum+68",
    "h_balta": "seg:balta+96", "h_balta_hafif": "seg:balta+236", "h_balta2": "seg:balta+372", "h_sniper": "seg:sniper+45", "h_seri": "seg:seri+12",
    "sn_durbun": "seg:sniper+62", "sn_atis": "seg:sniper+112", "sn_yavas": "seg:sniper+150",
}
T1 = olay_zamani(Y7, "kayit_bas")
T2O = olay_zamani(Y7, "oynat_bas_omuz")
T2D = olay_zamani(Y8, "oynat_bas_dusuk")
MAVI_FLAS = (0.35, 0.8, 1.0)
GOLGE_DESEN = [0.03, 0.03, 0.04, 0.06, 0.12, 0.3, 0.7, 1.15, 1.0, 1.0, 1.0, 1.0]      # 3. tur: fener acilisi yanip sonmeden, yumusak
BOSS_KIRP = (0.0, 0.0, 0.94, 0.94)
UST = BAR + 96


def boss_kare(ad, ofset=0):
    """boss sinematiginin ses olayindan kare (boss_vurgu = ad karti, boss_soz = soz, boss_kukreme)"""
    for kf, tip, d in olaylar(B8):
        if tip == "bossses" and d and d[0] == ad:
            return kf + ofset
    raise KeyError(B8 + " " + ad)


try:
    _zb = [float(v) for v in open(os.path.join(BOSS_SES, "boss_soz_zarf.txt")).read().split()]
    SOZ_SURE = (max(i for i, v in enumerate(_zb) if v > 0.05) + 1) / 60 + 0.1
except Exception:
    SOZ_SURE = 3.0
# --- 0) studyo
SIYAH(0.2, "bas")
V(MRK, 34, 2.6, stil="temiz", etiket="marka", vurus=0.0, crt_kapanis=8)
SIYAH(0.3, "marka_sonrasi")
# --- 1) soguk acilis: bos sokakta ilerleyen kamera, acil yayin, olu lamba, lambanin altindan gelen siluetler, fenerde yuz ve hamle, karanlik
V(SN8, KF["sokak"], 5.0, stil="gece", isik=1.25, girisKarart=14, etiket="sokak", vurus=0.0, alt=[("KARANTİNA BÖLGESİ  ·  03:14", 1.4, SOLUK)])
V(ACI, "t:2.2", 1.3, stil="ham", etiket="terminal1", glit=3)
V(GC, "seg:lamba+30", 1.4, stil="gece", etiket="lamba", titre=0.6, zoom=1.09, ses=False, vurus=0.25)
V(SN8, KF["siluet"], 3.0, stil="gece", isik=1.15, etiket="siluet", vurus=0.0, harman=8)
V(SN8, KF["fener_yuz"], 2.9, stil="gece", isik=1.15, etiket="fener_yuz", vurus=0.0, ca=1)
SIYAH(0.45, "fener_son")
# --- 2) gorev: jenerator + silahlar
KART("SON JENERATÖRÜ", 1.2, "KORU.", 0.4, px=84, etiket="kart_jen", vurus=1.0, braam=True)
V(SN8, KF["jen_yakin"], 1.6, stil="gece", isik=1.35, etiket="jen_yakin", vurus=0.5, sars=0.15)
# HIS montaji: her silahin vurus ani, HUD geri bildirimi (hasar sayisi, KAFADAN, seri) gorunur; agir cekim anlarinda darbe
V(H8, KF["h_keles"], 2.0, stil="gece", isik=1.25, vurus=0.7, etiket="keles", ca=1)
V(H8, KF["h_keles_yavas"], 1.0, stil="gece", isik=1.3, vurus=1.0, etiket="keles_yavas", sars=0.3)
V(H8, KF["h_pompali"], 1.6, stil="gece", isik=1.4, vurus=1.2, sars=0.7, etiket="pompali", zoom=1.06, odak=(0.5, 0.5))
V(H8, KF["h_magnum"], 1.1, stil="gece", isik=1.25, vurus=0.8, etiket="magnum")
V(H8, KF["h_magnum_yavas"], 1.1, stil="gece", isik=1.3, vurus=1.1, sars=0.4, etiket="magnum_yavas")
V(H8, KF["h_balta"], 2.0, stil="gece", isik=1.35, vurus=1.2, sars=0.5, etiket="balta_agir", zoom=1.05, odak=(0.5, 0.52))
V(H8, KF["h_balta_hafif"], 1.2, stil="gece", isik=1.3, vurus=0.8, etiket="balta_hafif")
V(H8, KF["h_balta2"], 1.5, stil="gece", isik=1.35, vurus=1.2, sars=0.5, etiket="balta_agir2")
V(YK2, "seg:bomba_pisir+78", 0.7, stil="gece", isik=1.3, vurus=0.4, etiket="bomba_nisan")
V(YK2, "seg:bomba_hava+58", 0.8, stil="sicak", vurus=1.1, sars=0.7, etiket="bomba_hava", isik=1.1)
V(YK2, "seg:firsat+114", 0.6, stil="sicak", isik=1.1, vurus=1.2, flas=0.8, sars=0.8, etiket="firsat_patlama")
V(YK2, "seg:sok+100", 0.8, stil="gece", isik=1.3, vurus=0.9, etiket="sok", ca=1)
# sniper: durbunde nefes, kafa, surgu, ikinci kafa, ucuncusu agir cekimde
V(S8, KF["sn_durbun"], 1.2, stil="gece", isik=1.35, vurus=0.5, etiket="sniper", zoom=1.04)
V(S8, KF["sn_atis"], 0.9, stil="gece", isik=1.35, vurus=0.9, etiket="sniper_atis", sars=0.3)
V(S8, KF["sn_yavas"], 1.5, stil="gece", isik=1.4, vurus=1.1, etiket="sniper_yavas", sars=0.35, ca=1)
V(H8, KF["h_seri"], 1.4, stil="gece", isik=1.25, vurus=0.9, etiket="seri", ca=1)
# --- 3) YANKI PROTOKOLU (~31 sn)
SIYAH(0.25, "yanki_oncesi")
HOLO("YANKI PROTOKOLÜ", 1.8, "HER DALGA KAYDEDİLİR.", 0.45, etiket="kart_yanki", vurus=0.8, ust="kayit")
V(Y7, KF["y_kayit"], 2.8, stil="gece", isik=1.3, etiket="y_kayit", ust=("kayit", T1), vurus=0.4,
  alt=[("HER ADIMIN.", 0.25, BEYAZ), ("HER ATIŞIN.", 0.9, KIRMIZI)])
V(Y7, KF["y_geri"], 0.6, hiz=-5.0, stil="gece", isik=1.25, etiket="y_geri", vhs=True, ust=("geri", T1), ses=False, vurus=0.0)
V(Y8, KF["y_dusuk"], 3.0, hiz=[(0.0, 1.0), (0.10, 2.9), (0.115, 1.0), (1.0, 1.0)], stil="gece", isik=1.3, zoom=1.15, odak=(0.5, 0.58), etiket="y_dusuk", ust=("oynat", T2D), vurus=0.0, flas=0.3, flas_renk=MAVI_FLAS,
  alt=[("SONRAKİ DALGADA", 0.5, BEYAZ), ("YANINDA SAVAŞIR.", 1.25, MAVI)])
BOLUNMUS(Y7, T1 + KF["bolunmus_t"], T2O + KF["bolunmus_t"], 3.0, (T1, T2O), odak_sol=KF["odak_sol"], odak_sag=KF["odak_sag"], etiket="y_bolunmus",
         vurus=0.7, stil="gece", isik=1.3)
V(Y8, KF["y_teleyakin"], 2.8, stil="gece", isik=1.3, etiket="y_teleyakin", vurus=0.5, harman=5)
V(Y7, KF["y_yanyana"], 2.6, stil="gece", isik=1.25, zoom=1.2, odak=(0.5, 0.6), etiket="y_yanyana", vurus=0.5, alt_y=UST,
  alt=[("YAKININDA SAVAŞ:", 0.3, BEYAZ), ("YANKIN DAHA SERT VURUR.", 0.9, MAVI)])
V(Y7, KF["y_kayip"], 1.8, stil="gece", isik=1.3, etiket="y_kayip", vurus=0.6, titre=0.2, flas=0.3, flas_renk=(1.0, 0.25, 0.2),
  alt=[("KAYBETTİĞİN DENEME BİLE", 0.3, BEYAZ), ("GERİ DÖNER.", 0.9, KIRMIZI)])
V(Y7, KF["y_mudahale"], 1.6, stil="gece", isik=1.3, etiket="y_mudahale", vurus=0.5, cikisKarart=4, harman=5,
  alt=[("JENERATÖRÜ", 0.3, BEYAZ), ("O DA KORUR.", 0.8, MAVI)])
HOLO("GEÇMİŞİN", 1.8, "SENİNLE SAVAŞIR.", 0.4, etiket="kart_yanki2", vurus=1.0)
# --- 4) Sehir + tehditler + suru
KART("BÖLÜM 2", 1.4, "ŞEHİR MERKEZİ.", 0.35, px=84, etiket="kart3", vurus=1.0, braam=True, vurgu=AMBER)
V(S6, "seg:sokak+50", 0.9, stil="yagmur", vurus=0.6, etiket="karartma", ca=1, titre=0.25, harman=4)
V(S6, "ev:fener+6", 1.3, stil="yagmur", vurus=0.0, etiket="golge", isik=1.1, nabiz=True, titre=0.2, desen=GOLGE_DESEN, darbe=1.0, darbe_j=6)
V(S6, KF["bombaci"], 0.9, stil="yagmur", vurus=0.6, etiket="bombaci", isik=1.3, harman=4)
V(S6, "seg:dev+124", 1.0, stil="yagmur", flas=0.4, vurus=0.7, etiket="dev_simsek", zoom=1.1, odak=(0.5, 0.42), darbe=0.7)
V(SN8, KF["suru_kosu"], 2.4, stil="gece", isik=1.2, etiket="suru_kosu", vurus=0.6, ca=1)
KART("DÖRT ZORLUK.", 1.4, "KÂBUS SENİ BEKLİYOR.", 0.35, px=78, etiket="kart4", vurus=0.9, vurgu=KIRMIZI, cikis=3)
# --- 5) boss: oyunun giris sinematigi (yeni soz), yuz yakin plani, yanki CELLAT'a ates eder
SIYAH(0.5, "boss_oncesi")
# 5. tur: boss kesitleri zaman sirasinda (boss_ad vurusun icine geri donuyordu: "geri sariyor" hissi); ad karti vurustan sonra devam eder
V(B8, "seg:basla+29", 1.0, stil="gece", etiket="boss_vurus", sars=0.4, kirp=BOSS_KIRP, titre=0.3)
V(B8, "seg:basla+59", 1.5, stil="gece", etiket="boss_ad", kirp=BOSS_KIRP, titre=0.2, vurus=0.6)
# soz kesiti kukreme olayindan ONCE biter (5. tur: son iki kare kukremenin ilk parlamasini tasiyip tek kare yanip sonme yapiyordu)
V(B8, boss_kare("boss_soz", -6), min(SOZ_SURE + 0.5, (boss_kare("boss_kukreme", -3) - boss_kare("boss_soz", -6)) / 30.0), stil="gece", etiket="boss_soz", isik=1.06, kirp=BOSS_KIRP, titre=0.2)
V(B8, boss_kare("boss_kukreme", 2), 1.0, stil="gece", vurus=0.9, etiket="boss_kukreme", sars=0.35, ca=2, kirp=BOSS_KIRP, darbe=0.8)
V(B8, "seg:yuz+8", 2.0, stil="gece", isik=1.1, etiket="boss_yuz", vurus=0.5, sars=0.2, ca=1)
V(Y7B, KF["y_boss"], 1.9, stil="gece", isik=1.45, etiket="y_boss", vurus=0.9, braam=True, alt_y=UST,
  alt=[("TAKVİYE YOK.", 0.3, BEYAZ), ("YANKIN VAR.", 0.9, MAVI)])
# --- 6) dusus
KART("ONLAR DURMUYOR.", 0.9, px=84, etiket="kart6", vurus=1.0, flas=0.3, whoosh=False)
V(SN8, KF["suru_yavas"], 1.6, stil="gece", isik=1.25, etiket="suru_yavas", vurus=0.9, ca=2)
# --- 7) son mermi
KART("SON MERMİ.", 0.8, px=84, etiket="kart8", vurus=1.0, braam=True, whoosh=False)
V(KIL, 24, 0.6, stil="kil", etiket="kil_ates", vurus=0.0)
V(KIL, 44, 0.6, stil="kil", etiket="kil_ucus")
V(KIL, 67, 0.7, stil="kil", etiket="kil_yakin")
V(KIL, 120, 1.4, stil="kil", etiket="kil_olum", isik=1.6, zoom=1.12, odak=(0.5, 0.36))
V(KIL, 186, 1.2, stil="kil", etiket="kil_zafer", cikisKarart=6, isik=1.35)
SIYAH(0.4, "sessizlik")
BASLIK(4.8, 2.3, 3.0, 4.0)
# --- 8) KAYIT isigi, dugme
SIYAH(1.3, "son_sessiz", rec=True, rec_bas=0.2)
V(S4, 349, 0.37, stil="yagmur", etiket="buton", zoom=2.9, zoom0=1.7, odak=(0.51, 0.25), ses=False, glit=2, ca=3, sars=0.7, titre=0.5, isik=0.85, darbe=1.0)
SIYAH(0.6, "son")


'''
s = s[:i0] + KURGU + s[i1:]
# kart yazilarinin bozuk floresan titremesi kisa (0.4 -> 0.2 sn): kartlar erken okunsun
degis('def floresan(t, seed, sure=0.4):', 'def floresan(t, seed, sure=0.2):')
degis('v = 1 - guc * (0.05 * abs(r.normal()) + (0.45 if r.random() < 0.05 else 0.0))', 'v = 1 - guc * (0.05 * abs(r.normal()) + (0.22 if r.random() < 0.03 else 0.0))')
degis('while _tt < T0["polis"] - 0.2:', 'while _tt < T0["bombaci"] - 0.2:')

# --- kalp: soguk acilista da (siluetlerden yuzun hamlesine kadar yavas)
degis('''_tt = T0["kart4"] + 0.3; _ara = 0.7                            # zorluk kartindan bossa hizlanan kalp''',
      '''_tt = T0["siluet"] + 0.2                                          # 7. surum: soguk aciliste yavas kalp (siluetler -> fenerde yuz)
while _tt < T0["fener_son"] - 0.1:
    KALP.append(_tt); _tt += 0.95
_tt = T0["kart4"] + 0.3; _ara = 0.7                            # zorluk kartindan bossa hizlanan kalp''')

# --- etiketli ses / muzik blogu
j0 = s.index("# --- zaman isaretleri")
j1 = s.index("# --- ducking")
SES = r'''# --- zaman isaretleri (7. surum: marka -> soguk acilis -> gorev -> YANKI -> Sehir -> KABUS -> boss -> dusus -> son mermi -> baslik)
T = {ad: sh["k0"] / FPS for ad, sh in etiketler.items()}


def S_(ad):
    return etiketler[ad]["n"] / FPS


T_marka = T["marka"]; T_sokak = T["sokak"]; T_terminal = T["terminal1"]; T_lamba = T["lamba"]; T_siluet = T["siluet"]; T_yuz = T["fener_yuz"]; T_fs = T["fener_son"]
T_jen = T["kart_jen"]; T_yanki = T["yanki_oncesi"]; T_ys = T["kart_yanki2"]; T_kart3 = T["kart3"]; T_kart4 = T["kart4"]
T_boss = T["boss_oncesi"]; T_drop = T["kart6"]; T_kil = T["kart8"]; T_sessiz = T["sessizlik"]; T_baslik = T["baslik"]; T_son = sure_toplam
print("isaretler: marka %.1f sokak %.1f yuz %.1f jen %.1f yanki %.1f yanki_son %.1f sehir %.1f zorluk %.1f boss %.1f drop %.1f sonmermi %.1f baslik %.1f son %.1f"
      % (T_marka, T_sokak, T_yuz, T_jen, T_yanki, T_ys, T_kart3, T_kart4, T_boss, T_drop, T_kil, T_baslik, T_son))

D1, F1n, G1, A1, Bb1, C2 = 36.71, 43.65, 49.0, 55.0, 58.27, 65.41
BPM = 100.0; VUR = 60.0 / BPM


def yayli_darbe(dur=1.6, g=1.0, kok=587.33):
    """uyumsuz yayli cigligi: kucuk ikili + tritone kumesi, sert atak, titrek tremolo, perde hafif yukari kayar"""
    n = int(dur * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for oran, gg in ((1.0, 1.0), (2 ** (1 / 12), 0.9), (2 ** (6 / 12), 0.7), (2.0 * 2 ** (1 / 12), 0.5), (0.5, 0.45)):
        ph = np.cumsum(2 * np.pi * kok * oran * (1 + 0.03 * tt / dur) / SR)
        for h in range(1, 9):
            y += np.sin(ph * h + rng.uniform(0, 6)) / h * gg * (1.0 if h % 2 else 0.7)
    trem = 0.75 + 0.25 * np.sin(2 * np.pi * 11 * tt)
    e = np.exp(-tt * 2.2) * (1 - np.exp(-tt * 300))
    g1 = rng.normal(0, 1, n)
    y = y * trem * e * 0.12 + (yumusat(g1, 2) - yumusat(g1, 8)) * np.exp(-tt * 14) * 0.5
    return (np.tanh(y * 1.5) * g * 0.6).astype(np.float32)


def shepard(dur, g=1.0, hiz=0.13):
    """Shepard-Risset glissandosu: hep yukselen, hic varmayan gerilim"""
    n = int(dur * SR); tt = np.arange(n) / SR
    y = np.zeros(n); N_ = 7
    for i in range(N_):
        p = (i + hiz * tt) % N_
        ph = np.cumsum(2 * np.pi * 40.0 * 2 ** p / SR)
        y += np.sin(ph) * np.exp(-((p - N_ / 2) / (N_ / 5)) ** 2)
    e = zarf(n, min(1.5, dur * 0.3), 0.25) * (0.35 + 0.65 * (tt / dur) ** 1.5)
    return (y * e * g * 0.12).astype(np.float32)


def ters_swell(dur=0.9, g=1.0):
    """ters cevrilmis yanki gibi emilen giris; kesmede birden durur"""
    n = int(dur * SR); tt = np.arange(n) / SR; u = tt / dur
    g1 = rng.normal(0, 1, n)
    y = (yumusat(g1, 2) - yumusat(g1, 30)) * u ** 3 * 0.5 + np.sin(2 * np.pi * D1 * 4 * tt) * u ** 2.5 * 0.3
    m = int(0.01 * SR); y[-m:] *= np.linspace(1, 0, m)
    return (y * g).astype(np.float32)


def dron_korku(dur, g=1.0):
    """kucuk ikili vurusan alt dron + ince, kararsiz yuksek ton"""
    n = int(dur * SR); tt = np.arange(n) / SR
    y = np.sin(2 * np.pi * 36.71 * tt) * 0.6 + np.sin(2 * np.pi * 38.89 * tt) * 0.5
    y += np.sin(2 * np.pi * 1174.66 * tt * (1 + 0.003 * np.sin(2 * np.pi * 0.3 * tt))) * 0.04 * (0.5 + 0.5 * np.sin(2 * np.pi * 0.17 * tt))
    y += np.sin(2 * np.pi * 1244.5 * tt) * 0.025
    return (y * zarf(n, 1.5, 1.0) * g * 0.3).astype(np.float32)


def yanki_arpej(dur, g=1.0, geri_besleme=0.45, gecikme=0.45, tekrar=4):
    """soguk re minor arpej (100 bpm sekizlik) + sag / sol gecikme: muzik kendi yankisini calar"""
    notalar = [587.33, 440.0, 698.46, 440.0, 659.26, 440.0, 523.25, 440.0]
    n = int((dur + gecikme * tekrar + 0.6) * SR)
    out = np.zeros((n, 2), np.float32)
    tt_ = 0.0; i = 0
    while tt_ < dur:
        u = tt_ / max(1.0, dur)
        x = pluck(notalar[i % 8] * (2.0 if (i // 16) % 2 == 1 and u > 0.45 else 1.0), 0.35, 0.3 * (0.55 + 0.45 * u) * g)
        i0 = int(tt_ * SR)
        for e in range(tekrar):
            j0 = i0 + int(e * gecikme * SR)
            if j0 >= n:
                break
            m = min(len(x), n - j0)
            kaz = geri_besleme ** e
            pan = 0.0 if e == 0 else (-0.85 if e % 2 else 0.85)
            out[j0:j0 + m, 0] += x[:m] * kaz * (1 - max(0.0, pan) * 0.85)
            out[j0:j0 + m, 1] += x[:m] * kaz * (1 - max(0.0, -pan) * 0.85)
        tt_ += VUR / 2; i += 1
    return out


def veri_cizirti(dur=0.4, g=1.0):
    """dijital veri cizirtisi: kisa kare dalga / gurultu kirpintilari"""
    n = int(dur * SR); tt = np.arange(n) / SR
    r = np.random.default_rng(77)
    y = np.zeros(n); i = 0
    while i < n:
        L = int(r.integers(int(0.004 * SR), int(0.03 * SR)))
        f = float(r.choice([440, 880, 1760, 3520, 2637, 1318]))
        s_ = np.sign(np.sin(2 * np.pi * f * np.arange(L) / SR)) * r.uniform(0.2, 0.6) if r.random() > 0.3 else r.normal(0, 0.5, L)
        y[i:i + L] = s_[: n - i]; i += L
    return (y * np.exp(-tt * 3.0) * g * 0.35).astype(np.float32)


def bant_dur(dur=0.45, g=1.0):
    """bant durmasi: ses perdesi sifira duser"""
    n = int(dur * SR); tt = np.arange(n) / SR; u = tt / dur
    f = 220 * (1 - u) ** 1.5 + 4
    y = np.sin(np.cumsum(2 * np.pi * f / SR)) + 0.5 * np.sin(np.cumsum(2 * np.pi * f * 1.5 / SR)) + 0.3 * np.sin(np.cumsum(2 * np.pi * f * 2.0 / SR))
    return (y * (1 - u) ** 0.8 * g * 0.35).astype(np.float32)


def geri_sar(dur, g=1.0):
    """geri sarma vizirtisi: hizla yukselen titrek ton + cizirti"""
    n = int(dur * SR); tt = np.arange(n) / SR; u = tt / dur
    f = 700 + 2600 * u + 380 * np.sin(2 * np.pi * 13 * tt)
    y = np.sin(np.cumsum(2 * np.pi * f / SR)) * 0.25 + np.sin(np.cumsum(2 * np.pi * f * 0.5 / SR)) * 0.15
    g1 = rng.normal(0, 1, n)
    y += (yumusat(g1, 2) - yumusat(g1, 6)) * 0.35 * (0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 9 * tt)))
    return (y * zarf(n, 0.04, 0.06) * g * 0.6).astype(np.float32)


def oyun_sesi(ad, tz, g, p=1.0, kes_sn=None):
    x = ses(ad)
    if x is None:
        return
    if abs(p - 1) > 0.02: x = perde(x, p)
    if kes_sn: x = kes(x, kes_sn)
    ekle(islak, x, tz, g)


def kes(x, sure, son=0.35):
    n = min(len(x), int(sure * SR)); m = min(n // 2, int(son * SR))
    x = x[:n].copy()
    x[-m:] *= np.linspace(1, 0, m)[:, None] if x.ndim == 2 else np.linspace(1, 0, m)
    return x


SESSIZ_SEHIR = (T["karartma"] + 0.35, T["bombaci"])         # isiklar olunce muzik susar: yagmur, kalp, fener

# --- 0) marka: kendi sesi (sfx'te); alta hafif sub; ekran kapanisi (cizgiye cokus)
ekle(kuru, sub_dron(T_marka, T_sokak + 0.6, D1, 0.35), T_marka)
T_kapanis = T_sokak - 0.32 - 8 / FPS
ekle(islak, tarama(2400.0, 90.0, 0.34, 0.5), T_kapanis)
ekle(kuru, kick(70, 28, 0.6, 0.55, tik=0.15), T_kapanis + 0.2)
ekle(islak, tik(0.6), T_kapanis + 0.3)
# --- 1) soguk acilis (muzik yok): ruzgar / bocek / uzak inleme + alt dron + korku dronu; terminalde telsiz paraziti; lamba cizirtisi;
#     siluetlerde yavas kalp (KALP); fenerde yuz: yukselis, hamlede ciglik + darbe, sonra tam sessizlik
ekle(kuru, sub_dron(T_sokak, T_fs + 0.2, D1, 0.7), T_sokak)
ekle(islak, dron_korku(T_fs - T_sokak + 0.3, 0.8), T_sokak + 0.3)
oyun_sesi("ruzgar_gece", T_sokak, 0.55, kes_sn=T_fs - T_sokak + 0.5)
oyun_sesi("gece_bocekleri", T_sokak, 0.25, kes_sn=S_("sokak") + 1.0)
oyun_sesi("uzak_inleme_2", T_sokak + 1.6, 0.5)
oyun_sesi("uzak_siren_1", T_sokak + 3.2, 0.22)
oyun_sesi("lamba_vizilti", T_lamba - 0.1, 0.7, kes_sn=S_("lamba") + 0.3)
oyun_sesi("lamba_cizirti_1", T_lamba + 0.35, 0.6)
oyun_sesi("lamba_cizirti_2", T_lamba + 0.9, 0.5)
ekle(islak, parazit(S_("terminal1") + 0.3, 0.7), T_terminal)
ekle(kuru, boom(0.5, 50, 28, 1.2), T_terminal)
oyun_sesi("uzak_inleme_4", T_siluet + 0.4, 0.6, p=0.9)
oyun_sesi("Normal", T_siluet + 0.2, 0.5, p=0.85, kes_sn=S_("siluet") + 0.3)
oyun_sesi("metal_gicirti_1", T_siluet + 1.5, 0.35)
oyun_sesi("fener_ac", T_yuz + 0.1, 0.6)
ekle(islak, riser(1.25, 0.9), T_yuz)
T_hamle = T_yuz + 1.22
oyun_sesi("Scream", T_hamle - 0.05, 0.9, p=0.82, kes_sn=1.3)
ekle(islak, yayli_darbe(1.4, 1.0, 622.25), T_hamle)
ekle(kuru, vurus(1.4), T_hamle); duck_zaman.append((T_hamle, 1.0))
ekle(islak, (rng.normal(0, 1, int(0.2 * SR)) * 0.3).astype(np.float32), T_hamle)
# --- 2) gorev (kart_jen -> yanki): braam, sub + pad (yukselir) + re minor pluck motifi, kesmelerde kick; jeneratorde kivilcim sesleri olaylardan
ekle(kuru, sub_dron(T_jen, T_yanki + 0.3, D1, 1.0), T_jen)
ekle(bed, pad(T_jen, T_yanki + 0.3, D1, 0.9, yukselis=True), T_jen)
oyun_sesi("jenerator_ugultu", T["jen_yakin"], 0.6, kes_sn=S_("jen_yakin") + 0.2)
motif = [146.83, 146.83, 174.61, 146.83, 220.0, 146.83, 261.63, 220.0]        # re minor
tt_ = T_jen + 0.5; i = 0
while tt_ < T_yanki - 0.2:
    u = (tt_ - T_jen) / max(1.0, T_yanki - T_jen)
    ekle(bed, pluck(motif[i % 8] * (2 if (i // 16) % 2 == 1 and u > 0.5 else 1), 0.45, 0.35 + 0.5 * u), tt_)
    if i % 2 == 0 and tt_ >= T["keles"]:
        ekle(kuru, kick(96, 38, 0.6, 0.45 + 0.4 * u), tt_)
    if i % 4 == 2 and tt_ >= T["keles"]:
        ekle(islak, trampet(0.25 + 0.3 * u), tt_)
    tt_ += VUR / 2; i += 1

# HIS montaji: agir cekim / darbe anlarinda alt gumleme, muzik bir an kisilir
for ad_ in ("keles_yavas", "pompali", "magnum_yavas", "balta_agir", "balta_agir2", "sok", "sniper_yavas"):
    if ad_ in T:
        ekle(kuru, boom(1.0, 60, 27, 2.0), T[ad_] + 0.05); duck_zaman.append((T[ad_] + 0.05, 0.8))
oyun_sesi("ui_onay", T["seri"] + 0.9, 0.0)
# --- 3) YANKI PROTOKOLU: kendi muzigi (arpej kendi yankisini calar); geri sarmada bant durur, dogusta yankilar dolar
T_yk = T["kart_yanki"]; T_gr = T["y_geri"]; T_oy = T["y_dusuk"]; T_bl = T["y_bolunmus"]
ekle(kuru, boom(0.9, 70, 32, 2.0), T_yk)
ekle(islak, veri_cizirti(0.45, 1.0), T_yk)
ekle(islak, shimmer(2.2, 1174.66, 0.8), T_yk + 0.05)
ekle(bed, yanki_arpej(T_gr - T_yk - 0.25, 0.85, geri_besleme=0.3), T_yk + 0.25)
ekle(kuru, sub_dron(T_yk, T_gr + 0.1, D1, 0.7), T_yk)
ekle(kuru, bant_dur(0.42, 1.0), T_gr - 0.04)
ekle(islak, geri_sar(S_("y_geri") + 0.05, 0.9), T_gr)
tt_ = T["y_kayit"]
while tt_ < T_gr - 0.05:                                    # kayitta nabiz gibi kick, geri sarmada kesilir
    ekle(kuru, kick(88, 36, 0.55, 0.5, 0.25), tt_)
    tt_ += VUR
ekle(kuru, kick(140, 60, 0.2, 0.7, 0.9), T_oy)
ekle(islak, veri_cizirti(0.25, 0.6), T_oy)
oyun_sesi("yanki_dogus", T_oy + 0.12, 1.1)
ekle(kuru, boom(1.0, 62, 28, 2.6), T_oy + 0.1)
ekle(islak, shimmer(2.4, 1318.5, 0.9), T_oy + 0.1)
ekle(bed, yanki_arpej(T_ys - T_oy, 1.0, geri_besleme=0.55), T_oy + 0.15)
ekle(bed, pad(T_oy, T_ys + 1.5, D1, 0.55), T_oy)
ekle(kuru, sub_dron(T_oy, T_ys + 1.0, D1, 0.8), T_oy)
ekle(islak, shimmer(T_ys - T_oy, 880.0, 0.7), T_oy)
tt_ = T_bl; i = 0
while tt_ < T_ys - 0.1:
    u = (tt_ - T_bl) / max(1.0, T_ys - T_bl)
    ekle(kuru, kick(92, 38, 0.6, 0.5 + 0.4 * u, 0.3), tt_)
    if i % 2 == 1: ekle(islak, trampet(0.25 + 0.3 * u), tt_)
    tt_ += VUR; i += 1
ekle(islak, shimmer(1.3, 1760.0, 0.7), T["y_yanyana"])
ekle(islak, yayli_darbe(1.2, 0.6, 466.16), T["y_kayip"] + 0.05)
oyun_sesi("yanki_rezonans", T["y_yanyana"] + 0.3, 0.5)
oyun_sesi("yanki_sonme", T["y_kayip"] + 0.1, 0.5, p=0.9)
ekle(islak, braam(2.4, D1 * 2, 0.8), T_ys)

# --- 4) Sehir (kart3 -> kart4): daha karanlik pad (fa minor), yagmur dokusu, agir kick, gok gurultusu; isiklar olunce muzik susar; suru kosusunda yukselis + agir cekim gumlemesi
ekle(kuru, sub_dron(T_kart3, T_kart4 + 0.5, F1n, 1.0), T_kart3)
ekle(bed, pad(T_kart3, T_kart4 + 0.5, F1n, 0.9), T_kart3)
ekle(islak, yagmur(T["suru_kosu"] - T["karartma"] + 0.5, 0.9), T["karartma"])
oyun_sesi("uzak_siren_1", T["karartma"] + 0.1, 0.3)
oyun_sesi("uzak_gok_gurultusu_1", T["karartma"] + 0.4, 0.6)
motif2 = [174.61, 174.61, 207.65, 174.61, 261.63, 174.61, 311.13, 261.63]      # fa minor
tt_ = T["karartma"]; i = 0
while tt_ < T_kart4 - 0.2:
    u = (tt_ - T["karartma"]) / max(1.0, T_kart4 - T["karartma"])
    if SESSIZ_SEHIR[0] <= tt_ < SESSIZ_SEHIR[1]:
        tt_ += VUR / 2; i += 1; continue
    if i % 2 == 0: ekle(kuru, kick(90, 36, 0.7, 0.6 + 0.4 * u, 0.3), tt_)
    ekle(bed, pluck(motif2[i % 8], 0.4, 0.3 + 0.4 * u), tt_)
    if i % 4 == 2: ekle(islak, trampet(0.3 + 0.3 * u), tt_)
    tt_ += VUR / 2; i += 1
gs = etiketler["golge"]
oyun_sesi("fener_ac", gs["k0"] / FPS + 5 / FPS, 0.65)
ekle(kuru, boom(0.6, 70, 30, 1.5), gs["k0"] / FPS + gs.get("darbe_j", 0) / FPS)
T_sk = T["suru_kosu"]
ekle(islak, riser(2.0, 1.0), T_sk - 0.2)
oyun_sesi("Ghost_Run", T_sk, 0.5, p=0.95, kes_sn=S_("suru_kosu") + 0.2)
oyun_sesi("Scream", T_sk + 0.6, 0.6, p=0.75, kes_sn=1.4)
ekle(kuru, boom(1.3, 60, 26, 2.8), T_sk + 1.8); duck_zaman.append((T_sk + 1.8, 0.9))

# --- 5) zorluk (kart4 -> boss): sub + Shepard (bossa kadar hep yukselir); kalp hizlanir
ekle(kuru, sub_dron(T_kart4, T_boss + 0.3, D1, 0.8), T_kart4)
ekle(islak, shepard(T_boss - T_kart4 + 0.4, 0.9), T_kart4)
for tb in KALP:
    ekle(kuru, kalp(1.0 if tb < T_kart4 else 1.0 + 0.3 * (tb - T_kart4) / max(1.0, T_boss - T_kart4)), tb)
ekle(islak, riser(min(2.0, T_boss - T_kart4), 1.0), T_boss - min(2.0, T_boss - T_kart4))

# --- 6) boss: oyunun kendi sinematik sesleri (kayittaki bossses olaylari) + yeni soz + kukreme; yuz yakin planinda kukreme + braam; yanki bossa ates eder
kap = [sh for sh in shots if sh["tip"] == "video" and sh.get("etiket", "") in ("boss_vurus", "boss_ad", "boss_soz", "boss_kukreme")]


def kap_zaman(kf):
    for sh in kap:
        k = sh["konum"]
        if k[0] - 0.5 <= kf <= k[-1] + 0.5:
            j = int(np.searchsorted(k, kf))
            return sh["k0"] / FPS + min(j, len(k) - 1) / FPS
    sonraki = [sh for sh in kap if sh["konum"][0] > kf]
    if sonraki:
        return sonraki[0]["k0"] / FPS - (sonraki[0]["konum"][0] - kf) / FPS
    return kap[-1]["k0"] / FPS + (kf - kap[-1]["konum"][0]) / FPS


boss_olay = {}
for kf, tip, d in olaylar(B8):
    if tip == "bossses":
        boss_olay.setdefault(d[0], []).append((kf, float(d[1].replace(",", "."))))
T_bv = T["boss_vurus"]
T_darbe = kap_zaman(boss_olay["boss_darbe"][0][0]) if "boss_darbe" in boss_olay else T_bv + 0.5
T_soz = kap_zaman(boss_olay["boss_soz"][0][0]) if "boss_soz" in boss_olay else T["boss_soz"] + 0.2
soz_sure = SOZ_SURE
KAZANC = {"boss_yukselis": (islak, 1.1), "boss_geliyor": (islak, 0.9), "boss_darbe": (kuru, 2.0), "boss_gumleme": (kuru, 1.7),
          "boss_vurgu": (kuru, 1.4), "boss_lamba": (islak, 1.1), "boss_ugultu": (kuru, 0.9), "boss_kalp": (kuru, 1.5), "boss_kukreme": (islak, 1.2)}
T_kes = T["boss_yuz"]
for ad, liste in boss_olay.items():
    if ad not in KAZANC:
        continue
    hedef, g = KAZANC[ad]
    yol = os.path.join(BOSS_SES, ad + ".wav")
    x = wav(yol) if os.path.exists(yol) else ses(ad)
    if x is None:
        continue
    for kf, v in liste:
        tz = kap_zaman(kf)
        if tz < T_bv - 0.3 or tz > T_kes - 0.2:
            continue
        y = kes(x, T_soz - tz - 0.05) if ad in ("boss_geliyor", "boss_vurgu") and tz < T_soz else kes(x, T_kes - tz, 0.3)
        ekle(hedef, y, tz, g * v)
ekle(kuru, vurus(1.2), T_darbe); duck_zaman.append((T_darbe, 1.0))
ekle(kuru, sub_dron(T_bv, T_drop + 0.4, D1, 0.5), T_bv)
# soze parlaklik + sikistirma (canavar sozu miksin ustunde okunsun)
x = wav(os.path.join(BOSS_SES, "boss_soz.wav")).astype(np.float64)
Xf = np.fft.rfft(x, axis=0); fr = np.fft.rfftfreq(len(x), 1 / SR) + 1e-6
Xf *= (1 + (10 ** (8 / 20) - 1) / (1 + (1200 / fr) ** 2))[:, None]
x = np.fft.irfft(Xf, len(x), axis=0)
m_ = np.abs(x).max(axis=1); e_ = np.zeros(len(m_)); s_ = 0.0
ka, kb = np.exp(-1 / (0.006 * SR)), np.exp(-1 / (0.12 * SR))
for i_ in range(len(m_)):
    v_ = m_[i_]; s_ = ka * s_ + (1 - ka) * v_ if v_ > s_ else kb * s_ + (1 - kb) * v_; e_[i_] = s_
esik = e_.max() * 10 ** (-20 / 20)
kaz = np.where(e_ > esik, (np.maximum(e_, 1e-9) / esik) ** (1 / 4 - 1), 1.0)
x = x * kaz[:, None]
x = (x * 0.9 / np.abs(x).max()).astype(np.float32)
x = kes(x, max(0.5, T_kes - T_soz - 0.05), 0.25)
# 8. surum: tepe normalizasyonu tek bir vurusa takiliyordu (soz mikste -26 dB kaldi): etkin duzey -13 dBFS'e getirilir
_m = x.mean(axis=1); _w = int(0.05 * SR); _k = max(1, len(_m) // _w)
_pr = np.sqrt(np.mean(_m[:_k * _w].reshape(_k, _w) ** 2, axis=1)); _e = _pr[_pr > _pr.max() * 0.01]
_etkin = 20 * np.log10(np.sqrt(np.mean(_e ** 2)) + 1e-9)
x = (x * 10 ** ((-7.0 - _etkin) / 20)).astype(np.float32)        # olcum sikistirma sonrasi oldugu icin dusuk okur: -7 hedef = mikste ~-15 dB
print("boss sozu etkin %.1f dB -> -7.0 dB" % _etkin)
ekle(kuru, x, T_soz, 1.0)
soz_kapi = (T_soz + 0.05, min(T_soz + soz_sure + 0.15, T_kes))
# yuz yakin plani: kukreme (kayitta havuzdan calar ama boss_ sesleri olaylardan atlanir) + braam + darbe
xk = wav(os.path.join(BOSS_SES, "boss_kukreme.wav"))
ekle(islak, kes(xk, S_("boss_yuz") + 0.6, 0.4), T["boss_yuz"] + 0.15, 1.0)
ekle(islak, braam(2.4, D1 * 2, 0.9), T["boss_yuz"])
ekle(kuru, boom(0.9, 60, 28, 2.0), T["boss_yuz"] + 0.15)
# yanki bossa ates eder: kick + trampet, bossun kukremesi
tt_ = T["y_boss"]; i = 0
while tt_ < T_drop - 0.1:
    ekle(kuru, kick(96, 38, 0.6, 0.9), tt_)
    if i % 2 == 1: ekle(islak, trampet(0.6), tt_)
    tt_ += VUR; i += 1
ekle(islak, kes(xk, S_("y_boss") + 0.6, 0.5), T["y_boss"] + 0.4, 0.7)

# --- 7) dusus (kart6 -> kart8): 100 bpm tam ritim + yaylilar + braam'lar
ekle(kuru, sub_dron(T_drop, T_kil + 0.3, D1, 1.2), T_drop)
ekle(bed, pad(T_drop, T_kil + 0.3, D1, 1.1), T_drop)
ekle(bed, yaylilar(T_drop, T_kil + 0.3, D1, 1.6, BPM), T_drop)
tt_ = T_drop; i = 0
while tt_ < T_kil - 0.05:
    ekle(kuru, kick(100, 40, 0.65, 1.4, 0.6), tt_)
    ekle(kuru, kick(80, 46, 0.3, 0.5, 0.25), tt_ + VUR / 2)
    if i % 2 == 1: ekle(islak, trampet(1.2), tt_)
    for q in (0.25, 0.75): ekle(islak, tik(0.5, 0.003), tt_ + VUR * q)
    for q in (0.0, 0.5): ekle(islak, shaker(0.35 if q == 0 else 0.22), tt_ + VUR * q)
    if i % 4 == 0:
        ekle(bed, pluck(293.66 if (i // 4) % 2 == 0 else 349.23, 0.4, 0.5), tt_)
    tt_ += VUR; i += 1
tt_ = T_drop; i = 0
while tt_ < T_kil - 0.3:
    ekle(bed, pluck(motif[i % 8] * 2, 0.3, 0.3), tt_); tt_ += VUR / 2; i += 1
oyun_sesi("Scream", T["suru_yavas"] + 0.1, 0.5, p=0.82)
oyun_sesi("Ghost_Run", T["suru_yavas"], 0.45, p=0.6, kes_sn=S_("suru_yavas") + 0.3)
ekle(kuru, boom(1.0, 55, 26, 2.2), T["suru_yavas"] + 0.1)
if "y_yanyana_c" in T: ekle(islak, shimmer(1.3, 1318.5, 0.6), T["y_yanyana_c"])

# --- 8) son mermi: kendi sesi (sfx); alta hafif dron
ekle(kuru, sub_dron(T_kil, T_sessiz, D1, 0.5), T_kil)

# --- kesme darbeleri, braam, whoosh, glitch (tum kesitler)
for sh in shots:
    tz = sh["k0"] / FPS
    if sh.get("vurus", 0) > 0:
        ekle(kuru, vurus(sh["vurus"]), tz)
        duck_zaman.append((tz, min(1.0, sh["vurus"])))
    if sh.get("braam"):
        ekle(islak, braam(2.6 if sh["tip"] != "baslik" else 4.2, D1 * 2, 1.0 if sh["tip"] != "baslik" else 1.3), tz)
    if sh.get("whoosh"):
        ekle(islak, whoosh(0.7, 1.0), tz - 0.6)
    if sh["tip"] in ("video", "resim") and sh.get("glit", 0) > 0:
        n_ = int(sh["glit"] / FPS * SR)
        ekle(islak, ((rng.random(n_) < 0.5) * rng.normal(0, 1, n_) * 0.35).astype(np.float32), tz)
    if sh.get("darbe", 0) > 0:                                   # uyumsuz yayli: yuz / golge / dev / maske anlari
        td = tz + sh.get("darbe_j", 0) / FPS
        ekle(islak, yayli_darbe(1.6, sh["darbe"]), td)
        duck_zaman.append((td, 0.6))
    for j0, nk, *_ in sh.get("bilinc", ()):                      # bilincalti kare: kisa ciglik + tik
        tb_ = tz + j0 / FPS
        ekle(islak, yayli_darbe(0.7, 0.55, 698.46), tb_)
        ekle(kuru, tik(0.8, 0.004), tb_)
    if sh["tip"] in ("kart", "holo"):                            # kart vurusundan once emilen ters yanki
        ekle(islak, ters_swell(0.9, 0.55), tz - 0.9)

# --- 9) sessizlik + baslik: braam + darbe + sub; slogan darbesi; son boom
ekle(kuru, boom(1.2, 50, 26, 3.5), T_baslik)
ekle(kuru, sub_dron(T_baslik, T_son, D1, 0.9), T_baslik)
ekle(islak, pad(T_baslik + 0.3, T_son, D1, 0.6), T_baslik + 0.3)
ekle(islak, shimmer(3.0, 1174.0, 0.6), T_baslik + 0.2)
sl = T_baslik + etiketler["baslik"]["slogan_bas"]
ekle(kuru, vurus(0.9), sl); duck_zaman.append((sl, 0.8))
ekle(kuru, boom(1.0, 45, 24, 3.0), T_baslik + etiketler["baslik"]["sonme_bas"] - 0.2)
x = parazit(T_son - T_baslik, 0.25, seed=42)
x[-int(0.8 * SR):] *= np.linspace(1, 0, int(0.8 * SR)).astype(np.float32)
ekle(islak, x, T_baslik)
# --- 10) dugme: baslik sonrasi sessizlik, golge kadin atilir: ciglik + yayli + darbe
T_buton = T["buton"]
ekle(kuru, vurus(1.3), T_buton)
x = ses("Scream")
if x is not None: ekle(islak, perde(x, 0.9)[: int(1.2 * SR)], T_buton, 0.85)
ekle(islak, yayli_darbe(1.3, 1.1, 739.99), T_buton)

'''
s = s[:j0] + SES + s[j1:]
# fenerde yuzun hamlesinden sonra tam sessizlik (fener_son), yankinin kayit karesinde perde kaldirma ayni
degis('''# marka ve son mermi kendi sesleriyle: doku kisik
for a0, b0 in ((T_marka, T_marka + S_("marka")), (T["kil_ates"], T_sessiz)):''',
      '''# marka ve son mermi kendi sesleriyle: doku kisik
for a0, b0 in ((T_marka, T_marka + S_("marka")), (T["kil_ates"], T_sessiz)):''')
degis('''# isiklar olunce muzik yatagi da coker (yagmur + kalp kalir), polis kesmesinde geri gelir''',
      '''# fenerde hamleden sonra karanlik: her sey kesilir (0.45 sn), gorev kartiyla doner
i0, i1 = int((T_fs + 0.08) * SR), int(T_jen * SR)
mix_sessiz = np.linspace(1.0, 0.0, min(int(0.06 * SR), i1 - i0))
# isiklar olunce muzik yatagi da coker (yagmur + kalp kalir), polis kesmesinde geri gelir''')
degis('''mix = kuru.astype(np.float64)''', '''kuru[i0:i0 + len(mix_sessiz)] *= mix_sessiz[:, None]; kuru[i0 + len(mix_sessiz):i1] = 0
islak[i0:i0 + len(mix_sessiz)] *= mix_sessiz[:, None]; islak[i0 + len(mix_sessiz):i1] *= 0.04
mix = kuru.astype(np.float64)''')
s = s.replace("python fragman_surum3.py <cikti.mp4>", "python fragman_surum7.py <cikti.mp4>")
io.open(hedef, "w", encoding="utf-8", newline="\n").write(s)
print("fragman_surum7.py yazildi:", s.count("\n"), "satir")
