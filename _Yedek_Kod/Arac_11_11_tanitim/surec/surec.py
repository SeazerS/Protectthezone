"""gelistirme sureci montaji: ilk prototip (eylul kayitlari) -> cevre mimarisi -> zombiler -> tasarim -> kod -> testler -> atmosfer -> son hali
kullanim: python surec.py <cikti.mp4>
"""
import sys, os, glob, wave, subprocess, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

P = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone"
Y = os.path.join(P, "_Yedek_Kod")
KS = os.path.join(P, "_Yedek_KarantinaSokagi", "onizleme")
S = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\tanitim"
MASA = r"C:\Users\saban\OneDrive\Masaüstü"
FF = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
FONT = os.path.join(P, "Assets", "Font", "RussoOne-Regular.ttf")
MONO = r"C:\Windows\Fonts\consola.ttf"
W, H, FPS, SR = 1920, 1080, 30, 44100
CIKTI = sys.argv[1]
KARE = os.path.join(S, "surec_kare")
os.makedirs(KARE, exist_ok=True)
for f in glob.glob(os.path.join(KARE, "*.jpg")):
    os.remove(f)
AMBER, BEYAZ, SOLUK = (0xFF, 0xAF, 0x1F), (0xEA, 0xF0, 0xF5), (0x8E, 0x9B, 0xA9)
rng = np.random.default_rng(3)
OLCEK = 0.86   # toplam sure ~46 sn icin

# ------------------------------------------------------------------ kesit listesi
# ("resim", yol, sure, odak(x,y 0-1) | None)   ("video", klasor/kaynak, bas sn, sure, odak, zoom)   ("kod", dosya, bas satir, satir sayisi, sure)   ("log", yol, sure)
# bolum: ("bolum", etiket)
L = [
    ("bolum", "08.09", "İLK PROTOTİP"),
    ("video", os.path.join(S, "surec_kaynak", "v1"), 0.0, 2.0, None, 1.0),
    ("video", os.path.join(MASA, "VİDEO2.mp4"), 2.2, 2.0, (0.27, 0.27), 1.55),
    ("video", os.path.join(MASA, "Reload.mp4"), 7.0, 1.8, (0.27, 0.27), 1.55),
    ("bolum", "28.10", "ÇEVRE MİMARİSİ"),
    ("resim", os.path.join(Y, r"Arac_30_10_sehir\goruntu\once_tepeden.png"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_29_10_aksam\sonuclar\3_SampleScene_oyun.png"), 0.8, None),
    ("resim", os.path.join(KS, "09_harita_ustten.png"), 0.8, None),
    ("resim", os.path.join(KS, "03_cadde_orta_gunduz.png"), 0.7, None),
    ("resim", os.path.join(KS, r"3_tur\14_siperler_gunduz.png"), 0.7, None),
    ("resim", os.path.join(KS, r"3_tur\16_yanmis_arac_gunduz.png"), 0.7, None),
    ("resim", os.path.join(Y, r"Arac_30_10_sehir\goruntu\sonra_tepeden.png"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_30_10_sehir\goruntu\sonra_baslangic_gunduz.png"), 0.7, None),
    ("resim", os.path.join(Y, r"Arac_30_10_bosluk\goruntu\bosluk_once_sehir.png"), 0.5, None),
    ("resim", os.path.join(Y, r"Arac_30_10_bosluk\goruntu\bosluk_sonra_sehir.png"), 0.5, None),
    ("resim", os.path.join(Y, r"Arac_01_11_giris\gece\goruntu\kus_sehir.jpg"), 0.7, None),
    ("bolum", "30.10", "ZOMBİLER"),
    ("resim", os.path.join(Y, r"Arac_30_10\test_sonuclari\zemin\ONCE_olu.png"), 0.7, None, (0, 0, 0.42, 1)),
    ("resim", os.path.join(Y, r"Arac_30_10\test_sonuclari\zemin\SONRA_Karantina.png"), 0.7, None, (0, 0, 0.42, 1)),
    ("resim", os.path.join(Y, r"Arac_31_10_his\goruntu\zombi_tepki.png"), 0.9, None, (0, 0, 0.5, 0.5)),
    ("resim", os.path.join(Y, r"Arac_02_11_vurus\goruntu\pence_copzombie.jpg"), 0.8, None, (0, 0, 0.5, 0.5)),
    ("resim", os.path.join(Y, r"Arac_03_11_kan_duyuru\montaj_yara_once.jpg"), 0.6, None, (0, 0, 0.5, 0.5)),
    ("resim", os.path.join(Y, r"Arac_03_11_kan_duyuru\montaj_yara_Girlscout.jpg"), 0.7, None),
    ("resim", os.path.join(Y, r"Arac_03_11_kan_duyuru\kirp_yara_once_sonra.jpg"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_04_11_zemin_yazi\resim\once_oyun_hulk_yurume_yan.png"), 0.5, None),
    ("resim", os.path.join(Y, r"Arac_04_11_zemin_yazi\resim\sonra_oyun_hulk_yurume_yan.png"), 0.6, None),
    ("resim", os.path.join(Y, r"Arac_09_11_bitirme\resim\parcalanma_test1_kafa_patlama_a.png"), 0.7, None),
    ("resim", os.path.join(Y, r"Arac_09_11_bitirme\resim\parcalanma_test1_kalabalik_fps.png"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_04_11_zorluk\resim\boss_ofke.png"), 0.8, None),
    ("bolum", "31.10", "TASARIM"),
    ("resim", os.path.join(Y, r"Arac_31_10_his\arayuz\once_ui_karantina\1_hud_1920x1080.jpg"), 0.7, None),
    ("resim", os.path.join(Y, r"Arac_31_10_his\arayuz\sonra_ui3_karantina\1_hud_1920x1080.jpg"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_03_11_gorsel\montaj_menu.jpg"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_03_11_etkilesim\kirp_alt.jpg"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_03_11_yanma_menu\arkaplan_aday_pozlar.jpg"), 0.8, None),
    ("resim", os.path.join(Y, r"once_04_11_silah_model3\Assets\Model\Silahlar\Pompalı\Pompalı_Renk.png"), 0.6, None),
    ("resim", os.path.join(Y, r"once_10_11_balta3\BlenderKaynak\desen\balta_dovme.png"), 0.6, None),
    ("resim", os.path.join(Y, r"once_10_11_balta3\Model_Balta\Balta_Renk.png"), 0.6, None),
    ("resim", os.path.join(Y, r"once_10_11_balta3\BlenderKaynak\balta_cikti\balta_kafa.png"), 0.7, None),
    ("resim", os.path.join(Y, r"Arac_10_11_balta3\resim\b3c_bosta_model.png"), 0.7, None),
    ("resim", os.path.join(Y, r"once_11_11_balta_can\Eldiven_Renk.png"), 0.6, None),
    ("resim", os.path.join(Y, r"Arac_11_11_balta_can\goruntu\00_can_dolu.png"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_30_10_duzen\goruntu\kutu_noktalari_KarantinaSokagi_sonra.png"), 0.7, None),
    ("resim", os.path.join(Y, r"Arac_30_10_duzen\goruntu\yanki_protokolu.png"), 0.8, None),
    ("bolum", "", "KOD"),
    ("kod", os.path.join(P, r"Assets\Script\Dusman.cs"), 6, 19, 1.7),
    ("kod", os.path.join(P, r"Assets\Script\Silahlar\Balta.cs"), 6, 21, 1.7),
    ("kod", os.path.join(P, r"Assets\Script\GameManager.cs"), 417, 22, 1.7),
    ("bolum", "", "TESTLER"),
    ("resim", os.path.join(Y, r"Arac_30_10\test_sonuclari\silah\tepme_egrileri.png"), 0.9, None),
    ("resim", os.path.join(Y, r"Arac_30_10\test_sonuclari\kol_pozlari_onizleme.png"), 0.7, None, (0, 0, 0.5, 1)),
    ("resim", os.path.join(Y, r"Arac_30_10\test_sonuclari\silah\bomba_tutus_secenekleri.png"), 0.7, None, (0, 0, 0.5, 0.5)),
    ("resim", os.path.join(Y, r"Arac_30_10\test_sonuclari\silah\namlu_alevleri.png"), 0.7, None),
    ("resim", os.path.join(Y, r"Arac_31_10_his\goruntu\durbun_atis.png"), 0.8, None, (0, 0, 0.5, 1)),
    ("resim", os.path.join(Y, r"Arac_01_11_giris\goruntu\t9_oranlar.jpg"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_31_10_his\ses_spektrogram.png"), 0.7, None),
    ("resim", os.path.join(Y, r"Arac_10_11_carpistirici\resim_once\Bus_1_yan.png"), 0.5, None),
    ("resim", os.path.join(Y, r"Arac_10_11_carpistirici\resim_sonra\Bus_1_yan.png"), 0.5, None),
    ("resim", os.path.join(Y, r"Arac_04_11_zorluk\resim\menu_Zor_2560x1080.png"), 0.6, None),
    ("log", os.path.join(S, r"..\test_11_11_can\can\sonuc.txt"), 1.8),
    ("resim", os.path.join(Y, r"Arac_01_11_giris\gece\goruntu\paket_efekt_testi.jpg"), 0.6, None, (0, 0, 1, 0.5)),
    ("bolum", "01.11", "ATMOSFER"),
    ("resim", os.path.join(KS, "08_geri_bakis_gece.png"), 0.7, None),
    ("resim", os.path.join(KS, "11_ates_kontrol_gece.png"), 0.7, None),
    ("resim", os.path.join(Y, r"Arac_02_11_lod\ay_golge\n0_golgeli.jpg"), 0.7, None),
    ("resim", os.path.join(Y, r"Arac_02_11_ates\goruntu\sonra_karantina_gece.jpg"), 0.8, None, (0, 0, 1, 0.45)),
    ("resim", os.path.join(Y, r"Arac_03_11_gorsel\giris_1_1,8.jpg"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_03_11_gorsel\giris_5_18,0.jpg"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_02_11_ates\goruntu\sonra_giris_karantina_10-19sn.jpg"), 0.9, None, (0, 0, 0.5, 0.5)),
    ("resim", os.path.join(Y, r"Arac_01_11_giris\gece\goruntu\gece_sehir.jpg"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_11_11_acilis\v3\resim\g_11_65_yuz.png"), 0.5, None),
    ("resim", os.path.join(Y, r"Arac_11_11_acilis\v3\resim\g_14_60.png"), 0.7, None),
    ("resim", os.path.join(Y, r"Arac_03_11_gorsel\menu_07_3,20.jpg"), 0.9, None),
    ("bolum", "11.11", "SON HALİ"),
    ("resim", os.path.join(S, r"karantina2\f_01800.jpg"), 1.6, None),
]


def font(px, mono=False):
    return ImageFont.truetype(MONO if mono else FONT, px)


def harfli(d, xy, metin, f, renk, bosluk):
    x, y = xy
    for c in metin:
        d.text((x, y), c, font=f, fill=renk, anchor="ls")
        x += d.textlength(c, font=f) + bosluk


def etiket_kati(tarih, ad):
    """sol altta kucuk kusak: amber cizgi + tarih (soluk) + asama adi"""
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    zemin = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    zd = ImageDraw.Draw(zemin)
    x0, y0, gen = 84, 930, 640
    for i in range(gen):
        a = int(160 * (1 - (i / gen) ** 1.6))
        zd.line([(x0 - 22 + i, y0 - 58), (x0 - 22 + i, y0 + 34)], fill=(6, 8, 10, a))
    img.alpha_composite(zemin)
    d = ImageDraw.Draw(img)
    d.rectangle([x0 - 22, y0 - 58, x0 - 17, y0 + 34], fill=AMBER + (255,))
    if tarih:
        harfli(d, (x0, y0 - 28), tarih, font(22), SOLUK + (255,), 5)
    harfli(d, (x0, y0 + 22), ad, font(44), BEYAZ + (255,), 4)
    return img


def sigdir(im, odak=None):
    """1920x1080 tuval: arkada bulanik doldurma, onde oranli sigdirilmis resim"""
    im = im.convert("RGB")
    ar = im.width / im.height
    # arka plan: kaplayacak sekilde buyut, bulaniklastir, karart
    if ar > W / H:
        bh = H; bw = int(H * ar)
    else:
        bw = W; bh = int(W / ar)
    bg = im.resize((max(bw, W), max(bh, H)), Image.BILINEAR)
    bg = bg.crop(((bg.width - W) // 2, (bg.height - H) // 2, (bg.width - W) // 2 + W, (bg.height - H) // 2 + H))
    bg = bg.filter(ImageFilter.GaussianBlur(36)).point(lambda v: int(v * 0.45))
    kg, kh = W - 40, H - 40
    if ar > kg / kh:
        fw = kg; fh = int(kg / ar)
    else:
        fh = kh; fw = int(kh * ar)
    fg = im.resize((fw, fh), Image.LANCZOS)
    bg.paste(fg, ((W - fw) // 2, (H - fh) // 2))
    return bg


def yakinlas(tuval, s, odak):
    """tuvalden s kat yakinlastirilmis kare (odak: 0-1 merkez)"""
    if s <= 1.001:
        return tuval
    cw, ch = int(W / s), int(H / s)
    ox, oy = (odak if odak else (0.5, 0.5))
    cx, cy = int(ox * W), int(oy * H)
    x0 = min(max(cx - cw // 2, 0), W - cw)
    y0 = min(max(cy - ch // 2, 0), H - ch)
    return tuval.crop((x0, y0, x0 + cw, y0 + ch)).resize((W, H), Image.BILINEAR)


def kod_kareleri(yol, bas, n, kare_sayisi):
    satirlar = open(yol, encoding="utf-8").read().splitlines()[bas - 1:bas - 1 + n]
    satirlar = [s.replace("\t", "    ")[:118] for s in satirlar]
    metin = "\n".join(satirlar)
    toplam = len(metin)
    fm, fb = font(26, True), font(22)
    kareler = []
    anahtar = {"public", "private", "static", "class", "void", "float", "int", "bool", "string", "new", "return", "if", "else", "foreach", "var", "using", "readonly", "event", "const", "override", "true", "false", "null", "this"}
    for k in range(kare_sayisi):
        # once hizli yazilir, son %20 bekler
        oran = min(1.0, (k / max(1, kare_sayisi * 0.8)))
        gor = int(toplam * (1 - (1 - oran) ** 2))
        im = Image.new("RGB", (W, H), (18, 20, 24))
        d = ImageDraw.Draw(im)
        d.rectangle([0, 0, W, 56], fill=(28, 31, 36))
        d.rectangle([0, 56, W, 59], fill=AMBER)
        d.text((40, 16), os.path.basename(yol), font=fb, fill=BEYAZ)
        d.text((W - 40, 16), "Assets/Script", font=fb, fill=SOLUK, anchor="ra")
        goster = metin[:gor]
        y = 90
        for i, s in enumerate(goster.split("\n")):
            d.text((40, y), "%3d" % (bas + i), font=fm, fill=(70, 76, 86))
            x = 110
            yorum = s.lstrip().startswith("//")
            # basit renklendirme: yorum yesil, string turuncu, anahtar mavi
            j = 0
            parcalar = []
            if yorum:
                parcalar = [(s, (96, 150, 96))]
            else:
                kelime = ""
                icinde = False
                for c in s:
                    if c == '"':
                        if icinde:
                            parcalar.append((kelime + c, (214, 150, 90))); kelime = ""; icinde = False
                        else:
                            if kelime: parcalar.append((kelime, None)); kelime = ""
                            kelime = c; icinde = True
                        continue
                    if icinde:
                        kelime += c; continue
                    if c.isalnum() or c == "_":
                        kelime += c
                    else:
                        if kelime: parcalar.append((kelime, (110, 160, 230) if kelime in anahtar else None)); kelime = ""
                        parcalar.append((c, None))
                if kelime: parcalar.append((kelime, (110, 160, 230) if kelime in anahtar else None))
            for p, renk in parcalar:
                d.text((x, y), p, font=fm, fill=renk or (214, 220, 226))
                x += d.textlength(p, font=fm)
            if i == len(goster.split("\n")) - 1 and gor < toplam and (k // 8) % 2 == 0:
                d.rectangle([x + 2, y + 2, x + 14, y + 30], fill=AMBER)
            y += 36
        kareler.append(im)
    return kareler


def log_kareleri(yol, kare_sayisi):
    satirlar = [s for s in open(yol, encoding="utf-8").read().splitlines() if "TAMAM" in s][:22]
    fm, fb = font(24, True), font(22)
    kareler = []
    for k in range(kare_sayisi):
        n = min(len(satirlar), int(len(satirlar) * min(1.0, k / (kare_sayisi * 0.75))) + 1)
        im = Image.new("RGB", (W, H), (14, 16, 18))
        d = ImageDraw.Draw(im)
        d.rectangle([0, 0, W, 56], fill=(24, 27, 31))
        d.rectangle([0, 56, W, 59], fill=AMBER)
        d.text((40, 16), "BaltaCanTest  ·  sonuc.txt", font=fb, fill=BEYAZ)
        d.text((W - 40, 16), "Unity batchmode  ·  kopya proje", font=fb, fill=SOLUK, anchor="ra")
        y = 90
        for s in satirlar[:n]:
            i = s.find("TAMAM")
            d.text((40, y), s[:i], font=fm, fill=(120, 128, 140))
            x = 40 + d.textlength(s[:i], font=fm)
            d.text((x, y), "TAMAM", font=fm, fill=(110, 210, 130))
            x += d.textlength("TAMAM", font=fm)
            d.text((x, y), s[i + 5:], font=fm, fill=(214, 220, 226))
            y += 36
        if k > kare_sayisi * 0.8:
            d.text((40, y + 10), "BITTI hata=0  ·  32 kontrol", font=fm, fill=AMBER)
        kareler.append(im)
    return kareler


def video_kareleri(kaynak, bas, sure):
    n = int(round(sure * FPS))
    if os.path.isdir(kaynak):
        yollar = sorted(glob.glob(os.path.join(kaynak, "f_*.jpg")))[int(bas * FPS):int(bas * FPS) + n]
        return [Image.open(y).convert("RGB") for y in yollar]
    gecici = os.path.join(S, "surec_kaynak", "tmp_" + os.path.splitext(os.path.basename(kaynak))[0])
    os.makedirs(gecici, exist_ok=True)
    for f in glob.glob(os.path.join(gecici, "*.jpg")):
        os.remove(f)
    subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-ss", str(bas), "-t", str(sure), "-i", kaynak, "-vf", "fps=30,scale=1920:-2:flags=lanczos", "-q:v", "3", os.path.join(gecici, "f_%04d.jpg")], check=True)
    yollar = sorted(glob.glob(os.path.join(gecici, "f_*.jpg")))[:n]
    return [Image.open(y).convert("RGB") for y in yollar]


# ------------------------------------------------------------------ kareleri uret
GECIS = 4   # kesitler arasi karisim karesi
kesitler = []      # her kesit: kare listesi (PIL)
etiket_zaman = []  # (kesit indeksi, etiket resmi)
bekleyen_etiket = None
for it in L:
    if it[0] == "bolum":
        bekleyen_etiket = etiket_kati(it[1], it[2]); continue
    if it[0] == "resim":
        yol, sure, odak = it[1], it[2], it[3]
        kirp = it[4] if len(it) > 4 else None
        if not os.path.exists(yol):
            print("YOK:", yol); continue
        n = max(6, int(round(sure * OLCEK * FPS)))
        im0 = Image.open(yol)
        if kirp:
            im0 = im0.crop((int(kirp[0] * im0.width), int(kirp[1] * im0.height), int(kirp[2] * im0.width), int(kirp[3] * im0.height)))
        tuval = sigdir(im0, odak)
        yon = 1 if rng.random() < 0.5 else -1
        kareler = []
        for k in range(n):
            t = k / max(1, n - 1)
            s = 1.0 + 0.045 * (t if yon > 0 else 1 - t)
            kareler.append(yakinlas(tuval, s, odak))
    elif it[0] == "video":
        _, kaynak, bas, sure, odak, zoom = it
        ham = video_kareleri(kaynak, bas, sure * OLCEK + 0.2)
        n = int(round(sure * OLCEK * FPS))
        ham = ham[:n]
        kareler = []
        for k, im in enumerate(ham):
            tuval = sigdir(im)
            t = k / max(1, len(ham) - 1)
            s = 1.0 + (zoom - 1.0) * (0.3 + 0.7 * t)
            kareler.append(yakinlas(tuval, s, odak))
    elif it[0] == "kod":
        _, yol, bas, n_satir, sure = it
        kareler = kod_kareleri(yol, bas, n_satir, int(round(sure * OLCEK * FPS)))
    elif it[0] == "log":
        _, yol, sure = it
        kareler = log_kareleri(os.path.abspath(yol), int(round(sure * OLCEK * FPS)))
    else:
        continue
    kesitler.append(kareler)
    if bekleyen_etiket is not None:
        etiket_zaman.append((len(kesitler) - 1, bekleyen_etiket)); bekleyen_etiket = None

# birlestir: 4 karelik karisim
cikti = []
for i, kareler in enumerate(kesitler):
    if i == 0:
        cikti.extend(kareler); continue
    for j in range(min(GECIS, len(kareler))):
        a = (j + 1) / (GECIS + 1)
        cikti[-GECIS + j] = Image.blend(cikti[-GECIS + j], kareler[j], a)
    cikti.extend(kareler[GECIS:])
# kesit baslangic kareleri (etiketler icin)
bas_kare = []
k = 0
for i, kareler in enumerate(kesitler):
    bas_kare.append(k)
    k += len(kareler) - (GECIS if i > 0 else 0)
toplam = len(cikti)
SON_FADE = int(1.0 * FPS)
ETIKET_SURE, ETIKET_GECIS = int(2.6 * FPS), int(0.3 * FPS)
etiketler = [(bas_kare[i] + 4, bas_kare[i] + 4 + ETIKET_SURE, im) for i, im in etiket_zaman]
siyah = Image.new("RGB", (W, H), (0, 0, 0))
kesme_zamanlari = [b / FPS for b in bas_kare[1:]]
for k, im in enumerate(cikti):
    for b, s, kat in etiketler:
        if b <= k < s:
            a = min(1.0, (k - b) / ETIKET_GECIS, (s - 1 - k) / ETIKET_GECIS)
            kat2 = kat if a >= 1 else Image.merge("RGBA", kat.split()[:3] + (kat.split()[3].point(lambda v: int(v * a)),))
            im = Image.alpha_composite(im.convert("RGBA"), kat2).convert("RGB")
    if k < int(0.6 * FPS):
        im = Image.blend(siyah, im, k / (0.6 * FPS))
    if k >= toplam - SON_FADE:
        im = Image.blend(im, siyah, (k - (toplam - SON_FADE) + 1) / SON_FADE)
    im.save(os.path.join(KARE, "f_%05d.jpg" % k), quality=93)
print("kare", toplam, "sure %.1f sn, kesit %d" % (toplam / FPS, len(kesitler)))

# ------------------------------------------------------------------ ses: menu muzigi + kesme tiklari
N = int(toplam / FPS * SR)
mix = np.zeros((N, 2), dtype=np.float32)


def wav(yol):
    hedef = os.path.join(S, "wav_onbellek", os.path.splitext(os.path.basename(yol))[0] + ".wav")
    os.makedirs(os.path.dirname(hedef), exist_ok=True)
    if not os.path.exists(hedef):
        subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-i", yol, "-ac", "2", "-ar", str(SR), "-c:a", "pcm_s16le", hedef], check=True)
    w = wave.open(hedef, "rb")
    x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float32) / 32768.0
    w.close()
    return x.reshape(-1, 2)


def koy(x, t, g):
    i = int(t * SR)
    j = min(N, i + len(x))
    if j > i:
        mix[i:j] += x[: j - i] * g


muzik = wav(os.path.join(P, r"Assets\Audio\Uretilen\menu_muzik.wav"))[int(8 * SR):]
zarf = np.ones(N, dtype=np.float32)
gi, go = int(1.2 * SR), int(2.5 * SR)
zarf[:gi] = np.linspace(0, 1, gi); zarf[-go:] = np.linspace(1, 0, go)
m = muzik[:N]
koy(m * zarf[: len(m), None], 0, 0.9)
tik = wav(os.path.join(P, r"Assets\Audio\Uretilen\ui_uzerine.wav"))
for t in kesme_zamanlari:
    koy(tik, t, 0.22)
tepe = float(np.abs(mix).max())
if tepe > 0.95:
    mix *= 0.95 / tepe
print("ses rms %.1f dBFS" % (20 * np.log10(np.sqrt(np.mean(mix ** 2)) + 1e-9)))
ses = os.path.join(S, "surec_ses.wav")
with wave.open(ses, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((np.clip(mix, -1, 1) * 32767).astype("<i2").tobytes())

subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-framerate", str(FPS), "-i", os.path.join(KARE, "f_%05d.jpg"), "-i", ses,
                "-vf", "scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p", "-c:v", "libx264", "-preset", "slow", "-crf", "19",
                "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv",
                "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "-shortest", CIKTI], check=True)
print("yazildi", CIKTI, os.path.getsize(CIKTI) // 1024, "KB")
