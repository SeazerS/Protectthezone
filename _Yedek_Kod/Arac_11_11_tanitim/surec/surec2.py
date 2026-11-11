"""gelistirme sureci montaji 2: yavastan hizlanan kurgu + kesmelere oturan gerilim muzigi (sentetik), araya oynanis klipleri
kullanim: python surec2.py <cikti.mp4> [-sadeceSes]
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
KARE = os.path.join(S, "surec2_kare")
os.makedirs(KARE, exist_ok=True)
if not SADECE_SES:
    for f in glob.glob(os.path.join(KARE, "*.jpg")):
        os.remove(f)
AMBER, BEYAZ, SOLUK = (0xFF, 0xAF, 0x1F), (0xEA, 0xF0, 0xF5), (0x8E, 0x9B, 0xA9)
rng = np.random.default_rng(5)
KL = os.path.join(S, "klipler3")
KAR = os.path.join(S, "karantina2")

# ------------------------------------------------------------------ kesit listesi (sure: sn; basta yavas, sona dogru hizlanir)
# ("resim", yol, sure, kirp)   ("video", kaynak klasor | mp4, bas (kare | sn), sure, odak, zoom)   ("kod", dosya, bas satir, n, sure)   ("log", yol, sure)   ("bolum", tarih, ad)
L = [
    ("bolum", "08.09", "İLK PROTOTİP"),
    ("video", os.path.join(S, "surec_kaynak", "v1"), 0, 2.6, None, 1.0),
    ("video", os.path.join(MASA, "VİDEO2.mp4"), 2.2, 2.4, (0.27, 0.27), 1.6),
    ("video", os.path.join(MASA, "Reload.mp4"), 7.0, 2.2, (0.27, 0.27), 1.6),
    ("bolum", "28.10", "ÇEVRE MİMARİSİ"),
    ("resim", os.path.join(Y, r"Arac_29_10_aksam\sonuclar\3_SampleScene_oyun.png"), 2.0, None),
    ("resim", os.path.join(Y, r"Arac_30_10_sehir\goruntu\sonra_baslangic_gunduz.png"), 1.8, None),
    ("resim", os.path.join(KS, "09_harita_ustten.png"), 1.5, None),
    ("resim", os.path.join(KS, "03_cadde_orta_gunduz.png"), 1.3, None),
    ("resim", os.path.join(KS, r"3_tur\14_siperler_gunduz.png"), 1.2, None),
    ("bolum", "30.10", "ZOMBİLER"),
    ("resim", os.path.join(Y, r"Arac_31_10_his\goruntu\zombi_tepki.png"), 1.3, (0, 0, 0.5, 0.5)),
    ("resim", os.path.join(Y, r"Arac_02_11_vurus\goruntu\pence_copzombie.jpg"), 1.1, (0, 0, 0.5, 0.5)),
    ("resim", os.path.join(Y, r"Arac_03_11_kan_duyuru\montaj_yara_once.jpg"), 0.9, (0, 0, 0.5, 0.5)),
    ("resim", os.path.join(Y, r"Arac_03_11_kan_duyuru\montaj_yara_Girlscout.jpg"), 1.0, None),
    ("resim", os.path.join(Y, r"Arac_04_11_zemin_yazi\resim\once_oyun_hulk_yurume_yan.png"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_04_11_zemin_yazi\resim\sonra_oyun_hulk_yurume_yan.png"), 0.8, None),
    ("bolum", "31.10", "TASARIM"),
    ("resim", os.path.join(Y, r"Arac_31_10_his\arayuz\once_ui_karantina\1_hud_1920x1080.jpg"), 1.0, None),
    ("resim", os.path.join(Y, r"Arac_31_10_his\arayuz\sonra_ui3_karantina\1_hud_1920x1080.jpg"), 1.0, None),
    ("resim", os.path.join(Y, r"Arac_03_11_gorsel\montaj_menu.jpg"), 0.9, None),
    ("resim", os.path.join(Y, r"Arac_10_11_balta2\resim\bosta_yeni_bicim.png"), 0.9, None),
    ("resim", os.path.join(Y, r"Arac_30_10_duzen\goruntu\yanki_protokolu.png"), 0.9, None),
    ("bolum", "", "KOD"),
    ("kod", os.path.join(P, r"Assets\Script\Dusman.cs"), 6, 19, 1.5),
    ("kod", os.path.join(P, r"Assets\Script\Silahlar\Balta.cs"), 6, 21, 1.3),
    ("bolum", "", "OYNANIŞ"),
    ("video", KL, "seg:sarjor+20", 1.6, None, 1.0),        # keles sikma + sarjor
    ("video", KL, "ev:sarjor-6", 1.5, None, 1.0),
    ("video", KL, "ev:kutu_alindi-30", 1.5, None, 1.0),     # yerden mermi kutusu
    ("video", KL, "seg:silah_degis+2", 1.3, None, 1.0),     # silah degistirme
    ("video", KAR, 985, 0.9, None, 1.0),                    # pompali
    ("video", KAR, 1075, 0.9, None, 1.0),                   # cift namlu
    ("video", KAR, 1532, 0.8, None, 1.0),                   # balta agir
    ("video", KAR, 1718, 0.9, None, 1.0),                   # bomba patlama
    ("bolum", "", "TESTLER"),
    ("resim", os.path.join(Y, r"Arac_30_10\test_sonuclari\silah\tepme_egrileri.png"), 0.8, None),
    ("resim", os.path.join(Y, r"Arac_31_10_his\goruntu\durbun_atis.png"), 0.7, (0, 0, 0.5, 1)),
    ("log", os.path.join(S, r"..\test_11_11_can\can\sonuc.txt"), 1.1),
    ("resim", os.path.join(Y, r"Arac_10_11_carpistirici\resim_once\Bus_1_yan.png"), 0.5, None),
    ("resim", os.path.join(Y, r"Arac_10_11_carpistirici\resim_sonra\Bus_1_yan.png"), 0.5, None),
    ("bolum", "01.11", "ATMOSFER"),
    ("resim", os.path.join(KS, "08_geri_bakis_gece.png"), 0.6, None),
    ("resim", os.path.join(Y, r"Arac_02_11_ates\goruntu\sonra_karantina_gece.jpg"), 0.6, (0, 0, 1, 0.45)),
    ("resim", os.path.join(Y, r"Arac_03_11_gorsel\giris_1_1,8.jpg"), 0.55, None),
    ("resim", os.path.join(Y, r"Arac_03_11_gorsel\giris_5_18,0.jpg"), 0.5, None),
    ("resim", os.path.join(Y, r"Arac_02_11_ates\goruntu\sonra_giris_karantina_10-19sn.jpg"), 0.5, (0, 0, 0.5, 0.5)),
    ("resim", os.path.join(Y, r"Arac_01_11_giris\gece\goruntu\gece_sehir.jpg"), 0.45, None),
    ("resim", os.path.join(Y, r"Arac_11_11_acilis\v3\resim\g_11_65_yuz.png"), 0.4, None),
    ("resim", os.path.join(Y, r"Arac_11_11_acilis\v3\resim\g_14_60.png"), 0.45, None),
    ("video", KAR, 1962, 0.9, None, 1.0),                   # boss + patlama (son)
]


def font(px, mono=False):
    return ImageFont.truetype(MONO if mono else FONT, px)


def harfli(d, xy, metin, f, renk, bosluk):
    x, y = xy
    for c in metin:
        d.text((x, y), c, font=f, fill=renk, anchor="ls")
        x += d.textlength(c, font=f) + bosluk


def etiket_kati(tarih, ad):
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


# ------------------------------------------------------------------ kareler
kesitler, etiket_zaman, bekleyen, kesit_itemleri = [], [], None, []
for it in L:
    if it[0] == "bolum":
        bekleyen = (it[1], it[2]); continue
    if it[0] == "resim":
        _, yol, sure, kirp = it
        if not os.path.exists(yol):
            print("YOK:", yol); continue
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
        _, kaynak, bas, sure, odak, zoom = it
        n = int(round(sure * FPS))
        if os.path.isdir(kaynak):
            b0 = olay_karesi(kaynak, bas) if isinstance(bas, str) else int(bas)
            n = min(n, len(glob.glob(os.path.join(kaynak, "f_*.jpg"))) - b0)
        if SADECE_SES:
            kareler = [None] * n
        else:
            ham = video_kareleri(kaynak, bas, sure)[:n]
            kareler = []
            for k, im in enumerate(ham):
                tuval = im if im.size == (W, H) else sigdir(im)
                t = k / max(1, len(ham) - 1)
                kareler.append(yakinlas(tuval, 1.0 + (zoom - 1.0) * (0.3 + 0.7 * t), odak) if zoom > 1 else tuval)
            n = len(kareler)
    elif it[0] == "kod":
        _, yol, bas, ns, sure = it
        n = int(round(sure * FPS))
        kareler = [None] * n if SADECE_SES else kod_kareleri(yol, bas, ns, n)
    elif it[0] == "log":
        _, yol, sure = it
        n = int(round(sure * FPS))
        kareler = [None] * n if SADECE_SES else log_kareleri(os.path.abspath(yol), n)
    else:
        continue
    kesitler.append(kareler)
    kesit_itemleri.append(it)
    if bekleyen is not None:
        etiket_zaman.append((len(kesitler) - 1, bekleyen)); bekleyen = None

GECIS = 4
bas_kare, k = [], 0
for i, kareler in enumerate(kesitler):
    bas_kare.append(k)
    k += len(kareler) - (GECIS if i > 0 else 0)
toplam = k
SON_FADE = int(0.8 * FPS)
kesme = [b / FPS for b in bas_kare[1:]]
print("kare", toplam, "sure %.1f sn, kesit %d" % (toplam / FPS, len(kesitler)))

if not SADECE_SES:
    cikti = []
    for i, kareler in enumerate(kesitler):
        if i == 0:
            cikti.extend(kareler); continue
        for j in range(min(GECIS, len(kareler))):
            cikti[-GECIS + j] = Image.blend(cikti[-GECIS + j], kareler[j], (j + 1) / (GECIS + 1))
        cikti.extend(kareler[GECIS:])
    ETIKET_SURE, ETIKET_GECIS = int(2.4 * FPS), int(0.3 * FPS)
    etiketler = [(bas_kare[i] + 4, bas_kare[i] + 4 + ETIKET_SURE, etiket_kati(*e)) for i, e in etiket_zaman]
    siyah = Image.new("RGB", (W, H), (0, 0, 0))
    for k, im in enumerate(cikti):
        for b, s, kat in etiketler:
            if b <= k < s:
                a = min(1.0, (k - b) / ETIKET_GECIS, (s - 1 - k) / ETIKET_GECIS)
                kat2 = kat if a >= 1 else Image.merge("RGBA", kat.split()[:3] + (kat.split()[3].point(lambda v: int(v * a)),))
                im = Image.alpha_composite(im.convert("RGBA"), kat2).convert("RGB")
        if k < int(1.0 * FPS):
            im = Image.blend(siyah, im, k / (1.0 * FPS))
        if k >= toplam - SON_FADE:
            im = Image.blend(im, siyah, (k - (toplam - SON_FADE) + 1) / SON_FADE)
        im.save(os.path.join(KARE, "f_%05d.jpg" % k), quality=93)
    print("kareler yazildi")

# ------------------------------------------------------------------ muzik: kesmelere oturan gerilim (dron + nabiz + vuruslar + yukselis)
sure = toplam / FPS
N = int(sure * SR)
t = np.arange(N) / SR
mix = np.zeros((N, 2), dtype=np.float32)
ilerleme = np.clip(t / sure, 0, 1)                      # 0..1


def ekle(x, bas, g=1.0):
    i = int(bas * SR); j = min(N, i + len(x))
    if j > i:
        mix[i:j] += (x[: j - i] * g)[:, None] if x.ndim == 1 else x[: j - i] * g


# dron: iki kalin sinus + yavas titresim, zamanla kalinlasip acilir
dron = (0.20 * np.sin(2 * np.pi * 55 * t) + 0.10 * np.sin(2 * np.pi * 82.4 * t + 0.4) + 0.05 * np.sin(2 * np.pi * 110 * t) * (0.5 + 0.5 * np.sin(2 * np.pi * 0.13 * t)))
dron *= 0.65 + 0.35 * ilerleme
# ust ton: 164.8 Hz, sadece ikinci yarida, giderek acilir
dron += 0.06 * np.sin(2 * np.pi * 164.8 * t) * np.clip((ilerleme - 0.45) / 0.4, 0, 1)
# ruzgar / gurultu: alcak gecirilmis gurultu, dalgalanir, sonda artar
gur = np.convolve(rng.normal(0, 1, N).astype(np.float32), np.ones(300) / 300, mode="same")
gur *= 0.5 * (0.35 + 0.35 * np.sin(2 * np.pi * 0.07 * t + 1.2)) * (0.6 + 0.8 * ilerleme)
ekle(dron.astype(np.float32), 0, 0.55)
ekle(gur.astype(np.float32), 0, 0.35)


def vurus(f0, sure_s, perde_dus=1.6, g=1.0):
    n = int(sure_s * SR); tt = np.arange(n) / SR
    y = np.sin(2 * np.pi * (f0 * (1 + perde_dus * np.exp(-tt * 12))) * tt) * np.exp(-tt * (4.0 / sure_s))
    y += np.convolve(rng.normal(0, 1, n), np.ones(40) / 40, mode="same") * np.exp(-tt * 30) * 0.5
    return (y * g).astype(np.float32)


# nabiz: aralik her kesitin suresine baglanir (uzun kesit = yavas nabiz, kisa = hizli); kesmelerde daha sert vurus
sinirlar = [0.0] + kesme + [sure]
for i in range(len(sinirlar) - 1):
    a, b = sinirlar[i], sinirlar[i + 1]
    d = b - a
    adim = max(0.22, min(1.2, d / 2))      # kesit basina 2+ nabiz
    p = ilerleme[int(a * SR)]
    k = 0
    tt = a
    while tt < b - 0.05:
        g = (0.9 if k == 0 else 0.5) * (0.45 + 0.55 * p)
        ekle(vurus(46, 0.35, 1.4, g), tt)
        tt += adim; k += 1
# bolum baslarina derin vurus
for i, _ in etiket_zaman:
    ekle(vurus(38, 1.4, 2.0, 1.1), bas_kare[i] / FPS)
# son 6 sn: yukselis (gurultu suzgec acilir + perde yukselir), son kesitte kesme
yb = max(0.0, sure - 6.0)
n = int((sure - yb) * SR); tt = np.arange(n) / SR
yuk = np.sin(2 * np.pi * (70 + 90 * (tt / 6.0) ** 2) * tt) * (tt / 6.0) ** 1.5 * 0.35
yuk += np.convolve(rng.normal(0, 1, n), np.ones(int(60 - 50 * 0.9)) / 10, mode="same") * (tt / 6.0) ** 2 * 0.25
ekle(yuk.astype(np.float32), yb)
# en son: tek derin vurus + sessizlik
ekle(vurus(34, 2.0, 2.2, 1.3), sure - 0.95)
# kesmelerde ince tik (ui_uzerine, hafif)
def wav(yol):
    hedef = os.path.join(S, "wav_onbellek", os.path.splitext(os.path.basename(yol))[0] + ".wav")
    os.makedirs(os.path.dirname(hedef), exist_ok=True)
    if not os.path.exists(hedef):
        subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-i", yol, "-ac", "2", "-ar", str(SR), "-c:a", "pcm_s16le", hedef], check=True)
    w = wave.open(hedef, "rb"); x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float32) / 32768.0; w.close()
    return x.reshape(-1, 2)
tik = wav(os.path.join(P, r"Assets\Audio\Uretilen\ui_uzerine.wav"))
for tt_ in kesme:
    ekle(tik, tt_, 0.12)
# oynanis klipleri: oyunun kendi sesleri (olaylar) - keles atisi, sarjor, kutu alma, silah degistirme, pompali, patlama
def kaynak_olaylari(klasor):
    out = []
    for l in open(os.path.join(klasor, "olaylar.txt"), encoding="utf-8").read().splitlines():
        p = l.split("|")
        out.append((int(p[0]), p[1], p[2:]))
    return out
klip_sayac = 0
for i, it in enumerate(kesit_itemleri):
    if it[0] != "video" or not os.path.isdir(it[1]) or "olaylar.txt" not in os.listdir(it[1]):
        continue
    kaynak, bas, sure_k = it[1], it[2], it[3]
    if isinstance(bas, str):
        bas = olay_karesi(kaynak, bas)
    out0 = bas_kare[i] / FPS
    for kf, tip, d in kaynak_olaylari(kaynak):
        if not (bas - 1 <= kf < bas + int(sure_k * FPS)):
            continue
        tz = out0 + (kf - bas) / FPS
        if tip == "ates" and d[0] == "Ak47":
            ekle(wav(os.path.join(P, r"Assets\Audio\Weapons\Taramalises.wav")), tz, 0.6)
        elif tip == "sarjor":
            ekle(wav(os.path.join(P, r"Assets\Audio\Weapons\Sarjordoldurma.wav")), tz, 0.7)
        elif tip == "kutu_alindi":
            ekle(wav(os.path.join(P, r"Assets\Audio\Other\MermiAlma.wav")), tz, 0.8)
        elif tip == "silah":
            ekle(wav(os.path.join(P, r"Assets\Audio\Uretilen\silah_degistir.wav")), tz, 0.6)
        elif tip == "havuz":
            ad, v = d[0], float(d[1].replace(",", "."))
            mes = float(d[4].replace(",", ".")); dmin = float(d[5]); bl = float(d[3].replace(",", "."))
            g = v if bl < 0.5 else v * min(1.0, dmin / max(mes, dmin))
            if ad in ("vurus_tik", "lamba_cizirti_1", "lamba_cizirti_2", "telsiz_4", "metal_gicirti_1", "dalga_sireni"):
                continue
            if ad.startswith("bomba_patlama"):
                g = max(g, 0.8)
            yol = None
            for kok in (os.path.join(P, "Assets", "Audio"),):
                for dd, _, fs in os.walk(kok):
                    for f in fs:
                        if os.path.splitext(f)[0] == ad and os.path.splitext(f)[1].lower() in (".wav", ".mp3"):
                            yol = os.path.join(dd, f)
            if yol:
                ekle(wav(yol), tz, g * 0.7)

p99 = float(np.percentile(np.abs(mix), 99.9))
mix *= 0.8 / max(p99, 1e-6)
m = np.abs(mix); diz = 0.7
mix = np.where(m > diz, np.sign(mix) * (diz + (1 - diz) * np.tanh((m - diz) / (1 - diz))), mix).astype(np.float32)
print("ses rms %.1f dBFS, tepe %.2f" % (20 * np.log10(np.sqrt(np.mean(mix ** 2)) + 1e-9), float(np.abs(mix).max())))
ses = os.path.join(S, "surec2_ses.wav")
with wave.open(ses, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((np.clip(mix, -1, 1) * 32767).astype("<i2").tobytes())
subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-framerate", str(FPS), "-i", os.path.join(KARE, "f_%05d.jpg"), "-i", ses,
                "-vf", "scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p", "-c:v", "libx264", "-preset", "slow", "-crf", "19",
                "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv",
                "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "-shortest", CIKTI], check=True)
print("yazildi", CIKTI, os.path.getsize(CIKTI) // 1024, "KB")
