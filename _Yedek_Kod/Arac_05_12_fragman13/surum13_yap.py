# -*- coding: utf-8 -*-
# 05.12: Arac_03_12_fragman9\fragman_surum9.py -> fragman_surum13.py (~84 sn, TAMAMEN INGILIZCE). 12. surumun miks yamalari (efekt ayri yolda,
# muzik efektin altinda kisilir, boss sozunde muzik kisilir) + 12en'in Ingilizce ust yazilari; kesitler kurgu13_blok.txt, muzik ses13_bas.txt
# (bu klasor) + 9'daki ses11_son.txt / ses12_miks.txt / ses12_olcum.txt. Kaynaklar oyun -dil en ile yeniden cekildi: E:\ptz_out\fragman13.
# Her calismada bastan uretir. python surum13_yap.py
import os, io
burasi = os.path.dirname(os.path.abspath(__file__))
F9 = os.path.join(burasi, "..", "Arac_03_12_fragman9")
s = io.open(os.path.join(F9, "fragman_surum9.py"), encoding="utf-8").read()


def oku(ad, klasor=None):
    return io.open(os.path.join(klasor or burasi, ad), encoding="utf-8").read()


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


# ---------------- cikti yollari (ornek: ustte 12en, altta 13)
degis('OUT9 = r"E:\\ptz_out\\fragman9"\n', 'OUT9 = r"E:\\ptz_out\\fragman9"\nOUT13 = r"E:\\ptz_out\\fragman13"                  # 13. surum: Ingilizce cekimler\n')
degis('KARE = os.path.join(OUT9, "fragman_kare9")', 'KARE = os.path.join(OUT13, "fragman_kare13")')
degis('ESKI_KARE = os.path.join(OUT8, "fragman_kare7")', 'ESKI_KARE = os.path.join(OUT9, "fragman_kare12en")')
degis('os.path.join(OUT9, "kontak9.jpg")', 'os.path.join(OUT13, "kontak13.jpg")', 2)
degis('os.path.join(OUT9, "ornek9.jpg")', 'os.path.join(OUT13, "ornek13.jpg")', 2)
degis('sesyol = os.path.join(OUT9, "fragman9_ses.wav")', 'sesyol = os.path.join(OUT13, "fragman13_ses.wav")')
# ---------------- kaynaklar: Ingilizce yeniden cekim (his9 ve his9b ayni cekim: yeni his9 = his9b duzeni)
degis('MRK = r"E:\\ptz_out\\marka\\video"', 'MRK = os.path.join(OUT13, "marka")')
degis('KIL = r"E:\\ptz_out\\sonmermi\\video5_Ak47_kafa"', 'KIL = os.path.join(OUT13, "sonmermi")')
degis('Y7 = os.path.join(OUT7, "yanki7f")', 'Y7 = os.path.join(OUT13, "yanki7f")')
for ad, eski in (("S6", 'os.path.join(OUT7, "sehir6")'), ("YK2", 'os.path.join(OUT7, "yeni_k2")'), ("Y7B", 'os.path.join(OUT7, "yanki7boss")'),
                 ("SN8", 'os.path.join(OUT8, "sinema8b")'), ("Y8", 'os.path.join(OUT8, "yanki8")'), ("H8", 'os.path.join(OUT8, "his8")'),
                 ("S8", 'os.path.join(OUT8, "sniper8")'), ("B8", 'os.path.join(OUT8, "boss8")'), ("H9", 'os.path.join(OUT9, "his9")'),
                 ("H9B", 'os.path.join(OUT9, "his9b")'), ("H9C", 'os.path.join(OUT9, "his9c")')):
    yeni = {"H9B": "his9"}.get(ad, eski.split('"')[1])
    degis("%s = %s" % (ad, eski), '%s = os.path.join(OUT13, "%s")' % (ad, yeni))
# ---------------- boss sozu Ingilizce (oyunun kendi Ingilizce sozu; cekimde de -dil en ile o caliyor)
degis('open(os.path.join(BOSS_SES, "boss_soz_zarf.txt"))', 'open(os.path.join(BOSS_SES, "boss_soz_en_zarf.txt"))')
degis('wav(os.path.join(BOSS_SES, "boss_soz.wav"))', 'wav(os.path.join(BOSS_SES, "boss_soz_en.wav"))')
# ---------------- ust yazilar Ingilizce (12en ile ayni)
degis('"KAYIT", f1,', '"REC", f1,')
degis('"DALGA 1", f2,', '"WAVE 1", f2,')
degis('"OYNAT", f1,', '"PLAY", f1,')
degis('"DALGA 1 KAYDI  ·  YANKI"', '"WAVE 1 REPLAY  ·  ECHO"')
degis('"GERİ SAR"', '"REWIND"')
degis('"DALGA 1  ·  SEN"', '"WAVE 1  ·  YOU"')
degis('"DALGA 2  ·  YANKIN"', '"WAVE 2  ·  YOUR ECHO"')
degis('"BÖLGEYİ KORU."', '"HOLD THE ZONE."')
# ---------------- kaynak karesine gore siyah seviyesi (logonun gri zemini) - 12'den
degis('    if sh.get("kar"):\n        a = kar_kati(',
      '    if sh.get("siyah"):                                          # logonun gri zemini karanliktan acilsin\n'
      '        b_ = float(np.interp(sh["konum"][j], [p[0] for p in sh["siyah"]], [p[1] for p in sh["siyah"]]))\n'
      '        if b_ > 0:\n            a = np.clip((a - b_) / (1.0 - b_), 0.0, None)\n'
      '    if sh.get("kar"):\n        a = kar_kati(')
# ---------------- kesit listesi
blok("# --- 0) kanca: yanki jeneratorun yaninda", 'SON_KAYIT(3.2, "son_kayit")\n', oku("kurgu13_blok.txt"), son_dahil=True)
# kalp: aciliste yavas (siluet -> fener), golgeden bossa hizlanir; nabiz_degeri sirali dizi bekler
blok("KALP = []\n", "KALP_ARR = np.array(KALP)",
     'KALP = []\n_tt = T0["siluet"] + 0.2                                          # 13: soguk aciliste yavas kalp\n'
     'while _tt < T0["fener_son"] - 0.1:\n    KALP.append(_tt); _tt += 0.95\n'
     '_tt = T0["golge"] + 0.2; _ara = 0.6                             # 13: golgeden bossa hizlanan kalp\n'
     'while _tt < T0["boss_oncesi"] - 0.1:\n    KALP.append(_tt); _tt += _ara; _ara = max(0.38, _ara * 0.88)\n'
     'KALP.sort()\n')
# zaman isaretleri
blok('T_kanca = T["kanca_yanki"]; T_marka', "\n\n\ndef kesit_olay",
     'T_boss = T["boss_oncesi"]; T_drop = T["suru_yavas"]; T_kil = T["kart8"]; T_sessiz = T["sessizlik"]; T_baslik = T["baslik"]\n'
     'T_marka = T["marka"]; T_son = sure_toplam')
blok('print("isaretler: marka', "\n\nD1, F1n",
     'print("isaretler: giris %.1f jenerator %.1f kayit %.1f dogus %.1f echo_karti %.1f bolunmus %.1f mekanik %.1f balta %.1f kabus %.1f sehir %.1f boss %.1f dusus %.1f sonmermi %.1f baslik %.1f logo %.1f son %.1f"\n'
     '      % (T["sokak"], T["jen_yakin"], T["y_kayit"], T["y_dogus"], T["kart_yanki"], T["y_bolunmus"], T["keles"], T["balta"], T["suru_kosu"], T["sehir_genis"],\n'
     '         T_boss, T_drop, T_kil, T_baslik, T_marka, T_son))')
# muzik: giris .. Sehir yeni (ses13_bas); boss blogu 9. surumden (darbe kesitinden: boss_vurus korunur)
blok('SESSIZ_SEHIR = (T["sehir_genis"]', "# --- 6) boss:", oku("ses13_bas.txt"))
degis('ekle(kuru, vurus(1.2), T_darbe); duck_zaman.append((T_darbe, 1.0))', 'T_darbe = max(T_darbe, T_bv)\nekle(kuru, vurus(1.2), T_darbe); duck_zaman.append((T_darbe, 1.0))')
degis('T_bs = T["kuzey_oncesi"] + 0.5', 'T_bs = T_marka + 0.2')
# 13: boss sesleri darbe kesitinden (boss_vurus) basliyor; 5.4 sn'lik gumleme / yukselis / darbe sozun altina uzaniyor, whisper turbo
#   "Quarantine"i "Call game" duydu -> sozden once biten seslerin hepsi soz baslamadan kesilir (12'de T_bv ad karti oldugu icin bu sesler hic yoktu)
degis('if ad in ("boss_geliyor", "boss_vurgu") and tz < T_soz else',
      'if ad in ("boss_geliyor", "boss_vurgu", "boss_gumleme", "boss_yukselis", "boss_darbe") and tz < T_soz else')
# soz kisma penceresi kukremenin ilk anini yutmasin (12'den)
degis('soz_kapi = (T_soz + 0.05, min(T_soz + soz_sure + 0.15, T_kes))',
      'soz_kapi = (T_soz + 0.05, min(T_soz + soz_sure + 0.15, T_kes, T["boss_kukreme"] - 0.15))')
blok("# --- 10) KUZEY HATTI (9. surum)", "# --- ducking", oku("ses11_son.txt", F9))
# miks: son mermi atissiz baslar (kil_ucus); fener sessizligi ve sehir karartmasi yok (12'den)
degis('(T["kil_ates"], T_sessiz)', '(T["kil_ucus"], T_sessiz)')
blok("# fenerde hamleden sonra karanlik", "bed *= duck[:, None]", "")
degis("kuru[i0:i0 + len(mix_sessiz)] *= mix_sessiz[:, None]; kuru[i0 + len(mix_sessiz):i1] = 0\n", "")
degis("islak[i0:i0 + len(mix_sessiz)] *= mix_sessiz[:, None]; islak[i0 + len(mix_sessiz):i1] *= 0.04\n", "")
blok("# 5. surum: Yanki perdesi", "p99 = float(",
     "# 11-13: tek kazanc egrisi: giris ~2 dB, Yanki perdesi (kayit -> kayip) ~3 dB yukari, yankinin bossa atisi ve baslik -2 dB, logo normal\n"
     "_g_t = [0.0, T['y_kayit'] - 0.2, T['y_kayit'], T['keles'], T['keles'] + 0.3, T['y_boss'] - 0.15, T['y_boss'], T_drop - 0.1, T_drop + 0.15,\n"
     "        T_baslik - 0.25, T_baslik, T_marka, T_marka + 0.25, T_son + 1.0]\n"
     "_g_v = [1.25, 1.25, 1.4, 1.4, 1.0, 1.0, 0.8, 0.8, 1.0, 1.0, 0.8, 0.8, 1.0, 1.0]\n"
     "mix *= np.interp(np.arange(N) / SR, _g_t, _g_v)[:, None]\n")
blok('for ad in [e for e in ("kanca_yanki", "marka", "sokak"', ") if e in etiketler]:",
     'for ad in [e for e in ("sokak", "siluet", "fener_yuz", "jen_yakin", "y_kayit", "y_dogus", "kart_yanki", "y_bolunmus", "y_teleyakin", "y_rezonans",\n'
     '                          "y_yanyana", "y_kayip", "keles", "keles_sekme", "pompali", "magnum", "sniper", "balta", "varil", "bomba_hava", "ikmal_etiket",\n'
     '                          "seri", "suru_kosu", "sehir_genis", "golge", "bombaci", "dev_simsek", "boss_vurus", "boss_ad", "boss_soz", "boss_kukreme",\n'
     '                          "boss_yuz", "y_boss", "suru_yavas", "kart8", "baslik", "marka"')
# ---------------- 12. surum: efekt / muzik dengesi, boss sozunde muzik kisma (surum12_yap ile ayni)
degis('sfx = np.zeros((N, 2), dtype=np.float32)\nduck_zaman = []\n',
      'sfx = np.zeros((N, 2), dtype=np.float32)\nduck_zaman = []\n'
      'sfx_k = np.zeros((N, 2), dtype=np.float32)                       # 12: kendi sesi olan kaynaklar (logo, son mermi) ayri, degismez\n'
      'destek = np.zeros((N, 2), dtype=np.float32)                      # 12: oldurme / patlama alt gumlemesi (muzikle kisilmaz)\n'
      'soz = np.zeros((N, 2), dtype=np.float32)                         # 12: boss sozu ayri yolda\n'
      'patlama = np.zeros((N, 2), dtype=np.float32)                     # 12: bomba / varil patlamasi ayri yolda\n')
degis('        kanal_ekle(sfx, perde(klip, p) if klip.ndim == 2 else klip, tz, g * SFX, pan)\n',
      '        kanal_ekle(patlama if (tip == "havuz" and ad.startswith("bomba_patlama")) else sfx, perde(klip, p) if klip.ndim == 2 else klip, tz, g * SFX, pan)\n')
degis('SFX = 0.9\n',
      'SFX = 0.9\n'
      'EF_SURUS = 1.6        # efektin yumusak kirpma surusu (11: 2.2), patlama tepesi daha az ezilir\n'
      'EF_KURU = 1.41        # oyun goruntusunde efekt +3 dB\n'
      'EF_KURU_M = 1.78      # mekaniklerde efekt +5 dB\n'
      'EF_YANKI_M = 0.6      # mekaniklerde efektin yankisi -4.5 dB, vurus net duyulsun\n'
      'SC_DERIN = 0.35       # muzik efekt zarfiyla en cok -3.7 dB kisilir\n'
      'MUZIK_M = 0.84        # mekaniklerde muzik -1.5 dB\n'
      'MUZIK_YANKI_M = 0.55  # mekaniklerde muzigin yankisi -5 dB\n'
      'MEK_SEVIYE = 1.7      # mekanik perdesi butun olarak +4.6 dB (normalizasyondan sonra)\n'
      'PATLAMA_SURUS = 1.0   # patlama kendi yolunda, hafif kirpma\n'
      'SOZ_KURU = 0.28       # boss sozunde kuru muzik ve boss sesleri -11 dB (12: 0.45; 13 mikste "Quarantine" ortuluyordu)\n'
      'SOZ_G = 1.19          # 13: boss sozu +1.5 dB\n'
      'PARCA_UST = 3         # ayni karede ayni tur parca sesi (uzuv, et) en cok 3\n'
      'PATLAMA_G = 1.5       # patlamanin kendisi +3.5 dB\n'
      'SEBEKE_G = 0.5        # 13: yeni cekimlerde sebeke cizirtisi / patlagi (5 karede bir) -6 dB, fenerde yuzu ortmesin\n'
      '_parca_say = {}\n')
degis('            if ad in ATLA or ad.startswith("boss_"): continue\n',
      '            if ad in ATLA or ad.startswith("boss_"): continue\n'
      '            if ad.startswith(("uzuv_kopma", "et_dusme", "kafa_patlama")):\n'
      '                _k = (id(sh), pan, kf, ad[:6]); _parca_say[_k] = _parca_say.get(_k, 0) + 1\n'
      '                if _parca_say[_k] > PARCA_UST: continue\n')
degis('            if ad.startswith("bomba_patlama"): g = max(g, 0.9)\n',
      '            if ad.startswith("bomba_patlama"): g = max(g, 0.9) * PATLAMA_G\n'
      '            if ad.startswith("sebeke_"): g *= SEBEKE_G\n')
degis('ekle(sfx, dil, sh["k0"] / FPS, sh.get("wavg", 1.0))', 'ekle(sfx_k, dil, sh["k0"] / FPS, sh.get("wavg", 1.0))')
degis('sfx = (np.tanh(sfx * 2.2) / 2.2).astype(np.float32)\nislak += sfx\n',
      'sfx_k = (np.tanh(sfx_k * 2.2) / 2.2).astype(np.float32)         # logo / son mermi 11. surumdeki gibi\n'
      'islak += sfx_k\n'
      'sfx11 = (np.tanh((sfx + patlama) * 2.2) / 2.2).astype(np.float32)   # olcum icin 11. surum hali\n'
      'sfx = (np.tanh(sfx * EF_SURUS) / EF_SURUS + np.tanh(patlama * PATLAMA_SURUS) / PATLAMA_SURUS).astype(np.float32)\n')
# 13: islenmis soz tek basina whisper turbo'da hatasiz, mikste "Quarantine" -> "Call game": soz +1.5 dB, soz altinda kuru muzik / boss sesleri -11 dB
degis('ekle(kuru, x, T_soz, 1.4)', 'ekle(soz, x, T_soz, 1.4 * SOZ_G)')
degis("mix *= 0.9 / max(p99, 1e-6)\n", "mix *= 0.9 / max(p99, 1e-6)\n" + oku("ses12_olcum.txt", F9))
degis("bed *= duck[:, None]\nislak += bed\n", "bed *= duck[:, None]\n_bed_kopya = bed.copy()\nislak += bed\n")
blok("mix = kuru.astype(np.float64)\n", "i0, i1 = int(T_sessiz * SR)",
     oku("ses12_miks.txt", F9).replace('os.path.join(OUT9, "etiket12.txt")', 'os.path.join(OUT13, "etiket13.txt")'))
# ---------------- 13: yumusak kirpma tepeyi 1.0'a yaklastiriyor, AAC'de gercek tepe +0.9 dBFS cikti: son miks -1.2 dB (tepe ~0.87)
degis('son_n = int(0.6 * SR)\nmix[-son_n:] *= np.linspace(1, 0, son_n)[:, None]\n',
      'son_n = int(0.6 * SR)\nmix[-son_n:] *= np.linspace(1, 0, son_n)[:, None]\n'
      'mix *= 10 ** (-1.2 / 20)                                        # 13: AAC gercek tepe payi\n')
# ---------------- denetim: kesit listesinde Turkce harfli yazi kalmasin
_kurgu = s[s.find("# --- 13. surum (05.12"):s.find("# ================================================================== SES")]
_kalan = [l.strip() for l in _kurgu.splitlines() if not l.lstrip().startswith("#") and any(c in l for c in "ÇĞİÖŞÜçğıöşüÂâ")]
if _kalan:
    raise SystemExit("Turkce yazi kaldi:\n  " + "\n  ".join(_kalan))
if "etiket13.txt" not in s:
    raise SystemExit("etiket13 yolu yok")
io.open(os.path.join(burasi, "fragman_surum13.py"), "w", encoding="utf-8", newline="\n").write(s)
print("yazildi fragman_surum13.py", len(s))
