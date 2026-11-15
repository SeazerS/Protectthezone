"""gelistirme sureci montaji 3: acilis/kapanis karti, yanki (klon) kesiti, kesitler vurus izgarasina oturur (sure = vurus sayisi),
derin sentetik muzik (sub dron + akor dokusu + kalp atisi + bolum vurusu + yukselis + yanki)
kullanim: python surec3.py <cikti.mp4> [-sadeceSes]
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
SADECE_SES = "-sadeceSes" in sys.argv
KARE = os.path.join(S, "surec3_kare")
os.makedirs(KARE, exist_ok=True)
if not SADECE_SES:
    for f in glob.glob(os.path.join(KARE, "*.jpg")):
        os.remove(f)
AMBER, BEYAZ, SOLUK = (0xFF, 0xAF, 0x1F), (0xEA, 0xF0, 0xF5), (0x8E, 0x9B, 0xA9)
rng = np.random.default_rng(7)
KL = os.path.join(S, "klipler3")
KAR = os.path.join(S, "karantina2")
YAN = os.path.join(S, "yanki")
# kart zemini: arayuzsuz gece karesi (menu karesinde oyunun kendi basligi ve dugmeler gorunuyordu)
MENU_ARKA = os.path.join(KS, "08_geri_bakis_gece.png")

# notalar (Hz): sub kok; akor hep minor
D1, F1, G1, A1, Bb1 = 36.71, 43.65, 49.0, 55.0, 58.27

# ------------------------------------------------------------------ kesit listesi
# ("bolum", tarih, ad, bpm, kok)  -> sonraki kesitlerin suresi VURUS sayisi (kesmeler vurusa oturur)
# ("kart", "bas"|"son", sn)   ("resim", yol, vurus, kirp)   ("video", kaynak, bas, vurus, odak, zoom)   ("kod", dosya, bas satir, n, vurus)   ("log", yol, vurus)
L = [
    ("bolum", "", "", None, D1),
    ("kart", "bas", 3.6),
    ("bolum", "TEMMUZ 2026", "İLK PROTOTİP", 56, D1),
    ("video", os.path.join(S, "surec_kaynak", "v1"), 0, 2, None, 1.0),
    ("video", os.path.join(MASA, "VİDEO2.mp4"), 2.2, 2, (0.27, 0.27), 1.6),
    ("video", os.path.join(MASA, "Reload.mp4"), 3.0, 2, (0.27, 0.27), 1.6),     # 7.0'da duraklatma menusu cikiyordu
    ("bolum", "28.10", "ÇEVRE MİMARİSİ", 68, F1),
    ("resim", os.path.join(Y, r"Arac_29_10_aksam\sonuclar\3_SampleScene_oyun.png"), 2, None),
    ("resim", os.path.join(Y, r"Arac_30_10_sehir\goruntu\sonra_baslangic_gunduz.png"), 2, None),
    ("resim", os.path.join(KS, "02_kontrol_ustten_gunduz.png"), 1, None),      # 09_harita_ustten hac gibi gorunuyordu
    ("resim", os.path.join(KS, "03_cadde_orta_gunduz.png"), 1, None),
    ("resim", os.path.join(KS, r"3_tur\14_siperler_gunduz.png"), 1, None),
    ("bolum", "30.10", "ZOMBİLER", 76, D1),
    # etiketli test izgaralari (zombi_tepki, pence, montaj_yara) cikti: oyun ici klip + tek kare kirpmalar
    ("video", KAR, "seg:keles+70", 2, None, 1.0),
    ("resim", os.path.join(Y, r"Arac_03_11_kan_duyuru\kirp_yara_once_sonra.jpg"), 1, (0, 0, 0.5, 1)),
    ("video", KAR, "seg:magnum+70", 1, None, 1.0),       # magnum nisan, zombiler yakin
    ("resim", os.path.join(Y, r"Arac_04_11_zemin_yazi\resim\sonra_oyun_hulk_yurume_yan.png"), 1, None),
    ("bolum", "31.10", "TASARIM", 84, G1),
    ("resim", os.path.join(Y, r"Arac_31_10_his\arayuz\sonra_ui3_karantina\1_hud_1920x1080.jpg"), 1, None),   # once/sonra tekrar gibiydi, sadece sonra
    ("video", os.path.join(S, "menu"), 30, 2, None, 1.0),                                                   # gercek ana menu (8'li logo izgarasi yerine)
    ("resim", os.path.join(Y, r"Arac_10_11_balta2\resim\bosta_yeni_bicim.png"), 1, (0.3, 0.28, 1, 1)),   # ustteki duyuru karti kirpildi, balta kalsin
    ("bolum", "", "KOD", 84, F1),
    ("kod", os.path.join(P, r"Assets\Script\Dusman.cs"), 6, 19, 2),
    ("kod", os.path.join(P, r"Assets\Script\Yanki\Yanki.cs"), 5, 20, 2),
    ("bolum", "30.10", "YANKI PROTOKOLÜ  ·  KLONUN", 90, D1),
    ("video", YAN, "seg:yanki+6", 2, None, 1.0),          # hologram dogusu + REZONANS
    ("video", YAN, "seg:yanki+88", 2, None, 1.0),         # YANKI - DALGA 1 zombilere yuruyor
    ("video", YAN, "seg:yanki+153", 1, None, 1.0),        # yanki ates ediyor
    ("bolum", "", "OYNANIŞ", 100, G1),
    ("video", KL, "ev:sarjor-22", 2, None, 1.0),          # keles sikma + sarjor (iki ayri klip tekrar gibiydi, tek klip)
    ("video", KL, "ev:kutu_alindi-30", 2, None, 1.0),     # yerden mermi kutusu
    ("video", KL, "seg:silah_degis+2", 2, None, 1.0),     # silah degistirme
    ("video", KAR, 990, 1, None, 1.0),                    # pompali (atis 992)
    ("video", KAR, 1075, 1, None, 1.0),                   # cift namlu
    ("video", KAR, 1532, 2, None, 1.0),                   # balta agir
    ("video", KAR, 1718, 2, None, 1.0),                   # bomba patlama
    ("bolum", "", "TESTLER", 110, A1),
    ("resim", os.path.join(Y, r"Arac_30_10\test_sonuclari\silah\tepme_egrileri.png"), 1, None),
    ("resim", os.path.join(Y, r"Arac_31_10_his\goruntu\durbun_yakin.png"), 1, (0, 0, 0.5, 1)),              # etiketli izgara yerine tek durbun
    ("log", os.path.join(S, r"..\test_11_11_can\can\sonuc.txt"), 2),
    ("resim", os.path.join(Y, r"Arac_10_11_carpistirici\resim_sonra\Bus_1_yan.png"), 1, None),
    ("bolum", "01.11", "ATMOSFER", 124, Bb1),
    # kontak sayfasi gibi izgaralar (sonra_karantina_gece, gece_sehir, sonra_giris) cikti; kart zemini 08_geri_bakis tekrar olmasin diye burada yok
    ("resim", os.path.join(KS, r"3_tur\14_siperler_gece.png"), 1, None),
    ("resim", os.path.join(KS, "11_ates_kontrol_gece.png"), 1, None),
    ("resim", os.path.join(Y, r"Arac_03_11_gorsel\giris_1_1,8.jpg"), 1, None),
    ("resim", os.path.join(Y, r"Arac_03_11_gorsel\giris_5_18,0.jpg"), 1, None),
    ("resim", os.path.join(KS, "07_kuzey_garaj_gece.png"), 1, None),
    ("resim", os.path.join(Y, r"Arac_11_11_acilis\v3\resim\g_11_65_yuz.png"), 1, None),
    ("video", KAR, 1962, 2, None, 1.0),                   # boss + patlama (son)
    ("bolum", "", "", None, D1),
    ("kart", "son", 4.4),
]


def font(px, mono=False):
    return ImageFont.truetype(MONO if mono else FONT, px)


def harfli(d, xy, metin, f, renk, bosluk, hiza="l"):
    x, y = xy
    if hiza == "m":
        x -= (sum(d.textlength(c, font=f) for c in metin) + bosluk * (len(metin) - 1)) / 2
    for c in metin:
        d.text((x, y), c, font=f, fill=renk, anchor="l" + "s")
        x += d.textlength(c, font=f) + bosluk


def etiket_kati(tarih, ad):
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    zemin = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    zd = ImageDraw.Draw(zemin)
    x0, y0, gen = 84, 930, 760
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


def sigdir(im):
    im = im.convert("RGB")
    ar = im.width / im.height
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
    if s <= 1.001:
        return tuval
    cw, ch = int(W / s), int(H / s)
    ox, oy = (odak if odak else (0.5, 0.5))
    cx, cy = int(ox * W), int(oy * H)
    x0 = min(max(cx - cw // 2, 0), W - cw)
    y0 = min(max(cy - ch // 2, 0), H - ch)
    return tuval.crop((x0, y0, x0 + cw, y0 + ch)).resize((W, H), Image.BILINEAR)


def golge_yaz(img, xy, metin, f, renk, bosluk, alfa=1.0):
    """ortalanmis, arkasi bulanik golgeli yazi"""
    kat = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(kat)
    harfli(d, xy, metin, f, (0, 0, 0, 255), bosluk, "m")
    kat = kat.filter(ImageFilter.GaussianBlur(7))
    d = ImageDraw.Draw(kat)
    harfli(d, xy, metin, f, renk + (255,), bosluk, "m")
    if alfa < 1:
        kat = Image.merge("RGBA", kat.split()[:3] + (kat.split()[3].point(lambda v: int(v * alfa)),))
    img.alpha_composite(kat)


def kart_arka(n):
    """acilis/kapanis zemini: menu gecesi, koyu ve bulanik, yavas yakinlasir"""
    if os.path.exists(MENU_ARKA):
        im = sigdir(Image.open(MENU_ARKA)).filter(ImageFilter.GaussianBlur(10)).point(lambda v: int(v * 0.32))
    else:
        im = Image.new("RGB", (W, H), (8, 9, 12))
    return im


def kart_kareleri(tur, sure):
    n = int(round(sure * FPS))
    arka = kart_arka(n)
    kareler = []
    for k in range(n):
        t = k / FPS
        s = 1.0 + 0.05 * (k / max(1, n - 1)) if tur == "bas" else 1.05 - 0.04 * (k / max(1, n - 1))
        im = yakinlas(arka, s, None).convert("RGBA")
        if tur == "bas":
            # 0.5 sn karanlik, sonra PROTECT THE / ZONE harf araligi daralarak belirir, cizgi acilir, alt yazi
            a1 = min(1.0, max(0.0, (t - 0.5) / 0.7))
            a2 = min(1.0, max(0.0, (t - 0.8) / 0.7))
            a3 = min(1.0, max(0.0, (t - 1.7) / 0.6))
            e1 = 1 - (1 - a1) ** 3
            e2 = 1 - (1 - a2) ** 3
            if a1 > 0:
                golge_yaz(im, (W / 2, H / 2 - 120), "PROTECT THE", font(74), BEYAZ, 16 + 30 * (1 - e1), a1)
            if a2 > 0:
                golge_yaz(im, (W / 2, H / 2 + 75), "ZONE", font(190), AMBER, 24 + 50 * (1 - e2), a2)
            if a3 > 0:
                d = ImageDraw.Draw(im)
                gen = int(170 * a3)
                d.rectangle([W / 2 - gen, H / 2 + 150, W / 2 + gen, H / 2 + 154], fill=AMBER + (int(255 * a3),))
                golge_yaz(im, (W / 2, H / 2 + 212), "GELİŞTİRME SÜRECİ  ·  TEMMUZ – KASIM 2026", font(30), SOLUK, 8, a3)
            # karanliktan acilma + sona dogru hafif kararma (ilk kesite gecis)
            genel = min(1.0, t / 0.6)
            if t > sure - 0.5:
                genel *= max(0.0, (sure - t) / 0.5) * 0.6 + 0.4
            im = Image.blend(Image.new("RGBA", (W, H), (0, 0, 0, 255)), im, genel)
        else:
            # vurustan sonra 0.4 sn karanlik, baslik belirir, 1.2 sn sonunda teknoloji satiri, son 1.2 sn sonme
            a1 = min(1.0, max(0.0, (t - 0.4) / 0.8))
            a2 = min(1.0, max(0.0, (t - 1.3) / 0.7))
            e1 = 1 - (1 - a1) ** 3
            arka_a = min(1.0, max(0.0, (t - 0.3) / 1.4))
            im = Image.blend(Image.new("RGBA", (W, H), (0, 0, 0, 255)), im, arka_a)
            if a1 > 0:
                golge_yaz(im, (W / 2, H / 2 - 120), "PROTECT THE", font(74), BEYAZ, 16 + 20 * (1 - e1), a1)
                golge_yaz(im, (W / 2, H / 2 + 75), "ZONE", font(190), AMBER, 24 + 30 * (1 - e1), a1)
            if a2 > 0:
                d = ImageDraw.Draw(im)
                gen = int(170 * a2)
                d.rectangle([W / 2 - gen, H / 2 + 150, W / 2 + gen, H / 2 + 154], fill=AMBER + (int(255 * a2),))
                golge_yaz(im, (W / 2, H / 2 + 212), "UNITY  ·  C#  ·  URP", font(30), SOLUK, 8, a2)
                golge_yaz(im, (W / 2, H / 2 + 262), "DALGA SAVUNMASI  ·  BİRİNCİ ŞAHIS  ·  2026", font(24), SOLUK, 6, a2)
            if t > sure - 1.2:
                im = Image.blend(im, Image.new("RGBA", (W, H), (0, 0, 0, 255)), min(1.0, (t - (sure - 1.2)) / 1.2))
        kareler.append(im.convert("RGB"))
    return kareler


ANAHTAR = {"public", "private", "static", "class", "void", "float", "int", "bool", "string", "new", "return", "if", "else", "foreach", "var", "using", "readonly", "event", "const", "override", "true", "false", "null", "this"}


def kod_kareleri(yol, bas, n, kare_sayisi):
    satirlar = [s.replace("\t", "    ")[:118] for s in open(yol, encoding="utf-8").read().splitlines()[bas - 1:bas - 1 + n]]
    metin = "\n".join(satirlar)
    toplam = len(metin)
    fm, fb = font(26, True), font(22)
    kareler = []
    for k in range(kare_sayisi):
        oran = min(1.0, k / max(1, kare_sayisi * 0.8))
        gor = int(toplam * (1 - (1 - oran) ** 2))
        im = Image.new("RGB", (W, H), (18, 20, 24))
        d = ImageDraw.Draw(im)
        d.rectangle([0, 0, W, 56], fill=(28, 31, 36)); d.rectangle([0, 56, W, 59], fill=AMBER)
        d.text((40, 16), os.path.basename(yol), font=fb, fill=BEYAZ)
        d.text((W - 40, 16), "Assets/Script", font=fb, fill=SOLUK, anchor="ra")
        goster = metin[:gor].split("\n")
        y = 90
        for i, s in enumerate(goster):
            d.text((40, y), "%3d" % (bas + i), font=fm, fill=(70, 76, 86))
            x = 110
            parcalar = []
            if s.lstrip().startswith("//"):
                parcalar = [(s, (96, 150, 96))]
            else:
                kelime, icinde = "", False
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
                        if kelime: parcalar.append((kelime, (110, 160, 230) if kelime in ANAHTAR else None)); kelime = ""
                        parcalar.append((c, None))
                if kelime: parcalar.append((kelime, (110, 160, 230) if kelime in ANAHTAR else None))
            for p, renk in parcalar:
                d.text((x, y), p, font=fm, fill=renk or (214, 220, 226))
                x += d.textlength(p, font=fm)
            if i == len(goster) - 1 and gor < toplam and (k // 8) % 2 == 0:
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
        d.rectangle([0, 0, W, 56], fill=(24, 27, 31)); d.rectangle([0, 56, W, 59], fill=AMBER)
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


def olay_karesi(klasor, anahtar):
    """'seg:ad+ofset' / 'ev:tip+ofset' -> kare"""
    tur, geri = anahtar.split(":")
    ofset = 0
    for ayrac in ("+", "-"):
        if ayrac in geri:
            geri, o = geri.split(ayrac); ofset = int(o) * (1 if ayrac == "+" else -1); break
    for l in open(os.path.join(klasor, "olaylar.txt"), encoding="utf-8").read().splitlines():
        p = l.split("|")
        if tur == "seg" and p[1] == "seg" and p[2] == geri: return int(p[0]) + ofset
        if tur == "ev" and p[1] == geri: return int(p[0]) + ofset
    raise KeyError(anahtar)


def video_kareleri(kaynak, bas, sure):
    n = int(round(sure * FPS))
    if os.path.isdir(kaynak):
        if isinstance(bas, str):
            bas = olay_karesi(kaynak, bas)
        yollar = sorted(glob.glob(os.path.join(kaynak, "f_*.jpg")))
        bas = int(bas)
        return [Image.open(y).convert("RGB") for y in yollar[bas:bas + n]]
    gecici = os.path.join(S, "surec_kaynak", "tmp_" + os.path.splitext(os.path.basename(kaynak))[0])
    os.makedirs(gecici, exist_ok=True)
    for f in glob.glob(os.path.join(gecici, "*.jpg")):
        os.remove(f)
    subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-ss", str(bas), "-t", str(sure + 0.2), "-i", kaynak, "-vf", "fps=30,scale=1920:-2:flags=lanczos", "-q:v", "3", os.path.join(gecici, "f_%04d.jpg")], check=True)
    return [Image.open(y).convert("RGB") for y in sorted(glob.glob(os.path.join(gecici, "f_*.jpg")))[:n]]


# ------------------------------------------------------------------ kareler (sureler vurus izgarasina oturur)
GECIS = 4
kesitler, etiket_zaman, bekleyen, kesit_itemleri, gecisler = [], [], None, [], []
bolumler = []          # (kesit indeksi, bpm, kok, tarih, ad)
bpm, kok = None, D1
bolum_ilk = True
for it in L:
    if it[0] == "bolum":
        _, tarih, ad, bpm, kok = it
        bekleyen = (tarih, ad) if ad else None
        bolumler.append([len(kesitler), bpm, kok, tarih, ad])
        bolum_ilk = True
        continue
    vurus = 60.0 / bpm if bpm else None
    # harmanli gecis varsa kesit 4 kare uzun uretilir ki kesmeler vurus izgarasindan kaymasin
    harman = GECIS if (kesitler and not bolum_ilk and it[0] != "kart" and kesit_itemleri[-1][0] != "kart") else 0
    if it[0] == "kart":
        _, tur, sure = it
        n = int(round(sure * FPS))
        kareler = [None] * n if SADECE_SES else kart_kareleri(tur, sure)
    elif it[0] == "resim":
        _, yol, v, kirp = it
        if not os.path.exists(yol):
            print("YOK:", yol); continue
        sure = v * vurus + harman / FPS
        n = max(6, int(round(sure * FPS)))
        if SADECE_SES:
            kareler = [None] * n
        else:
            im0 = Image.open(yol)
            if kirp:
                im0 = im0.crop((int(kirp[0] * im0.width), int(kirp[1] * im0.height), int(kirp[2] * im0.width), int(kirp[3] * im0.height)))
            tuval = sigdir(im0)
            yon = 1 if rng.random() < 0.5 else -1
            kareler = [yakinlas(tuval, 1.0 + 0.045 * ((k / max(1, n - 1)) if yon > 0 else 1 - k / max(1, n - 1)), None) for k in range(n)]
    elif it[0] == "video":
        _, kaynak, bas, v, odak, zoom = it
        sure = v * vurus + harman / FPS
        n = int(round(sure * FPS))
        if os.path.isdir(kaynak):
            b0 = olay_karesi(kaynak, bas) if isinstance(bas, str) else int(bas)
            mevcut = len(glob.glob(os.path.join(kaynak, "f_*.jpg"))) - b0
            if mevcut < n:
                print("KISA KLIP (izgaradan kayar):", kaynak, bas, n, "->", mevcut)
            n = min(n, mevcut)
        if SADECE_SES:
            kareler = [None] * n
        else:
            ham = video_kareleri(kaynak, bas, sure)[:n]
            if len(ham) < n and ham:
                print("KISA MP4 (son kare tekrar):", kaynak, n, "->", len(ham))
                ham += [ham[-1]] * (n - len(ham))
            kareler = []
            for k, im in enumerate(ham):
                tuval = im if im.size == (W, H) else sigdir(im)
                t = k / max(1, len(ham) - 1)
                kareler.append(yakinlas(tuval, 1.0 + (zoom - 1.0) * (0.3 + 0.7 * t), odak) if zoom > 1 else tuval)
            n = len(kareler)
    elif it[0] == "kod":
        _, yol, bas, ns, v = it
        n = int(round(v * vurus * FPS)) + harman
        kareler = [None] * n if SADECE_SES else kod_kareleri(yol, bas, ns, n)
    elif it[0] == "log":
        _, yol, v = it
        n = int(round(v * vurus * FPS)) + harman
        kareler = [None] * n if SADECE_SES else log_kareleri(os.path.abspath(yol), n)
    else:
        continue
    kesitler.append(kareler)
    kesit_itemleri.append(it)
    gecisler.append(min(harman, len(kareler)))
    bolum_ilk = False
    if bekleyen is not None:
        etiket_zaman.append((len(kesitler) - 1, bekleyen)); bekleyen = None

# gecis: sadece sabit resimler / kod arasinda 4 kare harman; kartlara ve bolum baslarina sert kesme
bas_kare, k = [], 0
for i, kareler in enumerate(kesitler):
    g = gecisler[i]
    bas_kare.append(k)
    k += len(kareler) - g
toplam = k
kesme = [b / FPS for b in bas_kare[1:]]
# bolum zamanlari (sn)
bolum_zaman = []
for j, (ki, b, kk, tarih, ad) in enumerate(bolumler):
    bas_s = bas_kare[ki] / FPS if ki < len(bas_kare) else toplam / FPS
    bolum_zaman.append([bas_s, b, kk, tarih, ad, ki])
for j in range(len(bolum_zaman)):
    bolum_zaman[j].append(bolum_zaman[j + 1][0] if j + 1 < len(bolum_zaman) else toplam / FPS)
print("kare", toplam, "sure %.1f sn, kesit %d" % (toplam / FPS, len(kesitler)))
for bz in bolum_zaman:
    print("  %6.2f-%6.2f  %s %s  bpm=%s" % (bz[0], bz[6], bz[3], bz[4], bz[1]))

if not SADECE_SES:
    cikti = []
    for i, kareler in enumerate(kesitler):
        g = gecisler[i]
        if g == 0:
            cikti.extend(kareler); continue
        for j in range(min(g, len(kareler))):
            cikti[-g + j] = Image.blend(cikti[-g + j], kareler[j], (j + 1) / (g + 1))
        cikti.extend(kareler[g:])
    ETIKET_GECIS = int(0.3 * FPS)
    etiketler = []
    for i, e in etiket_zaman:
        # etiket bolum suresine sigsin
        bz = next(b for b in bolum_zaman if b[5] == i)
        sure_e = min(2.4, (bz[6] - bz[0]) - 0.4)
        etiketler.append((bas_kare[i] + 3, bas_kare[i] + 3 + int(sure_e * FPS), etiket_kati(*e)))
    for k, im in enumerate(cikti):
        for b, s, kat in etiketler:
            if b <= k < s:
                a = min(1.0, (k - b) / ETIKET_GECIS, (s - 1 - k) / ETIKET_GECIS)
                kat2 = kat if a >= 1 else Image.merge("RGBA", kat.split()[:3] + (kat.split()[3].point(lambda v: int(v * a)),))
                im = Image.alpha_composite(im.convert("RGBA"), kat2).convert("RGB")
        im.save(os.path.join(KARE, "f_%05d.jpg" % k), quality=93)
    print("kareler yazildi")

# ------------------------------------------------------------------ muzik: derin (sub dron + minor akor dokusu + kalp atisi + bolum vurusu + yukselis + yanki)
sure = toplam / FPS
N = int(sure * SR)
t = np.arange(N, dtype=np.float64) / SR
ilerleme = np.clip(t / sure, 0, 1)
kuru = np.zeros((N, 2), dtype=np.float32)     # yankisiz (sub, vuruslar)
islak = np.zeros((N, 2), dtype=np.float32)    # yankiya giden (doku, vurus kuyruklari, sfx)


def ekle(hedef, x, bas, g=1.0):
    i = int(bas * SR)
    if i < 0:
        x = x[-i:]; i = 0
    j = min(N, i + len(x))
    if j > i:
        hedef[i:j] += (x[: j - i] * g)[:, None] if x.ndim == 1 else x[: j - i] * g


def yumusat(x, n):
    n = max(1, int(n))
    return np.convolve(x, np.ones(n) / n, mode="same")


# kok frekans zamanla (bolum degisiminde 0.35 sn kayma), faz surekli
kok_t = np.full(N, D1)
for bz in bolum_zaman:
    kok_t[int(bz[0] * SR):] = bz[2]
kok_t = yumusat(kok_t, 0.35 * SR)
son_bolum_bas = bolum_zaman[-1][0]          # kapanis karti


def ton(oran, zarf, detune=0.0):
    f = kok_t * oran * (1 + detune)
    ph = np.cumsum(2 * np.pi * f / SR)
    return (np.sin(ph) * zarf).astype(np.float32)


# sub dron: kok + oktav, nefes alir, ilerledikce acilir
nefes = 0.85 + 0.15 * np.sin(2 * np.pi * 0.09 * t)
sub_zarf = (0.55 + 0.45 * ilerleme) * nefes
sub_zarf *= np.clip(t / 2.5, 0, 1)                                            # acilista yavas girer
sub_zarf *= np.where(t > son_bolum_bas, np.clip(1 - (t - son_bolum_bas - 1.5) / 2.6, 0, 1), 1)   # kapanista soner
sub = ton(1.0, sub_zarf * 0.42) + ton(2.0, sub_zarf * 0.16) + ton(3.0, sub_zarf * 0.05)
kuru[:, 0] += sub; kuru[:, 1] += sub

# akor dokusu: minor (kok*2, kucuk ucluk, besli, iki oktav), her tonda ikiz detune (genislik), bolum icinde kesmeye dogru kabarir
doku_zarf = np.zeros(N)
for bz in bolum_zaman:
    a, b = int(bz[0] * SR), int(bz[6] * SR)
    if b <= a: continue
    u = np.linspace(0, 1, b - a)
    if bz[1] is None:
        doku_zarf[a:b] = 0.35 if bz[4] == "" and bz[0] < 1 else 0.5
    else:
        doku_zarf[a:b] = 0.35 + 0.65 * u ** 2.2
doku_zarf = yumusat(doku_zarf, 0.08 * SR) * (0.45 + 0.55 * ilerleme)
doku_zarf *= np.clip((t - 0.6) / 1.6, 0, 1)
doku_zarf *= np.where(t > son_bolum_bas, np.clip(1 - (t - son_bolum_bas - 0.8) / 2.4, 0, 1), 1)
lfo = 0.5 + 0.5 * np.sin(2 * np.pi * 0.21 * t + 0.7)
# ust katman (orta bant): kucuk hoparlorde de duyulsun diye kok*6 / *8 / *12 tonlari, yavas dalgalanir
lfo2 = 0.5 + 0.5 * np.sin(2 * np.pi * 0.16 * t + 2.1)
oranlar = [(2.0, 0.30), (2.0 * 2 ** (3 / 12), 0.22), (2.0 * 2 ** (7 / 12), 0.20), (4.0, 0.14 * lfo), (4.0 * 2 ** (3 / 12), 0.09 * lfo),
           (4.0 * 2 ** (7 / 12), 0.24 * lfo2), (8.0, 0.22 * (0.4 + 0.6 * lfo2)), (8.0 * 2 ** (3 / 12), 0.14 * lfo), (12.0, 0.09 * lfo2), (16.0, 0.05 * lfo)]
for o, g in oranlar:
    islak[:, 0] += ton(o, doku_zarf * g, +0.0035) * 0.5 + ton(o, doku_zarf * g, -0.0012) * 0.5
    islak[:, 1] += ton(o, doku_zarf * g, -0.0035) * 0.5 + ton(o, doku_zarf * g, +0.0012) * 0.5
# alcak ruzgar: suzulmus gurultu, bolum sonlarinda kabarir; ustune ince "hava" (bant gecirilmis gurultu)
ruzgar = yumusat(rng.normal(0, 1, N), 220) * (0.25 + 0.75 * doku_zarf) * 0.16 * (0.4 + 0.6 * ilerleme)
ham_g = rng.normal(0, 1, N)
hava = (yumusat(ham_g, 3) - yumusat(ham_g, 14)) * (0.3 + 0.7 * doku_zarf) * 0.09 * (0.5 + 0.5 * ilerleme)
islak[:, 0] += (ruzgar + hava).astype(np.float32); islak[:, 1] += (np.roll(ruzgar, 900) + np.roll(hava, 500)).astype(np.float32)


def kick(f0=96, f1=38, dur=0.7, g=1.0, tik=0.4):
    n = int(dur * SR); tt = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-tt * 24)
    ph = np.cumsum(2 * np.pi * f / SR)
    y = np.sin(ph) * np.exp(-tt * (5.0 / dur)) * (1 - np.exp(-tt * 900))
    y += yumusat(rng.normal(0, 1, n), 12) * np.exp(-tt * 160) * tik
    return (y * g).astype(np.float32)


def boom(g=1.0):
    """bolum vurusu: 60->27 Hz sub patlamasi + suzulmus gurultu darbesi, uzun kuyruk"""
    n = int(3.0 * SR); tt = np.arange(n) / SR
    f = 27 + 33 * np.exp(-tt * 6)
    ph = np.cumsum(2 * np.pi * f / SR)
    y = np.sin(ph) * np.exp(-tt * 1.6) * (1 - np.exp(-tt * 600))
    y += yumusat(rng.normal(0, 1, n), 30) * np.exp(-tt * 9) * 0.9
    y += yumusat(rng.normal(0, 1, n), 6) * np.exp(-tt * 40) * 0.35
    return (y * g).astype(np.float32)


def ters_kabarma(sure_s, g=1.0):
    """kesmeden once kabaran suzulmus gurultu (kesmeye dogru cekilir)"""
    n = int(sure_s * SR); tt = np.arange(n) / SR
    y = yumusat(rng.normal(0, 1, n), 24) * (tt / sure_s) ** 3
    return (y * g).astype(np.float32)


# kalp atisi / vurus izgarasi: her bolumde bpm'e gore; ilk bolumlerde lub-dub, sonra sert kick + yarim vurus tom + ceyrek tik
for bz in bolum_zaman:
    bas_s, b, kk, tarih, ad, ki, bit_s = bz
    if b is None: continue
    v = 60.0 / b
    tt = bas_s; i = 0
    while tt < bit_s - 0.02:
        p = tt / sure
        g = 0.55 + 0.45 * p
        ekle(kuru, kick(96, 36, 0.75, g * (1.0 if i % 2 == 0 else 0.85)), tt)
        ekle(islak, kick(96, 36, 0.75, g * 0.5), tt)
        if b < 80:
            ekle(kuru, kick(72, 40, 0.5, g * 0.5, 0.15), tt + 0.17)          # dub
        if b >= 95:
            ekle(kuru, kick(80, 48, 0.3, g * 0.38, 0.12), tt + v / 2)        # yarim vurus tom
        if b >= 105:
            for q in (0.25, 0.75):
                ekle(islak, kick(140, 90, 0.12, g * 0.18, 0.5), tt + v * q)  # ceyrek tik
        tt += v; i += 1
    # bolum basi: derin vurus, oncesinde kabarma
    ekle(kuru, boom(1.0 + 0.25 * (bas_s / sure)), bas_s)
    ekle(islak, boom(0.55), bas_s)
    ekle(islak, ters_kabarma(min(1.2, 60.0 / b * 1.5), 0.45 + 0.4 * (bas_s / sure)), bas_s - min(1.2, 60.0 / b * 1.5))

# acilis: baslik belirince derin vurus (0.5 sn) ve ZONE'da ikinci (0.8 sn)
ekle(kuru, boom(0.9), 0.5)
ekle(islak, boom(0.5), 0.5)
ekle(kuru, kick(70, 32, 1.2, 0.8, 0.1), 0.85)
# son kesit (boss) boyunca yukselis: perde kayar, gurultu acilir, tikler siklasir; kapanis kartinda tek buyuk vurus
yb = bolum_zaman[-1][0]
yuk_sure = 4.2
n = int(yuk_sure * SR); tt = np.arange(n) / SR
u = tt / yuk_sure
f = 55 * 2 ** (u ** 1.6 * 2.6)
ph = np.cumsum(2 * np.pi * f / SR)
yuk = np.sin(ph) * u ** 1.8 * 0.42 + np.sin(ph * 1.5) * u ** 2.5 * 0.12
yuk += yumusat(rng.normal(0, 1, n), 40) * u ** 2 * 0.22 + yumusat(rng.normal(0, 1, n), 4) * u ** 4 * 0.2
ekle(islak, yuk.astype(np.float32), yb - yuk_sure)
tk = yb - yuk_sure + 0.6; ara = 0.42
while tk < yb - 0.03:
    ekle(islak, kick(150, 95, 0.1, 0.22 + 0.3 * (tk - (yb - yuk_sure)) / yuk_sure, 0.6), tk)
    ara *= 0.86; tk += max(0.045, ara)
ekle(kuru, boom(1.45), yb)
ekle(islak, boom(0.9), yb)
ekle(kuru, kick(60, 28, 2.4, 0.9, 0.0), yb + 0.02)


# oynanis klipleri: oyunun kendi sesleri (olaylar), muzigin altinda
def wav(yol):
    hedef = os.path.join(S, "wav_onbellek", os.path.splitext(os.path.basename(yol))[0] + ".wav")
    os.makedirs(os.path.dirname(hedef), exist_ok=True)
    if not os.path.exists(hedef):
        subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-i", yol, "-ac", "2", "-ar", str(SR), "-c:a", "pcm_s16le", hedef], check=True)
    w = wave.open(hedef, "rb"); x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float32) / 32768.0; w.close()
    return x.reshape(-1, 2)


def kaynak_olaylari(klasor):
    out = []
    for l in open(os.path.join(klasor, "olaylar.txt"), encoding="utf-8").read().splitlines():
        p = l.split("|")
        out.append((int(p[0]), p[1], p[2:]))
    return out


ses_yollari = {}
for dd, _, fs in os.walk(os.path.join(P, "Assets", "Audio")):
    for f in fs:
        if os.path.splitext(f)[1].lower() in (".wav", ".mp3"):
            ses_yollari.setdefault(os.path.splitext(f)[0], os.path.join(dd, f))
SFX = 0.55
for i, it in enumerate(kesit_itemleri):
    if it[0] != "video" or not os.path.isdir(it[1]) or "olaylar.txt" not in os.listdir(it[1]):
        continue
    kaynak, bas = it[1], it[2]
    n_k = len(kesitler[i])
    if isinstance(bas, str):
        bas = olay_karesi(kaynak, bas)
    out0 = bas_kare[i] / FPS
    for kf, tip, d in kaynak_olaylari(kaynak):
        if not (bas - 1 <= kf < bas + n_k):
            continue
        tz = out0 + (kf - bas) / FPS
        if tip == "ates" and d[0] == "Ak47":
            ekle(islak, wav(os.path.join(P, r"Assets\Audio\Weapons\Taramalises.wav")), tz, 0.6 * SFX)
        elif tip == "sarjor":
            ekle(islak, wav(os.path.join(P, r"Assets\Audio\Weapons\Sarjordoldurma.wav")), tz, 0.7 * SFX)
        elif tip == "kutu_alindi":
            ekle(islak, wav(os.path.join(P, r"Assets\Audio\Other\MermiAlma.wav")), tz, 0.8 * SFX)
        elif tip == "silah":
            ekle(islak, wav(os.path.join(P, r"Assets\Audio\Uretilen\silah_degistir.wav")), tz, 0.6 * SFX)
        elif tip == "havuz":
            ad, v = d[0], float(d[1].replace(",", "."))
            mes = float(d[4].replace(",", ".")); dmin = float(d[5]); bl = float(d[3].replace(",", "."))
            g = v if bl < 0.5 else v * min(1.0, dmin / max(mes, dmin))
            if ad in ("vurus_tik", "lamba_cizirti_1", "lamba_cizirti_2", "telsiz_4", "metal_gicirti_1", "dalga_sireni"):
                continue
            if ad.startswith("bomba_patlama"):
                g = max(g, 0.8)
            if ad in ses_yollari:
                ekle(islak, wav(ses_yollari[ad]), tz, g * 0.7 * SFX)

# yanki (reverb): sentetik darbe yaniti (1.9 sn, suzulmus gurultu, iki kanal ayri), FFT evrisimi
IRn = int(1.9 * SR); itt = np.arange(IRn) / SR
def ir(seed):
    r = np.random.default_rng(seed).normal(0, 1, IRn)
    r = yumusat(r, 5) * np.exp(-itt * 3.4) * (1 - np.exp(-itt * 400))
    r[: int(0.02 * SR)] = 0            # on gecikme
    return r / np.sqrt(np.sum(r ** 2))
L_ = 1 << int(np.ceil(np.log2(N + IRn)))
def yankila(x, seed):
    X = np.fft.rfft(x.astype(np.float64), L_); Hh = np.fft.rfft(ir(seed), L_)
    return np.fft.irfft(X * Hh, L_)[:N]
mix = kuru.astype(np.float64)
mix[:, 0] += islak[:, 0] + 0.55 * yankila(islak[:, 0], 11) * 6.0
mix[:, 1] += islak[:, 1] + 0.55 * yankila(islak[:, 1], 12) * 6.0
# 2 sn sessizlik kuyrugu yok: kapanis kartinda sub soner, yanki kuyrugu kartla biter
p99 = float(np.percentile(np.abs(mix), 99.9))
mix *= 0.82 / max(p99, 1e-6)
m = np.abs(mix); diz = 0.72
mix = np.where(m > diz, np.sign(mix) * (diz + (1 - diz) * np.tanh((m - diz) / (1 - diz))), mix).astype(np.float32)
rms = 20 * np.log10(np.sqrt(np.mean(mix ** 2)) + 1e-9)
print("ses rms %.1f dBFS, tepe %.2f" % (rms, float(np.abs(mix).max())))
# bolum bolum seviye (kontrol)
for bz in bolum_zaman:
    a, b = int(bz[0] * SR), int(bz[6] * SR)
    if b > a:
        print("  %-28s rms %.1f" % ((bz[4] or "kart"), 20 * np.log10(np.sqrt(np.mean(mix[a:b] ** 2)) + 1e-9)))
ses = os.path.join(S, "surec3_ses.wav")
with wave.open(ses, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((np.clip(mix, -1, 1) * 32767).astype("<i2").tobytes())
subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-framerate", str(FPS), "-i", os.path.join(KARE, "f_%05d.jpg"), "-i", ses,
                "-vf", "scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p", "-c:v", "libx264", "-preset", "slow", "-crf", "19",
                "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv",
                "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "-shortest", CIKTI], check=True)
print("yazildi", CIKTI, os.path.getsize(CIKTI) // 1024, "KB")
