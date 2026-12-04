# -*- coding: utf-8 -*-
# 03.12: fragman_surum9.py -> fragman_surum11.py (~56 sn, Yanki perdesi onde, mekanikler, kar sahnesi yok, logo sonda). Kesitler kurgu11_blok.txt,
# muzik ses11_bas.txt + ses11_son.txt; boss / dusus / son mermi / kesme darbeleri / baslik bloklari 9. surumden. Her calismada bastan uretir.
import os, io
burasi = os.path.dirname(os.path.abspath(__file__))
s = io.open(os.path.join(burasi, "fragman_surum9.py"), encoding="utf-8").read()


def oku(ad):
    return io.open(os.path.join(burasi, ad), encoding="utf-8").read()


def degis(eski, yeni, say=1):
    global s
    n = s.count(eski)
    if n != say:
        raise SystemExit("bulunamadi (%d): %s" % (n, eski[:100]))
    s = s.replace(eski, yeni)


def blok(bas, son, yeni, son_dahil=False):
    """bas isaretinden son isaretine kadar (son haric / dahil) yeni metin"""
    global s
    i = s.find(bas)
    j = s.find(son, i + 1)
    if i < 0 or j < 0 or s.count(bas) != 1:
        raise SystemExit("blok yok: %s .. %s" % (bas[:60], son[:60]))
    if son_dahil:
        j += len(son)
    s = s[:i] + yeni + s[j:]


# cikti yollari
degis('KARE = os.path.join(OUT9, "fragman_kare9")', 'KARE = os.path.join(OUT9, "fragman_kare11")')
degis('ESKI_KARE = os.path.join(OUT8, "fragman_kare7")', 'ESKI_KARE = os.path.join(OUT9, "fragman_kare10")')
degis('os.path.join(OUT9, "kontak9.jpg")', 'os.path.join(OUT9, "kontak11.jpg")', 2)
degis('os.path.join(OUT9, "ornek9.jpg")', 'os.path.join(OUT9, "ornek11.jpg")', 2)
degis('sesyol = os.path.join(OUT9, "fragman9_ses.wav")', 'sesyol = os.path.join(OUT9, "fragman11_ses.wav")')
# kaynak karesine gore siyah seviyesi (logonun gri zemini)
degis('    if sh.get("kar"):\n        a = kar_kati(',
      '    if sh.get("siyah"):                                          # logonun gri zemini karanliktan acilsin\n'
      '        b_ = float(np.interp(sh["konum"][j], [p[0] for p in sh["siyah"]], [p[1] for p in sh["siyah"]]))\n'
      '        if b_ > 0:\n            a = np.clip((a - b_) / (1.0 - b_), 0.0, None)\n'
      '    if sh.get("kar"):\n        a = kar_kati(')
# kesit listesi
blok("# --- 0) kanca: yanki jeneratorun yaninda", 'SON_KAYIT(3.2, "son_kayit")\n', oku("kurgu11_blok.txt"), son_dahil=True)
# kalp: fenerdeki golgeden bossa
blok("KALP = []\n", "KALP_ARR = np.array(KALP)",
     'KALP = []\n_tt = T0["golge"] + 0.2; _ara = 0.5                          # 11. surum: golgeden bossa hizlanan kalp\n'
     'while _tt < T0["boss_ad"] - 0.1:\n    KALP.append(_tt); _tt += _ara; _ara = max(0.35, _ara * 0.85)\n')
# zaman isaretleri
blok('T_kanca = T["kanca_yanki"]; T_marka', "\n\n\ndef kesit_olay",
     'T_boss = T["boss_oncesi"]; T_drop = T["suru_yavas"]; T_kil = T["kart8"]; T_sessiz = T["sessizlik"]; T_baslik = T["baslik"]\n'
     'T_marka = T["marka"]; T_son = sure_toplam')
blok('print("isaretler: marka', "\n\nD1, F1n",
     'print("isaretler: giris %.1f kayit %.1f dogus %.1f yanki_karti %.1f bolunmus %.1f mekanik %.1f balta %.1f kabus %.1f sehir %.1f boss %.1f dusus %.1f sonmermi %.1f baslik %.1f logo %.1f son %.1f"\n'
     '      % (T["siluet"], T["y_kayit"], T["y_dogus"], T["kart_yanki"], T["y_bolunmus"], T["keles"], T["balta"], T["suru_kosu"], T["karartma"], T_boss, T_drop,\n'
     '         T_kil, T_baslik, T_marka, T_son))')
# muzik: giris .. Sehir yeni; boss blogu 9. surumden (bas: ad karti; yanki bossa ates eder, sonra dusus)
blok('SESSIZ_SEHIR = (T["sehir_genis"]', "# --- 6) boss:", oku("ses11_bas.txt"))
degis('T_bv = T["boss_vurus"]', 'T_bv = T["boss_ad"]')
degis('ekle(kuru, vurus(1.2), T_darbe); duck_zaman.append((T_darbe, 1.0))', 'T_darbe = max(T_darbe, T_bv)\nekle(kuru, vurus(1.2), T_darbe); duck_zaman.append((T_darbe, 1.0))')
degis('T_bs = T["kuzey_oncesi"] + 0.5', 'T_bs = T_marka + 0.2')
# soz kisma penceresi kukremenin ilk anini yutuyordu (kukreme -20 dB): kukreme kesitinden once acilir
degis('soz_kapi = (T_soz + 0.05, min(T_soz + soz_sure + 0.15, T_kes))',
      'soz_kapi = (T_soz + 0.05, min(T_soz + soz_sure + 0.15, T_kes, T["boss_kukreme"] - 0.15))')
blok("# --- 10) KUZEY HATTI (9. surum)", "# --- ducking", oku("ses11_son.txt"))
# miks: son mermi atissiz baslar (kil_ucus); fener sessizligi ve sehir karartmasi yok
degis('(T["kil_ates"], T_sessiz)', '(T["kil_ucus"], T_sessiz)')
blok("# fenerde hamleden sonra karanlik", "bed *= duck[:, None]", "")
degis("kuru[i0:i0 + len(mix_sessiz)] *= mix_sessiz[:, None]; kuru[i0 + len(mix_sessiz):i1] = 0\n", "")
degis("islak[i0:i0 + len(mix_sessiz)] *= mix_sessiz[:, None]; islak[i0 + len(mix_sessiz):i1] *= 0.04\n", "")
blok("# 5. surum: Yanki perdesi", "p99 = float(",
     "# 11. surum: tek kazanc egrisi: giris ~2 dB, Yanki perdesi (kayit -> kayip) ~3 dB yukari, yankinin bossa atisi ve baslik -2 dB, logo normal\n"
     "_g_t = [0.0, T['y_kayit'] - 0.2, T['y_kayit'], T['keles'], T['keles'] + 0.3, T['y_boss'] - 0.15, T['y_boss'], T_drop - 0.1, T_drop + 0.15,\n"
     "        T_baslik - 0.25, T_baslik, T_marka, T_marka + 0.25, T_son + 1.0]\n"
     "_g_v = [1.25, 1.25, 1.4, 1.4, 1.0, 1.0, 0.8, 0.8, 1.0, 1.0, 0.8, 0.8, 1.0, 1.0]\n"
     "mix *= np.interp(np.arange(N) / SR, _g_t, _g_v)[:, None]\n")
blok('for ad in [e for e in ("kanca_yanki", "marka", "sokak"', ") if e in etiketler]:",
     'for ad in [e for e in ("siluet", "jen_yakin", "y_kayit", "y_dogus", "kart_yanki", "y_bolunmus", "y_rezonans", "y_kayip", "keles", "magnum", "sniper",\n'
     '                          "balta", "varil", "bomba_hava", "suru_kosu", "karartma", "golge", "boss_ad", "boss_soz", "boss_kukreme", "y_boss", "suru_yavas",\n'
     '                          "kart8", "baslik", "marka"')
io.open(os.path.join(burasi, "fragman_surum11.py"), "w", encoding="utf-8", newline="\n").write(s)
print("yazildi fragman_surum11.py", len(s))
