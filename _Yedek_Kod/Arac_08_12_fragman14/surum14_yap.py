# -*- coding: utf-8 -*-
# 08.12: Arac_05_12_fragman13\fragman_surum13.py -> fragman_surum14.py (~87 sn, TAMAMEN INGILIZCE, Fable plani). Kaynaklar 08.12 kaynagindan
# yeniden cekildi (E:\ptz_out\fragman14); kesitler kurgu14_blok.txt. Ses: zombi tur yataklari (C), boss perdesi sessiz (D; zombi / siren /
# helikopter yok, yagmur x0.28), boss darbesinden once 0.40 sn tam sessizlik, bombaci_sersem'de oyunun sersemlik suzgeci.
# Her calismada bastan uretir. python surum14_yap.py
import os, io
burasi = os.path.dirname(os.path.abspath(__file__))
F13 = os.path.join(burasi, "..", "Arac_05_12_fragman13")
s = io.open(os.path.join(F13, "fragman_surum13.py"), encoding="utf-8").read()


def oku(ad, klasor=None):
    return io.open(os.path.join(klasor or burasi, ad), encoding="utf-8").read()


def degis(eski, yeni, say=1):
    global s
    n = s.count(eski)
    if n != say:
        raise SystemExit("bulunamadi (%d): %s" % (n, eski[:100]))
    s = s.replace(eski, yeni)


def blok(bas, son, yeni, son_dahil=False):
    global s
    i = s.find(bas)
    j = s.find(son, i + 1)
    if i < 0 or j < 0 or s.count(bas) != 1:
        raise SystemExit("blok yok: %s .. %s" % (bas[:60], son[:60]))
    if son_dahil:
        j += len(son)
    s = s[:i] + yeni + s[j:]


# ---------------- cikti yollari (ornek: ustte 13, altta 14)
degis('OUT13 = r"E:\\ptz_out\\fragman13"                  # 13. surum: Ingilizce cekimler\n',
      'OUT13 = r"E:\\ptz_out\\fragman13"                  # 13. surum: Ingilizce cekimler\n'
      'OUT14 = r"E:\\ptz_out\\fragman14"                  # 14. surum: 08.12 kaynagindan cekimler\n')
degis('KARE = os.path.join(OUT13, "fragman_kare13")', 'KARE = os.path.join(OUT14, "fragman_kare14")')
degis('ESKI_KARE = os.path.join(OUT9, "fragman_kare12en")', 'ESKI_KARE = os.path.join(OUT13, "fragman_kare13")')
degis('os.path.join(OUT13, "kontak13.jpg")', 'os.path.join(OUT14, "kontak14.jpg")', 2)
degis('os.path.join(OUT13, "ornek13.jpg")', 'os.path.join(OUT14, "ornek14.jpg")', 2)
degis('sesyol = os.path.join(OUT13, "fragman13_ses.wav")', 'sesyol = os.path.join(OUT14, "fragman14_ses.wav")')
degis('os.path.join(OUT13, "etiket13.txt")', 'os.path.join(OUT14, "etiket14.txt")')
for ad, say in (("marka", 1), ("sonmermi", 1), ("yanki7f", 1), ("sehir6", 1), ("yeni_k2", 1), ("yanki7boss", 1), ("sinema8b", 1), ("yanki8", 1),
                ("his8", 1), ("sniper8", 1), ("boss8", 1), ("his9", 2), ("his9c", 1)):
    degis('os.path.join(OUT13, "%s")' % ad, 'os.path.join(OUT14, "%s")' % ad, say)
# ---------------- 14: zombi tur dongüleri (Resources/ZombiSes/<tur>) ses yollarina
degis('def ses(ad):\n',
      'for dd, _, fs in os.walk(os.path.join(P, "Assets", "Resources", "ZombiSes")):     # 14: zombi tur donguleri (C)\n'
      '    for f in fs:\n'
      '        if f.lower().endswith(".wav"):\n'
      '            ses_yollari.setdefault(os.path.splitext(f)[0], os.path.join(dd, f))\n\n\n'
      'def ses(ad):\n')
# ---------------- kesit listesi
blok("# --- 13. surum (05.12, ~84 sn", 'SIYAH(0.5, "son")\n', oku("kurgu14_blok.txt"), son_dahil=True)
degis('_tt = T0["golge"] + 0.2; _ara = 0.6', '_tt = T0["golge_fener"] + 0.2; _ara = 0.6')
# ---------------- 14: boss perdesinde (darbe -> kukremenin sonu) zombi / siren / helikopter yok (oyunda da yok, D)
degis('            if ad in ATLA or ad.startswith("boss_"): continue\n',
      '            if ad in ATLA or ad.startswith("boss_"): continue\n'
      '            if sh.get("etiket", "").startswith("boss_") and any(k_ in ad.lower() for k_ in ("zombi", "normal", "ghost", "siren", "heli", "inleme", "scream", "steps", "pervane")): continue\n')
# ---------------- muzik / ses: golge -> golge_fener (fener sesi olaydan geliyor, elle eklenen ikinci kopya cikar)
degis('T_gl = T["golge"]', 'T_gl = T["golge_fener"]')
degis('oyun_sesi("fener_ac", T_gl + 5 / FPS, 0.65)\n', '')
degis('etiketler["golge"].get("darbe_j", 0)', 'etiketler["golge_fener"].get("darbe_j", 0)')
# siluet: tek "Normal" yerine gorunen turler (izci + parazitin kendi sesi)
degis('oyun_sesi("Normal", T_sil + 0.1, 0.5, p=0.85, kes_sn=S_("siluet") + 0.3)\n',
      'oyun_sesi("Normal", T_sil + 0.1, 0.3, p=0.85, kes_sn=S_("siluet") + 0.3)          # 14: parazitler kendi sesinde\n')
degis('# --- 6) boss: oyunun kendi sinematik sesleri', oku("ses14_ek.txt") + '\n# --- 6) boss: oyunun kendi sinematik sesleri')
# magnum kesiti cevirmeden sonra kafa vurusunun hemen onunden baslayabiliyor: oldurme gumlemesi kesitin kendi karesinden
degis('T["magnum"] + 45 / FPS', 'T["magnum"] + MAGNUM_OLDUR / FPS')
# 14 (Fable): son mermi kesitinde arka plandaki Turkce "FIRIN" tabelasi; kadraj daralinca mermi / kafa kesiliyordu: yalniz tabela bolgesi
#     kare kare izlenen yumusak kenarli bulaniklikla okunmaz olur (bulanik=[(kaynak kare, merkez x, merkez y), ..], boy=(gen, yuk) oransal)
degis('        if sh.get("kirp"):\n            x0, y0, x1, y1 = sh["kirp"]\n',
      '        if sh.get("bulanik"):\n'
      '            a = tabela_bulanik(a, sh["bulanik"], pos, sh.get("bulanik_boy", (0.10, 0.08)))\n'
      '        if sh.get("kirp"):\n            x0, y0, x1, y1 = sh["kirp"]\n')
degis('def kare_uret(sh, j):\n',
      'def tabela_bulanik(a, izler, pos, boy, r=18):\n'
      '    ks = [p[0] for p in izler]\n'
      '    if pos < ks[0] - 3 or pos > ks[-1] + 3:\n'
      '        return a\n'
      '    cx = float(np.interp(pos, ks, [p[1] for p in izler])); cy = float(np.interp(pos, ks, [p[2] for p in izler]))\n'
      '    hh, ww = a.shape[0], a.shape[1]\n'
      '    im = Image.fromarray(np.clip(a * 255, 0, 255).astype(np.uint8))\n'
      '    b = np.asarray(im.filter(ImageFilter.GaussianBlur(r)), np.float32) / 255.0\n'
      '    m = Image.new("L", (ww, hh), 0)\n'
      '    ImageDraw.Draw(m).rectangle([int((cx - boy[0] / 2) * ww), int((cy - boy[1] / 2) * hh), int((cx + boy[0] / 2) * ww), int((cy + boy[1] / 2) * hh)], fill=255)\n'
      '    mm = np.asarray(m.filter(ImageFilter.GaussianBlur(int(0.012 * ww))), np.float32)[..., None] / 255.0\n'
      '    return a * (1 - mm) + b * mm\n\n\n'
      'def kare_uret(sh, j):\n')
# 14: patlamanin parlak bulutunda amber alt yazi kayboluyordu (bombaci_sersem): kesite ozel yumusak koyu zemin (alt_zemin = koyuluk)
degis('def altyazi(a, parcalar, t, px=50, bosluk=9, y=None):\n    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).convert("RGBA")\n    f = font(px)\n    d0 = ImageDraw.Draw(im)\n'
      '    genis = [sum(d0.textlength(c, font=f) for c in m) + bosluk * (len(m) - 1) for m, _, _ in parcalar]\n'
      '    bosl = d0.textlength(" ", font=f) + bosluk\n'
      '    x = W / 2 - (sum(genis) + bosl * (len(parcalar) - 1)) / 2\n'
      '    y = H - BAR - 58 if y is None else y\n',
      'def altyazi(a, parcalar, t, px=50, bosluk=9, y=None, zemin=0.0):\n    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).convert("RGBA")\n    f = font(px)\n    d0 = ImageDraw.Draw(im)\n'
      '    genis = [sum(d0.textlength(c, font=f) for c in m) + bosluk * (len(m) - 1) for m, _, _ in parcalar]\n'
      '    bosl = d0.textlength(" ", font=f) + bosluk\n'
      '    x = W / 2 - (sum(genis) + bosl * (len(parcalar) - 1)) / 2\n'
      '    y = H - BAR - 58 if y is None else y\n'
      '    if zemin > 0 and t >= parcalar[0][1]:\n'
      '        top = sum(genis) + bosl * (len(parcalar) - 1)\n'
      '        z = Image.new("L", (W, H), 0)\n'
      '        ImageDraw.Draw(z).rectangle([int(x - 60), int(y - px * 0.95), int(x + top + 60), int(y + px * 0.35)], fill=int(255 * min(1.0, zemin) * ease_out((t - parcalar[0][1]) / 0.25)))\n'
      '        z = z.filter(ImageFilter.GaussianBlur(28))\n'
      '        siyah = Image.new("RGBA", (W, H), (0, 0, 0, 255)); siyah.putalpha(z)\n'
      '        im.alpha_composite(siyah)\n')
degis('        a = altyazi(a, sh["alt"], t, y=sh.get("alt_y"))', '        a = altyazi(a, sh["alt"], t, y=sh.get("alt_y"), zemin=sh.get("alt_zemin", 0.0))')
# 14 (Fable): baslik kartindaki "HOLD THE ZONE." satiri cikar (kullanici 07.12'de bu ifadeyi oyundan kaldirtti); amber cizgi kalir
degis('        im.alpha_composite(yazi_kati("HOLD THE ZONE.", 44, BEYAZ, 10 + 20 * (1 - u3), H / 2 + 240, u3, 0.2))\n', '')
# 09.12 ogleden sonra: magnum cevirme sesi fragmanin en yuksek ani oluyordu (rms -7.9, pompali atisi -8.4): inceleme kesitlerinde oyun sesleri -6 dB
degis('            if ad.startswith("sebeke_"): g *= SEBEKE_G\n',
      '            if ad.startswith("sebeke_"): g *= SEBEKE_G\n'
      '            if sh.get("etiket", "") in ("magnum_cevir", "sniper_ayar"): g *= INCELE_G\n')
degis('SFX = 0.9\n', 'SFX = 0.9\nINCELE_G = float(os.environ.get("INCELE_G", "1.0"))   # 09.12: inceleme kesitlerinde oyun sesi kazanci (Fable olcum kurali)\n_olay_kayit = []\n')
# 09.12 (Fable): olay basina tek basina duzey (kazanclariyla): OLAY_OLC=1 ile her olayin son miksteki en yuksek 0.4 sn rms'i yazilir
degis('        kanal_ekle(patlama if (tip == "havuz" and ad.startswith("bomba_patlama")) else sfx, perde(klip, p) if klip.ndim == 2 else klip, tz, g * SFX, pan)\n',
      '        _olay_kayit.append((sh.get("etiket", ""), tip, ad if tip in ("havuz", "ates") else tip, tz, perde(klip, p) if klip.ndim == 2 else klip, g * SFX))\n'
      '        kanal_ekle(patlama if (tip == "havuz" and ad.startswith("bomba_patlama")) else sfx, perde(klip, p) if klip.ndim == 2 else klip, tz, g * SFX, pan)\n')
degis('_k11 = _gc * _f11; _k12 = _gc * _f12 * _mek\n',
      '_k11 = _gc * _f11; _k12 = _gc * _f12 * _mek\n'
      'if os.environ.get("OLAY_OLC"):\n'
      '    _son = 10 ** (-1.2 / 20); _w = int(0.4 * SR)\n'
      '    def _olc(y, tz):\n'
      '        i0 = int(tz * SR); y = y if y.ndim == 1 else y.mean(axis=1); n = min(len(y), N - i0)\n'
      '        if n <= 0: return -120.0\n'
      '        z = y[:n] * Gd[i0:i0 + n] * _k12[i0:i0 + n] * _son\n'
      '        if n < _w: return 20 * np.log10(np.sqrt(np.mean(z ** 2)) + 1e-12)\n'
      '        return 10 * np.log10(np.convolve(z ** 2, np.ones(_w) / _w, mode="valid").max() + 1e-12)\n'
      '    for et_, tip_, ad_, tz_, y_, g_ in _olay_kayit:\n'
      '        print("OLAY %-15s %-6s %-28s %6.2f %6.1f dB" % (et_, tip_, ad_, tz_, _olc(y_ * g_, tz_)))\n')
# boss sesleri yalniz darbe kesiminden sonra (onceki 0.3 sn sessizlige dusuyordu); darbe kesimde
degis('        if tz < T_bv - 0.3 or tz > T_kes - 0.2:\n', '        if tz < T_bv - 0.01 or tz > T_kes - 0.2:\n')
degis('T_darbe = max(T_darbe, T_bv)\nekle(kuru, vurus(1.2), T_darbe)', 'T_darbe = T_bv                                                  # 14: darbe kesimle ayni karede\nekle(kuru, vurus(1.2), T_darbe)')
# ---------------- 14: sessizlik kapisi + sersemlik suzgeci
degis('# --- reverb ve miks\n', oku("ses14_kapi.txt") + '\n# --- reverb ve miks\n')
degis('i0, i1 = int(T_sessiz * SR), int(T_baslik * SR)\n',
      'mix *= _kapi[:, None]                                           # 14: on-boss sessizliginde yanki kuyruklari da susar\n'
      'SERSEM_SUZ(mix)\n'
      'i0, i1 = int(T_sessiz * SR), int(T_baslik * SR)\n')
degis('"seri", "suru_kosu", "sehir_genis", "golge", "bombaci", "dev_simsek",', '"seri", "suru_kosu", "sehir_genis", "golge_fener", "bombaci_sersem", "dev_simsek",')
degis('rms = 20 * np.log10(np.sqrt(np.mean(mix ** 2)) + 1e-9)\n',
      'rms = 20 * np.log10(np.sqrt(np.mean(mix ** 2)) + 1e-9)\n'
      '_a, _b = int((T_bv - 0.30) * SR), int(T_bv * SR)\n'
      'print("SESSIZLIK KAPISI: boss oncesi son 0.30 sn rms %.1f dBFS (<= -45)" % (20 * np.log10(np.sqrt(np.mean(mix[_a:_b] ** 2)) + 1e-12)))\n')
# ---------------- denetim: kesit listesinde Turkce harfli yazi kalmasin
_kurgu = s[s.find("# --- 14. surum (08.12"):s.find("# ================================================================== SES")]
if not _kurgu:
    raise SystemExit("kurgu bolgesi bulunamadi")
_kalan = [l.strip() for l in _kurgu.splitlines() if not l.lstrip().startswith("#") and any(c in l for c in "ÇĞİÖŞÜçğıöşüÂâ")]
if _kalan:
    raise SystemExit("Turkce yazi kaldi:\n  " + "\n  ".join(_kalan))
for yasak in ('"fragman13_ses.wav"', '"etiket13.txt"', 'fragman_kare13")\nESKI'):
    if yasak in s:
        raise SystemExit("13 yolu kaldi: " + yasak)
io.open(os.path.join(burasi, "fragman_surum14.py"), "w", encoding="utf-8", newline="\n").write(s)
print("yazildi fragman_surum14.py", len(s))
