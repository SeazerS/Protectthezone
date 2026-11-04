# ======================================================================= POMPALI (kisa namlulu cift kirma) - renkli sertlestirme, gul isleme, sam isi namlu
def ust_profil(profil_xz, y_merkez, kalinlik, pah=0.0, pah_seg=2):
    """Unity ust gorunus profili [(x, z)] y boyunca ekstrude (ust mandal gibi yatay parcalar)."""
    return ekstrude(profil_xz, kalinlik, "z", R(0, y_merkez, 0), pah, pah_seg)


def pompali():
    xs, xd = 0.1148, 0.1505        # sol / sag namlu eksenleri
    x0 = (xs + xd) / 2
    yb = 1.470
    mats = [mal_renk_sertlestirme("S_Sertlestirme"),
            mal_isleme("S_IslemeYan", "pompali_yan.png", (0.648, 0.742, 1.438, 1.473), taban_turu="sertlestirme"),
            mal_sam("S_Sam"),
            mal_mavi_celik("S_Mavi"),
            mal_altin("S_Altin"),
            mal_ceviz("S_CevizKabza", acik=(0.15, 0.06, 0.022), dama=(0.53, 0.665, 1.425, 1.461, 0.0, 0.0, 0.0026, 0.24, 0.6), dama_turu="pul"),
            mal_ceviz("S_CevizKundak", acik=(0.15, 0.06, 0.022), dama=(0.80, 0.925, yb - 0.038, yb - 0.02, 0.0, 0.0, 0.0026), dama_turu="pul"),
            mal_abanoz("S_Abanoz"),
            mal_pirinc("S_Pirinc"),
            mal_duz("S_Kovan", (0.55, 0.09, 0.05), 0.55),
            mal_celik("S_KoyuCelik", (0.12, 0.12, 0.13), 0.4),
            mal_duz("S_Kara", (0.005, 0.005, 0.005), 0.75, 0.0)]
    govde = Parca("handle_low", mats)
    namlular = Parca("barrel_low", mats)
    horoz_sol = Parca("HorozSol", mats)
    horoz_sag = Parca("HorozSag", mats)

    # --- namlular: sam isi celik, agizlari karanlik; ust sirtta altin kakma cizgi ve altin boncuk
    for x in (xs, xd):
        namlular.ekle(tornala([(0.0, 0.0), (0.0145, 0.0), (0.0145, 0.12), (0.0125, 0.16), (0.0115, 0.95), (0.011, 1.0), (0.0, 1.0)], R(x, yb, 0.746), R(x, yb, 1.069), 32), "S_Sam")
        namlular.ekle(boru((x, yb, 1.0683), (x, yb, 1.0697), 0.0082, 16), "S_Kara")
    namlular.ekle(dikdortgen_yol([(0.014, 0.006), (0.0125, 0.0055)], [(x0, yb + 0.0135, 0.75), (x0, yb + 0.012, 1.065)], 0.3), "S_Mavi")
    namlular.ekle(kutu_u((x0, yb + 0.0168, 0.79), (0.0045, 0.0009, 0.075)), "S_Altin")
    namlular.ekle(kure_u((x0, yb + 0.0172, 1.058), 0.0022, 12, 8), "S_Altin")
    namlular.ekle(dikdortgen_yol([(0.012, 0.012), (0.011, 0.011)], [(x0, yb - 0.008, 0.75), (x0, yb - 0.0075, 1.065)], 0.3), "S_Mavi")
    namlular.ekle(kutu_u((x0, yb - 0.026, 0.765), (0.04, 0.028, 0.045), 0.004), "S_Mavi")   # namlu topugu (alt kolda)
    # --- on kundak: ince ceviz, pul tirtikli; arkada sertlestirilmis demir, onde altin cizgi + abanoz uc + altin itme dugmesi
    namlular.ekle(dikdortgen_yol([(0.036, 0.024), (0.038, 0.026)], [(x0, yb - 0.026, 0.775), (x0, yb - 0.027, 0.795)], 0.35, 3), "S_Sertlestirme")
    on_k = [(0.036, 0.024, yb - 0.027, 0.794), (0.038, 0.026, yb - 0.028, 0.83), (0.038, 0.027, yb - 0.0285, 0.89), (0.034, 0.024, yb - 0.027, 0.94)]
    namlular.ekle(dikdortgen_yol([(w, h) for w, h, _, _ in on_k], [(x0, cy, z) for _, _, cy, z in on_k], 0.4, 4), "S_CevizKundak")
    namlular.ekle(dikdortgen_yol([(0.0342, 0.0242), (0.0342, 0.0242)], [(x0, yb - 0.027, 0.9395), (x0, yb - 0.027, 0.9418)], 0.4, 4), "S_Altin")
    namlular.ekle(dikdortgen_yol([(0.034, 0.024), (0.03, 0.02), (0.022, 0.014)], [(x0, yb - 0.027, 0.9415), (x0, yb - 0.027, 0.958), (x0, yb - 0.026, 0.965)], 0.45, 4), "S_Abanoz")
    namlular.ekle(boru((x0, yb - 0.026, 0.9645), (x0, yb - 0.026, 0.9675), 0.003, 14), "S_Altin")
    # --- govde: namlu arkasi (dik kama) tam boy, alt kol namlularin altinda one uzanir; ustte namlu arkasinda iki "cit" kubbesi
    alici = [(0.688, 1.437), (0.698, 1.432), (0.80, 1.432), (0.805, 1.437), (0.805, 1.4505), (0.745, 1.4505), (0.745, 1.478), (0.738, 1.481), (0.70, 1.481), (0.688, 1.474)]
    govde.ekle(yan_profil(alici, x0, 0.05, 0.003, 3), "S_Sertlestirme")
    for x in (xs, xd):
        govde.ekle(tornala([(0.0, 0.0), (0.006, 0.05), (0.0125, 0.3), (0.0158, 0.65), (0.0168, 1.0), (0.0, 1.0)], R(x, yb, 0.718), R(x, yb, 0.745), 32), "S_Sertlestirme")
        govde.ekle(boru((x, yb + 0.011, 0.7315), (x, yb + 0.0152, 0.7285), 0.0022, 12), "S_Altin")   # atis pimi
    # yan kilit plakalari: altin gul isleme (malzeme), arka kuyrugu kabzaya biner
    yan = [(0.645, 1.452), (0.652, 1.44), (0.665, 1.4365), (0.742, 1.4365), (0.742, 1.4745), (0.70, 1.4745), (0.672, 1.471), (0.655, 1.465)]
    for s in (-1, 1):
        govde.ekle(yan_profil(yan, x0 + s * 0.0256, 0.0022, 0.0005), "S_IslemeYan")
        govde.ekle(vida((x0 + s * 0.0268, 1.4405, 0.738), (s, 0, 0), 0.0018, 0.0008), "S_Altin")
        govde.ekle(vida((x0 + s * 0.0268, 1.462, 0.668), (s, 0, 0), 0.0018, 0.0008), "S_Altin")
    # ust kuyruk + kivrik ust mandal (ucu altin)
    govde.ekle(dikdortgen_yol([(0.024, 0.006), (0.02, 0.006), (0.014, 0.005)], [(x0, 1.4795, 0.712), (x0, 1.477, 0.67), (x0, 1.471, 0.64)], 0.4, 3), "S_Sertlestirme")
    kol_profil = [(x0 - 0.004, 0.728), (x0 + 0.004, 0.728), (x0 + 0.005, 0.70), (x0 + 0.012, 0.684), (x0 + 0.021, 0.676), (x0 + 0.023, 0.682), (x0 + 0.016, 0.692), (x0 + 0.0045, 0.704), (x0 - 0.004, 0.71)]
    govde.ekle(ust_profil(kol_profil, 1.4835, 0.004, 0.0008), "S_Sertlestirme")
    govde.ekle(kure(R(x0 + 0.022, 1.4842, 0.679), 0.0045, 16, 10, (1.0, 1.0, 0.75)), "S_Altin")
    # --- tetik korkulugu (mavi celik, kabza altina uzanan kuyruk) + iki altin tetik
    korkuluk = [(0.645, 1.432), (0.645, 1.395), (0.66, 1.385), (0.715, 1.385), (0.73, 1.4), (0.73, 1.432), (0.722, 1.432), (0.722, 1.405), (0.715, 1.393), (0.66, 1.393), (0.653, 1.4), (0.653, 1.432)]
    govde.ekle(yan_profil(korkuluk, x0, 0.009, 0.001), "S_Mavi")
    govde.ekle(dikdortgen_yol([(0.012, 0.003), (0.01, 0.003)], [(x0, 1.429, 0.65), (x0, 1.417, 0.598)], 0.3, 2), "S_Mavi")
    for z in (0.668, 0.69):
        govde.ekle(yan_profil([(z - 0.004, 1.432), (z + 0.004, 1.432), (z + 0.0065, 1.414), (z + 0.004, 1.401), (z - 0.002, 1.398), (z - 0.004, 1.41)], x0, 0.005, 0.0006), "S_Altin")
    # --- kusbasi kabza: ceviz, pul tirtikli; ucunda altin kapak, altinda altin kayis halkasi, yanlarda altin oval
    kb = [(0.70, 1.462, 0.046, 0.05), (0.655, 1.455, 0.044, 0.05), (0.61, 1.444, 0.042, 0.05), (0.565, 1.432, 0.043, 0.052),
          (0.525, 1.42, 0.045, 0.056), (0.495, 1.41, 0.047, 0.062), (0.476, 1.399, 0.045, 0.064)]
    govde.ekle(dikdortgen_yol([(w, h) for _, _, w, h in kb], [(x0, y, z) for z, y, _, _ in kb], 0.45, 4), "S_CevizKabza")
    yon = (0.476 - 0.495, 1.399 - 1.41)
    a1, a2 = uzat((0.476, 1.399), yon, -0.0008), uzat((0.476, 1.399), yon, 0.0065)
    govde.ekle(dikdortgen_yol([(0.0455, 0.0645), (0.041, 0.057)], [(x0, a1[1], a1[0]), (x0, a2[1], a2[0])], 0.45, 4), "S_Altin")
    govde.ekle(boru((x0, 1.3705, 0.487), (x0, 1.366, 0.487), 0.0022, 10), "S_Altin")
    govde.ekle(halka_u((x0, 1.3605, 0.487), (1, 0, 0), 0.0058, 0.0014, 20, 8), "S_Altin")
    for s in (-1, 1):
        govde.ekle(kure(R(x0 + s * 0.0232, 1.407, 0.503), 0.0075, 20, 10, (0.12, 1.5, 1.0)), "S_Altin")
    # --- dis horozlar (yan kilit plakalarinin disinda; pivot (x0+-0.0286, 1.466, 0.70)): ates edilmis duruşta modellendi, burun
    # cit ustundeki atis pimine iceri uzanir; SilahMekanik kurulu iken 34 derece geri yatirir
    hr = [(0.693, 1.459), (0.707, 1.459), (0.713, 1.468), (0.718, 1.478), (0.725, 1.484), (0.731, 1.487), (0.729, 1.4915), (0.719, 1.4905),
          (0.709, 1.4905), (0.699, 1.496), (0.689, 1.506), (0.679, 1.513), (0.672, 1.5095), (0.678, 1.5), (0.687, 1.488), (0.691, 1.472)]
    for s, parca in ((-1, horoz_sol), (1, horoz_sag)):
        x = x0 + s * 0.0286
        parca.ekle(yan_profil(hr, x, 0.006, 0.0008), "S_Sertlestirme")
        parca.ekle(kutu_u((x0 + s * 0.0233, 1.4885, 0.7255), (0.0106, 0.0042, 0.0058), 0.0012), "S_Sertlestirme")   # iceri burun
        for zz in (0.6795, 0.6825, 0.6855):
            parca.ekle(kutu_u((x, 1.5133 - 0.7 * (zz - 0.679), zz), (0.0068, 0.0011, 0.0011), 0.0003), "S_Sertlestirme")   # spur tirtigi
        parca.ekle(silindir(R(x - s * 0.0031, 1.466, 0.70), R(x + s * 0.0031, 1.466, 0.70), 0.0035, 16), "S_Altin")   # pivot vidasi
    noktalar = {"Namlu": (x0, yb + 0.003, 1.075), "NamluSag": (xd, yb, 1.075), "NamluSol": (xs, yb, 1.075)}
    kovan1 = pompali_kovan("Cylinder (1)", mats)
    kovan2 = pompali_kovan("Cylinder (2)", mats)
    return {"parcalar": [govde, namlular, horoz_sol, horoz_sag, kovan1, kovan2], "malzemeler": mats, "noktalar": noktalar,
            "yeniDugumler": {"HorozSol": {"ust": "Pompalı/model/handle_low", "pivot": (x0 - 0.0286, 1.466, 0.70)},
                             "HorozSag": {"ust": "Pompalı/model/handle_low", "pivot": (x0 + 0.0286, 1.466, 0.70)}}, "bos": [],
            "yerel": ["Cylinder (1)", "Cylinder (2)"], "yerelOlcek": {"Cylinder (1)": (0.0234, 0.0324, 0.0162), "Cylinder (2)": (0.0234, 0.0324, 0.0162)},
            "doku": 4096, "goz": (-0.127, 1.65, -0.097)}


