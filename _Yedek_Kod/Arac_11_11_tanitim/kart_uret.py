"""tanitim videosu yazi kartlari: seffaf 1920x1080 PNG (oyunun Russo One fontu, menu renkleri)
kullanim: python kart_uret.py <cikti klasoru>
"""
import sys, os
from PIL import Image, ImageDraw, ImageFont, ImageFilter

FONT = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone\Assets\Font\RussoOne-Regular.ttf"
W, H = 1920, 1080
AMBER = (0xFF, 0xAF, 0x1F)
BEYAZ = (0xEA, 0xF0, 0xF5)
SOLUK = (0x8E, 0x9B, 0xA9)
cikti = sys.argv[1]
os.makedirs(cikti, exist_ok=True)


def font(px):
    return ImageFont.truetype(FONT, px)


def golge_yaz(img, xy, metin, f, renk, hiza="la", bosluk=0):
    """arkasi bulanik golgeli yazi (okunurluk)"""
    gol = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(gol)
    yaz(d, xy, metin, f, (0, 0, 0, 230), hiza, bosluk)
    gol = gol.filter(ImageFilter.GaussianBlur(6))
    img.alpha_composite(gol)
    d = ImageDraw.Draw(img)
    yaz(d, xy, metin, f, renk + (255,), hiza, bosluk)


def genislik(d, metin, f, bosluk):
    if bosluk <= 0:
        return d.textlength(metin, font=f)
    return sum(d.textlength(c, font=f) for c in metin) + bosluk * (len(metin) - 1)


def yaz(d, xy, metin, f, renk, hiza="la", bosluk=0):
    x, y = xy
    if bosluk <= 0:
        d.text((x, y), metin, font=f, fill=renk, anchor=hiza)
        return
    # harf araligi: tek tek
    g = genislik(d, metin, f, bosluk)
    if hiza[0] == "m":
        x -= g / 2
    elif hiza[0] == "r":
        x -= g
    for c in metin:
        d.text((x, y), c, font=f, fill=renk, anchor="l" + hiza[1])
        x += d.textlength(c, font=f) + bosluk


def alt_bant(ad, baslik, alt=None, y0=860):
    """sol altta kucuk kusak: amber cizgi + baslik + soluk alt satir (oyun ici kartlar HUD'un ustunde: y0 700)"""
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    x0 = 96
    # yari seffaf koyu zemin, soldan saga solan
    zemin = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    zd = ImageDraw.Draw(zemin)
    gen = 760
    for i in range(gen):
        a = int(150 * (1 - (i / gen) ** 1.6))
        zd.line([(x0 - 24 + i, y0 - 30), (x0 - 24 + i, y0 + 110)], fill=(6, 8, 10, a))
    img.alpha_composite(zemin)
    d = ImageDraw.Draw(img)
    d.rectangle([x0 - 24, y0 - 30, x0 - 18, y0 + 110], fill=AMBER + (255,))
    golge_yaz(img, (x0, y0), baslik, font(54), BEYAZ, "la", 4)
    if alt:
        golge_yaz(img, (x0 + 2, y0 + 72), alt, font(24), SOLUK, "la", 5)
    img.save(os.path.join(cikti, ad + ".png"))


def orta_kart(ad, baslik, alt=None, buyuk=112):
    """ortada buyuk yazi (tam kart)"""
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    golge_yaz(img, (W / 2, H / 2 - (34 if alt else 0)), baslik, font(buyuk), BEYAZ, "mm", 10)
    if alt:
        d = ImageDraw.Draw(img)
        d.rectangle([W / 2 - 60, H / 2 + 44, W / 2 + 60, H / 2 + 48], fill=AMBER + (255,))
        golge_yaz(img, (W / 2, H / 2 + 92), alt, font(30), SOLUK, "mm", 8)
    img.save(os.path.join(cikti, ad + ".png"))


def son_kart(ad):
    """kapanis: PROTECT THE ZONE + teknoloji satiri"""
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    golge_yaz(img, (W / 2, H / 2 - 110), "PROTECT THE", font(74), BEYAZ, "mm", 16)
    golge_yaz(img, (W / 2, H / 2 + 10), "ZONE", font(190), AMBER, "mm", 24)
    d = ImageDraw.Draw(img)
    d.rectangle([W / 2 - 160, H / 2 + 150, W / 2 + 160, H / 2 + 154], fill=AMBER + (255,))
    golge_yaz(img, (W / 2, H / 2 + 200), "UNITY  ·  C#  ·  URP", font(30), SOLUK, "mm", 8)
    golge_yaz(img, (W / 2, H / 2 + 250), "DALGA SAVUNMASI  ·  BİRİNCİ ŞAHIS", font(24), SOLUK, "mm", 6)
    img.save(os.path.join(cikti, ad + ".png"))


alt_bant("k_menu", "ANA MENÜ", "HARİTA  ·  ZORLUK  ·  REKORLAR")
alt_bant("k_giris", "GİRİŞ SİNEMATİĞİ", "HER HARİTADA AYRI SENARYO")
alt_bant("k_karantina", "KARANTİNA SOKAĞI", "DALGA SAVUNMASI", 700)
alt_bant("k_silahlar", "5 SİLAH", "AK-47  ·  POMPALI  ·  MAGNUM  ·  SNİPER  ·  BALTA", 700)
alt_bant("k_balta", "KARA BALTA", "HAFİF / AĞIR VURUŞ  ·  CAN SİSTEMİ", 700)
alt_bant("k_bomba", "BOMBA", "TUT, NİŞANLA, FIRLAT", 700)
alt_bant("k_boss", "BOSS DALGASI", "EVRELİ BOSS  ·  ÖLDÜRME SERİSİ", 700)
alt_bant("k_sehir", "ŞEHİR MERKEZİ", "GECE  ·  EL FENERİ  ·  İKİ TRAFO", 700)
alt_bant("k_dalga", "DALGA SAVUNMASI", "5 DALGA  ·  ZORLUK  ·  YANKI PROTOKOLÜ", 700)
orta_kart("k_amac", "BÖLGEYİ KORU", "JENERATÖRÜ ZOMBİLERDEN KORU, DALGALARI ATLAT")
son_kart("k_son")
print("kartlar hazir:", cikti)
