# -*- coding: utf-8 -*-
# 03.12: fragman_surum9.py (2. tur) -> fragman_surum10.py (45 sn, logo sonda, Yanki ile giris). Kesitler kurgu10_blok.txt, muzik ses10_bas.txt +
# ses10_son.txt; boss / dusus / son mermi / kesme darbeleri / baslik bloklari 9. surumden. Her calismada fragman_surum9.py'den bastan uretir.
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
degis('KARE = os.path.join(OUT9, "fragman_kare9")', 'KARE = os.path.join(OUT9, "fragman_kare10")')
degis('ESKI_KARE = os.path.join(OUT8, "fragman_kare7")', 'ESKI_KARE = os.path.join(OUT9, "fragman_kare9")')
degis('os.path.join(OUT9, "kontak9.jpg")', 'os.path.join(OUT9, "kontak10.jpg")', 2)
degis('os.path.join(OUT9, "ornek9.jpg")', 'os.path.join(OUT9, "ornek10.jpg")', 2)
degis('sesyol = os.path.join(OUT9, "fragman9_ses.wav")', 'sesyol = os.path.join(OUT9, "fragman10_ses.wav")')
# kaynak karesine gore siyah seviyesi: logo videosu beyaz parlamadan ~52. kareye kadar gri zeminle iniyor, sonda karanliktan acilsin
degis('    if sh.get("kar"):\n        a = kar_kati(',
      '    if sh.get("siyah"):                                          # logonun gri zemini karanliktan acilsin\n'
      '        b_ = float(np.interp(sh["konum"][j], [p[0] for p in sh["siyah"]], [p[1] for p in sh["siyah"]]))\n'
      '        if b_ > 0:\n            a = np.clip((a - b_) / (1.0 - b_), 0.0, None)\n'
      '    if sh.get("kar"):\n        a = kar_kati(')
# kesit listesi
blok("# --- 0) kanca: yanki jeneratorun yaninda", 'SON_KAYIT(3.2, "son_kayit")\n', oku("kurgu10_blok.txt"), son_dahil=True)
# kalp: yalniz devden bossa
blok("KALP = []\n", "KALP_ARR = np.array(KALP)",
     'KALP = []\n_tt = T0["dev_simsek"] + 0.15; _ara = 0.5                      # 10. surum: devden bossa hizlanan kalp\n'
     'while _tt < T0["boss_ad"] - 0.1:\n    KALP.append(_tt); _tt += _ara; _ara = max(0.35, _ara * 0.85)\n')
# zaman isaretleri
blok('T_kanca = T["kanca_yanki"]; T_marka', "\n\n\ndef kesit_olay",
     'T_kanca = T["kanca_yanki"]; T_bl = T["y_bolunmus"]; T_mont = T["keles_yavas"]; T_yy = T["y_yanyana"]; T_sk = T["suru_kosu"]\n'
     'T_sg = T["sehir_genis"]; T_kart4 = T["dev_simsek"]; T_boss = T["boss_oncesi"]; T_drop = T["suru_yavas"]; T_kil = T["kart8"]\n'
     'T_sessiz = T["sessizlik"]; T_baslik = T["baslik"]; T_kuzey = T["kuzey_hatti"]; T_ks = T["kuzey_sonrasi"]; T_marka = T["marka"]; T_son = sure_toplam')
blok('print("isaretler: marka', "\n\nD1, F1n",
     'print("isaretler: kanca %.1f bolunmus %.1f montaj %.1f yanki %.1f suru %.1f sehir %.1f boss %.1f dusus %.1f sonmermi %.1f baslik %.1f kuzey %.1f logo %.1f son %.1f"\n'
     '      % (T_kanca, T_bl, T_mont, T_yy, T_sk, T_sg, T_boss, T_drop, T_kil, T_baslik, T_kuzey, T_marka, T_son))')
# muzik: kanca .. Sehir yeni; boss blogu 9. surumden (bas: ad karti, son: dusus), yankinin bossa atisi yok
blok('SESSIZ_SEHIR = (T["sehir_genis"]', "# --- 6) boss:", oku("ses10_bas.txt"))
degis('T_bv = T["boss_vurus"]', 'T_bv = T["boss_ad"]')
degis('ekle(kuru, vurus(1.2), T_darbe); duck_zaman.append((T_darbe, 1.0))', 'T_darbe = max(T_darbe, T_bv)\nekle(kuru, vurus(1.2), T_darbe); duck_zaman.append((T_darbe, 1.0))')
blok('T_kes = T["y_boss"]', "\n", 'T_kes = T["suru_yavas"]                                         # 10. surum: boss sesleri suruye kadar')
blok("# yanki bossa ates eder: kick + trampet", "# --- 7) dusus", "")
degis('T_bs = T["kuzey_oncesi"] + 0.5', 'T_bs = T_kuzey + 0.3')
blok("# --- 10) KUZEY HATTI (9. surum)", "# --- ducking", oku("ses10_son.txt"))
# miks: marka (sonda) + son mermi kendi sesleriyle; fener sessizligi ve sehir karartmasi yok
degis('(T["kil_ates"], T_sessiz)', '(T["kil_ucus"], T_sessiz)')
blok("# fenerde hamleden sonra karanlik", "bed *= duck[:, None]", "")
degis("kuru[i0:i0 + len(mix_sessiz)] *= mix_sessiz[:, None]; kuru[i0 + len(mix_sessiz):i1] = 0\n", "")
degis("islak[i0:i0 + len(mix_sessiz)] *= mix_sessiz[:, None]; islak[i0 + len(mix_sessiz):i1] *= 0.04\n", "")
blok("# 5. surum: Yanki perdesi", "p99 = float(",
     "# 10. surum: kanca + Yanki mekanigi (arpej / parilti perdesi) ~3.5 dB yukari; baslik -2 dB; KUZEY -2.5 dB; lamba sonunca yalniz ruzgar\n"
     "i0, i1 = int(T_kanca * SR), int(T_mont * SR); r_ = int(0.25 * SR)\n"
     "kz = np.ones(N); kz[i0:i1] = 1.5; kz[i1:i1 + r_] = np.linspace(1.5, 1.0, r_)\n"
     "mix *= kz[:, None]\n"
     "for a0, b0, g0 in ((T_baslik, T_kuzey, 0.8), (T_kuzey, T_marka, 0.75)):\n"
     "    i0, i1 = int(a0 * SR), int(b0 * SR); r_ = int(0.25 * SR)\n"
     "    kz = np.ones(N); kz[i0:i1] = g0; kz[i0 - r_:i0] = np.linspace(kz[i0 - r_], g0, r_); kz[i1:i1 + r_] = np.linspace(g0, 1.0, r_)\n"
     "    mix *= kz[:, None]\n"
     "i0, i1 = int((T_lamba + 0.25) * SR), int(T_marka * SR); r_ = int(0.3 * SR)\n"
     "if i1 > i0 + r_:\n"
     "    mix[i0:i0 + r_] *= np.linspace(1.0, 0.6, r_)[:, None]; mix[i0 + r_:i1] *= 0.6\n")
blok('for ad in [e for e in ("kanca_yanki", "marka", "sokak"', ") if e in etiketler]:",
     'for ad in [e for e in ("kanca_yanki", "y_bolunmus", "keles_yavas", "keles", "keles_sekme", "ikmal_etiket", "balta", "y_yanyana", "suru_kosu",\n'
     '                          "sehir_genis", "boss_ad", "boss_soz", "boss_kukreme", "suru_yavas", "kart8", "baslik", "kuzey_hatti", "marka"')
io.open(os.path.join(burasi, "fragman_surum10.py"), "w", encoding="utf-8", newline="\n").write(s)
print("yazildi fragman_surum10.py", len(s))
