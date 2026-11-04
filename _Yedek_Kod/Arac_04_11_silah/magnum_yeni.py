# ======================================================================= MAGNUM - parlak nikel, altin defne isleme, ates mavisi, gul agaci
def oluklu_tambur(x, y, z0, z1, r, n=6, derinlik=0.0042, gecis=0.008, faz=0.0, seg=96):
    """tambur govdesi: n dar ve derin oluk (uclari yuvarlak sonumlu). Unity metre."""
    zs = sorted(set([round(z0 + gecis * k / 6, 6) for k in range(7)] + [round(z1 - gecis * k / 6, 6) for k in range(7)] + [round((z0 + z1) / 2, 6)]))
    kesitler = []
    for z in zs:
        e0 = min(1.0, max(0.0, (z - z0) / gecis))
        e1 = min(1.0, max(0.0, (z1 - z) / gecis))
        d = derinlik * (e0 * e0 * (3 - 2 * e0)) * (e1 * e1 * (3 - 2 * e1))
        pts = []
        for j in range(seg):
            a = TAU * j / seg
            oluk = max(0.0, math.cos(n * (a - faz))) ** 4
            rr = r - d * oluk
            pts.append(R(x + rr * math.cos(a), y + rr * math.sin(a), z))
        kesitler.append(pts)
    return loft(kesitler, True)


def yildiz_plaka(x, y, z, r_dis, r_ic, uc, kalinlik, faz=0.0):
    """tambur arka yuzundeki ejektor yildizi: kok uzayinda z'ye dik ince plaka."""
    profil = []
    for i in range(uc * 2):
        rr = r_dis if i % 2 == 0 else r_ic
        a = TAU * i / (uc * 2) + faz
        profil.append((rr * math.cos(a), rr * math.sin(a)))
    return ekstrude(profil, kalinlik, "y", R(x, y, z), kalinlik * 0.25, 1)


def kenar_yolu(yol_zy, hler, taraf, pay):
    """kabza yolunun on (+1) ya da arka (-1) kenari boyunca noktalar: (z, y) yol, h kesit derinlikleri."""
    sonuc = []
    n = len(yol_zy)
    for i, (z, y) in enumerate(yol_zy):
        a = yol_zy[max(0, i - 1)]
        b = yol_zy[min(n - 1, i + 1)]
        dz, dy = b[0] - a[0], b[1] - a[1]
        L = math.hypot(dz, dy)
        dz, dy = dz / L, dy / L
        # yol yonune dik, ileri (+z) bakan
        nz, ny = -dy, dz
        if nz < 0:
            nz, ny = -nz, -ny
        k = taraf * (hler[i] / 2 - pay)
        sonuc.append((z + nz * k, y + ny * k))
    return sonuc


def magnum():
    x0 = 0.155
    yb = 1.52           # namlu ekseni
    yt, zt = 1.5068, 0.5642   # tambur ekseni / tambur dugum orijini (on yuz)
    mats = [mal_nikel("S_Nikel"),
            mal_isleme("S_IslemeArka", "magnum_madalyon.png", (0.429, 0.482, 1.449, 1.536), taban_turu="nikel"),
            mal_isleme("S_IslemeAlt", "magnum_serit_alt.png", (0.487, 0.574, 1.4425, 1.4665), taban_turu="nikel"),
            mal_isleme("S_IslemeNamlu", "magnum_serit_namlu.png", (0.626, 0.776, yb - 0.0322, yb - 0.0112), taban_turu="nikel"),
            mal_altin("S_Altin"),
            mal_ates_mavisi("S_AtesMavisi"),
            mal_ceviz("S_GulAgaci", acik=(0.13, 0.032, 0.014), koyu=(0.02, 0.005, 0.003), puruz=0.2, figur=0.4, serit_guc=0.75),
            mal_mavi_celik("S_Mavi"),
            mal_metal_parlak("S_Krom", (0.7, 0.7, 0.72)),
            mal_pirinc("S_Pirinc"),
            mal_celik("S_KoyuCelik", (0.06, 0.06, 0.07), 0.4),
            mal_duz("S_Kara", (0.005, 0.005, 0.005), 0.75, 0.0)]
    govde = Parca("mainbody", mats)
    namlu = Parca("barel", mats)
    kabza = Parca("handle", mats)
    horoz = Parca("hammer", mats)
    tetik = Parca("trigger", mats)
    tambur = Parca("chamber", mats)
    yildiz = Parca("popper", mats)
    kol = Parca("slide_open", mats)
    vidalar = Parca("nuts", mats)
    arka_nisan = Parca("aim_back", mats)
    dugme = Parca("button", mats)

    # --- cerceve: arka blok yanlarinda defne celengi madalyonu, alt kayista defne seridi, yuvarlak sirtli ust kemer + altin cizgi
    arka = [(0.425, 1.455), (0.425, 1.49), (0.44, 1.545), (0.47, 1.556), (0.485, 1.556), (0.485, 1.44), (0.47, 1.448), (0.45, 1.44)]
    govde.ekle(yan_profil(arka, x0, 0.034, 0.003, 3), "S_IslemeArka")
    govde.ekle(ust_yuvarlak_yol([(0.026, 0.013, 0.008), (0.026, 0.013, 0.008)], [(x0, 1.5495, 0.478), (x0, 1.5495, 0.582)], 8, 0.0), "S_Nikel")
    govde.ekle(kutu_u((x0, 1.5562, 0.53), (0.0026, 0.0012, 0.092), 0.0004), "S_Altin")
    govde.ekle(kutu_u((x0, 1.455, 0.53), (0.034, 0.03, 0.1), 0.003), "S_IslemeAlt")
    on = [(0.575, 1.44), (0.60, 1.466), (0.612, 1.49), (0.612, 1.54), (0.60, 1.556), (0.575, 1.556)]
    govde.ekle(yan_profil(on, x0, 0.034, 0.003, 3), "S_Nikel")
    govde.ekle(boru((x0, yb, 0.595), (x0, yb, 0.62), 0.017, 32, pah=0.002), "S_Nikel")
    govde.ekle(silindir(R(x0, yb, 0.4846), R(x0, yb, 0.4856), 0.0034, 16), "S_Altin")   # atis pimi yuvasi (tambur acilinca gorunur)
    korkuluk = [(0.46, 1.44), (0.459, 1.418), (0.466, 1.404), (0.48, 1.396), (0.525, 1.396), (0.538, 1.403), (0.546, 1.417), (0.547, 1.44),
                (0.539, 1.44), (0.538, 1.42), (0.532, 1.409), (0.523, 1.404), (0.482, 1.404), (0.472, 1.41), (0.467, 1.421), (0.468, 1.44)]
    govde.ekle(yan_profil(korkuluk, x0, 0.009, 0.0012), "S_Nikel")
    # --- namlu: konik, agzi altin halkali; alt kizak (ejektor kilifi) yanlarinda defne seridi; pencereli havalandirma rayi; altin boncuk
    L = 0.18
    namlu.ekle(tornala([(0.0, 0.0), (0.0145, 0.0), (0.0145, 0.6), (0.0138, 0.94), (0.0128, 0.975), (0.0118, 1.0), (0.0065, 1.0), (0.0065, 0.94), (0.0, 0.94)],
                       R(x0, yb, 0.612), R(x0, yb, 0.612 + L), 32), "S_Nikel")
    namlu.ekle(silindir(R(x0, yb, 0.612 + 0.94 * L + 0.0004), R(x0, yb, 0.612 + L - 0.0006), 0.0063, 16), "S_Kara")
    namlu.ekle(halka_u((x0, yb, 0.612 + L - 0.0005), (0, 0, 1), 0.0093, 0.0011, 28, 6), "S_Altin")
    namlu.ekle(dikdortgen_yol([(0.021, 0.032), (0.021, 0.032), (0.019, 0.028)], [(x0, yb - 0.022, 0.612), (x0, yb - 0.022, 0.73), (x0, yb - 0.021, 0.786)], 0.25), "S_IslemeNamlu")
    namlu.ekle(kutu_u((x0, yb + 0.0198, 0.70), (0.011, 0.0028, 0.176), 0.0008), "S_Nikel")
    for k in range(8):
        z = 0.622 + k * 0.0225
        namlu.ekle(kutu_u((x0, yb + 0.0158, z), (0.0085, 0.006, 0.006), 0.0006), "S_Nikel")
        if k < 7:
            namlu.ekle(kutu_u((x0, yb + 0.0158, z + 0.01125), (0.0072, 0.0055, 0.0165)), "S_Kara")
    namlu.ekle(yan_profil([(0.758, yb + 0.021), (0.789, yb + 0.021), (0.789, yb + 0.033), (0.784, yb + 0.036), (0.776, yb + 0.034)], x0, 0.0036, 0.0005), "S_Nikel")
    namlu.ekle(kure_u((x0, yb + 0.0335, 0.7845), 0.0019, 12, 8), "S_Altin")
    # --- tambur: dar derin oluklar, arka kenarinda altin bilezik, arka / on bos yuvalar (kovanlar ayri dugumlerde)
    tr = 0.0305
    tambur.ekle(tornala([(0.0, 0.0), (0.026, 0.0), (tr, 0.6), (tr, 1.0), (0.0, 1.0)], R(x0, yt, zt - 0.078), R(x0, yt, zt - 0.07), 48), "S_Nikel")
    tambur.ekle(oluklu_tambur(x0, yt, zt - 0.0705, zt - 0.0075, tr, 6, 0.0042, 0.008, TAU / 12), "S_Nikel")
    tambur.ekle(tornala([(0.0, 0.0), (tr, 0.0), (tr, 0.3), (0.026, 1.0), (0.0, 1.0)], R(x0, yt, zt - 0.008), R(x0, yt, zt), 48), "S_Nikel")
    tambur.ekle(halka_u((x0, yt, zt - 0.0738), (0, 0, 1), tr + 0.0001, 0.0009, 72, 6), "S_Altin")
    for k in range(6):
        a = TAU * (k / 6) + TAU / 12
        ck, cky = x0 + 0.0205 * math.cos(a + TAU / 12), yt + 0.0205 * math.sin(a + TAU / 12)
        tambur.ekle(boru((ck, cky, zt - 0.0784), (ck, cky, zt - 0.0779), 0.0054, 18), "S_Kara")   # bos yuva (arka)
        tambur.ekle(boru((ck, cky, zt + 0.0004), (ck, cky, zt - 0.0001), 0.0048, 18), "S_Kara")   # yuva agzi (on)
    tambur.ekle(boru((x0, yt, zt - 0.082), (x0, yt, zt + 0.004), 0.0045, 12), "S_Krom")
    # --- yildiz: ejektor cubugu (nikel) + ates mavisi tirtikli uc + arka yuzde altiköseli yildiz plaka (cubukla birlikte iter)
    yildiz.ekle(boru((x0, yt, zt - 0.005), (x0, yt, zt + 0.13), 0.0042, 14), "S_Nikel")
    yildiz.ekle(boru((x0, yt, zt + 0.128), (x0, yt, zt + 0.145), 0.0055, 16, pah=0.001), "S_AtesMavisi")
    tirtik(yildiz, "S_AtesMavisi", (x0, yt, zt + 0.1365), (0, 0, 1), 0.0055, 0.012, 16, 0.0008, 0.0009)
    yildiz.ekle(yildiz_plaka(x0, yt, zt - 0.0782, 0.0118, 0.0072, 6, 0.0006, TAU / 12), "S_Krom")
    # --- kol (tambur mentesesi)
    kol.ekle(kutu_u((x0 - 0.008, 1.472, 0.581), (0.012, 0.044, 0.012), 0.002), "S_Nikel")
    kol.ekle(boru((x0, yt, zt + 0.003), (x0, yt, zt + 0.022), 0.009, 20, pah=0.001), "S_Nikel")
    # --- horoz: ates mavisi, zarif kavisli; spur ustunde tirtik
    hr = [(0.4303, 1.4731), (0.4443, 1.4731), (0.452, 1.49), (0.4535, 1.508), (0.449, 1.528), (0.44, 1.541), (0.428, 1.548), (0.414, 1.548),
          (0.408, 1.541), (0.416, 1.535), (0.426, 1.53), (0.433, 1.512), (0.432, 1.495), (0.429, 1.484)]
    horoz.ekle(yan_profil(hr, x0, 0.0085, 0.0012), "S_AtesMavisi")
    for zz in (0.4155, 0.4195, 0.4235, 0.4272):
        horoz.ekle(kutu_u((x0, 1.5484, zz), (0.0105, 0.0012, 0.0014), 0.0003), "S_AtesMavisi")
    # --- tetik: altin, genis
    tt = [(0.4986, 1.4607), (0.5066, 1.4607), (0.5095, 1.445), (0.5085, 1.43), (0.5055, 1.418), (0.5005, 1.411), (0.4955, 1.412), (0.4975, 1.425), (0.4985, 1.44)]
    tetik.ekle(yan_profil(tt, x0, 0.0065, 0.0009), "S_Altin")
    # --- arka gez: koyu, iki kanatli centik
    arka_nisan.ekle(kutu_u((x0, 1.5585, 0.458), (0.022, 0.006, 0.016), 0.0015), "S_Mavi")
    for s in (-1, 1):
        arka_nisan.ekle(kutu_u((x0 + s * 0.0062, 1.5635, 0.4525), (0.0068, 0.0055, 0.004), 0.0006), "S_Mavi")
    # --- tambur birakma dugmesi (sol, madalyonun ustunde): ates mavisi, tirtikli
    dugme.ekle(kutu_u((x0 - 0.0185, 1.5395, 0.468), (0.0035, 0.008, 0.018), 0.0015), "S_AtesMavisi")
    for k in range(4):
        dugme.ekle(kutu_u((x0 - 0.0205, 1.5395, 0.4615 + k * 0.0043), (0.0009, 0.0068, 0.0013)), "S_AtesMavisi")
    # --- vidalar: ates mavisi (nikel uzerinde klasik)
    for s in (-1, 1):
        for (zz, yy) in ((0.447, 1.538), (0.585, 1.47), (0.597, 1.528)):
            vidalar.ekle(vida((x0 + s * 0.017, yy, zz), (s, 0, 0), 0.0028, 0.0012), "S_AtesMavisi")
    # --- kabza: gul agaci, on yuzde parmak yuvalari, arkada nikel sirt, altin madalyon, nikel taban + altin kayis halkasi
    yol = [(0.465, 1.455), (0.445, 1.42), (0.418, 1.38), (0.392, 1.34), (0.372, 1.305)]
    hler = [0.032, 0.041, 0.046, 0.047, 0.042]
    kabza.ekle(dikdortgen_yol([(0.03, 0.032), (0.035, 0.041), (0.038, 0.046), (0.039, 0.047), (0.036, 0.042)], [(x0, y, z) for z, y in yol], 0.42, 4), "S_GulAgaci")
    on_kenar = kenar_yolu(yol, hler, 1, 0.0)
    for t in (0.36, 0.56, 0.76):
        i = int(t * (len(on_kenar) - 1))
        f = t * (len(on_kenar) - 1) - i
        z = on_kenar[i][0] + (on_kenar[i + 1][0] - on_kenar[i][0]) * f
        y = on_kenar[i][1] + (on_kenar[i + 1][1] - on_kenar[i][1]) * f
        kabza.ekle(kure(R(x0, y, z), 0.009, 18, 10, (1.95, 0.62, 0.5)), "S_GulAgaci")
    arka_kenar = kenar_yolu(yol, hler, -1, 0.0012)
    kabza.ekle(dikdortgen_yol([(0.013, 0.004)] * len(arka_kenar), [(x0, y, z) for z, y in arka_kenar], 0.35, 3), "S_Nikel")
    for s in (-1, 1):
        kabza.ekle(silindir(R(x0 + s * 0.0185, 1.38, 0.418), R(x0 + s * 0.0199, 1.38, 0.418), 0.0075, 28), "S_Altin")
        kabza.ekle(halka_u((x0 + s * 0.0199, 1.38, 0.418), (1, 0, 0), 0.0064, 0.0008, 28, 6), "S_Altin")
    yon = (0.372 - 0.392, 1.305 - 1.34)
    a1, a2 = uzat((0.372, 1.305), yon, -0.0008), uzat((0.372, 1.305), yon, 0.006)
    kabza.ekle(dikdortgen_yol([(0.0365, 0.0425), (0.034, 0.039)], [(x0, a1[1], a1[0]), (x0, a2[1], a2[0])], 0.4, 4), "S_Nikel")
    kabza.ekle(halka_u((x0, a2[1] - 0.0078, a2[0] - 0.002), (1, 0, 0), 0.0058, 0.0013, 20, 8), "S_Altin")
    kabza.ekle(boru((x0, a2[1] + 0.0005, a2[0] - 0.002), (x0, a2[1] - 0.0024, a2[0] - 0.002), 0.0022, 10), "S_Altin")
    noktalar = {"Namlu": (x0, yb, 0.612 + L)}
    # kovan yuvalari (tambur arka yuzu, kok uzayi): Unity'de en yakin 6 kovan dugumune cocuk olarak takilir
    yuvalar = [(x0 + 0.0205 * math.cos(TAU * k / 6 + TAU / 6), yt + 0.0205 * math.sin(TAU * k / 6 + TAU / 6), zt - 0.0805) for k in range(6)]
    kovan = magnum_kovan("MagnumKovan", mats)
    return {"parcalar": [govde, namlu, kabza, horoz, tetik, tambur, yildiz, kol, vidalar, arka_nisan, dugme, kovan], "malzemeler": mats,
            "noktalar": noktalar, "yeniDugumler": {}, "bos": ["aim_front", "flute"],
            "yerel": ["MagnumKovan"], "yerelOlcek": {},  # kovan cocuk dugume takiliyor (dunya olcegi 1): metre kalsin
            "kovanAtama": {"mesh": "MagnumKovan", "dugumler": ["Magnum_Bos_Kovan", "Magnum_Bos_Kovan2", "Magnum_Bos_Kovan3", "Magnum_Bos_Kovan4", "Magnum_Bos_Kovan5", "Magnum_Bos_Kovan6", "Magnum_Bos_Kovan7", "Magnum_Bos_Kovan8", "Magnum_Bos_Kovan9"], "yuvalar": yuvalar},
            "doku": 2048, "goz": (-0.071, 1.656, -0.263)}


def magnum_kovan(ad, mats):
    """revolver kovani, metre: +y boyunca 0..0.03, r 0.0055 (disa aktarirken dugum olcegine bolunur)."""
    p = Parca(ad, mats)
    p.ekle(tornala([(0.0, 0.0), (0.0062, 0.0), (0.0062, 0.05), (0.0055, 0.1), (0.0055, 0.95), (0.0045, 1.0), (0.0, 1.0)], Vector((0, 0, 0)), Vector((0, 0.03, 0)), 16), "S_Pirinc")
    p.ekle(silindir(Vector((0, -0.0003, 0)), Vector((0, 0.0005, 0)), 0.0022, 10), "S_KoyuCelik")  # kapsul
    return p


