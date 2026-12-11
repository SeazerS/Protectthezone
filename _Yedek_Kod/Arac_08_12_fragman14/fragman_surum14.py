# -*- coding: utf-8 -*-
"""FRAGMAN 7. SURUM (30.11): kullanici "fragmani begenmedim, cok daha iyisini yap; 90-100 sn; LinkedIn tanitimi; Yanki protokolu
temel ayrim; sinirlarini zorla". Yeni sinematik cekimler (TanitimCek8: serbest kamera, dolly, alcak aci, tele), yeni boss sozu, yeniden kurgu.
Asagisi 6. surumun aciklamasi:
FRAGMAN 6. SURUM (27.11): 5. surumun ~70 sn kisa hali (kullanici: "cok uzun geldi; kisa ve oz, etkisi yuksek, anlasilir;
vurgu noktalarini unutma"). KURGU blogu kurgu6_blok.py'den; render_surum6.ps1 -> masaustu Fragman_LinkedIn6.mp4.
Asagisi 5. surumun aciklamasi:
FRAGMAN 5. SURUM (26.11 aksam): kullanici "fragman biraz uzun, 110-140 sn olsun; Yanki protokolunu vurgula, oyunun en buyuk farki;
bazi zombileri binanin icinde oldurmussun, orayi duzenle; ilk vurus noktasi burasi, kusursuzunu ver".
Yanki perdesi Karantina'nin acik sokaginda yeniden cekildi (TanitimCek7 -tcMod yanki7, E:\\ptz_out\\fragman7\\yanki7): ayni kayit uc aci
(yan profil + dogus / omuz ustu + sonme / arkadan yan yana rezonans), kayip yanki, mudahale, bossa ates eden yanki. render_surum5.ps1 ->
masaustu Fragman_LinkedIn5.mp4.
Asagisi 4. surumun aciklamasi:
FRAGMAN 4. SURUM (26.11): 3. surum + 20-26.11 eklentileri (silah incelemesi / magnum cevirme, bomba 2.0, patlayici FIRSAT + zincir,
jenerator destegi sok, gece: arama helikopteri / lamba basi / ufuk catismasi / ruzgar, boss sersemligi, GOREV brifing karti, rutbe terfisi + sicil).
Yeni cekimler TanitimCek6 (E:\\ptz_out\\fragman6\\yeni_k | gece | sersem | arayuz); render_surum4.ps1 -> masaustu Fragman_LinkedIn4.mp4.
Asagisi 3. surumun aciklamasi:
FRAGMAN 3. SURUM (19.11 gece): 2. surumun (fragman_korku.py) gorunusu + gerilimi, iki fark:
1) atislar kafaya ve govdeye: oyun kayitlari TanitimCek5 ile yeniden cekildi (nisan kafa / gogus kemigine kilitli; fragman5\\*).
2) YANKI PROTOKOLU kendi perdesi: kayit (KAYIT ust yazisi) -> geri sarma -> oynatma (yanki dogar) -> bolunmus ekran (DALGA 1 SEN |
   DALGA 2 YANKIN, ayni an) -> rezonans -> yanki bombasi -> mudahale -> kirmizi kayip yanki -> GECMISIN SENINLE SAVASIR.
   Tarz: hologram kartlari (harfler cozulerek gelir, tarama cizgisi, RGB kayma), kamera ust yazisi, VHS geri sarma; ses: gecikmeli (yankili)
   arpej, bant durmasi + geri sarma, yankinin atislari yankilanir; bossta yanki da ates eder.
kullanim: python fragman_surum7.py <cikti.mp4> [-sadeceSes] [-hizli] [-kontak] [-sadece etiket,..] [-parca i/n] [-ornek sn,sn,..]
  -parca i/n: sadece si % n == i kesitlerinin karelerini yazar (paralel render; ses yok). Sonra -sadeceSes ile ses + birlestirme.
  -ornek: verilen saniyelerin / etiket+kare karelerini E:\\ptz_out\\fragman5\\ornek3.jpg'ye koyar.
"""
import sys, os, glob, wave, subprocess, math
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops

W, H, FPS, SR = 1920, 1080, 30, 44100
P = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone"
S = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\tanitim"   # 12.11 kareleri
FF = r"E:\ptz_tts\ffmpeg\ffmpeg.exe"                 # 03.12: kalici yer (eski oturumun gecici klasoru silinebilir)
FONT = os.path.join(P, "Assets", "Font", "RussoOne-Regular.ttf")
OUT4 = r"E:\ptz_out\fragman4"
OUT = r"E:\ptz_out\fragman5"
BAR = 138                      # 2.39:1 serit
CIKTI = sys.argv[1]
SADECE_SES = "-sadeceSes" in sys.argv
HIZLI = "-hizli" in sys.argv
KONTAK = "-kontak" in sys.argv
SADECE = sys.argv[sys.argv.index("-sadece") + 1].split(",") if "-sadece" in sys.argv else None
PARCA = tuple(int(v) for v in sys.argv[sys.argv.index("-parca") + 1].split("/")) if "-parca" in sys.argv else None
ORNEK = sys.argv[sys.argv.index("-ornek") + 1].split(",") if "-ornek" in sys.argv else None      # saniye ya da etiket+kare
OUT6 = r"E:\ptz_out\fragman6"
OUT7 = r"E:\ptz_out\fragman7"
OUT8 = r"E:\ptz_out\fragman8"
OUT9 = r"E:\ptz_out\fragman9"
OUT13 = r"E:\ptz_out\fragman13"                  # 13. surum: Ingilizce cekimler
OUT14 = r"E:\ptz_out\fragman14"                  # 14. surum: 08.12 kaynagindan cekimler
KARE = os.path.join(OUT14, "fragman_kare14")
ESKI_KARE = os.path.join(OUT13, "fragman_kare13")         # ornek: ustte 8. surum
os.makedirs(KARE, exist_ok=True)
if not SADECE_SES and SADECE is None and not KONTAK and PARCA is None and ORNEK is None:
    for f in glob.glob(os.path.join(KARE, "*.jpg")):
        os.remove(f)
AMBER, BEYAZ, SOLUK, KIRMIZI, MAVI = (0xFF, 0xAF, 0x1F), (0xEA, 0xF0, 0xF5), (0x8E, 0x9B, 0xA9), (0xFF, 0x4A, 0x3A), (0x6F, 0xE3, 0xFF)
rng = np.random.default_rng(3)

# kaynaklar
MRK = os.path.join(OUT14, "marka")                       # WinterAp marka karti (5.3 sn, video_ses.wav)
ACI = r"E:\ptz_out\acilis8\video"                     # acilis 8: acil durum yayini (21.5 sn, video_ses.wav; kare = (t-0.1)*30)
KIL = os.path.join(OUT14, "sonmermi")         # son mermi kamerasi (9.2 sn, ses.wav)
S4 = os.path.join(OUT4, "sehir4")                     # 2. surum Sehir cekimi: sadece atissiz kareler (bilincalti yuz, dugme)
BK = os.path.join(OUT4, "bosskuzey")                  # boss kuzeyden: oyunun sinematigi + isaret (atis yok; ses olaylari buradan)
K6 = os.path.join(OUT, "karantina6")                  # 3. surum: Karantina, nisan kafa / gogus
S5 = os.path.join(OUT, "sehir5")                      # 3. surum: Sehir, nisan kafa / gogus
B2 = os.path.join(OUT, "boss2")                       # 3. surum: HUD'lu boss dovusu + bossa ates eden yanki
Y6 = os.path.join(OUT, "yanki6")                      # 3. surum: YANKI PROTOKOLU (dalga 1 kaydi, dalga 2 oynatma, rezonans, kayip, mudahale)
YK = os.path.join(OUT6, "yeni_k")                    # 4. surum: Karantina gece: inceleme, FIRSAT + zincir, sok, bomba 2.0
GC = os.path.join(OUT6, "gece")                      # 4. surum: helikopter, lamba basi, ufuk catismasi, ruzgar
SRS = os.path.join(OUT6, "sersem")                   # 4. surum: Karantina boss centik -> SERSEMLEDI + FIRSAT
AY = os.path.join(OUT6, "arayuz")                    # 4. surum: GOREV brifing karti, terfi damgasi
Y7 = os.path.join(OUT14, "yanki7f")                   # 5. surum: YANKI PROTOKOLU Karantina acik sokak (kayit, profil, omuz, yanyana, kayip, mudahale, boss)
SICIL4 = os.path.join(OUT6, "resim", "sicil_efsane.jpg")
ROZET4 = os.path.join(OUT6, "resim", "rozet_tabakasi.jpg")
F1 = os.path.join(S, "fragman1c")                     # 12.11 sinematik planlar (giris motoru: lamba, surukle, ciglik, dev, patlama, vinc, yuz)
F3 = os.path.join(S, "fragman3")                      # 12.11 suru plani
MENU_KABUS = r"E:\ptz_out\menu2\005_bolum_kabus.jpg"
MENU_SICIL = r"E:\ptz_out\menu2\009_sicil.jpg"
BOSS_SES = os.path.join(P, "Assets", "Resources", "BossGirisi")
WAV_KAYNAK = {MRK: (os.path.join(MRK, "video_ses.wav"), 0.0), ACI: (os.path.join(ACI, "video_ses.wav"), 0.0), KIL: (os.path.join(KIL, "ses.wav"), 0.0)}


def font(px):
    return ImageFont.truetype(FONT, px)


# ------------------------------------------------------------------ kaynak kareler / olaylar
_olay_onbellek = {}


def olaylar(klasor):
    if klasor not in _olay_onbellek:
        out = []
        yol = os.path.join(klasor, "olaylar.txt")
        if os.path.exists(yol):
            for l in open(yol, encoding="utf-8").read().splitlines():
                p = l.split("|")
                if len(p) >= 2 and p[0].isdigit():
                    out.append((int(p[0]), p[1], p[2:]))
        _olay_onbellek[klasor] = out
    return _olay_onbellek[klasor]


def isaret(klasor, anahtar):
    """'seg:ad+ofset' / 'ev:tip+ofset' / 'cekim:ad+ofset' / sayi / 't:saniye' -> kaynak kare"""
    if isinstance(anahtar, (int, float)):
        return int(anahtar)
    tur, geri = anahtar.split(":")
    if tur == "t":
        return int(round((float(geri) - 0.1) * FPS))
    ofset = 0
    for ayrac in ("+", "-"):
        if ayrac in geri:
            geri, o = geri.split(ayrac); ofset = int(o) * (1 if ayrac == "+" else -1); break
    for kf, tip, d in olaylar(klasor):
        if tur == "seg" and tip == "seg" and d and d[0] == geri: return kf + ofset
        if tur == "cekim" and tip == "cekim" and d and d[0] == geri: return kf + ofset
        if tur == "ev" and tip == geri: return kf + ofset
    raise KeyError(klasor + " " + anahtar)


def kaynak_olcek(klasor):
    degisim = [(0, 1.0)]
    for kf, tip, d in olaylar(klasor):
        if tip == "yavas":
            degisim.append((kf, float(d[0].replace(",", "."))))
    return degisim


def olcek_kare(klasor, kf):
    s = 1.0
    for k, v in kaynak_olcek(klasor):
        if kf >= k: s = v
    return s


_kare_onbellek = {}
_kare_sira = []
_desen = {}
# 9. surum: (cekim klasoru, kare) -> (onceki, kendi, sonraki) agirlik; balta ikinci hafif vurustan sonra tek karede kameranin onunden geciyor
HAREKET_BULANIK = {("his9c", 157): (0.3, 0.35, 0.35)}


def kare_yolu(klasor, i):
    if klasor not in _desen:
        bes = [f for f in glob.glob(os.path.join(klasor, "f_*.jpg")) if len(os.path.basename(f)) == 11]
        _desen[klasor] = "f_%05d.jpg" if bes else "f_%04d.jpg"
    return os.path.join(klasor, _desen[klasor] % i)


def kare_oku(klasor, i):
    yol = kare_yolu(klasor, i)
    if yol in _kare_onbellek:
        return _kare_onbellek[yol]
    if not os.path.exists(yol):
        return None
    a = np.asarray(Image.open(yol).convert("RGB"), dtype=np.float32) / 255.0
    ag = HAREKET_BULANIK.get((os.path.basename(klasor.rstrip("\\/")), i))
    if ag:                                                       # tek karede gecen hizli hareket: komsularla harman (hareket bulanikligi)
        kom = [kare_yolu(klasor, i - 1), kare_yolu(klasor, i + 1)]
        if all(os.path.exists(y) for y in kom):
            a = a * ag[1] + sum(np.asarray(Image.open(y).convert("RGB"), dtype=np.float32) / 255.0 * w for y, w in zip(kom, (ag[0], ag[2])))
    _kare_onbellek[yol] = a
    _kare_sira.append(yol)
    if len(_kare_sira) > 10:
        del _kare_onbellek[_kare_sira.pop(0)]
    return a


def kare_sayisi(klasor):
    """en buyuk kare numarasi + 1 (eski klasorlerde sadece kullanilan kareler duruyor, numaralar seyrek)"""
    nolar = [int(os.path.basename(f)[2:-4]) for f in glob.glob(os.path.join(klasor, "f_*.jpg")) if os.path.basename(f)[2:-4].isdigit()]
    return max(nolar) + 1 if nolar else 0


# oyun zamani (Time.time) <-> kare: yanki kaydi ve oynatmasi ayni kayit saniyesinde eslesir
_zaman_onbellek = {}


def zamanlar(klasor):
    if klasor not in _zaman_onbellek:
        yol = os.path.join(klasor, "zaman.txt")
        _zaman_onbellek[klasor] = np.array([float(v) for v in open(yol).read().split()]) if os.path.exists(yol) else np.zeros(0)
    return _zaman_onbellek[klasor]


def oyun_kare(klasor, oyun_t):
    z = zamanlar(klasor)
    return float(np.interp(oyun_t, z, np.arange(len(z))))


def olay_zamani(klasor, tip):
    for kf, t_, d in olaylar(klasor):
        if t_ == tip:
            return float(d[0]) if d and d[0] else float(zamanlar(klasor)[kf])
    raise KeyError(klasor + " " + tip)


# ------------------------------------------------------------------ gorsel efektler
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
_r = np.sqrt(((xx - W / 2) / (W / 2)) ** 2 + ((yy - H / 2) / (H / 2)) ** 2)
VINYET = np.clip(1.0 - 0.55 * np.clip((_r - 0.45) / 0.9, 0, 1) ** 1.6, 0, 1).astype(np.float32)
GRENLER = [rng.normal(0, 1, (H // 2, W // 2)).astype(np.float32) for _ in range(6)]


def gren(k, guc):
    g = GRENLER[k % len(GRENLER)]
    g = np.roll(g, (k * 37) % (H // 2), axis=0)
    g = np.repeat(np.repeat(g, 2, axis=0), 2, axis=1)
    return g * guc


# gc: gunduz -> gece cevirme gucu; film: siyah noktasi + egri; hal: halasyon (parlak kenarda kizil parilti); serit: anamorfik yatay isik seridi
STIL = {
    "gece": dict(kon=1.10, poz=1.04, doy=0.90, golge=(-0.012, 0.004, 0.026), isik=(0.045, 0.018, -0.02), vin=1.1, gren=0.026, bloom=0.30, film=0.9, hal=0.22, serit=0.35),
    "gun": dict(kon=1.10, poz=1.12, doy=0.86, golge=(-0.012, 0.006, 0.03), isik=(0.05, 0.02, -0.025), vin=1.05, gren=0.026, bloom=0.26, gc=0.85, film=0.8, hal=0.25, serit=0.35),
    "yagmur": dict(kon=1.14, poz=1.08, doy=0.86, golge=(-0.016, 0.0, 0.022), isik=(0.02, 0.03, 0.01), vin=1.1, gren=0.026, bloom=0.34, film=0.8, hal=0.2, serit=0.4),
    "sicak": dict(kon=1.10, poz=1.04, doy=1.0, golge=(-0.01, 0.0, 0.025), isik=(0.06, 0.025, -0.02), vin=1.0, gren=0.026, bloom=0.38, gc=0.5, film=0.7, hal=0.35, serit=0.45),
    "kil": dict(kon=1.10, poz=1.1, doy=0.82, golge=(-0.012, 0.006, 0.03), isik=(0.05, 0.02, -0.02), vin=1.05, gren=0.022, bloom=0.3, gc=1.0, film=0.7, hal=0.3, serit=0.5),
    "ham": dict(kon=1.0, poz=1.0, doy=1.0, golge=(0, 0, 0), isik=(0, 0, 0), vin=0.6, gren=0.02, bloom=0.0),
    "temiz": dict(kon=1.0, poz=1.0, doy=1.0, golge=(0, 0, 0), isik=(0, 0, 0), vin=0.0, gren=0.0, bloom=0.0),
    "kayit": dict(kon=1.25, poz=0.95, doy=0.55, golge=(-0.02, 0.02, 0.02), isik=(0.0, 0.03, 0.0), vin=1.3, gren=0.07, bloom=0.15),
    # 9. surum: KUZEY HATTI (bolum 3, yakinda): soguk, soluk, lamba sicak kalir
    "kar": dict(kon=1.08, poz=1.03, doy=0.82, golge=(-0.012, 0.004, 0.03), isik=(0.0, 0.012, 0.03), vin=1.1, gren=0.026, bloom=0.3, film=0.8, hal=0.1, serit=0.3),
}
LUMA = np.array([0.299, 0.587, 0.114], dtype=np.float32)
YUKARI = (np.clip(1 - (yy - H * 0.15) / (H * 0.5), 0, 1) ** 0.6).astype(np.float32)     # serit altindan baslayan gok maskesi (ND filtre gibi)


def bloom(a, guc):
    if guc <= 0 or HIZLI:
        return a
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((W // 6, H // 6), Image.BILINEAR)
    im = im.point(lambda v: max(0, v - 165) * 2).filter(ImageFilter.GaussianBlur(7)).resize((W, H), Image.BILINEAR)
    return a + np.asarray(im, dtype=np.float32) / 255.0 * guc


def gece_cevir(a, guc):
    """gunduz cekimini aksama cevirir: soluk gok kararir, orta tonlar duser ve soguyur, sicak / cok parlak isiklar (namlu, lamba, patlama) kalir"""
    if guc <= 0:
        return a
    lum = a @ LUMA
    doy = a.max(-1) - a.min(-1)
    gok = YUKARI * np.clip((lum - 0.28) / 0.32, 0, 1) * np.clip(1 - doy / 0.2, 0, 1)
    kal = np.maximum(np.clip((lum - 0.5) / 0.3, 0, 1) * np.clip((doy - 0.12) / 0.25, 0, 1), np.clip((lum - 0.86) / 0.06, 0, 1))   # beyaz yazi (ZAFER) da kalir
    d = np.power(np.clip(a, 0, None), 1.15) * 0.9
    dl = (d @ LUMA)[..., None]
    d = dl + (d - dl) * 0.68
    d = d + np.array([-0.01, 0.003, 0.026], dtype=np.float32) * (1 - np.clip(dl / 0.45, 0, 1))
    d = d * (1 - 0.88 * gok)[..., None]
    k = (kal * 0.85)[..., None]
    out = d * (1 - k) + a * k
    return a + (out - a) * guc


def filmik(a, guc):
    """siyah noktasi biraz basilir (bulanik gri siyah kalmasin), golgeler koyulasir, parlak uclar yumusak omuzla kirpilir"""
    b = 0.014 * guc
    x = np.clip((a - b) / (1 - b), 0, None)
    x = np.power(x, 1 + 0.05 * guc)
    omuz = 0.82
    return np.where(x > omuz, omuz + (1 - omuz) * np.tanh((x - omuz) / (1 - omuz)), x)


def halasyon(a, guc):
    """film halasyonu: parlak alanlarin cevresinde kizil-turuncu parilti"""
    if guc <= 0 or HIZLI:
        return a
    k = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((W // 8, H // 8), Image.BILINEAR)
    k = k.point(lambda v: max(0, v - 175) * 3).convert("L").filter(ImageFilter.GaussianBlur(5)).resize((W, H), Image.BILINEAR)
    m = np.asarray(k, dtype=np.float32)[..., None] / 255.0
    return a + m * np.array([1.0, 0.32, 0.12], dtype=np.float32) * guc * 0.6


def anamorfik(a, guc):
    """cok parlak noktalardan yatay mavi isik seridi (anamorfik lens)"""
    if guc <= 0 or HIZLI:
        return a
    w8, h8 = W // 8, H // 8
    k = np.asarray(Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((w8, h8), Image.BILINEAR), dtype=np.float32) / 255.0
    l = np.clip((k @ LUMA - 0.88) / 0.12, 0, 1)
    if l.max() <= 0.01:
        return a
    c = np.cumsum(np.pad(l, ((0, 0), (1, 0))), axis=1)
    out = np.zeros_like(l)
    for r_, g_ in ((6, 0.5), (24, 0.3), (70, 0.2)):
        i0 = np.clip(np.arange(w8) - r_, 0, w8); i1 = np.clip(np.arange(w8) + r_ + 1, 0, w8)
        out += (c[:, i1] - c[:, i0]) / (2 * r_ + 1) * g_
    im = Image.fromarray((np.clip(out * 3.0, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(0.7))
    m = np.asarray(im.resize((W, H), Image.BILINEAR), dtype=np.float32)[..., None] / 255.0
    return a + m * np.array([0.35, 0.62, 1.0], dtype=np.float32) * guc * 0.5


def grade(a, stil, k):
    s = STIL[stil]
    a = gece_cevir(a, s.get("gc", 0))
    a = a * s["poz"]
    lum = a @ LUMA
    a = (a - 0.5) * s["kon"] + 0.5
    g = np.clip(1.0 - lum / 0.35, 0, 1)[..., None]
    h = np.clip((lum - 0.55) / 0.45, 0, 1)[..., None]
    a = a + g * np.array(s["golge"], dtype=np.float32) + h * np.array(s["isik"], dtype=np.float32)
    l3 = lum[..., None]
    a = l3 + (a - l3) * s["doy"]
    if s.get("film", 0) > 0:
        a = filmik(a, s["film"])
    a = a * (1 - (1 - VINYET) * s["vin"])[..., None]
    a = bloom(a, s["bloom"])
    a = halasyon(a, s.get("hal", 0))
    a = anamorfik(a, s.get("serit", 0))
    if not HIZLI and s["gren"] > 0:
        lum2 = np.clip(a @ LUMA, 0, 1)
        a = a + gren(k, s["gren"])[..., None] * (0.25 + 0.75 * np.sqrt(lum2) * (1 - lum2) * 2)[..., None]
    return a


def titreme(k, guc):
    """olu lamba / film titremesi: 9. surum yavas dalgalanma (kare kare rastgele ve ani kararma tek kare yanip sonme gibi okunuyordu)"""
    v = 1 - guc * 0.06 * (0.5 + 0.5 * math.sin(k * 0.35) * math.sin(k * 0.13 + 1.0))
    return max(0.0, v)


def bilincalti(src, kf, zoom, odak, k):
    """1-2 karelik yuz: sert kontrast, kizil, bozuk"""
    a = kare_oku(src, kf)
    if a is None:
        return np.zeros((H, W, 3), dtype=np.float32)
    a = geometri(a, zoom, odak, 0, 0)
    l = a @ LUMA
    p1, p2 = np.percentile(l, (8, 99))
    l = np.clip((l - p1) / max(0.05, p2 - p1), 0, 1) ** 0.85
    a = l[..., None] * np.array([1.0, 0.3, 0.24], dtype=np.float32) + (l ** 3)[..., None] * 0.35
    a = glitch(a, 0.6, k)
    return a * VINYET[..., None]


def kromatik(a, px):
    if px <= 0:
        return a
    b = a.copy()
    b[..., 0] = np.roll(a[..., 0], px, axis=1)
    b[..., 2] = np.roll(a[..., 2], -px, axis=1)
    return b


def glitch(a, guc, k):
    r = np.random.default_rng(k * 7 + 1)
    b = a.copy()
    n = int(4 + 10 * guc)
    for _ in range(n):
        y0 = int(r.integers(0, H - 40)); hh = int(r.integers(6, 60)); dx = int(r.integers(-160, 160) * guc)
        b[y0:y0 + hh] = np.roll(a[y0:y0 + hh], dx, axis=1)
        if r.random() < 0.3:
            b[y0:y0 + hh] = 1 - b[y0:y0 + hh] * 0.6
    b = kromatik(b, int(6 + 18 * guc))
    cizgi = (np.arange(H) % 4 < 2).astype(np.float32)[:, None, None]
    b = b * (1 - 0.18 * guc * cizgi)
    b += r.normal(0, 0.08 * guc, (H // 4, W // 4, 1)).repeat(4, 0).repeat(4, 1)
    return b


def geometri(a, olcek, odak, dx, dy):
    if abs(olcek - 1) < 0.002 and dx == 0 and dy == 0:
        return a
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8))
    s = max(olcek, 1.0 + (abs(dx) + abs(dy)) / 600.0 + 0.001)
    cw, ch = int(W / s), int(H / s)
    ox, oy = odak if odak else (0.5, 0.5)
    x0 = int(min(max(ox * W - cw / 2 + dx, 0), W - cw)); y0 = int(min(max(oy * H - ch / 2 + dy, 0), H - ch))
    im = im.crop((x0, y0, x0 + cw, y0 + ch)).resize((W, H), Image.BILINEAR)
    return np.asarray(im, dtype=np.float32) / 255.0


def sigdir(a, s):
    """kareyi s oraninda kucultup ortaya koyar (serit arasina sigsin: marka, menu, panel)"""
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((int(W * s), int(H * s)), Image.LANCZOS)
    out = Image.new("RGB", (W, H), (0, 0, 0))
    out.paste(im, ((W - im.width) // 2, (H - im.height) // 2))
    return np.asarray(out, dtype=np.float32) / 255.0


def harfli(d, xy, metin, f, renk, bosluk, hiza="m", anchor="ls"):
    x, y = xy
    gen = sum(d.textlength(c, font=f) for c in metin) + bosluk * (len(metin) - 1)
    if hiza == "m": x -= gen / 2
    elif hiza == "r": x -= gen
    for c in metin:
        d.text((x, y), c, font=f, fill=renk, anchor=anchor)
        x += d.textlength(c, font=f) + bosluk
    return gen


_yazi_onbellek = {}


def yazi_kati(metin, px, renk, bosluk, y, alfa=1.0, parlak=0.0, parlak_renk=None, x=W / 2, hiza="m", olcek=1.0):
    anahtar = (metin, px, renk, round(bosluk, 1), round(y, 1), round(alfa, 2), round(parlak, 2), parlak_renk, x, hiza, round(olcek, 3))
    if anahtar in _yazi_onbellek:
        return _yazi_onbellek[anahtar]
    kat = _yazi_kati(metin, px, renk, bosluk, y, alfa, parlak, parlak_renk, x, hiza, olcek)
    if len(_yazi_onbellek) > 40:
        _yazi_onbellek.clear()
    _yazi_onbellek[anahtar] = kat
    return kat


def _yazi_kati(metin, px, renk, bosluk, y, alfa, parlak, parlak_renk, x, hiza, olcek):
    kat = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    f = font(int(px * olcek))
    d = ImageDraw.Draw(kat)
    harfli(d, (x, y), metin, f, (0, 0, 0, 255), bosluk * olcek, hiza)
    kat = kat.filter(ImageFilter.GaussianBlur(8))
    if parlak > 0:
        p = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        pd = ImageDraw.Draw(p)
        pr = parlak_renk or renk
        harfli(pd, (x, y), metin, f, pr + (255,), bosluk * olcek, hiza)
        p = p.filter(ImageFilter.GaussianBlur(26))
        p = Image.merge("RGBA", p.split()[:3] + (p.split()[3].point(lambda v: int(min(255, v * parlak * 1.6))),))
        kat.alpha_composite(p)
    d = ImageDraw.Draw(kat)
    harfli(d, (x, y), metin, f, renk + (255,), bosluk * olcek, hiza)
    if alfa < 1:
        kat = Image.merge("RGBA", kat.split()[:3] + (kat.split()[3].point(lambda v: int(v * alfa)),))
    return kat


_sis = None


def sis_zemin(k, parlaklik=0.07, renk=(1.0, 0.75, 0.45)):
    global _sis
    if _sis is None:
        _sis = []
        r = np.random.default_rng(11)
        for i in range(3):
            n = r.normal(0, 1, (H // 16, W // 16)).astype(np.float32)
            im = Image.fromarray(((n - n.min()) / (n.max() - n.min()) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(3)).resize((W, H), Image.BICUBIC)
            _sis.append(np.asarray(im, dtype=np.float32) / 255.0)
    t = k / FPS
    i = int(t / 4) % 3; u = (t / 4) % 1
    d = _sis[i] * (1 - u) + _sis[(i + 1) % 3] * u
    d = np.roll(d, int(t * 9) % W, axis=1)
    out = np.zeros((H, W, 3), dtype=np.float32)
    for c in range(3):
        out[..., c] = d * parlaklik * renk[c] * VINYET
    return out


def ease_out(u):
    u = min(max(u, 0.0), 1.0)
    return 1 - (1 - u) ** 3


# ------------------------------------------------------------------ uretilen kesitler
def floresan(t, seed, sure=0.2):
    """9. surum: yazi yumusak yanar (eskisi floresan gibi tek karelik acip kapaniyordu: kullanici tek kare yanip sonmeyi takilma goruyor)"""
    if t < 0:
        return 0.0
    u = min(1.0, t / sure)
    return u * u * (3 - 2 * u)


def kart_karesi(metin, k, n, ikinci=None, ikinci_bas=0.0, renk=BEYAZ, px=86, bosluk=14, cikis=0, vurgu=None, seed=0):
    a = sis_zemin(k, 0.06, (0.55, 0.62, 0.8))
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).convert("RGBA")
    t = k / FPS
    u = ease_out(t / 0.35)
    f1 = floresan(t, seed * 3 + 1)
    alfa = f1
    if cikis and k >= n - cikis:
        alfa *= (n - k) / cikis
    surun = round(1.0 + 0.035 * t / max(0.1, n / FPS), 3)          # yazi yavasca yaklasir
    r = np.random.default_rng(seed * 1000 + k)
    titrer = f1 < 1.0 or t < 0.4
    dx = 0                 # 9. surum: kare kare yatay titreme yok
    y = H / 2 + px * 0.35 if not ikinci else H / 2 - px * 0.35
    if alfa > 0:
        im.alpha_composite(yazi_kati(metin, px, renk, bosluk + 14 * (1 - u), y, alfa, 0.35, None, x=W / 2 + dx, olcek=surun))
    if ikinci and t >= ikinci_bas:
        u2 = ease_out((t - ikinci_bas) / 0.35)
        f2 = floresan(t - ikinci_bas, seed * 3 + 2)
        titrer = titrer or f2 < 1.0
        a2 = f2 * (alfa if cikis else 1)
        if a2 > 0:
            im.alpha_composite(yazi_kati(ikinci, px, vurgu or AMBER, bosluk + 14 * (1 - u2), H / 2 + px * 1.05, a2, 0.5, None, x=W / 2 - dx, olcek=surun))
    out = np.asarray(im.convert("RGB"), dtype=np.float32) / 255.0
    if titrer:
        out = kromatik(out, 4)
    return out


# ------------------------------------------------------------------ YANKI tarzi: hologram kart, kamera ust yazisi, VHS geri sarma, bolunmus ekran
HOLO_HARF = "ABCDEFGHIKLMNOPRSTUVYZ0123456789#%&/<>=+"


def cozulen(metin, t, seed, bas=0.04, adim=0.03, sure=0.14):
    """harfler soldan saga cozulur: once bos, sonra her kare degisen isaret, sonra asil harf"""
    r = np.random.default_rng(seed * 977 + int(t * FPS + 0.5))
    out = []
    for i, c in enumerate(metin):
        t0 = bas + i * adim
        if c == " " or t >= t0 + sure:
            out.append(c)
        elif t >= t0:
            out.append(HOLO_HARF[int(r.integers(0, len(HOLO_HARF)))])
        else:
            out.append(" ")
    return "".join(out)


def harfli_sabit(d, xy, son, simdi, f, renk, bosluk):
    """simdiki harfleri son metnin harf yerlerine (cozulurken yazi kaymasin), ortali"""
    x, y = xy
    gen = sum(d.textlength(c, font=f) for c in son) + bosluk * (len(son) - 1)
    x -= gen / 2
    for c_son, c in zip(son, simdi):
        w = d.textlength(c_son, font=f)
        if c != " ":
            cx = x + (w - d.textlength(c, font=f)) / 2
            d.text((cx, y), c, font=f, fill=renk, anchor="ls")
        x += w + bosluk


def holo_yazi(son, simdi, px, renk, bosluk, y, parlak=0.6):
    kat = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    f = font(px)
    p = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    harfli_sabit(ImageDraw.Draw(p), (W / 2, y), son, simdi, f, renk + (255,), bosluk)
    g = p.filter(ImageFilter.GaussianBlur(18))
    g = Image.merge("RGBA", g.split()[:3] + (g.split()[3].point(lambda v: int(min(255, v * parlak * 1.8))),))
    kat.alpha_composite(g)
    kat.alpha_composite(p)
    return kat


def vizor(im, renk=MAVI, a=150, pay=70):
    """kamera vizoru koseleri (serit icinde)"""
    d = ImageDraw.Draw(im)
    x0, y0, x1, y1 = pay + 20, BAR + 26, W - pay - 20, H - BAR - 26
    L_ = 46
    for (x, y, sx, sy) in ((x0, y0, 1, 1), (x1, y0, -1, 1), (x0, y1, 1, -1), (x1, y1, -1, -1)):
        d.line([(x, y), (x + sx * L_, y)], fill=renk + (a,), width=3)
        d.line([(x, y), (x, y + sy * L_)], fill=renk + (a,), width=3)


def zaman_kodu(sn):
    sn = max(0.0, sn)
    return "00:00:%02d:%02d" % (int(sn), int((sn % 1) * FPS))


def ust_yazi(im, tur, tz, sn, x0=None, y0=None, kucuk=False, tc_ust=False):
    """KAYIT (kirmizi nokta) / OYNAT (camgobegi ucgen) / GERI SAR (cift ucgen) + kayit zaman kodu"""
    d = ImageDraw.Draw(im)
    s = 0.8 if kucuk else 1.0
    x0 = 120 if x0 is None else x0
    y0 = BAR + 62 if y0 is None else y0
    f1, f2 = font(int(30 * s)), font(int(21 * s))
    if tur == "kayit":
        yan = (tz * 1.0) % 1.0 < 0.62
        if yan:
            d.ellipse([x0, y0 - 22 * s, x0 + 22 * s, y0], fill=(255, 64, 52, 255))
        harfli(d, (x0 + 36 * s, y0), "REC", f1, (255, 96, 84, 255), 5, "l")
        harfli(d, (x0 + 36 * s, y0 + 30 * s), "WAVE 1", f2, SOLUK + (230,), 4, "l")
    elif tur == "oynat":
        d.polygon([(x0, y0 - 24 * s), (x0, y0), (x0 + 21 * s, y0 - 12 * s)], fill=MAVI + (255,))
        harfli(d, (x0 + 36 * s, y0), "PLAY", f1, MAVI + (255,), 5, "l")
        harfli(d, (x0 + 36 * s, y0 + 30 * s), "WAVE 1 REPLAY  ·  ECHO", f2, (190, 236, 255, 230), 4, "l")
    elif tur == "cctv":
        if (tz * 1.0) % 1.0 < 0.62:
            d.ellipse([x0, y0 - 22 * s, x0 + 22 * s, y0], fill=(255, 64, 52, 255))
        harfli(d, (x0 + 36 * s, y0), "CANLI", f1, (255, 96, 84, 255), 5, "l")
        harfli(d, (x0 + 36 * s, y0 + 30 * s), "KAM 03  ·  KONTROL NOKTASI", f2, (214, 222, 214, 230), 4, "l")
    elif tur == "kuzey":
        if (tz * 1.0) % 1.0 < 0.62:
            d.ellipse([x0, y0 - 22 * s, x0 + 22 * s, y0], fill=(255, 64, 52, 255))
        harfli(d, (x0 + 36 * s, y0), "CANLI", f1, (255, 96, 84, 255), 5, "l")
        harfli(d, (x0 + 36 * s, y0 + 30 * s), "KAM 09  ·  KUZEY HATTI", f2, (214, 222, 230, 230), 4, "l")
    elif tur == "geri":
        for k_ in (0, 1):
            xx = x0 + k_ * 20 * s
            d.polygon([(xx + 20 * s, y0 - 24 * s), (xx + 20 * s, y0), (xx, y0 - 12 * s)], fill=(235, 240, 245, 255))
        harfli(d, (x0 + 52 * s, y0), "REWIND", f1, (235, 240, 245, 255), 5, "l")
    if sn is not None:
        f3 = font(int(24 * s))
        renk_tc = (255, 120, 110, 225) if tur == "kayit" else (214, 222, 214, 225) if tur in ("cctv", "kuzey") else (200, 240, 255, 225)
        if tur == "cctv":
            harfli(d, (W - 120, H - BAR - 44), "04:13:%02d" % (27 + int(tz)), f3, renk_tc, 3, "r")
        elif tur == "kuzey":
            harfli(d, (W - 120, H - BAR - 44), "05:52:%02d" % (14 + int(tz)), f3, renk_tc, 3, "r")
        elif kucuk:
            harfli(d, (x0 + 36 * s, y0 + 58 * s), zaman_kodu(sn), f3, renk_tc, 3, "l")
        else:
            harfli(d, (W - 120, BAR + 62 if tc_ust else H - BAR - 44), zaman_kodu(sn), f3, renk_tc, 3, "r")


def holo_karesi(metin, k, n, ikinci=None, ikinci_bas=0.5, px=92, renk=MAVI, seed=0, cikis=0, kirmizi=False, ust="oynat"):
    t = k / FPS
    a = np.zeros((H, W, 3), np.float32) + np.array([0.006, 0.016, 0.026], np.float32)
    a += sis_zemin(k, 0.055, (0.25, 0.65, 1.0))
    # ince tarama izgarasi
    a[::4] *= 0.82
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).convert("RGBA")
    y1 = H / 2 + px * 0.32 if not ikinci else H / 2 - px * 0.18
    kat = holo_yazi(metin, cozulen(metin, t, seed, bas=0.03, adim=0.018, sure=0.1), px, renk, 16, y1)
    if ikinci and t >= ikinci_bas:
        # ikinci satir okunsun: hizli cozulur (~0.3 sn)
        kat.alpha_composite(holo_yazi(ikinci, cozulen(ikinci, t - ikinci_bas, seed + 7, bas=0.0, adim=0.01, sure=0.1), int(px * 0.56), BEYAZ, 10, H / 2 + px * 0.78, 0.25))
    # yatay dilim kaymasi (hologram sinyali): ilk 0.5 sn sik, sonra seyrek
    r = np.random.default_rng(seed * 31 + k)
    ka = np.asarray(kat).copy()
    n_dilim = 5 if t < 0.5 else 0          # 9. surum: giristen sonra ara ara tek kare kayma yok
    for _ in range(n_dilim):
        yy0 = int(r.integers(int(H * 0.3), int(H * 0.7))); hh = int(r.integers(4, 26)); dx = int(r.integers(-40, 40))
        ka[yy0:yy0 + hh] = np.roll(ka[yy0:yy0 + hh], dx, axis=1)
    ka[1::3, :, 3] = (ka[1::3, :, 3] * 0.55).astype(np.uint8)       # yazinin uzerinde tarama
    alfa = 1.0
    if cikis and k >= n - cikis:
        alfa = (n - k) / cikis
    if alfa < 1:
        ka[..., 3] = (ka[..., 3] * alfa).astype(np.uint8)
    im.alpha_composite(Image.fromarray(ka))
    vizor(im, KIRMIZI if kirmizi else MAVI, 120)
    ust_yazi(im, ust, t, None)
    out = np.asarray(im.convert("RGB"), dtype=np.float32) / 255.0
    out = kromatik(out, 5 if t < 0.4 else 2)
    if t < 0.1:
        out = out + (1 - t / 0.1) * 0.35 * np.array([0.4, 0.85, 1.0], np.float32)
    return out


def vhs(a, k, guc=1.0):
    """geri sarma: satirlar dalgalanir, iz bantlari asagi akar, renk soner ve camgobegine kayar"""
    r = np.random.default_rng(k * 31 + 7)
    out = np.empty_like(a)
    ofs = (np.sin(np.arange(0, H, 6) / 4.0 + k * 1.3) * 9 * guc + r.normal(0, 3, H // 6 + 1)[: len(range(0, H, 6))] * guc).astype(int)
    for i, y in enumerate(range(0, H, 6)):
        out[y:y + 6] = np.roll(a[y:y + 6], ofs[i], axis=1)
    for _ in range(3):
        y = (int(r.integers(0, H)) + k * 55) % H; hh = int(r.integers(10, 40))
        band = r.random((min(hh, H - y), W // 4, 1)).repeat(4, 1).astype(np.float32)
        out[y:y + hh] = out[y:y + hh] * 0.35 + band[: out[y:y + hh].shape[0]] * 0.75
    l = (out @ LUMA)[..., None]
    out = (l * 0.65 + out * 0.35) * np.array([0.82, 1.0, 1.15], np.float32) * 1.08
    out = np.asarray(Image.fromarray((np.clip(out, 0, 1) * 255).astype(np.uint8)).resize((W // 3, H), Image.BILINEAR).resize((W, H), Image.BILINEAR), np.float32) / 255.0
    out = kromatik(out, 7)
    out[::3] *= 0.86
    return out


YARIM_W, YARIM_H = W // 2, H - 2 * BAR


def yarim_kirp(a, ox):
    """bolunmus ekranin bir yarisi: tam yukseklik, odak x etrafinda 960x804 oraninda kesit"""
    cw = int(round(H * YARIM_W / YARIM_H))
    x0 = int(min(max(ox * W - cw / 2, 0), W - cw))
    im = Image.fromarray((np.clip(a[:, x0:x0 + cw], 0, 1) * 255).astype(np.uint8)).resize((YARIM_W, YARIM_H), Image.BILINEAR)
    return np.asarray(im, np.float32) / 255.0


_kor = None


def baslik_karesi(k, n, slogan_bas, yil_bas, sonme_bas):
    """PROTECT THE ZONE: vurusla gelir, isik suzmesi, kor parcaciklar; slogan, yil ve studyo sonradan"""
    global _kor
    t = k / FPS
    r = np.random.default_rng(99)
    if _kor is None:
        _kor = [dict(x=r.uniform(0.2, 0.8) * W, y=r.uniform(0.3, 1.1) * H, v=r.uniform(18, 60), s=r.uniform(1.5, 4.5), f=r.uniform(0, 6.28), a=r.uniform(0.3, 0.9)) for _ in range(90)]
    a = sis_zemin(k, 0.05, (1.0, 0.6, 0.3))
    pat = math.exp(-t * 1.6) * 0.9 + 0.12
    glow = np.exp(-(((xx - W / 2) / (W * 0.33)) ** 2 + ((yy - H / 2 - 40) / (H * 0.22)) ** 2)).astype(np.float32)
    for c, g in enumerate((1.0, 0.55, 0.18)):
        a[..., c] += glow * g * 0.22 * pat
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).convert("RGBA")
    kd = ImageDraw.Draw(im)
    for p in _kor:
        py = (p["y"] - p["v"] * t) % (H * 1.2) - H * 0.1
        px_ = p["x"] + math.sin(t * 1.3 + p["f"]) * 30
        al = int(255 * p["a"] * max(0.0, min(1.0, t / 0.5)) * (0.5 + 0.5 * math.sin(t * 5 + p["f"])))
        kd.ellipse([px_ - p["s"], py - p["s"], px_ + p["s"], py + p["s"]], fill=(255, 170, 60, al))
    for ad_, px_g, y_g, t0_g in (("ZONE", 236, H / 2 + 95, 0.10), ("PROTECT THE", 82, H / 2 - 118, 0.32)):
        tg = t - t0_g
        if 0.0 <= tg < 1.25:
            ug = ease_out(tg / 1.1)
            ga = 0.6 * (1 - ug) * min(1.0, tg / 0.08)
            if ga > 0.02:
                gk = yazi_kati(ad_, px_g, MAVI, (30 if ad_ == "ZONE" else 22) + 30 * (1 - ug), y_g + 10 * (1 - ug), ga, 0.25, (150, 200, 220),
                               x=W / 2 + 30 * (1 - ug), olcek=1.0 + 0.18 * (1 - ug))
                ka_ = np.asarray(gk).copy()
                ka_[1::3, :, 3] = (ka_[1::3, :, 3] * 0.4).astype(np.uint8)
                im.alpha_composite(Image.fromarray(ka_))
    u = ease_out(t / 0.42)
    olcek = 1.0 + 0.3 * (1 - u)
    par = 0.9 * math.exp(-t * 1.1) + 0.35
    im.alpha_composite(yazi_kati("ZONE", 236, AMBER, 30 + 40 * (1 - u), H / 2 + 95, u, par, (255, 190, 90), olcek=olcek))
    u2 = ease_out((t - 0.22) / 0.4)
    if u2 > 0:
        im.alpha_composite(yazi_kati("PROTECT THE", 82, BEYAZ, 22 + 40 * (1 - u2), H / 2 - 118, u2, 0.25, olcek=1.0 + 0.1 * (1 - u2)))
    if 0.5 <= t <= 1.3:
        kat = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        f = font(236); d = ImageDraw.Draw(kat)
        harfli(d, (W / 2, H / 2 + 95), "ZONE", f, (255, 255, 255, 255), 30)
        maske = kat.split()[3]
        sx = (t - 0.5) / 0.8
        band = Image.new("L", (W, H), 0)
        bd = ImageDraw.Draw(band)
        cx = -300 + sx * (W + 600)
        bd.polygon([(cx - 60, 0), (cx + 60, 0), (cx + 260, H), (cx + 140, H)], fill=200)
        band = band.filter(ImageFilter.GaussianBlur(22))
        band = ImageChops.multiply(band, maske)
        beyaz = Image.new("RGBA", (W, H), (255, 245, 220, 0))
        beyaz.putalpha(band)
        im.alpha_composite(beyaz)
    if t >= slogan_bas:
        u3 = ease_out((t - slogan_bas) / 0.35)
        d = ImageDraw.Draw(im)
        gen = int(190 * u3)
        d.rectangle([W / 2 - gen, H / 2 + 172, W / 2 + gen, H / 2 + 176], fill=AMBER + (int(255 * u3),))
    if t >= yil_bas:          # 9. surum: yil / studyo kapanis levhasinda (yil_bas buyuk verilir)
        u4 = ease_out((t - yil_bas) / 0.4)
        im.alpha_composite(yazi_kati("2026  ·  PC  ·  WINTERAP", 26, SOLUK, 8, H / 2 + 292, u4 * 0.9, 0.0))
    out = np.asarray(im.convert("RGB"), dtype=np.float32) / 255.0
    if t < 0.3:            # 9. surum: giris parlamasi 4 kare yerine 9 kare, daha hafif (sert patlama flas gibi okunuyordu)
        out = out + (1 - t / 0.3) ** 2 * 0.28 * np.array([1.0, 0.85, 0.6], dtype=np.float32)
    if t >= sonme_bas:
        out = out * max(0.0, 1 - (t - sonme_bas) / max(0.1, (n / FPS - sonme_bas)))
    return out


# ------------------------------------------------------------------ 9. surum: KUZEY HATTI (kar, yazi, damga) + kapanis levhasi
_KAR = {}


def _kar_parcalar():
    """uc derinlikte tane: uzak (cok, minik), orta (cizgili), yakin (az, iri, bulanik); sabit tohum, her karede ayni taneler"""
    if "p" not in _KAR:
        r = np.random.default_rng(77)
        katlar = []
        for n, r0, r1, a0, a1, v0, v1, ruz, bulan in ((1500, 0.7, 1.2, 0.22, 0.45, 32, 55, 0.35, 0.0),
                                                      (520, 1.3, 2.2, 0.40, 0.70, 75, 130, 0.7, 0.7),
                                                      (60, 3.5, 7.0, 0.16, 0.32, 190, 300, 1.25, 2.6)):
            katlar.append(dict(x=r.uniform(0, W + 40, n), y=r.uniform(0, H + 40, n), r=r.uniform(r0, r1, n), a=r.uniform(a0, a1, n),
                               v=r.uniform(v0, v1, n), ruz=ruz, bulan=bulan, faz=r.uniform(0, 6.28, n), sal=r.uniform(4, 14, n), fr=r.uniform(0.4, 1.1, n)))
        _KAR["p"] = katlar
    return _KAR["p"]


def _kar_ruzgar(src):
    """kaynak karesine gore biriken ruzgar kaymasi ve dusus: tipi olayinda (KuzeyCek Hamle) ruzgar sertlesir, yumusak gecer"""
    if src not in _KAR:
        n = kare_sayisi(src)
        g = np.full(n, 0.55)
        for kf, tip, d in olaylar(src):
            if tip == "tipi" and d and d[0]:
                g[kf:] = float(d[0])
        g = np.convolve(np.pad(g, (12, 12), mode="edge"), np.ones(25) / 25, mode="valid")[:n]
        kay = np.concatenate([[0.0], np.cumsum(-70.0 * (1 + 1.4 * g) / FPS)])[:n]
        dus = np.concatenate([[0.0], np.cumsum((1 + 0.25 * g) / FPS)])[:n]
        _KAR[src] = (kay, dus)
    return _KAR[src]


def kar_kati(a, f, src):
    """oyunun yakin kar taneleri bu cekimde kadraja girmiyordu: 2B kar, rengi sahnenin isigindan (lamba altinda sicak, lamba sonunce soner)"""
    kay, dus = _kar_ruzgar(src)
    fi = int(min(max(round(f), 0), len(kay) - 2))
    t = fi / FPS
    kucuk = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((W // 16, H // 16), Image.BILINEAR).filter(ImageFilter.GaussianBlur(2))
    ortam = np.asarray(kucuk.resize((W, H), Image.BILINEAR), np.float32) / 255.0
    renk = np.clip(np.array([0.66, 0.70, 0.78], np.float32) + ortam * 1.3, 0, 1)
    out = a
    for kat in _kar_parcalar():
        m = Image.new("L", (W, H), 0); d = ImageDraw.Draw(m)
        x = (kat["x"] + kay[fi] * kat["ruz"] + kat["sal"] * np.sin(t * kat["fr"] + kat["faz"])) % (W + 40) - 20
        y = (kat["y"] + kat["v"] * dus[fi]) % (H + 40) - 20
        sx = float((kay[fi + 1] - kay[fi]) * kat["ruz"] * 0.5)
        sy_ = kat["v"] * (dus[fi + 1] - dus[fi]) * 0.5
        for xi, yi, ri, ai, syi in zip(x.tolist(), y.tolist(), kat["r"].tolist(), kat["a"].tolist(), sy_.tolist()):   # PIL numpy sayisini kabul etmiyor
            al = int(255 * ai); sy = syi
            d.line([(xi - sx, yi - sy), (xi, yi)], fill=al, width=max(1, int(round(ri * 1.6))))
            d.ellipse([xi - ri, yi - ri, xi + ri, yi + ri], fill=al)
        if kat["bulan"] > 0:
            m = m.filter(ImageFilter.GaussianBlur(kat["bulan"]))
        mm = np.asarray(m, np.float32)[..., None] / 255.0
        out = out * (1 - mm) + renk * mm
    return out


def alfa_carp(kat, al):
    if al >= 0.999:
        return kat
    return Image.merge("RGBA", kat.split()[:3] + (kat.split()[3].point(lambda v: int(v * max(0.0, al))),))


def pahli(d, kutu, pah, fill=None, outline=None, width=1):
    """pahli levha (menu / HUD sablon dili): koseleri kesik dikdortgen"""
    x0, y0, x1, y1 = kutu
    p = [(x0 + pah, y0), (x1 - pah, y0), (x1, y0 + pah), (x1, y1 - pah), (x1 - pah, y1), (x0 + pah, y1), (x0, y1 - pah), (x0, y0 + pah)]
    if fill is not None:
        d.polygon(p, fill=fill)
    if outline is not None:
        d.line(p + [p[0]], fill=outline, width=width, joint="curve")


def yakinda_damgasi():
    """menudeki YAKINDA damgasi: koyu yari saydam pahli levha, amber kenar, amber YAKINDA, alti kemik rengi; 6 derece egik"""
    w, h = 480, 132                                              # 9. surum: alt satir telefonda okunmuyordu (Fable): 20 -> 26 px
    kat = Image.new("RGBA", (w + 60, h + 60), (0, 0, 0, 0))
    d = ImageDraw.Draw(kat)
    kutu = (30, 30, 30 + w, 30 + h)
    pahli(d, kutu, 14, fill=(10, 13, 15, 214))
    pahli(d, kutu, 14, outline=AMBER + (255,), width=4)
    harfli(d, (30 + w / 2, 30 + 70), "YAKINDA", font(58), AMBER + (255,), 18)
    harfli(d, (30 + w / 2, 30 + 112), "GÜNCELLEMEYLE GELİYOR", font(26), BEYAZ + (230,), 5)
    return kat.rotate(4, resample=Image.BICUBIC, expand=True)


_DAMGA = None
KUZEY_ZAMAN = dict(bolum=1.6, damga=2.4, son=4.5, lamba=4.7, bitis=5.5)      # lamba: KuzeyCek lamba_son (177 - 36) / 30; bitis = kesit suresi


def kuzey_yazi(a, t):
    """BOLUM 3 tanitimi: kamera ust yazisi (menu kucuk resmindeki gibi CANLI · KAM 09 · KUZEY HATTI), BOLUM 3 / KUZEY HATTI, YAKINDA damgasi;
    yazilar 4.5 sn'de soner (lamba 4.7'de cekimde soner); hepsi yumusak, yanip sonme yok"""
    global _DAMGA
    z = KUZEY_ZAMAN
    if t > z["lamba"]:                                           # lamba sonunca sahne 4 karede kararir, yarim saniye siluet kalir (Fable: sonus etkisizdi)
        a = a * (1.0 - 0.6 * ease_out((t - z["lamba"]) / 0.13))
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).convert("RGBA")
    ust = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    vizor(ust, (235, 240, 245), 110)
    ust_yazi(ust, "kuzey", t, t)
    im.alpha_composite(alfa_carp(ust, ease_out(t / 0.8)))
    cik = 1.0 - ease_out((t - z["son"]) / 0.35) if t > z["son"] else 1.0
    if t >= z["bolum"] and cik > 0:
        u = ease_out((t - z["bolum"]) / 0.45)
        im.alpha_composite(yazi_kati("BÖLÜM 3", 44, BEYAZ, 14 + 10 * (1 - u), 228, u * cik * 0.92, 0.0))
        im.alpha_composite(yazi_kati("KUZEY HATTI", 96, BEYAZ, 20 + 24 * (1 - u), 322, u * cik, 0.22, olcek=1.0 + 0.04 * (1 - u)))
    if t >= z["damga"] and cik > 0:
        if _DAMGA is None:
            _DAMGA = yakinda_damgasi()
        u = ease_out((t - z["damga"]) / 0.2)
        s = 1.12 - 0.12 * u
        dm = _DAMGA.resize((int(_DAMGA.width * s), int(_DAMGA.height * s)), Image.BICUBIC)
        dm = alfa_carp(dm, min(1.0, (t - z["damga"]) / 0.12) * cik)
        kat = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        kat.paste(dm, (int(W / 2 - dm.width / 2), int(418 - dm.height / 2)))
        im.alpha_composite(kat)
    out = np.asarray(im.convert("RGB"), np.float32) / 255.0
    if t > z["bitis"] - 0.2:                                     # son 6 kare: kamera yazisi dahil her sey soner
        out = out * max(0.0, (z["bitis"] - 1 / FPS - t) / (0.2 - 1 / FPS))
    return out


def son_kayit_karesi(k, n):
    """kapanis levhasi (son kare budur, siyah degil): kucuk baslik, okunur 2026 · PC · WINTERAP, KAYIT cercevesi + isleyen zaman kodu"""
    t = k / FPS
    a = sis_zemin(k + 900, 0.05, (1.0, 0.6, 0.3))
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).convert("RGBA")
    u1 = ease_out(t / 0.45)
    im.alpha_composite(yazi_kati("PROTECT THE", 46, BEYAZ, 16 + 10 * (1 - u1), H / 2 - 64, u1, 0.15))
    im.alpha_composite(yazi_kati("ZONE", 132, AMBER, 26 + 16 * (1 - u1), H / 2 + 54, u1, 0.35, (255, 190, 90)))
    u2 = ease_out((t - 0.25) / 0.4)
    if u2 > 0:
        d = ImageDraw.Draw(im)
        gen = int(150 * u2)
        d.rectangle([W / 2 - gen, H / 2 + 84, W / 2 + gen, H / 2 + 87], fill=AMBER + (int(230 * u2),))
    u3 = ease_out((t - 0.45) / 0.4)
    if u3 > 0:
        im.alpha_composite(yazi_kati("2026  ·  PC  ·  WINTERAP", 36, BEYAZ, 12, H / 2 + 146, u3 * 0.95, 0.0))
    u4 = ease_out((t - 0.7) / 0.4)
    if u4 > 0:
        ust = Image.new("RGBA", (W, H), (0, 0, 0, 0))
        vizor(ust, (255, 96, 84), 150)
        ust_yazi(ust, "kayit", t - 0.7, t - 0.7)
        im.alpha_composite(alfa_carp(ust, u4))
    return np.asarray(im.convert("RGB"), np.float32) / 255.0


def dikey_kaydir(a, dy):
    """kareyi dy px asagi kaydirir (ustteki serit altinda kalan satirlar gorunur: baltanin kaldirisi kadrajda kalsin)"""
    dy = int(round(dy))
    if dy == 0:
        return a
    out = np.zeros_like(a)
    if dy > 0:
        out[dy:] = a[:H - dy]
    else:                                                        # yukari: alt seridin altindaki satirlar acilir (dusen govde)
        out[:H + dy] = a[-dy:]
    return out


# ------------------------------------------------------------------ kesit listesi (DSL)
shots = []


# ek: titre (lamba titremesi 0..1), nabiz (kalp vinyeti), bilinc [(j0, kare sayisi, src, anahtar, ofset, zoom, odak)], darbe (uyumsuz yayli vurusu)
def crt(a, u, renk=(0.55, 0.92, 1.0)):
    """tup televizyon acilis / kapanisi: u 1 = tam goruntu, 0 = nokta. 0.35'e kadar yatay cizgi (nokta <-> tam en), ustunde dikey acilir / coker;
    cizgi beyaz cekirdek + marka mavisi hale, acildikca soner (21.11: marka ekrani kapanir, acil yayin ayni cizgiden acilir)"""
    u = min(max(u, 0.0), 1.0)
    w = ease_out(min(1.0, u / 0.35))
    hgt = max(0.0, (u - 0.35) / 0.65) ** 1.6
    gw, gh = max(2, int(W * max(w, 0.004))), max(2, int(H * max(hgt, 0.003)))
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).resize((gw, gh), Image.BILINEAR)
    out = np.zeros((H, W, 3), dtype=np.float32)
    x0, y0 = (W - gw) // 2, (H - gh) // 2
    out[y0:y0 + gh, x0:x0 + gw] = np.asarray(im, dtype=np.float32) / 255.0 * (0.7 + 0.3 * hgt)
    g = (1 - hgt) ** 1.5 * (0.25 + 0.75 * w)
    if g > 0.01:
        dy = np.arange(H, dtype=np.float32)[:, None] - H / 2
        dx = np.abs(np.arange(W, dtype=np.float32)[None, :] - W / 2) - W * w / 2
        xm = np.where(dx <= 0, 1.0, np.exp(-(np.maximum(dx, 0) / 60.0) ** 2)).astype(np.float32)
        cek = np.exp(-(dy / (2.5 + 8 * (1 - hgt))) ** 2) * xm
        hale = np.exp(-(dy / (30.0 + 60 * (1 - hgt))) ** 2) * xm
        out += (cek * g)[..., None] * np.array([0.85, 0.97, 1.0], dtype=np.float32) + (hale * g * 0.22)[..., None] * np.array(renk, dtype=np.float32)
    return out


def V(src, bas, sure, hiz=1.0, zoom=1.0, odak=None, sars=0.0, flas=0.0, glit=0, ca=0, girisKarart=0, cikisKarart=0, harman=0, stil="gece", ses=True, vurus=0.0, braam=False, whoosh=False, etiket="", kirp=None, isik=1.0, alt=None, sig=0.0, wavg=1.0, **ek):
    shots.append(dict(tip="video", src=src, bas=bas, sure=sure, hiz=hiz, zoom=zoom, odak=odak, sars=sars, flas=flas, glit=glit, ca=ca, girisKarart=girisKarart, cikisKarart=cikisKarart,
                      harman=harman, stil=stil, ses=ses, vurus=vurus, braam=braam, whoosh=whoosh, etiket=etiket, kirp=kirp, isik=isik, alt=alt, sig=sig, wavg=wavg, **ek))


def RESIM(yol, sure, zoom=1.0, odak=None, sig=0.0, stil="temiz", glit=0, ca=0, vurus=0.0, whoosh=False, etiket="", girisKarart=0, cikisKarart=0, flas=0.0, sars=0.0, **ek):
    shots.append(dict(tip="resim", yol=yol, sure=sure, zoom=zoom, odak=odak, sig=sig, stil=stil, glit=glit, ca=ca, vurus=vurus, whoosh=whoosh, etiket=etiket, girisKarart=girisKarart,
                      cikisKarart=cikisKarart, flas=flas, sars=sars, ses=False, harman=0, braam=False, **ek))


def altyazi(a, parcalar, t, px=50, bosluk=9, y=None, zemin=0.0):
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).convert("RGBA")
    f = font(px)
    d0 = ImageDraw.Draw(im)
    genis = [sum(d0.textlength(c, font=f) for c in m) + bosluk * (len(m) - 1) for m, _, _ in parcalar]
    bosl = d0.textlength(" ", font=f) + bosluk
    x = W / 2 - (sum(genis) + bosl * (len(parcalar) - 1)) / 2
    y = H - BAR - 58 if y is None else y
    if zemin > 0 and t >= parcalar[0][1]:
        top = sum(genis) + bosl * (len(parcalar) - 1)
        z = Image.new("L", (W, H), 0)
        ImageDraw.Draw(z).rectangle([int(x - 60), int(y - px * 0.95), int(x + top + 60), int(y + px * 0.35)], fill=int(255 * min(1.0, zemin) * ease_out((t - parcalar[0][1]) / 0.25)))
        z = z.filter(ImageFilter.GaussianBlur(28))
        siyah = Image.new("RGBA", (W, H), (0, 0, 0, 255)); siyah.putalpha(z)
        im.alpha_composite(siyah)
    for (m, bas, renk), g in zip(parcalar, genis):
        u = ease_out((t - bas) / 0.25)
        if u > 0:
            im.alpha_composite(yazi_kati(m, px, renk, bosluk, y, u, 0.3 if renk != BEYAZ else 0.12, None, x=x, hiza="l"))
        x += g + bosl
    return np.asarray(im.convert("RGB"), dtype=np.float32) / 255.0


def KART(metin, sure, ikinci=None, ikinci_bas=0.0, renk=BEYAZ, px=86, bosluk=14, cikis=0, vurus=0.8, braam=False, whoosh=True, etiket="", vurgu=None, flas=0.0, **ek):
    shots.append(dict(tip="kart", metin=metin, sure=sure, ikinci=ikinci, ikinci_bas=ikinci_bas, renk=renk, px=px, bosluk=bosluk, cikis=cikis, vurus=vurus, braam=braam, whoosh=whoosh, etiket=etiket, vurgu=vurgu, flas=flas, ses=False, harman=0, seed=len(shots), **ek))


def SIYAH(sure, etiket="", **ek):
    shots.append(dict(tip="siyah", sure=sure, etiket=etiket, ses=False, harman=0, vurus=0.0, braam=False, whoosh=False, **ek))


def BASLIK(sure, slogan_bas, yil_bas, sonme_bas, etiket="baslik"):
    shots.append(dict(tip="baslik", sure=sure, slogan_bas=slogan_bas, yil_bas=yil_bas, sonme_bas=sonme_bas, etiket=etiket, ses=False, harman=0, vurus=1.6, braam=True, whoosh=True))


def HOLO(metin, sure, ikinci=None, ikinci_bas=0.5, px=92, etiket="", vurus=0.7, cikis=0, kirmizi=False, **ek):
    """yanki karti: harfler cozulerek gelir, tarama, dilim kaymasi, vizor"""
    shots.append(dict(tip="holo", metin=metin, sure=sure, ikinci=ikinci, ikinci_bas=ikinci_bas, px=px, etiket=etiket, vurus=vurus, cikis=cikis, kirmizi=kirmizi,
                      ses=False, harman=0, braam=False, whoosh=False, seed=len(shots), **ek))


def BOLUNMUS(src, t_sol, t_sag, sure, t_ref, odak_sol=0.5, odak_sag=0.5, etiket="", stil="yagmur", vurus=0.5, **ek):
    """sol: dalga 1 (kayit), sag: dalga 2 (yanki oynatiyor); t_sol / t_sag: kesitin ilk karesinin oyun zamani, ikisi ayni hizda akar"""
    n = int(round(sure * FPS))
    ks = np.round(np.array([oyun_kare(src, t_sol + j / FPS) for j in range(n)]))      # 27.11: tam kare (harman cift goruntu yapiyordu)
    kd = np.round(np.array([oyun_kare(src, t_sag + j / FPS) for j in range(n)]))
    shots.append(dict(tip="bolunmus", src=src, konum=ks, konum_sag=kd, sure=sure, t_ref=t_ref, odak_sol=odak_sol, odak_sag=odak_sag, etiket=etiket, stil=stil,
                      vurus=vurus, ses=True, harman=0, braam=False, whoosh=False, sars=0.0, flas=0.0, glit=0, ca=0, girisKarart=0, cikisKarart=0, zoom=1.0,
                      odak=None, hiz=1.0, bas=0, **ek))


def SON_KAYIT(sure, etiket="son_kayit"):
    shots.append(dict(tip="son_kayit", sure=sure, etiket=etiket, ses=False, harman=0, vurus=0.0, braam=False, whoosh=False))


# ================================================================== KURGU
# 7. surum (30.11): kullanici "fragmani begenmedim, cok daha iyisini yap; 90-100 sn; LinkedIn tanitimi, Yanki protokolune onem ver; sinirlarini zorla".
# 6. surumun sorunlari: hep ayni sokak ve goz hizasi, zombiler kucuk ve uzak, HUD yazisi kalabaligi, 70 sn'de 60 kesit. Simdi: sinematik kamera
# (TanitimCek8: sokak dolly, yere yakin siluetler, fenerde yuz + hamle, jenerator, ustune kosan suru; yanki dusuk aci dogus, tele yakin;
# boss sinematigi yeni canavar sozuyle + yuz yakin plani), uzun soguk acilis, az ama vurucu yazi, Yanki perdesi ~31 sn.
S6 = os.path.join(OUT14, "sehir6")
YK2 = os.path.join(OUT14, "yeni_k2")
Y7B = os.path.join(OUT14, "yanki7boss")
SN8 = os.path.join(OUT14, "sinema8b")
Y8 = os.path.join(OUT14, "yanki8")
H8 = os.path.join(OUT14, "his8")
S8 = os.path.join(OUT14, "sniper8")                      # 5. tur: durbun cekimi (HUD tam, ilk 100 karede gorev karti durbune biniyor -> +62'den)
B8 = os.path.join(OUT14, "boss8")                        # 3. tur: yeni replik "KARANTINA BITTI... INFAZ BASLIYOR." ile cekim (boss8d: onceki replik)
if not os.path.isdir(B8): B8 = BK                      # boss8 cekimi yoksa (yeni soz hazirlanana kadar) eski bosskuzey
KF = {
    "y_kayit": "seg:kayit+14", "y_geri": "seg:kayit+110", "bolunmus_t": 1.25, "odak_sol": 0.5, "odak_sag": 0.62, "y_tele": "seg:oynat_tele+70",
    "y_yanyana": "seg:oynat_yanyana+12", "y_kayip": "seg:kayip+40", "y_mudahale": "seg:mudahale+70", "y_boss": "seg:boss_yanki+95", "y_yanyana_c": "seg:oynat_tele+215",
    "sokak": "seg:sokak_dolly+12", "siluet": "seg:siluet+45", "fener_yuz": "seg:fener_yuz+2", "jen_yakin": "seg:jen_yakin+112", "suru_kosu": "seg:suru_kosu+40",
    "suru_yavas": "seg:suru_kosu+146", "y_dusuk": "seg:oynat_dusuk+6", "y_teleyakin": "seg:oynat_teleyakin+12",
    "suru": "seg:suru+40", "bombaci": "ev:bombaci_vardi-14",
    "h_keles": "seg:keles+73", "h_keles_yavas": "seg:keles+150", "h_pompali": "ev:cift-12", "h_magnum": "seg:magnum+36", "h_magnum_yavas": "seg:magnum+68",
    "h_balta": "seg:balta+96", "h_balta_hafif": "seg:balta+236", "h_balta2": "seg:balta+372", "h_sniper": "seg:sniper+45", "h_seri": "seg:seri+12",
    "sn_durbun": "seg:sniper+62", "sn_atis": "seg:sniper+112", "sn_yavas": "seg:sniper+150",
}
T1 = olay_zamani(Y7, "kayit_bas")
T2O = olay_zamani(Y7, "oynat_bas_omuz")
T2D = olay_zamani(Y8, "oynat_bas_dusuk")
MAVI_FLAS = (0.35, 0.8, 1.0)
GOLGE_DESEN = [0.03, 0.03, 0.04, 0.06, 0.12, 0.3, 0.7, 1.15, 1.0, 1.0, 1.0, 1.0]      # 3. tur: fener acilisi yanip sonmeden, yumusak
BOSS_KIRP = (0.0, 0.0, 0.94, 0.94)
UST = BAR + 96


def boss_kare(ad, ofset=0):
    """boss sinematiginin ses olayindan kare (boss_vurgu = ad karti, boss_soz = soz, boss_kukreme)"""
    for kf, tip, d in olaylar(B8):
        if tip == "bossses" and d and d[0] == ad:
            return kf + ofset
    raise KeyError(B8 + " " + ad)


try:
    _zb = [float(v) for v in open(os.path.join(BOSS_SES, "boss_soz_en_zarf.txt")).read().split()]
    SOZ_SURE = (max(i for i, v in enumerate(_zb) if v > 0.05) + 1) / 60 + 0.1
except Exception:
    SOZ_SURE = 3.0
# --- 9. surum (03.12): kullanici "son eklediklerimizi de kat (keles hissi, mermi kutusu levhasi, Bolum 3 KUZEY HATTI yakinda); baltanin sag tiki
#     yarim kalmis duruyor; kusursuz, elestiriye acik olmayan fragman". Fable 5 (Agent modeli fable) elestirisi: 20 sn kancasiz acilis -> Yanki kancasi,
#     soguk acilis kisaldi (terminal / lamba cikti), tek kare yanip sonmeler (kart floresani, titreme, holo kaymasi) yumusadi, KUZEY HATTI tanitimi
#     basliktan sonra, son kare kapanis levhasi (dugme korkusu cikti). Balta: tek kesintisiz zincir (hafif + hafif + agir, agir oldurur).
H9 = os.path.join(OUT14, "his9")        # 1. cekim: keles agir cekim (kovan, kivilcim; 96'dan once gorev karti var)
H9B = os.path.join(OUT14, "his9")      # 2. cekim: gorev karti / jenerator istemi gizli; keles serisi, duvar sekmesi, mermi kutusu levhasi
H9C = os.path.join(OUT14, "his9c")      # 3. cekim: balta zinciri (polis, can 120): hafif 145, hafif 155, agir 173 -> 189 kafa oldu
KZ = os.path.join(OUT9, "kuzey")       # KuzeyCek: karli yol, sodyum lamba, tipiden gelen suru + dev; lamba_son olayi 177
KUKREME_KIRP = (0.083, 0.0, 0.917, 0.84)       # kukremede oyunun altyazisi harf harf dagiliyor: alt seridin altina itilir
# --- 14. surum (08.12, ~87 sn, TAMAMEN INGILIZCE): kullanici "son testlerden sonra fragmani yaptiklarinla birlikte son olacak sekilde guncelle;
#     cok iyi uyarla" (Fable plani). Butun cekimler 08.12 kaynagindan -dil en ile yeniden (E:\ptz_out\fragman14). 13'un bes perdesi korunur;
#     yeni: golge_fener (jenerator lambasi golgeyi gostermez, fener gosterir), bombaci_sersem (patlamanin kenarinda sersemlik + bogukluk),
#     onay alirsa magnum_cevir / sniper_ayar; ikmal_etiket 1.4; boss darbesinden once 0.40 sn tam sessizlik, darbe kesimde.
#     Yazilarda Turkce harf yok (yap betigi denetler).
GF = os.path.join(OUT14, "golge_fener")          # 14: Sehir, sebeke cokuk; calisma lambasinin altinda golge kadin, fener yanar, kamasir, magnum
BS = os.path.join(OUT14, "bombaci_sersem")       # 14: Sehir; pimi cekik bombaci dibinde indirilir, dusen bomba patlar, oyuncu sersemler
MC = os.path.join(OUT14, "incele14")             # 14: Paket 2 kaynagindan, sokak lambasinin onunde: magnum tek el cevirme (mc_bas) + sniper dugme (sa_bas)
SA = MC
INCELE = [a for a in sys.argv[sys.argv.index("-incele") + 1].split(",")] if "-incele" in sys.argv else []


def _bs_plan(n=72, on=15, hizli=2.4):
    """bombaci_sersem: atistan 0.5 sn gercek hiz, fitil hizli, patlamadan 3 kare once yine gercek hiz (sersemlik tam hizda gorunsun)"""
    A = isaret(BS, "ev:bs_atis")
    E = next((kf for kf, tip, d in olaylar(BS) if tip == "sersem" and kf > A), A + 48)
    m = max(1, int(round(((E - 3) - (A - 9 + on)) / hizli)))
    u1, u2 = on / (n - 1), (on + m) / (n - 1)
    print("bombaci_sersem: atis %d patlama %d, hizli bolum %d kare -> patlama ciktida %.2f sn" % (A, E, m, (on + m + 3) / FPS))
    return [(0.0, 1.0), (u1, 1.0), (u1 + 0.01, hizli), (u2 - 0.01, hizli), (u2, 1.0), (1.0, 1.0)], (on + m + 3) / n


BS_HIZ, BS_PATLAMA_U = _bs_plan() if os.path.isdir(BS) else (1.0, 0.6)
# --- 1) giris: karantina sokagi, lambanin altindan gecen siluetler, fenerde yuz ve hamle, son jenerator
V(SN8, "seg:sokak_dolly+72", 3.2, stil="gece", isik=1.4, girisKarart=14, etiket="sokak", vurus=0.0,
  alt=[("QUARANTINE ZONE  ·  03:14", 0.5, SOLUK)])
V(SN8, "seg:siluet+40", 2.0, stil="gece", isik=1.3, etiket="siluet", vurus=0.0, harman=6)
# 477 saldiri: hamle kesitin 1.2. saniyesinde, 493'te oyunun agir cekimi
V(SN8, KF["fener_yuz"], 2.0, stil="gece", isik=1.2, etiket="fener_yuz", vurus=0.0, ca=1)
SIYAH(0.35, "fener_son")
V(SN8, "seg:jen_yakin+88", 1.8, stil="gece", isik=1.45, etiket="jen_yakin", vurus=0.5, sars=0.1,
  alt=[("PROTECT THE", 0.15, BEYAZ), ("LAST GENERATOR.", 0.55, AMBER)])
# --- 2) ECHO: kayit, geri sarma, yankinin dogusu, protokol karti, ayni an iki dalga, tele yakin, rezonans, yan yana, kayip yanki
V(Y7, KF["y_kayit"], 2.4, stil="gece", isik=1.3, etiket="y_kayit", ust=("kayit", T1), vurus=0.6,
  alt=[("EVERY MOVE", 0.3, BEYAZ), ("IS RECORDED.", 0.85, KIRMIZI)])
V(Y7, KF["y_geri"], 0.6, hiz=-5.0, stil="gece", isik=1.25, etiket="y_geri", vhs=True, ust=("geri", T1), ses=False, vurus=0.0)
V(Y8, 696, 2.0, hiz=0.75, stil="gece", isik=1.3, etiket="y_dogus", ust=("oynat", T2D), vurus=0.0, flas=0.18, flas_renk=MAVI_FLAS,
  alt=[("NEXT WAVE,", 0.45, BEYAZ), ("IT FIGHTS BESIDE YOU.", 1.0, MAVI)])
HOLO("ECHO PROTOCOL", 1.8, "YOU ARE NOT ALONE.", 0.45, etiket="kart_yanki", vurus=0.8)
BOLUNMUS(Y7, T1 + KF["bolunmus_t"], T2O + KF["bolunmus_t"], 3.0, (T1, T2O), odak_sol=KF["odak_sol"], odak_sag=KF["odak_sag"], etiket="y_bolunmus",
         vurus=0.7, stil="gece", isik=1.3)
V(Y8, "seg:oynat_teleyakin+125", 2.3, stil="gece", isik=1.3, etiket="y_teleyakin", vurus=0.5, harman=5)
V(Y8, 864, 1.7, hiz=0.8, stil="gece", isik=1.3, etiket="y_rezonans", vurus=0.6,
  alt=[("STAY CLOSE:", 0.15, BEYAZ), ("YOUR ECHO HITS HARDER.", 0.5, MAVI)])
V(Y7, "seg:oynat_yanyana+18", 2.2, stil="gece", isik=1.25, zoom=1.15, odak=(0.5, 0.6), etiket="y_yanyana", vurus=0.5)
V(Y7, KF["y_kayip"], 2.4, stil="gece", isik=1.35, etiket="y_kayip", vurus=0.6, zoom=1.3, odak=(0.56, 0.52), flas=0.18, flas_renk=(1.0, 0.25, 0.2),
  alt=[("EVEN YOUR FAILED RUNS", 0.3, BEYAZ), ("COME BACK.", 0.95, KIRMIZI)])
# --- 3) mekanikler: her silah kendi kesitinde; ayni cekimden art arda kesitler zamanda ileri
V(H9, 110, 2.4, stil="gece", isik=1.3, vurus=0.9, etiket="keles", ca=1,
  alt=[("EVERY WEAPON", 0.2, BEYAZ), ("HAS ITS OWN FEEL.", 0.6, AMBER)])
V(H9, 404, 1.6, stil="gece", isik=1.4, vurus=0.6, etiket="keles_sekme")
V(H8, KF["h_pompali"], 1.8, stil="gece", isik=1.4, vurus=1.0, sars=0.5, etiket="pompali", zoom=1.06, odak=(0.5, 0.5))
# 14 (Fable): magnum tek el cevirme, yakalama karesinde mevcut kafa vurusuna kesilir (magnum kesiti +74'ten: +80 agir cekimde kafadan, +114 horoz)
if "magnum" in INCELE and os.path.isdir(MC):
    V(MC, "ev:mc_bas+6", 1.3, stil="gece", isik=1.15, vurus=0.4, etiket="magnum_cevir", zoom=1.3, odak=(0.6, 0.48))
    V(H8, "seg:magnum+74", 1.9, stil="gece", isik=1.25, vurus=0.6, etiket="magnum")
    MAGNUM_OLDUR = 6
else:
    V(H8, "seg:magnum+35", 2.9, stil="gece", isik=1.25, vurus=0.6, etiket="magnum")
    MAGNUM_OLDUR = 45
# 14 (Fable): once ayar, sonra atis: sniper dugme ayari (sol el sol alttan, kistirma 421-436), lamba altinda
if "sniper" in INCELE and os.path.isdir(SA):
    V(SA, "ev:sa_bas+63", 1.2, stil="gece", isik=1.15, vurus=0.4, etiket="sniper_ayar", zoom=1.2, odak=(0.6, 0.5))
V(S8, 140, 2.9, stil="gece", isik=1.75, vurus=0.6, etiket="sniper", zoom=1.45, odak=(0.545, 0.56))
V(H9C, 134, 3.47, hiz=[(0.0, 1.0), (0.655, 1.0), (0.662, 3.0), (0.81, 3.0), (0.817, 1.0), (1.0, 1.0)], stil="gece", isik=1.0, vurus=0.6, etiket="balta",
  ykay=[(0.0, 0), (0.311, 0), (0.408, 120), (0.515, 120), (0.631, 0), (0.835, 0), (0.932, -110), (1.0, -110)],
  alt=[("RIGHT CLICK:", 1.0, BEYAZ), ("HEAVY STRIKE.", 1.3, AMBER)])
V(YK2, 330, 2.2, stil="gece", isik=1.25, vurus=0.6, etiket="varil",
  alt=[("SHOOT THE BARREL,", 0.2, BEYAZ), ("TAKE THEM ALL.", 1.2, AMBER)])
V(YK2, 912, 2.1, stil="sicak", isik=1.15, vurus=0.5, etiket="bomba_hava",
  alt=[("COOK THE GRENADE,", 0.15, BEYAZ), ("DETONATE MID-AIR.", 1.1, AMBER)])
# 14: 1.8 -> 1.4 (Fable): levha okunur, kesit kisalir
V(H9, 1206, 1.4, hiz=1.2, stil="gece", isik=1.3, zoom=1.2, odak=(0.5, 0.55), vurus=0.5, etiket="ikmal_etiket")
V(H8, KF["h_seri"], 1.5, stil="gece", isik=1.25, vurus=0.9, etiket="seri", ca=1)
# --- 4) tehdit: kosan suru (NIGHTMARE), Bolum 2, fenerde golge (14), bombaci sersemi (14), dev; boss
V(SN8, KF["suru_kosu"], 1.8, stil="gece", isik=1.25, etiket="suru_kosu", vurus=0.8, ca=1,
  alt=[("FOUR DIFFICULTIES.", 0.2, BEYAZ), ("NIGHTMARE AWAITS.", 0.7, KIRMIZI)])
V(S6, "seg:sokak+43", 3.5, stil="yagmur", isik=1.6, etiket="sehir_genis", vurus=0.8,
  alt=[("CHAPTER 2:", 0.35, BEYAZ), ("DOWNTOWN.", 0.75, AMBER)])
# 14 (Fable 09.12): lambasiz karanlikta golge kadin neredeyse gorunmez; fener yanar (0.9 sn), belirir, kamasir, magnumla kafadan
V(GF, "ev:gf_fener-27", 2.8, stil="yagmur", isik=1.2, vurus=0.0, etiket="golge_fener", darbe=0.8, darbe_j=33, zoom=1.25, odak=(0.45, 0.52),
  alt=[("DARK HIDES THEM.", 0.2, BEYAZ), ("YOUR LIGHT FINDS THEM.", 1.0, AMBER)])
# 14: bombaci dibinde iner, bomba dusup yanip soner (fitil 1.6 sn hizlanir), patlar, oyuncu sersemler (salinim + vinyet + bogukluk)
V(BS, "ev:bs_atis-9", 2.4, hiz=BS_HIZ, stil="yagmur", isik=1.3, vurus=0.6, etiket="bombaci_sersem", alt_zemin=0.6,
  alt=[("STAND TOO CLOSE,", 0.15, BEYAZ), ("FEEL THE BLAST.", BS_PATLAMA_U * 2.4 + 0.05, AMBER)])
V(S6, "seg:dev+124", 1.4, stil="yagmur", flas=0.4, vurus=0.7, etiket="dev_simsek", zoom=1.1, odak=(0.5, 0.42), darbe=0.7)
# 14 (Fable b): 0.35 -> 0.40 sn tam sessizlik; boss darbesi kesimle ayni karede
SIYAH(0.40, "boss_oncesi")
V(B8, boss_kare("boss_darbe", 0), 1.0, stil="gece", etiket="boss_vurus", sars=0.4, kirp=BOSS_KIRP)
V(B8, "seg:basla+59", 1.5, stil="gece", etiket="boss_ad", kirp=BOSS_KIRP, vurus=0.6, zoom=1.12, odak=(0.5, 0.42))
V(B8, boss_kare("boss_soz", -6), min(SOZ_SURE + 0.1, (boss_kare("boss_kukreme", -3) - boss_kare("boss_soz", -6)) / 30.0), stil="gece", etiket="boss_soz",
  isik=1.06, kirp=KUKREME_KIRP, alt=[("QUARANTINE IS OVER...", 0.36, BEYAZ), ("THE EXECUTION BEGINS.", 1.45, KIRMIZI)])
V(B8, boss_kare("boss_kukreme", 2), 1.0, stil="gece", vurus=0.9, etiket="boss_kukreme", sars=0.35, ca=2, kirp=KUKREME_KIRP, darbe=0.8)
V(B8, "seg:yuz+14", 1.5, stil="gece", isik=1.15, etiket="boss_yuz", vurus=0.5, sars=0.2, ca=1)
V(Y7B, "seg:boss_yanki+89", 2.3, stil="gece", isik=1.45, etiket="y_boss", vurus=0.9, braam=True, alt_y=UST,
  alt=[("NO BACKUP.", 0.3, BEYAZ), ("ONLY YOUR ECHO.", 0.9, MAVI)])
# --- 5) dusus + son mermi + baslik + logo
# 14: suru 13'tekinden 23 kare gec yaklasti: agir cekim olayindan (13'te seg+146 = olay+6)
V(SN8, "ev:suru_yavas+6", 1.8, stil="gece", isik=1.25, etiket="suru_yavas", vurus=1.0, ca=2, alt=[("THEY NEVER STOP.", 0.25, BEYAZ)])
KART("LAST BULLET.", 0.7, px=84, etiket="kart8", vurus=1.0, braam=True, whoosh=False)
V(KIL, 44, 0.45, stil="kil", etiket="kil_ucus")
# 14 (Fable): arka plandaki FIRIN tabelasi kare kare izlenen yumusak bulaniklikla okunmaz
V(KIL, 67, 1.05, stil="kil", etiket="kil_yakin", kisik=[(87, 1.0), (88, 0.5), (89, 0.6), (90, 0.7), (92, 0.85), (95, 1.0)],
  bulanik=[(67, 0.435, 0.34), (80, 0.303, 0.333), (90, 0.22, 0.30), (100, 0.14, 0.28)], bulanik_boy=(0.11, 0.085))
V(KIL, 128, 1.1, stil="kil", etiket="kil_olum", isik=1.6, zoom=1.12, odak=(0.5, 0.36))
V(KIL, 186, 1.1, stil="kil", etiket="kil_zafer", cikisKarart=6, isik=1.35)
SIYAH(0.3, "sessizlik")
BASLIK(3.4, 1.5, 2.0, 2.9)
SIYAH(0.2, "marka_oncesi")
V(MRK, 38, 2.4, stil="temiz", etiket="marka", vurus=0.0, girisKarart=5, crt_kapanis=8, ykay=[(0.0, 30), (1.0, 30)],
  siyah=[(36, 0.54), (38, 0.40), (40, 0.30), (42, 0.21), (44, 0.155), (46, 0.10), (48, 0.083), (50, 0.055), (52, 0.02), (54, 0.0)])
SIYAH(0.5, "son")


# ------------------------------------------------------------------ yerlesim
def kaynak_konumlar(sh, n):
    b0 = isaret(sh["src"], sh["bas"])
    hiz = sh["hiz"]
    if isinstance(hiz, (int, float)):
        k = b0 + np.arange(n) * float(hiz)
        return np.round(k) if hiz >= 0.999 else k
    us = np.array([p[0] for p in hiz]); hs = np.array([p[1] for p in hiz])
    h = np.interp(np.arange(n) / max(1, n - 1), us, hs)
    k = b0 + np.concatenate([[0.0], np.cumsum(h)[:-1]])
    # 9. surum: hizlandirmada kesirli konum iki kareyi ust uste bindiriyordu (Fable: y_dusuk'ta cift yanki); agir cekim disinda tam kare
    return np.round(k) if hs.min() >= 0.999 else k


t_bas = []
k = 0
for sh in shots:
    sh["n"] = int(round(sh["sure"] * FPS))
    sh["k0"] = k
    t_bas.append(k / FPS)
    k += sh["n"]
toplam = k
sure_toplam = toplam / FPS
etiketler = {sh["etiket"]: sh for sh in shots if sh.get("etiket")}
T0 = {ad: sh["k0"] / FPS for ad, sh in etiketler.items()}
# kalp atislari (ses + vinyet nabzi): karartmada yavas, yankidan bossa hizlanir
KALP = []
_tt = T0["siluet"] + 0.2                                          # 13: soguk aciliste yavas kalp
while _tt < T0["fener_son"] - 0.1:
    KALP.append(_tt); _tt += 0.95
_tt = T0["golge_fener"] + 0.2; _ara = 0.6                             # 13: golgeden bossa hizlanan kalp
while _tt < T0["boss_oncesi"] - 0.1:
    KALP.append(_tt); _tt += _ara; _ara = max(0.38, _ara * 0.88)
KALP.sort()
KALP_ARR = np.array(KALP)
VINYET_NABIZ = np.clip((_r - 0.25) / 0.9, 0, 1).astype(np.float32) ** 1.3


def nabiz_degeri(tz):
    once = KALP_ARR[KALP_ARR <= tz]
    if len(once) == 0:
        return 0.0
    d = tz - once[-1]
    return float(math.exp(-d * 9) + 0.6 * math.exp(-max(0.0, d - 0.17) * 9) * (d >= 0.17))


print("kare", toplam, "sure %.1f sn, kesit %d" % (sure_toplam, len(shots)))
for sh in shots:
    print("  %6.2f  %-7s %-16s %s" % (sh["k0"] / FPS, sh["tip"], sh.get("etiket", ""), (os.path.basename(str(sh.get("src", ""))) + " " + str(sh.get("bas", ""))) if sh["tip"] == "video" else sh.get("metin", sh.get("yol", ""))))

for sh in shots:
    if sh["tip"] != "video":
        continue
    try:
        sh["konum"] = kaynak_konumlar(sh, sh["n"])
        son = kare_sayisi(sh["src"]) - 1
        if sh["konum"][-1] > son:
            print("UYARI: kaynak kisa", sh["etiket"], sh["konum"][-1], ">", son)
            sh["konum"] = np.minimum(sh["konum"], son)
        eksik = [int(p) for p in sh["konum"] if not os.path.exists(kare_yolu(sh["src"], int(math.floor(p))))]
        if eksik:
            print("UYARI: eksik kaynak kare", sh["etiket"], len(eksik), eksik[:4])
    except KeyError as e:
        print("KAYNAK YOK:", e, "-> siyah")
        sh["tip"] = "siyah"

_resim_onbellek = {}


def resim_oku(yol):
    if yol not in _resim_onbellek:
        im = Image.open(yol).convert("RGB")
        if im.size != (W, H):
            im = im.resize((W, H), Image.LANCZOS)
        _resim_onbellek[yol] = np.asarray(im, dtype=np.float32) / 255.0
    return _resim_onbellek[yol]


def kare_ara(src, p):
    i0 = int(math.floor(p)); f = p - i0
    x = kare_oku(src, i0)
    if x is None:
        return np.zeros((H, W, 3), np.float32)
    if f > 0.04:
        y = kare_oku(src, i0 + 1)
        if y is not None:
            x = x * (1 - f) + y * f
    return x


def bolunmus_karesi(sh, j, k, t):
    """solda dalga 1 (oyuncunun gozu, KAYIT), sagda dalga 2 (yanki ayni yolu / atisi oynatir, OYNAT); ayni kayit saniyesi"""
    src = sh["src"]; n = sh["n"]
    p1, p2 = sh["konum"][j], sh["konum_sag"][j]
    a = np.zeros((H, W, 3), np.float32)
    a[BAR:BAR + YARIM_H, :YARIM_W] = yarim_kirp(kare_ara(src, p1), sh["odak_sol"])
    a[BAR:BAR + YARIM_H, YARIM_W:] = yarim_kirp(kare_ara(src, p2), sh["odak_sag"])
    a = a * sh.get("isik", 1.0)
    a = grade(a, sh["stil"], k)
    im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).convert("RGBA")
    # ayirici: camgobegi cizgi + parilti
    cz = Image.new("RGBA", (W, H), (0, 0, 0, 0)); d = ImageDraw.Draw(cz)
    d.rectangle([W // 2 - 2, BAR, W // 2 + 1, H - BAR], fill=MAVI + (255,))
    pr = cz.filter(ImageFilter.GaussianBlur(10))
    im.alpha_composite(pr); im.alpha_composite(cz)
    z = zamanlar(src); T1_, T2_ = sh["t_ref"]
    # oyunun sol ust paneli yarimda kucuk kaliyor: yazilar onun altinda
    ust_yazi(im, "kayit", t, z[min(len(z) - 1, int(p1))] - T1_, x0=60, y0=BAR + 168, kucuk=True)
    ust_yazi(im, "oynat", t, z[min(len(z) - 1, int(p2))] - T2_, x0=W // 2 + 60, y0=BAR + 168, kucuk=True)
    u = ease_out(t / 0.3)
    im.alpha_composite(yazi_kati("WAVE 1  ·  YOU", 40, BEYAZ, 8, H - BAR - 44, u, 0.15, x=W / 4))
    im.alpha_composite(yazi_kati("WAVE 2  ·  YOUR ECHO", 40, MAVI, 8, H - BAR - 44, u, 0.5, x=W * 3 / 4))
    a = np.asarray(im.convert("RGB"), np.float32) / 255.0
    # 9. surum: giristeki 3 karelik glitch tek karelik beyaz seritler yapiyordu (Fable); yerine 5 karede acilis
    if j < 5:
        a = a * (0.35 + 0.65 * ease_out((j + 1) / 5))
    if sh.get("cikisKarart", 0) > 0 and j >= n - sh["cikisKarart"]:
        a = a * ((n - 1 - j) / sh["cikisKarart"])
    return a


def tabela_bulanik(a, izler, pos, boy, r=18):
    ks = [p[0] for p in izler]
    if pos < ks[0] - 3 or pos > ks[-1] + 3:
        return a
    cx = float(np.interp(pos, ks, [p[1] for p in izler])); cy = float(np.interp(pos, ks, [p[2] for p in izler]))
    hh, ww = a.shape[0], a.shape[1]
    im = Image.fromarray(np.clip(a * 255, 0, 255).astype(np.uint8))
    b = np.asarray(im.filter(ImageFilter.GaussianBlur(r)), np.float32) / 255.0
    m = Image.new("L", (ww, hh), 0)
    ImageDraw.Draw(m).rectangle([int((cx - boy[0] / 2) * ww), int((cy - boy[1] / 2) * hh), int((cx + boy[0] / 2) * ww), int((cy + boy[1] / 2) * hh)], fill=255)
    mm = np.asarray(m.filter(ImageFilter.GaussianBlur(int(0.012 * ww))), np.float32)[..., None] / 255.0
    return a * (1 - mm) + b * mm


def kare_uret(sh, j):
    a = _kare_uret(sh, j)
    k = sh["k0"] + j
    if sh.get("nabiz"):
        p = nabiz_degeri(k / FPS)
        if p > 0.01:
            a = a * (1 - 0.55 * p * VINYET_NABIZ)[..., None]
    for j0, nk, src, kf, zm, od in sh.get("bilinc", ()):
        if j0 <= j < j0 + nk:
            a = bilincalti(src, kf, zm, od, k)
    return a


def _kare_uret(sh, j):
    n = sh["n"]; k = sh["k0"] + j; t = j / FPS
    if sh["tip"] == "siyah":
        a = np.zeros((H, W, 3), dtype=np.float32)
        if sh.get("rec") and t >= sh.get("rec_bas", 0.25):
            im = Image.fromarray((a * 255).astype(np.uint8)).convert("RGBA")
            vizor(im, (255, 96, 84), 150)
            ust_yazi(im, "kayit", t - sh.get("rec_bas", 0.25), t - sh.get("rec_bas", 0.25))
            a = np.asarray(im.convert("RGB"), np.float32) / 255.0
        return a
    if sh["tip"] == "kart":
        a = kart_karesi(sh["metin"], j, n, sh["ikinci"], sh["ikinci_bas"], sh["renk"], sh["px"], sh["bosluk"], sh["cikis"], sh["vurgu"], sh.get("seed", 0))
        if sh["flas"] > 0 and j < 3:
            a = a + (1 - j / 3) * sh["flas"] * 0.45 * np.array([1.0, 0.16, 0.1], dtype=np.float32)
        return a
    if sh["tip"] == "baslik":
        return baslik_karesi(j, n, sh["slogan_bas"], sh["yil_bas"], sh["sonme_bas"])
    if sh["tip"] == "son_kayit":
        return son_kayit_karesi(j, n)
    if sh["tip"] == "holo":
        return holo_karesi(sh["metin"], j, n, sh["ikinci"], sh["ikinci_bas"], sh["px"], KIRMIZI if sh["kirmizi"] else MAVI, sh["seed"], sh["cikis"], sh["kirmizi"], sh.get("ust", "oynat"))
    if sh["tip"] == "bolunmus":
        return bolunmus_karesi(sh, j, k, t)
    if sh["tip"] == "resim":
        a = resim_oku(sh["yol"])
    else:
        pos = sh["konum"][j]
        i0 = int(math.floor(pos)); f = pos - i0
        a = kare_oku(sh["src"], i0)
        if a is None:
            a = np.zeros((H, W, 3), dtype=np.float32)
        elif f > 0.04:
            b = kare_oku(sh["src"], i0 + 1)
            if b is not None:
                a = a * (1 - f) + b * f
        if sh.get("bulanik"):
            a = tabela_bulanik(a, sh["bulanik"], pos, sh.get("bulanik_boy", (0.10, 0.08)))
        if sh.get("kirp"):
            x0, y0, x1, y1 = sh["kirp"]
            a = geometri(a, 1.0 / (x1 - x0), ((x0 + x1) / 2, (y0 + y1) / 2), 0, 0)
    dx = dy = 0
    if sh["sars"] > 0:
        r = np.random.default_rng(k)
        g = sh["sars"] * math.exp(-t * 5.0)
        dx, dy = int(r.normal(0, 22) * g), int(r.normal(0, 16) * g)
    z = sh["zoom"]
    if sh.get("zoom0"):
        olcek = sh["zoom0"] + (z - sh["zoom0"]) * (j / max(1, n - 1)) ** 1.6
    else:
        olcek = (z - 0.04) + 0.04 * (j / max(1, n - 1)) if z > 1.15 else 1.0 + (z - 1.0) * (j / max(1, n - 1))
    a = geometri(a, olcek, sh["odak"], dx, dy)
    if sh.get("ykay"):
        u_ = j / max(1, n - 1)
        a = dikey_kaydir(a, float(np.interp(u_, [p[0] for p in sh["ykay"]], [p[1] for p in sh["ykay"]])))
    if sh.get("sig", 0) > 0:
        a = sigdir(a, sh["sig"])
    if sh.get("isik", 1.0) != 1.0:
        a = a * sh["isik"]
    if sh.get("kisik"):                                          # kaynak karesine gore isik (son mermide oyunun isabet parlamasi bastirilir)
        a = a * float(np.interp(sh["konum"][j], [p[0] for p in sh["kisik"]], [p[1] for p in sh["kisik"]]))
    if sh.get("siyah"):                                          # logonun gri zemini karanliktan acilsin
        b_ = float(np.interp(sh["konum"][j], [p[0] for p in sh["siyah"]], [p[1] for p in sh["siyah"]]))
        if b_ > 0:
            a = np.clip((a - b_) / (1.0 - b_), 0.0, None)
    if sh.get("kar"):
        a = kar_kati(a, sh["konum"][j], sh["src"])
    a = grade(a, sh["stil"], k)
    if sh.get("titre", 0) > 0:
        a = a * titreme(k, sh["titre"])
    if sh.get("desen") and j < len(sh["desen"]):
        a = a * sh["desen"][j]
    if sh["ca"] > 0 or sh["sars"] > 0:
        a = kromatik(a, int(sh["ca"] + 10 * sh["sars"] * math.exp(-t * 5.0)))
    if sh["glit"] > 0 and j < sh["glit"]:
        a = glitch(a, 0.5 + 0.5 * (1 - j / sh["glit"]), k)
    if sh.get("vhs"):
        a = vhs(a, k)
    if sh.get("ust"):
        tur, tref = sh["ust"]
        z = zamanlar(sh["src"]); i_ = min(len(z) - 1, max(0, int(sh["konum"][j])))
        im = Image.fromarray((np.clip(a, 0, 1) * 255).astype(np.uint8)).convert("RGBA")
        vizor(im, (255, 96, 84) if tur == "kayit" else MAVI if tur == "oynat" else (235, 240, 245), 130)
        ust_yazi(im, tur, t, z[i_] - tref, tc_ust=bool(sh.get("alt")))
        a = np.asarray(im.convert("RGB"), np.float32) / 255.0
    if sh["flas"] > 0 and j < 5:
        a = a + (1 - j / 5) ** 2 * sh["flas"] * np.array(sh.get("flas_renk", (1.0, 0.9, 0.75)), dtype=np.float32)
    if sh["girisKarart"] > 0 and j < sh["girisKarart"]:
        a = a * (j / sh["girisKarart"])
    if sh["cikisKarart"] > 0 and j >= n - sh["cikisKarart"]:
        a = a * ((n - 1 - j) / sh["cikisKarart"])
    # tup ekran: ilk crt karede noktadan acilir, son crt_kapanis karede cizgiye cokup noktaya iner
    if sh.get("crt") and j < sh["crt"]:
        a = crt(a, (j + 0.5) / sh["crt"])
    if sh.get("crt_kapanis") and j >= n - sh["crt_kapanis"]:
        a = crt(a, (n - 1 - j + 0.5) / sh["crt_kapanis"])
    if sh.get("alt"):
        a = altyazi(a, sh["alt"], t, y=sh.get("alt_y"), zemin=sh.get("alt_zemin", 0.0))
    if sh.get("kuzey"):
        a = kuzey_yazi(a, t)
    return a


# ------------------------------------------------------------------ kontak sayfasi: her kesitin ilk + orta karesi
if KONTAK:
    ks = []
    for sh in shots:
        for j in (0, sh["n"] // 2):
            a = np.clip(kare_uret(sh, j), 0, 1)
            a[0:BAR] = 0; a[H - BAR:H] = 0
            im = Image.fromarray((a * 255).astype(np.uint8)).resize((480, 270))
            d = ImageDraw.Draw(im); d.rectangle([0, 0, 200, 14], fill=(0, 0, 0)); d.text((3, 1), "%.1f %s %s" % ((sh["k0"] + j) / FPS, sh.get("etiket", sh["tip"]), "+%d" % j), fill=(255, 255, 0))
            ks.append(im)
    c = 6; r = (len(ks) + c - 1) // c
    L = Image.new("RGB", (480 * c, 270 * r), (16, 16, 16))
    for i, im in enumerate(ks): L.paste(im, ((i % c) * 480, (i // c) * 270))
    L.save(os.path.join(OUT14, "kontak14.jpg"), quality=82)
    print("kontak", os.path.join(OUT14, "kontak14.jpg"))
    sys.exit(0)

# ------------------------------------------------------------------ ornek: ustte eski surum (fragman_kare), altta yeni
if ORNEK:
    c = len(ORNEK); w, h = 960, 540
    L = Image.new("RGB", (w * min(c, 4), h * 2 * ((c + 3) // 4)), (16, 16, 16))
    for i, o in enumerate(ORNEK):
        if "+" in o:
            ad, jj = o.split("+"); k = etiketler[ad]["k0"] + int(jj)
        else:
            k = int(round(float(o) * FPS))
        tz = k / FPS
        sh = [s for s in shots if s["k0"] <= k < s["k0"] + s["n"]][0]
        a = np.clip(kare_uret(sh, k - sh["k0"]), 0, 1)
        a[0:BAR] = 0; a[H - BAR:H] = 0
        yeni = Image.fromarray((a * 255).astype(np.uint8)).resize((w, h))
        eski_yol = os.path.join(ESKI_KARE, "f_%05d.jpg" % k)
        eski = Image.open(eski_yol).resize((w, h)) if os.path.exists(eski_yol) else Image.new("RGB", (w, h))
        x0, y0 = (i % 4) * w, (i // 4) * h * 2
        L.paste(eski, (x0, y0)); L.paste(yeni, (x0, y0 + h))
        d = ImageDraw.Draw(L); d.rectangle([x0, y0, x0 + 260, y0 + 16], fill=(0, 0, 0)); d.text((x0 + 3, y0 + 2), "%.2f %s ESKI / YENI" % (tz, sh.get("etiket", sh["tip"])), fill=(255, 255, 0))
    L.save(os.path.join(OUT14, "ornek14.jpg"), quality=88)
    print("ornek", os.path.join(OUT14, "ornek14.jpg"))
    sys.exit(0)

# ------------------------------------------------------------------ kare uretimi
if not SADECE_SES:
    onceki = None; onceki_si = -1
    for si, sh in enumerate(shots):
        n = sh["n"]
        if SADECE is not None and sh.get("etiket", "") not in SADECE:
            continue
        if PARCA is not None and si % PARCA[1] != PARCA[0]:
            continue
        # 9. surum: paralel parcada onceki kesit bu islemde uretilmemis olabilir (8. surumde harman baska kesitin son karesiyle karisiyordu)
        if sh["harman"] > 0 and si > 0 and (onceki is None or onceki_si != si - 1):
            o = shots[si - 1]
            onceki = np.clip(kare_uret(o, o["n"] - 1), 0, 1)
            onceki[0:BAR] = 0; onceki[H - BAR:H] = 0
        for j in range(n):
            k = sh["k0"] + j
            a = kare_uret(sh, j)
            if sh["harman"] > 0 and j < sh["harman"] and onceki is not None:
                a = a * ((j + 1) / (sh["harman"] + 1)) + onceki * (1 - (j + 1) / (sh["harman"] + 1))
            a = np.clip(a, 0, 1)
            a[0:BAR] = 0; a[H - BAR:H] = 0
            Image.fromarray((a * 255).astype(np.uint8)).save(os.path.join(KARE, "f_%05d.jpg" % k), quality=80 if HIZLI else 93, subsampling=0 if not HIZLI else 2)
            if j == n - 1:
                onceki = a; onceki_si = si
        print("  kesit %2d/%d %-16s bitti (kare %d)" % (si + 1, len(shots), sh.get("etiket", sh["tip"]), sh["k0"] + n), flush=True)
    print("kareler yazildi")
    if PARCA is not None:
        sys.exit(0)

# ================================================================== SES
N = int(sure_toplam * SR)
t = np.arange(N, dtype=np.float64) / SR
kuru = np.zeros((N, 2), dtype=np.float32)
islak = np.zeros((N, 2), dtype=np.float32)
bed = np.zeros((N, 2), dtype=np.float32)
sfx = np.zeros((N, 2), dtype=np.float32)
duck_zaman = []
sfx_k = np.zeros((N, 2), dtype=np.float32)                       # 12: kendi sesi olan kaynaklar (logo, son mermi) ayri, degismez
destek = np.zeros((N, 2), dtype=np.float32)                      # 12: oldurme / patlama alt gumlemesi (muzikle kisilmaz)
soz = np.zeros((N, 2), dtype=np.float32)                         # 12: boss sozu ayri yolda
patlama = np.zeros((N, 2), dtype=np.float32)                     # 12: bomba / varil patlamasi ayri yolda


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


def zarf(n, atak, cikis, tut=1.0):
    e = np.ones(n)
    na = max(1, int(atak * SR)); nc = max(1, int(cikis * SR))
    na = min(na, max(1, n // 2)); nc = min(nc, max(1, n // 2))      # 6. surum: kisa kesitte zarf sureden uzun kalmasin
    e[:na] = np.linspace(0, 1, na)
    e[-nc:] = np.minimum(e[-nc:], np.linspace(1, 0, nc))
    return e * tut


def boom(g=1.0, f0=60, f1=27, dur=3.0):
    n = int(dur * SR); tt = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-tt * 6)
    y = np.sin(np.cumsum(2 * np.pi * f / SR)) * np.exp(-tt * 1.6) * (1 - np.exp(-tt * 600))
    y += yumusat(rng.normal(0, 1, n), 30) * np.exp(-tt * 9) * 0.9
    y += yumusat(rng.normal(0, 1, n), 6) * np.exp(-tt * 40) * 0.35
    return (y * g).astype(np.float32)


def vurus(g=1.0):
    n = int(2.2 * SR); tt = np.arange(n) / SR
    y = boom(0.75, 90, 30, 2.2)
    y += yumusat(rng.normal(0, 1, n), 3) * np.exp(-tt * 18) * 0.7
    for fr, gg in ((2300, 0.08), (3150, 0.05), (4700, 0.03), (870, 0.1)):
        y += np.sin(2 * np.pi * fr * tt + rng.uniform(0, 6)) * np.exp(-tt * 9) * gg
    return (y * g).astype(np.float32)


def kick(f0=96, f1=38, dur=0.7, g=1.0, tik=0.4):
    n = int(dur * SR); tt = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-tt * 24)
    y = np.sin(np.cumsum(2 * np.pi * f / SR)) * np.exp(-tt * (5.0 / dur)) * (1 - np.exp(-tt * 900))
    y += yumusat(rng.normal(0, 1, n), 12) * np.exp(-tt * 160) * tik
    return (y * g).astype(np.float32)


def trampet(g=1.0):
    n = int(0.25 * SR); tt = np.arange(n) / SR
    y = (yumusat(rng.normal(0, 1, n), 2) - yumusat(rng.normal(0, 1, n), 9)) * np.exp(-tt * 22)
    y += np.sin(2 * np.pi * 185 * tt) * np.exp(-tt * 30) * 0.6
    return (y * g).astype(np.float32)


def tik(g=1.0, f=0.0025):
    n = int(0.03 * SR); tt = np.arange(n) / SR
    y = (rng.normal(0, 1, n) - yumusat(rng.normal(0, 1, n), 6)) * np.exp(-tt / f)
    return (y * g).astype(np.float32)


def braam(dur=2.6, kok=36.71, g=1.0):
    n = int(dur * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for v, det in enumerate((0.0, 0.006, -0.006, 0.013, -0.011)):
        f = kok * (1 + det) * (1 + 0.004 * np.sin(2 * np.pi * 0.4 * tt + v))
        ph = np.cumsum(2 * np.pi * f / SR)
        for h in range(1, 22):
            acilma = np.clip((tt * 2.2 - h * 0.07), 0, 1)
            y += np.sin(ph * h + v) / h * acilma * (0.9 if h % 2 else 0.6)
        ph5 = np.cumsum(2 * np.pi * f * 1.5 / SR)
        for h in range(1, 10):
            y += np.sin(ph5 * h + v) / h * np.clip((tt * 2.0 - h * 0.1), 0, 1) * 0.35
    y = np.tanh(y * 0.35) * 1.4
    e = zarf(n, 0.06, dur * 0.4) * (0.6 + 0.4 * np.clip(tt / 0.8, 0, 1))
    y = y * e + np.sin(2 * np.pi * kok * 0.5 * tt) * e * 0.5
    return (y * g * 0.5).astype(np.float32)


def riser(dur=3.0, g=1.0):
    n = int(dur * SR); tt = np.arange(n) / SR; u = tt / dur
    f = 60 * 2 ** (u ** 1.5 * 3.0)
    y = np.sin(np.cumsum(2 * np.pi * f / SR)) * u ** 1.8 * 0.4 + np.sin(np.cumsum(2 * np.pi * f * 1.5 / SR)) * u ** 2.5 * 0.12
    g1 = rng.normal(0, 1, n)
    y += yumusat(g1, 40) * u ** 2 * 0.25 + (yumusat(g1, 2) - yumusat(g1, 10)) * u ** 4 * 0.3
    out = (y * g).astype(np.float32)
    tk = 0.0; ara = dur / 9
    while tk < dur - 0.03:
        i = int(tk * SR); x = tik(0.25 + 0.4 * tk / dur)
        out[i:i + len(x)] += x[: max(0, min(len(x), n - i))]
        ara *= 0.84; tk += max(0.04, ara)
    return out


def whoosh(dur=0.7, g=1.0):
    n = int(dur * SR); tt = np.arange(n) / SR; u = tt / dur
    g1 = rng.normal(0, 1, n)
    y = (yumusat(g1, 3) - yumusat(g1, 40)) * np.sin(np.pi * u) ** 2 * (0.4 + 0.6 * u)
    return (y * g * 0.6).astype(np.float32)


def kalp(g=1.0):
    y = np.zeros(int(0.5 * SR), dtype=np.float32)
    a = kick(70, 34, 0.35, 1.0, 0.05); b = kick(60, 30, 0.3, 0.6, 0.03)
    y[: len(a)] += a; i = int(0.17 * SR); y[i:i + len(b)] += b[: len(y) - i]
    return y * g


def pluck(f, dur=0.5, g=1.0):
    n = int(dur * SR); tt = np.arange(n) / SR
    y = (np.sin(2 * np.pi * f * tt) + 0.5 * np.sin(2 * np.pi * f * 2 * tt) + 0.3 * np.sin(2 * np.pi * f * 3 * tt) * np.exp(-tt * 10) + 0.18 * np.sin(2 * np.pi * f * 4 * tt) * np.exp(-tt * 16)) * np.exp(-tt * 7)
    y += np.sin(2 * np.pi * f * 0.5 * tt) * np.exp(-tt * 5) * 0.3
    return (y * g * 0.8).astype(np.float32)


def parazit(dur, g=1.0, seed=5):
    r = np.random.default_rng(seed)
    n = int(dur * SR); tt = np.arange(n) / SR
    g1 = r.normal(0, 1, n)
    y = (yumusat(g1, 2) - yumusat(g1, 12)) * (0.35 + 0.35 * np.sin(2 * np.pi * 0.37 * tt) + 0.3 * np.abs(np.sin(2 * np.pi * 1.9 * tt + 1)))
    cit = (r.random(n) < 0.0007).astype(np.float64) * r.normal(0, 1, n) * 6
    y += yumusat(cit, 3)
    return (y * g * 0.5).astype(np.float32)


def yagmur(dur, g=1.0, seed=9):
    """yagmur dokusu: suzulmus gurultu, hafif dalgalanma"""
    r = np.random.default_rng(seed)
    n = int(dur * SR); tt = np.arange(n) / SR
    g1 = r.normal(0, 1, n)
    y = (yumusat(g1, 2) - yumusat(g1, 5)) * (0.7 + 0.3 * np.sin(2 * np.pi * 0.23 * tt))
    return (y * zarf(n, 0.4, 0.6) * g * 0.35).astype(np.float32)


def shimmer(dur, f=880.0, g=1.0):
    n = int(dur * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for i, (m, gg) in enumerate(((1.0, 1.0), (1.5, 0.5), (2.0, 0.4), (2.997, 0.25), (4.01, 0.15))):
        y += np.sin(2 * np.pi * f * m * tt * (1 + 0.004 * np.sin(2 * np.pi * (5.5 + i) * tt))) * gg
    e = zarf(n, 0.6, dur * 0.5)
    return (y * e * g * 0.12).astype(np.float32)


def pad(bas, son, kok, g=1.0, yukselis=False, minor=True):
    n = int((son - bas) * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    ucuncu = 2 ** (3 / 12) if minor else 2 ** (4 / 12)
    for o, gg in ((1.0, 0.5), (ucuncu, 0.35), (2 ** (7 / 12), 0.3), (2.0, 0.25), (2 * ucuncu, 0.15), (3.0, 0.1), (4.0, 0.08), (6.0, 0.05), (8.0, 0.04)):
        for det in (1.003, 0.997):
            y += np.sin(2 * np.pi * kok * 2 * o * det * tt + rng.uniform(0, 6)) * gg
    e = zarf(n, 1.2, 1.5)
    if yukselis:
        e = e * (0.4 + 0.6 * (tt / (son - bas)) ** 2)
    return (y * e * g * 0.16).astype(np.float32)


def sub_dron(bas, son, kok, g=1.0):
    n = int((son - bas) * SR); tt = np.arange(n) / SR
    y = np.sin(2 * np.pi * kok * tt) * 0.8 + np.sin(2 * np.pi * kok * 2 * tt) * 0.25
    return (y * zarf(n, 1.5, 1.5) * g * 0.22).astype(np.float32)


def tarama(f0, f1, dur, g=1.0):
    """sinus suzme: f0'dan f1'e ustel kayar (tup ekranin kapanirken inen, acilirken yukselen vinlamasi)"""
    n = int(dur * SR); tt = np.arange(n) / SR
    f = f0 * (f1 / f0) ** (tt / dur)
    y = np.sin(np.cumsum(2 * np.pi * f / SR)) * zarf(n, 0.01, 0.12)
    return (y * g * 0.5).astype(np.float32)


def yaylilar(bas, son, kok, g=1.0, bpm=100.0):
    n = int((son - bas) * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for det in (1.0, 1.004, 0.996):
        for h in range(1, 14):
            y += np.sin(2 * np.pi * kok * 4 * det * h * tt + rng.uniform(0, 6)) / h * (1.0 if h < 7 else 0.6)
        for h in range(1, 8):
            y += np.sin(2 * np.pi * kok * 4 * 2 ** (7 / 12) * det * h * tt + rng.uniform(0, 6)) / h * 0.5
    trem = 0.55 + 0.45 * np.clip(np.sin(2 * np.pi * (bpm / 60.0) * 4 * tt) * 3, -1, 1)
    e = zarf(n, 0.4, 1.0) * (0.5 + 0.5 * np.clip(tt / 4.0, 0, 1))
    return (y * trem * e * g * 0.045).astype(np.float32)


def shaker(g=1.0):
    n = int(0.08 * SR); tt = np.arange(n) / SR
    g1 = rng.normal(0, 1, n)
    return ((g1 - yumusat(g1, 4)) * np.exp(-tt * 45) * g * 0.5).astype(np.float32)


# --- oyun sesleri
def wav(yol):
    hedef = os.path.join(OUT, "wav_onbellek", os.path.splitext(os.path.basename(yol))[0] + "_" + str(abs(hash(yol)) % 100000) + ".wav")
    os.makedirs(os.path.dirname(hedef), exist_ok=True)
    if not os.path.exists(hedef):
        subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-i", yol, "-ac", "2", "-ar", str(SR), "-c:a", "pcm_s16le", hedef], check=True)
    w = wave.open(hedef, "rb"); x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float32) / 32768.0; w.close()
    return x.reshape(-1, 2)


def perde(x, p):
    if abs(p - 1) < 0.02:
        return x
    n2 = int(len(x) / p)
    idx = np.arange(n2) * p
    return np.stack([np.interp(idx, np.arange(len(x)), x[:, c]) for c in range(2)], axis=1).astype(np.float32)


ses_yollari = {}
for dd, _, fs in os.walk(os.path.join(P, "Assets", "Audio")):
    for f in fs:
        if os.path.splitext(f)[1].lower() in (".wav", ".mp3"):
            ses_yollari.setdefault(os.path.splitext(f)[0], os.path.join(dd, f))
for dd in (os.path.join(P, "Assets", "Resources", "Zafer"), os.path.join(P, "Assets", "Resources", "Arayuz"), os.path.join(P, "Assets", "Resources", "Kis")):
    if os.path.isdir(dd):
        for f in os.listdir(dd):
            if f.lower().endswith(".wav"):
                ses_yollari.setdefault(os.path.splitext(f)[0], os.path.join(dd, f))


for dd, _, fs in os.walk(os.path.join(P, "Assets", "Resources", "ZombiSes")):     # 14: zombi tur donguleri (C)
    for f in fs:
        if f.lower().endswith(".wav"):
            ses_yollari.setdefault(os.path.splitext(f)[0], os.path.join(dd, f))


def ses(ad):
    return wav(ses_yollari[ad]) if ad in ses_yollari else None


ATLA = {"vurus_tik", "lamba_cizirti_1", "lamba_cizirti_2", "telsiz_4", "metal_gicirti_1", "dalga_sireni", "ui_uzerine", "ui_onay", "seri_basamak", "savunma_alarmi", "dalga_temizlendi"}
SFX = 0.9
INCELE_G = float(os.environ.get("INCELE_G", "1.0"))   # 09.12: inceleme kesitlerinde oyun sesi kazanci (Fable olcum kurali)
_olay_kayit = []
EF_SURUS = 1.6        # efektin yumusak kirpma surusu (11: 2.2), patlama tepesi daha az ezilir
EF_KURU = 1.41        # oyun goruntusunde efekt +3 dB
EF_KURU_M = 1.78      # mekaniklerde efekt +5 dB
EF_YANKI_M = 0.6      # mekaniklerde efektin yankisi -4.5 dB, vurus net duyulsun
SC_DERIN = 0.35       # muzik efekt zarfiyla en cok -3.7 dB kisilir
MUZIK_M = 0.84        # mekaniklerde muzik -1.5 dB
MUZIK_YANKI_M = 0.55  # mekaniklerde muzigin yankisi -5 dB
MEK_SEVIYE = 1.7      # mekanik perdesi butun olarak +4.6 dB (normalizasyondan sonra)
PATLAMA_SURUS = 1.0   # patlama kendi yolunda, hafif kirpma
SOZ_KURU = 0.28       # boss sozunde kuru muzik ve boss sesleri -11 dB (12: 0.45; 13 mikste "Quarantine" ortuluyordu)
SOZ_G = 1.19          # 13: boss sozu +1.5 dB
PARCA_UST = 3         # ayni karede ayni tur parca sesi (uzuv, et) en cok 3
PATLAMA_G = 1.5       # patlamanin kendisi +3.5 dB
SEBEKE_G = 0.5        # 13: yeni cekimlerde sebeke cizirtisi / patlagi (5 karede bir) -6 dB, fenerde yuzu ortmesin
_parca_say = {}
# a) kendi sesi olan kaynaklar (marka, acilis, son mermi): kare konumuna gore dilim, kenarlar yumusak
for sh in shots:
    if sh["tip"] != "video" or not sh.get("ses") or "konum" not in sh or sh["src"] not in WAV_KAYNAK:
        continue
    yol, ofs = WAV_KAYNAK[sh["src"]]
    x = wav(yol)
    k0, k1 = sh["konum"][0], sh["konum"][-1] + 1
    a_, b_ = int((k0 / FPS + ofs) * SR), int((k1 / FPS + ofs) * SR)
    a_ = max(0, a_); b_ = min(len(x), b_)
    if b_ <= a_:
        continue
    dil = x[a_:b_].copy()
    m = min(len(dil) // 2, int(0.03 * SR))
    dil[:m] *= np.linspace(0, 1, m)[:, None]; dil[-m:] *= np.linspace(1, 0, m)[:, None]
    ekle(sfx_k, dil, sh["k0"] / FPS, sh.get("wavg", 1.0))
# b) oyun kayitlari: olay gunlugunden sesler (3B kazanc, agir cekimde pes); bolunmus ekranda sol / sag ayri kanal
def kanal_ekle(hedef, x, tz, g, pan):
    if pan is None or x.ndim != 2:
        ekle(hedef, x, tz, g)
        return
    x = x * np.array([1.0 if pan <= 0 else 1 - pan * 0.7, 1.0 if pan >= 0 else 1 + pan * 0.7], np.float32)
    ekle(hedef, x, tz, g)


kanallar = []
for sh in shots:
    if not sh.get("ses") or "konum" not in sh:
        continue
    if sh["tip"] == "video" and sh["src"] not in WAV_KAYNAK:
        kanallar.append((sh, sh["konum"], None))
    elif sh["tip"] == "bolunmus":
        kanallar.append((sh, sh["konum"], -0.8)); kanallar.append((sh, sh["konum_sag"], 0.8))
for sh, konum, pan in kanallar:
    src = sh["src"]
    geri = konum[-1] < konum[0]
    k_bas, k_son = min(konum[0], konum[-1]), max(konum[0], konum[-1])
    sirali = konum[::-1] if geri else konum
    for kf, tip, d in olaylar(src):
        if not (k_bas - 1 <= kf <= k_son + 1):
            continue
        j = int(np.searchsorted(sirali, kf))
        j = min(j, len(konum) - 1)
        if geri:
            j = len(konum) - 1 - j
        tz = sh["k0"] / FPS + j / FPS
        hiz_c = float(sh["hiz"]) if isinstance(sh["hiz"], (int, float)) else float(np.interp(j / max(1, len(konum) - 1), [p[0] for p in sh["hiz"]], [p[1] for p in sh["hiz"]]))
        p = olcek_kare(src, kf) * abs(hiz_c)
        p = max(0.2, min(1.0, p))
        if geri and tip != "havuz":
            continue
        klip, g = None, 0.0
        if tip == "ates":
            ad = d[1] if len(d) > 1 else ""
            if ad not in ses_yollari: continue
            klip = ses(ad); g = 0.55
        elif tip == "havuz" and len(d) >= 6:
            ad, v = d[0], float(d[1].replace(",", "."))
            if ad in ATLA or ad.startswith("boss_"): continue
            if sh.get("etiket", "").startswith("boss_") and any(k_ in ad.lower() for k_ in ("zombi", "normal", "ghost", "siren", "heli", "inleme", "scream", "steps", "pervane")): continue
            if ad.startswith(("uzuv_kopma", "et_dusme", "kafa_patlama")):
                _k = (id(sh), pan, kf, ad[:6]); _parca_say[_k] = _parca_say.get(_k, 0) + 1
                if _parca_say[_k] > PARCA_UST: continue
            mes = float(d[4].replace(",", ".")); dmin = float(d[5]); bl = float(d[3].replace(",", "."))
            g = v if bl < 0.5 else v * min(1.0, dmin / max(mes, dmin))
            if ad.startswith("bomba_patlama"): g = max(g, 0.9) * PATLAMA_G
            if ad.startswith("sebeke_"): g *= SEBEKE_G
            if sh.get("etiket", "") in ("magnum_cevir", "sniper_ayar"): g *= INCELE_G
            if ad.startswith("jenerator_vurus") or ad.startswith("elektrik"): g *= 0.8
            klip = ses(ad); g *= 0.75
            hp = float(d[2].replace(",", ".")) if len(d) > 2 else 1.0
            # yankinin atisi (oyun pes caliyor: 0.80-0.86): perdesi korunur + iki gecikmeli kopya (yanki yankilanir)
            if klip is not None and 0.5 < hp < 0.9:
                kp = perde(klip, p * hp)
                for gec, gg_, pn in ((0.0, 1.0, None), (0.13, 0.42, 0.6), (0.27, 0.2, -0.6)):
                    kanal_ekle(sfx, kp, tz + gec, g * gg_ * SFX * 1.3, pn if pan is None else pan)
                continue
            if geri:
                g *= 0.5
        elif tip == "oldu":
            klip = ses("Death"); g = 0.5 * min(1.0, 8.0 / max(2.0, float(d[1].replace(",", ".")) if len(d) > 1 else 8.0))
        elif tip == "sarjor":
            klip = ses("Sarjordoldurma"); g = 0.5
        elif tip == "silah":
            klip = ses("silah_degistir"); g = 0.45
        elif tip == "balta_istek":
            klip = ses("balta_agir_savur" if d and d[0] == "agir" else "balta_savur_1"); g = 0.6
        elif tip == "fener":
            klip = ses("fener_ac" if d and d[0] == "ac" else "fener_kapa"); g = 0.6
        elif tip == "simsek":
            klip = boom(1.0, 70, 30, 2.6); g = 0.8
        if klip is None or g <= 0:
            continue
        _olay_kayit.append((sh.get("etiket", ""), tip, ad if tip in ("havuz", "ates") else tip, tz, perde(klip, p) if klip.ndim == 2 else klip, g * SFX))
        kanal_ekle(patlama if (tip == "havuz" and ad.startswith("bomba_patlama")) else sfx, perde(klip, p) if klip.ndim == 2 else klip, tz, g * SFX, pan)
sfx_k = (np.tanh(sfx_k * 2.2) / 2.2).astype(np.float32)         # logo / son mermi 11. surumdeki gibi
islak += sfx_k
sfx11 = (np.tanh((sfx + patlama) * 2.2) / 2.2).astype(np.float32)   # olcum icin 11. surum hali
sfx = (np.tanh(sfx * EF_SURUS) / EF_SURUS + np.tanh(patlama * PATLAMA_SURUS) / PATLAMA_SURUS).astype(np.float32)

# --- zaman isaretleri (7. surum: marka -> soguk acilis -> gorev -> YANKI -> Sehir -> KABUS -> boss -> dusus -> son mermi -> baslik)
T = {ad: sh["k0"] / FPS for ad, sh in etiketler.items()}


def S_(ad):
    return etiketler[ad]["n"] / FPS


T_boss = T["boss_oncesi"]; T_drop = T["suru_yavas"]; T_kil = T["kart8"]; T_sessiz = T["sessizlik"]; T_baslik = T["baslik"]
T_marka = T["marka"]; T_son = sure_toplam


def kesit_olay(ad, tip):
    """etiketli kesitte kaynaktaki ilk olayin fragman zamani (yoksa None)"""
    sh = etiketler.get(ad)
    if sh is None or "konum" not in sh:
        return None
    k = sh["konum"]
    for kf, tip_, d in olaylar(sh["src"]):
        if tip_ == tip and k[0] - 0.5 <= kf <= k[-1] + 0.5:
            return sh["k0"] / FPS + min(int(np.searchsorted(k, kf)), len(k) - 1) / FPS
    return None
print("isaretler: giris %.1f jenerator %.1f kayit %.1f dogus %.1f echo_karti %.1f bolunmus %.1f mekanik %.1f balta %.1f kabus %.1f sehir %.1f boss %.1f dusus %.1f sonmermi %.1f baslik %.1f logo %.1f son %.1f"
      % (T["sokak"], T["jen_yakin"], T["y_kayit"], T["y_dogus"], T["kart_yanki"], T["y_bolunmus"], T["keles"], T["balta"], T["suru_kosu"], T["sehir_genis"],
         T_boss, T_drop, T_kil, T_baslik, T_marka, T_son))

D1, F1n, G1, A1, Bb1, C2 = 36.71, 43.65, 49.0, 55.0, 58.27, 65.41
BPM = 100.0; VUR = 60.0 / BPM


def yayli_darbe(dur=1.6, g=1.0, kok=587.33):
    """uyumsuz yayli cigligi: kucuk ikili + tritone kumesi, sert atak, titrek tremolo, perde hafif yukari kayar"""
    n = int(dur * SR); tt = np.arange(n) / SR
    y = np.zeros(n)
    for oran, gg in ((1.0, 1.0), (2 ** (1 / 12), 0.9), (2 ** (6 / 12), 0.7), (2.0 * 2 ** (1 / 12), 0.5), (0.5, 0.45)):
        ph = np.cumsum(2 * np.pi * kok * oran * (1 + 0.03 * tt / dur) / SR)
        for h in range(1, 9):
            y += np.sin(ph * h + rng.uniform(0, 6)) / h * gg * (1.0 if h % 2 else 0.7)
    trem = 0.75 + 0.25 * np.sin(2 * np.pi * 11 * tt)
    e = np.exp(-tt * 2.2) * (1 - np.exp(-tt * 300))
    g1 = rng.normal(0, 1, n)
    y = y * trem * e * 0.12 + (yumusat(g1, 2) - yumusat(g1, 8)) * np.exp(-tt * 14) * 0.5
    return (np.tanh(y * 1.5) * g * 0.6).astype(np.float32)


def shepard(dur, g=1.0, hiz=0.13):
    """Shepard-Risset glissandosu: hep yukselen, hic varmayan gerilim"""
    n = int(dur * SR); tt = np.arange(n) / SR
    y = np.zeros(n); N_ = 7
    for i in range(N_):
        p = (i + hiz * tt) % N_
        ph = np.cumsum(2 * np.pi * 40.0 * 2 ** p / SR)
        y += np.sin(ph) * np.exp(-((p - N_ / 2) / (N_ / 5)) ** 2)
    e = zarf(n, min(1.5, dur * 0.3), 0.25) * (0.35 + 0.65 * (tt / dur) ** 1.5)
    return (y * e * g * 0.12).astype(np.float32)


def ters_swell(dur=0.9, g=1.0):
    """ters cevrilmis yanki gibi emilen giris; kesmede birden durur"""
    n = int(dur * SR); tt = np.arange(n) / SR; u = tt / dur
    g1 = rng.normal(0, 1, n)
    y = (yumusat(g1, 2) - yumusat(g1, 30)) * u ** 3 * 0.5 + np.sin(2 * np.pi * D1 * 4 * tt) * u ** 2.5 * 0.3
    m = int(0.01 * SR); y[-m:] *= np.linspace(1, 0, m)
    return (y * g).astype(np.float32)


def dron_korku(dur, g=1.0):
    """kucuk ikili vurusan alt dron + ince, kararsiz yuksek ton"""
    n = int(dur * SR); tt = np.arange(n) / SR
    y = np.sin(2 * np.pi * 36.71 * tt) * 0.6 + np.sin(2 * np.pi * 38.89 * tt) * 0.5
    y += np.sin(2 * np.pi * 1174.66 * tt * (1 + 0.003 * np.sin(2 * np.pi * 0.3 * tt))) * 0.04 * (0.5 + 0.5 * np.sin(2 * np.pi * 0.17 * tt))
    y += np.sin(2 * np.pi * 1244.5 * tt) * 0.025
    return (y * zarf(n, 1.5, 1.0) * g * 0.3).astype(np.float32)


def yanki_arpej(dur, g=1.0, geri_besleme=0.45, gecikme=0.45, tekrar=4):
    """soguk re minor arpej (100 bpm sekizlik) + sag / sol gecikme: muzik kendi yankisini calar"""
    notalar = [587.33, 440.0, 698.46, 440.0, 659.26, 440.0, 523.25, 440.0]
    n = int((dur + gecikme * tekrar + 0.6) * SR)
    out = np.zeros((n, 2), np.float32)
    tt_ = 0.0; i = 0
    while tt_ < dur:
        u = tt_ / max(1.0, dur)
        x = pluck(notalar[i % 8] * (2.0 if (i // 16) % 2 == 1 and u > 0.45 else 1.0), 0.35, 0.3 * (0.55 + 0.45 * u) * g)
        i0 = int(tt_ * SR)
        for e in range(tekrar):
            j0 = i0 + int(e * gecikme * SR)
            if j0 >= n:
                break
            m = min(len(x), n - j0)
            kaz = geri_besleme ** e
            pan = 0.0 if e == 0 else (-0.85 if e % 2 else 0.85)
            out[j0:j0 + m, 0] += x[:m] * kaz * (1 - max(0.0, pan) * 0.85)
            out[j0:j0 + m, 1] += x[:m] * kaz * (1 - max(0.0, -pan) * 0.85)
        tt_ += VUR / 2; i += 1
    return out


def veri_cizirti(dur=0.4, g=1.0):
    """dijital veri cizirtisi: kisa kare dalga / gurultu kirpintilari"""
    n = int(dur * SR); tt = np.arange(n) / SR
    r = np.random.default_rng(77)
    y = np.zeros(n); i = 0
    while i < n:
        L = int(r.integers(int(0.004 * SR), int(0.03 * SR)))
        f = float(r.choice([440, 880, 1760, 3520, 2637, 1318]))
        s_ = np.sign(np.sin(2 * np.pi * f * np.arange(L) / SR)) * r.uniform(0.2, 0.6) if r.random() > 0.3 else r.normal(0, 0.5, L)
        y[i:i + L] = s_[: n - i]; i += L
    return (y * np.exp(-tt * 3.0) * g * 0.35).astype(np.float32)


def bant_dur(dur=0.45, g=1.0):
    """bant durmasi: ses perdesi sifira duser"""
    n = int(dur * SR); tt = np.arange(n) / SR; u = tt / dur
    f = 220 * (1 - u) ** 1.5 + 4
    y = np.sin(np.cumsum(2 * np.pi * f / SR)) + 0.5 * np.sin(np.cumsum(2 * np.pi * f * 1.5 / SR)) + 0.3 * np.sin(np.cumsum(2 * np.pi * f * 2.0 / SR))
    return (y * (1 - u) ** 0.8 * g * 0.35).astype(np.float32)


def geri_sar(dur, g=1.0):
    """geri sarma vizirtisi: hizla yukselen titrek ton + cizirti"""
    n = int(dur * SR); tt = np.arange(n) / SR; u = tt / dur
    f = 700 + 2600 * u + 380 * np.sin(2 * np.pi * 13 * tt)
    y = np.sin(np.cumsum(2 * np.pi * f / SR)) * 0.25 + np.sin(np.cumsum(2 * np.pi * f * 0.5 / SR)) * 0.15
    g1 = rng.normal(0, 1, n)
    y += (yumusat(g1, 2) - yumusat(g1, 6)) * 0.35 * (0.5 + 0.5 * np.abs(np.sin(2 * np.pi * 9 * tt)))
    return (y * zarf(n, 0.04, 0.06) * g * 0.6).astype(np.float32)


def oyun_sesi(ad, tz, g, p=1.0, kes_sn=None):
    x = ses(ad)
    if x is None:
        return
    if abs(p - 1) > 0.02: x = perde(x, p)
    if kes_sn: x = kes(x, kes_sn)
    ekle(islak, x, tz, g)


def kes(x, sure, son=0.35):
    n = min(len(x), int(sure * SR)); m = min(n // 2, int(son * SR))
    x = x[:n].copy()
    x[-m:] *= np.linspace(1, 0, m)[:, None] if x.ndim == 2 else np.linspace(1, 0, m)
    return x


# --- 13. surum muzik (12'nin tek tempo / re minor yapisi, kurgu 13'e gore): giris sokakta baslar (muzik yok: ruzgar, bocek, uzak inleme, dron),
#     fenerde yuz: yukselis + hamlede ciglik / darbe, karanlikta dron susar; jeneratorde motif; kayitta nabiz -> geri sarmada bant durur
#     -> yanki temasi Yanki perdesi boyunca -> mekanikler sabit yogunlukta -> KABUS + Sehir (fa minor, yagmur, sebeke cokunce darbe, kalp) -> boss
motif = [146.83, 146.83, 174.61, 146.83, 220.0, 146.83, 261.63, 220.0]        # re minor
T_bas = T["sokak"]; T_sil = T["siluet"]; T_yuz = T["fener_yuz"]; T_fs = T["fener_son"]
T_jen = T["jen_yakin"]; T_kay = T["y_kayit"]; T_gr = T["y_geri"]; T_oy = T["y_dogus"]; T_yk = T["kart_yanki"]
T_bl = T["y_bolunmus"]; T_rz = T["y_rezonans"]; T_kp = T["y_kayip"]; T_mont = T["keles"]; T_sk = T["suru_kosu"]; T_sg = T["sehir_genis"]
T_gl = T["golge_fener"]
T_kar = kesit_olay("sehir_genis", "seg") or (T_sg + 1.9)            # sebeke coktugu an (kaynakta seg karartma)
print("sebeke cokusu %.2f sn" % T_kar)
# --- 1) giris: ilk karede alcak darbe; ruzgar, bocekler, uzak inleme / siren; siluetlerin homurtusu; alt dron + korku dronu fenerin sonuna kadar
ekle(kuru, boom(1.0, 55, 26, 2.6), T_bas + 0.03); duck_zaman.append((T_bas + 0.03, 0.5))
oyun_sesi("ruzgar_gece", T_bas, 0.55, kes_sn=T_oy - T_bas + 0.6)
oyun_sesi("gece_bocekleri", T_bas, 0.25, kes_sn=T_jen - T_bas + 0.3)
oyun_sesi("uzak_inleme_2", T_bas + 1.6, 0.5)
oyun_sesi("uzak_siren_1", T_bas + 1.8, 0.22)
oyun_sesi("uzak_inleme_4", T_sil + 0.4, 0.6, p=0.9)
oyun_sesi("Normal", T_sil + 0.1, 0.3, p=0.85, kes_sn=S_("siluet") + 0.3)          # 14: parazitler kendi sesinde
ekle(kuru, sub_dron(T_bas, T_fs + 0.2, D1, 0.7), T_bas)
ekle(islak, dron_korku(T_fs - T_bas + 0.3, 0.8), T_bas)
# fenerde yuz: fener acilir, yukselis; hamle (kaynakta saldiri) ciglik + uyumsuz yayli + darbe
oyun_sesi("fener_ac", T_yuz + 0.1, 0.6)
ekle(islak, riser(1.25, 0.9), T_yuz)
T_hamle = kesit_olay("fener_yuz", "saldiri") or (T_yuz + 1.2)
print("fener hamlesi %.2f sn" % T_hamle)
oyun_sesi("Scream", T_hamle - 0.05, 0.9, p=0.82, kes_sn=1.3)
ekle(islak, yayli_darbe(1.4, 1.0, 622.25), T_hamle)
ekle(kuru, vurus(1.4), T_hamle); duck_zaman.append((T_hamle, 1.0))
ekle(islak, (rng.normal(0, 1, int(0.2 * SR)) * 0.3).astype(np.float32), T_hamle)
# jenerator: ugultu, alt dron yeniden, motif yavas baslar (kick yok)
oyun_sesi("jenerator_ugultu", T_jen, 0.6, kes_sn=S_("jen_yakin") + 0.3)
ekle(kuru, sub_dron(T_jen, T_kay + 0.2, D1, 0.7), T_jen)
ekle(islak, dron_korku(T_kay - T_jen + 0.3, 0.6), T_jen)
tt_ = T_jen + 0.1; i = 0
while tt_ < T_gr - 0.1:
    ekle(bed, pluck(motif[i % 8], 0.45, 0.35), tt_); tt_ += VUR / 2; i += 1
# kayit: nabiz gibi kick, geri sarmada kesilir
ekle(islak, veri_cizirti(0.3, 0.6), T_kay)
tt_ = T_kay
while tt_ < T_gr - 0.05:
    ekle(kuru, kick(88, 36, 0.55, 0.55, 0.25), tt_); tt_ += VUR
ekle(kuru, bant_dur(0.42, 1.0), T_gr - 0.04)
ekle(islak, geri_sar(S_("y_geri") + 0.05, 0.9), T_gr)
# --- 2) yanki dogar: darbe, veri cizirtisi, dogus sesi, parilti; yanki temasi (arpej + pad) Yanki perdesinin sonuna kadar
ekle(kuru, kick(140, 60, 0.2, 0.7, 0.9), T_oy)
ekle(islak, veri_cizirti(0.25, 0.6), T_oy)
oyun_sesi("yanki_dogus", T_oy + 0.12, 1.1)
ekle(kuru, boom(1.0, 62, 28, 2.6), T_oy + 0.1)
ekle(islak, shimmer(2.6, 1318.5, 0.9), T_oy + 0.1)
ekle(bed, yanki_arpej(T_mont - T_oy - 0.5, 1.0, geri_besleme=0.55), T_oy + 0.15)
ekle(bed, pad(T_oy, T_mont + 0.3, D1, 0.55), T_oy)
ekle(kuru, sub_dron(T_oy, T_mont + 0.2, D1, 0.8), T_oy)
# ECHO PROTOCOL karti
ekle(kuru, boom(0.9, 70, 32, 2.0), T_yk)
ekle(islak, veri_cizirti(0.45, 1.0), T_yk)
ekle(islak, shimmer(2.2, 1174.66, 0.8), T_yk + 0.05)
# ayni an iki dalga -> tele yakin -> rezonans -> yan yana -> kayip: duz kick, ikide bir trampet (yogunluk sabit)
oyun_sesi("yanki_dogus", T_bl + 0.1, 0.6)
tt_ = T_bl; i = 0
while tt_ < T_mont - 0.1:
    ekle(kuru, kick(92, 38, 0.6, 0.7, 0.3), tt_)
    if i % 2 == 1: ekle(islak, trampet(0.4), tt_)
    tt_ += VUR; i += 1
ekle(islak, shimmer(1.6, 1760.0, 0.7), T_rz)
oyun_sesi("yanki_rezonans", T_rz + 0.2, 0.55)
ekle(islak, yayli_darbe(1.2, 0.6, 466.16), T_kp + 0.05)
oyun_sesi("yanki_sonme", T_kp + 0.1, 0.5, p=0.9)
ekle(islak, ters_swell(0.9, 0.6), T_mont - 0.9)
# --- 3) mekanikler: braam, sub + pad, re minor pluck motifi + kick / trampet; yogunluk sabit (hizlanmaz)
ekle(islak, braam(2.4, D1 * 2, 0.7), T_mont)
ekle(kuru, sub_dron(T_mont, T_sk + 0.3, D1, 1.0), T_mont)
ekle(bed, pad(T_mont, T_sk + 0.3, D1, 0.8), T_mont)
tt_ = T_mont; i = 0
while tt_ < T_sk - 0.2:
    u = (tt_ - T_mont) / max(1.0, T_sk - T_mont)
    ekle(bed, pluck(motif[i % 8] * (2 if (i // 16) % 2 == 1 else 1), 0.45, 0.45 + 0.15 * u), tt_)
    if i % 2 == 0: ekle(kuru, kick(96, 38, 0.6, 0.7), tt_)
    if i % 4 == 2: ekle(islak, trampet(0.4), tt_)
    tt_ += VUR / 2; i += 1
# oldurme / patlama anlarinda alt gumleme, muzik bir an kisilir (yeni cekim karelerinden): pompali cift 302 (kesit 290'dan),
#   magnum seg+80 (kesit seg+35), sniper 204 (140), varil 368 (330), bomba 963 (912); balta 'oldu' olayindan
_t_balta = kesit_olay("balta", "oldu")
HIS_AN = [T["pompali"] + 12 / FPS, T["magnum"] + MAGNUM_OLDUR / FPS, T["sniper"] + (204 - 140) / FPS, T["varil"] + (368 - 330) / FPS, T["bomba_hava"] + (963 - 912) / FPS]
HIS_G = [0.6, 0.8, 0.8, 0.45, 0.45]
if _t_balta is not None: HIS_AN.append(_t_balta); HIS_G.append(0.8)
for t_, g_ in zip(HIS_AN, HIS_G):
    ekle(destek, boom(g_, 60, 27, 2.0), t_); duck_zaman.append((t_, 0.8))
print("balta oldurme ani %.2f" % (_t_balta or -1))
# --- 4) KABUS: suru kosusu (ciglik, darbe); Sehir: fa minor dron, yagmur, gok gurultusu, Shepard yukselisi; sebeke cokunce darbe;
#     fenerde golge kadin; kalp golgeden bossa hizlanir
ekle(islak, riser(1.6, 1.0), T_sk - 0.5)
oyun_sesi("Ghost_Run", T_sk, 0.5, p=0.95, kes_sn=S_("suru_kosu") + 0.2)
oyun_sesi("Scream", T_sk + 0.5, 0.6, p=0.75, kes_sn=1.3)
ekle(kuru, boom(1.3, 60, 26, 2.8), T_sk + 0.7); duck_zaman.append((T_sk + 0.7, 0.9))
ekle(kuru, sub_dron(T_sg, T_boss + 0.3, F1n, 1.0), T_sg)
ekle(islak, yagmur(T_boss - T_sg + 0.3, 0.9), T_sg)
oyun_sesi("uzak_gok_gurultusu_1", T_sg + 0.2, 0.6)
ekle(islak, shepard(T_boss - T_sg + 0.4, 0.9), T_sg)
ekle(islak, dron_korku(T_boss - T_sg + 0.3, 0.7), T_sg)
ekle(kuru, boom(0.9, 55, 26, 2.4), T_kar); duck_zaman.append((T_kar, 0.7))
ekle(kuru, boom(0.6, 70, 30, 1.5), T_gl + etiketler["golge_fener"].get("darbe_j", 0) / FPS)
for tb in KALP:
    ekle(kuru, kalp(1.2), tb)
ekle(islak, riser(1.2, 0.9), T_boss - 1.2)

# --- 14: zombi tur yataklari (C; Fable: tek basina calmaz, yatakta kalir): gorunen turun kendi dongusu, oyundaki perdesiyle;
#     duzey 13'teki "Normal" yatagina esitlenir (etkin rms), birden cok tur toplamda ayni duzey
TUR_P = {"asker": 0.86, "polis": 0.94, "kadin": 1.10, "izci": 1.20}
_n_ref = ses("Normal")
_N_RMS = float(np.sqrt(np.mean(_n_ref ** 2))) if _n_ref is not None else 0.05


def tur_yatak(etiket, turler, g=0.4, sure=None):
    if etiket not in etiketler:
        return
    t0 = T[etiket]; sure = S_(etiket) if sure is None else sure
    for i, tur in enumerate(turler):
        x = ses("zombi_%s_%d" % (tur, 1 + (i + len(etiket)) % 3))
        if x is None:
            print("tur sesi yok:", tur); continue
        x = perde(x, TUR_P[tur] * (0.98 + 0.03 * i))
        n_ = int((sure + 0.25) * SR)
        bas = int((len(x) - n_) * ((0.37 * i + 0.11 * len(etiket)) % 1.0)) if len(x) > n_ else 0
        y = x[bas:bas + n_].copy()
        r_ = float(np.sqrt(np.mean(y ** 2))) + 1e-9
        y *= min(4.0, _N_RMS / r_)
        m1 = min(len(y) // 3, int(0.12 * SR)); m2 = min(len(y) // 3, int(0.25 * SR))
        y[:m1] *= np.linspace(0, 1, m1)[:, None]; y[-m2:] *= np.linspace(1, 0, m2)[:, None]
        ekle(islak, y, t0, g / np.sqrt(len(turler)))
    print("tur yatagi %-15s %s (%.2f sn)" % (etiket, ",".join(turler), sure))


tur_yatak("siluet", ["izci"], 0.45)
tur_yatak("sehir_genis", ["polis", "kadin", "izci", "asker"], 0.4)
tur_yatak("golge_fener", ["kadin"], 0.45)
tur_yatak("bombaci_sersem", ["asker", "polis", "kadin"], 0.42, sure=BS_PATLAMA_U * S_("bombaci_sersem") if "bombaci_sersem" in etiketler else None)
tur_yatak("dev_simsek", ["polis", "asker"], 0.35)

# --- 6) boss: oyunun kendi sinematik sesleri (kayittaki bossses olaylari) + yeni soz + kukreme; yuz yakin planinda kukreme + braam; yanki bossa ates eder
kap = [sh for sh in shots if sh["tip"] == "video" and sh.get("etiket", "") in ("boss_vurus", "boss_ad", "boss_soz", "boss_kukreme")]


def kap_zaman(kf):
    for sh in kap:
        k = sh["konum"]
        if k[0] - 0.5 <= kf <= k[-1] + 0.5:
            j = int(np.searchsorted(k, kf))
            return sh["k0"] / FPS + min(j, len(k) - 1) / FPS
    sonraki = [sh for sh in kap if sh["konum"][0] > kf]
    if sonraki:
        return sonraki[0]["k0"] / FPS - (sonraki[0]["konum"][0] - kf) / FPS
    return kap[-1]["k0"] / FPS + (kf - kap[-1]["konum"][0]) / FPS


boss_olay = {}
for kf, tip, d in olaylar(B8):
    if tip == "bossses":
        boss_olay.setdefault(d[0], []).append((kf, float(d[1].replace(",", "."))))
T_bv = T["boss_vurus"]
T_darbe = kap_zaman(boss_olay["boss_darbe"][0][0]) if "boss_darbe" in boss_olay else T_bv + 0.5
T_soz = kap_zaman(boss_olay["boss_soz"][0][0]) if "boss_soz" in boss_olay else T["boss_soz"] + 0.2
soz_sure = SOZ_SURE
KAZANC = {"boss_yukselis": (islak, 1.1), "boss_geliyor": (islak, 0.9), "boss_darbe": (kuru, 2.0), "boss_gumleme": (kuru, 1.7),
          "boss_vurgu": (kuru, 1.4), "boss_lamba": (islak, 1.1), "boss_ugultu": (kuru, 0.9), "boss_kalp": (kuru, 1.5), "boss_kukreme": (islak, 1.2)}
T_kes = T["y_boss"]                                             # 2. tur: yuz yakin plani cikti, boss sesleri yankinin atisina kadar
for ad, liste in boss_olay.items():
    if ad not in KAZANC:
        continue
    hedef, g = KAZANC[ad]
    yol = os.path.join(BOSS_SES, ad + ".wav")
    x = wav(yol) if os.path.exists(yol) else ses(ad)
    if x is None:
        continue
    for kf, v in liste:
        tz = kap_zaman(kf)
        if tz < T_bv - 0.01 or tz > T_kes - 0.2:
            continue
        y = kes(x, T_soz - tz - 0.05) if ad in ("boss_geliyor", "boss_vurgu", "boss_gumleme", "boss_yukselis", "boss_darbe") and tz < T_soz else kes(x, T_kes - tz, 0.3)
        ekle(hedef, y, tz, g * v)
T_darbe = T_bv                                                  # 14: darbe kesimle ayni karede
ekle(kuru, vurus(1.2), T_darbe); duck_zaman.append((T_darbe, 1.0))
ekle(kuru, sub_dron(T_bv, T_drop + 0.4, D1, 0.5), T_bv)
# soze parlaklik + sikistirma (canavar sozu miksin ustunde okunsun)
x = wav(os.path.join(BOSS_SES, "boss_soz_en.wav")).astype(np.float64)
Xf = np.fft.rfft(x, axis=0); fr = np.fft.rfftfreq(len(x), 1 / SR) + 1e-6
Xf *= (1 + (10 ** (8 / 20) - 1) / (1 + (1200 / fr) ** 2))[:, None]
x = np.fft.irfft(Xf, len(x), axis=0)
m_ = np.abs(x).max(axis=1); e_ = np.zeros(len(m_)); s_ = 0.0
ka, kb = np.exp(-1 / (0.006 * SR)), np.exp(-1 / (0.12 * SR))
for i_ in range(len(m_)):
    v_ = m_[i_]; s_ = ka * s_ + (1 - ka) * v_ if v_ > s_ else kb * s_ + (1 - kb) * v_; e_[i_] = s_
esik = e_.max() * 10 ** (-20 / 20)
kaz = np.where(e_ > esik, (np.maximum(e_, 1e-9) / esik) ** (1 / 4 - 1), 1.0)
x = x * kaz[:, None]
x = (x * 0.9 / np.abs(x).max()).astype(np.float32)
x = kes(x, max(0.5, T_kes - T_soz - 0.05), 0.25)
# 8. surum: tepe normalizasyonu tek bir vurusa takiliyordu (soz mikste -26 dB kaldi): etkin duzey -13 dBFS'e getirilir
_m = x.mean(axis=1); _w = int(0.05 * SR); _k = max(1, len(_m) // _w)
_pr = np.sqrt(np.mean(_m[:_k * _w].reshape(_k, _w) ** 2, axis=1)); _e = _pr[_pr > _pr.max() * 0.01]
_etkin = 20 * np.log10(np.sqrt(np.mean(_e ** 2)) + 1e-9)
x = (x * 10 ** ((-7.0 - _etkin) / 20)).astype(np.float32)        # olcum sikistirma sonrasi oldugu icin dusuk okur: -7 hedef = mikste ~-15 dB
print("boss sozu etkin %.1f dB -> -7.0 dB" % _etkin)
ekle(soz, x, T_soz, 1.4 * SOZ_G)                                       # 2. tur (Fable): soz -22 dB, iki yani -11: ~+3 dB
soz_kapi = (T_soz + 0.05, min(T_soz + soz_sure + 0.15, T_kes, T["boss_kukreme"] - 0.15))
xk = wav(os.path.join(BOSS_SES, "boss_kukreme.wav"))
ekle(kuru, boom(0.9, 60, 28, 2.0), T["boss_kukreme"] + 0.1)
# yanki bossa ates eder: kick + trampet, bossun kukremesi
tt_ = T["y_boss"]; i = 0
while tt_ < T_drop - 0.1:
    ekle(kuru, kick(96, 38, 0.6, 0.9), tt_)
    if i % 2 == 1: ekle(islak, trampet(0.6), tt_)
    tt_ += VUR; i += 1
ekle(islak, kes(xk, S_("y_boss") + 0.6, 0.5), T["y_boss"] + 0.4, 0.7)

# --- 7) dusus (kart6 -> kart8): 100 bpm tam ritim + yaylilar + braam'lar
ekle(kuru, sub_dron(T_drop, T_kil + 0.3, D1, 1.2), T_drop)
ekle(bed, pad(T_drop, T_kil + 0.3, D1, 1.1), T_drop)
ekle(bed, yaylilar(T_drop, T_kil + 0.3, D1, 1.6, BPM), T_drop)
tt_ = T_drop; i = 0
while tt_ < T_kil - 0.05:
    ekle(kuru, kick(100, 40, 0.65, 1.4, 0.6), tt_)
    ekle(kuru, kick(80, 46, 0.3, 0.5, 0.25), tt_ + VUR / 2)
    if i % 2 == 1: ekle(islak, trampet(1.2), tt_)
    for q in (0.25, 0.75): ekle(islak, tik(0.5, 0.003), tt_ + VUR * q)
    for q in (0.0, 0.5): ekle(islak, shaker(0.35 if q == 0 else 0.22), tt_ + VUR * q)
    if i % 4 == 0:
        ekle(bed, pluck(293.66 if (i // 4) % 2 == 0 else 349.23, 0.4, 0.5), tt_)
    tt_ += VUR; i += 1
tt_ = T_drop; i = 0
while tt_ < T_kil - 0.3:
    ekle(bed, pluck(motif[i % 8] * 2, 0.3, 0.3), tt_); tt_ += VUR / 2; i += 1
oyun_sesi("Scream", T["suru_yavas"] + 0.1, 0.5, p=0.82)
oyun_sesi("Ghost_Run", T["suru_yavas"], 0.45, p=0.6, kes_sn=S_("suru_yavas") + 0.3)
ekle(kuru, boom(1.0, 55, 26, 2.2), T["suru_yavas"] + 0.1)
if "y_yanyana_c" in T: ekle(islak, shimmer(1.3, 1318.5, 0.6), T["y_yanyana_c"])

# --- 8) son mermi: kendi sesi (sfx); alta hafif dron
ekle(kuru, sub_dron(T_kil, T_sessiz, D1, 0.5), T_kil)

# --- kesme darbeleri, braam, whoosh, glitch (tum kesitler)
for sh in shots:
    tz = sh["k0"] / FPS
    if sh.get("vurus", 0) > 0:
        ekle(kuru, vurus(sh["vurus"]), tz)
        duck_zaman.append((tz, min(1.0, sh["vurus"])))
    if sh.get("braam"):
        ekle(islak, braam(2.6 if sh["tip"] != "baslik" else 4.2, D1 * 2, (1.0 if sh["tip"] != "baslik" else 1.3) * sh.get("braam_g", 1.0)), tz)
    if sh.get("whoosh"):
        ekle(islak, whoosh(0.7, 1.0), tz - 0.6)
    if sh["tip"] in ("video", "resim") and sh.get("glit", 0) > 0:
        n_ = int(sh["glit"] / FPS * SR)
        ekle(islak, ((rng.random(n_) < 0.5) * rng.normal(0, 1, n_) * 0.35).astype(np.float32), tz)
    if sh.get("darbe", 0) > 0:                                   # uyumsuz yayli: yuz / golge / dev / maske anlari
        td = tz + sh.get("darbe_j", 0) / FPS
        ekle(islak, yayli_darbe(1.6, sh["darbe"]), td)
        duck_zaman.append((td, 0.6))
    for j0, nk, *_ in sh.get("bilinc", ()):                      # bilincalti kare: kisa ciglik + tik
        tb_ = tz + j0 / FPS
        ekle(islak, yayli_darbe(0.7, 0.55, 698.46), tb_)
        ekle(kuru, tik(0.8, 0.004), tb_)
    if sh["tip"] in ("kart", "holo"):                            # kart vurusundan once emilen ters yanki
        ekle(islak, ters_swell(0.9, 0.55), tz - 0.9)

# --- 9) sessizlik + baslik: braam + darbe + sub; slogan darbesi; son boom
T_bs = T_marka + 0.2                                   # baslik yatagi kuzeyin rüzgârina devreder
ekle(kuru, boom(1.2, 50, 26, 3.5), T_baslik)
ekle(kuru, sub_dron(T_baslik, T_bs, D1, 0.9), T_baslik)
ekle(islak, pad(T_baslik + 0.3, T_bs, D1, 0.6), T_baslik + 0.3)
ekle(islak, shimmer(3.0, 1174.0, 0.6), T_baslik + 0.2)
sl = T_baslik + etiketler["baslik"]["slogan_bas"]
ekle(kuru, vurus(0.9), sl); duck_zaman.append((sl, 0.8))
ekle(kuru, boom(1.0, 45, 24, 3.0), T_baslik + etiketler["baslik"]["sonme_bas"] - 0.2)
x = parazit(T_bs - T_baslik, 0.25, seed=42)
x[-int(0.8 * SR):] *= np.linspace(1, 0, int(0.8 * SR)).astype(np.float32)
ekle(islak, x, T_baslik)
# --- 10) logo en sonda (11. surum): kendi sesi (sfx'te); alta hafif sub; ekran kapanisi (cizgiye cokus): tarama + darbe + tik
ekle(kuru, sub_dron(T_marka, T_son, D1, 0.4), T_marka)
T_kapanis = T_marka + S_("marka") - 8 / FPS
ekle(islak, tarama(2400.0, 90.0, 0.34, 0.5), T_kapanis)
ekle(kuru, kick(70, 28, 0.6, 0.55, tik=0.15), T_kapanis + 0.2)
ekle(islak, tik(0.6), T_kapanis + 0.27)

# --- ducking
duck = np.ones(N, dtype=np.float32)
for tz, g in duck_zaman:
    i = int(tz * SR); n_ = int(0.5 * SR)
    seg = np.linspace(0, 1, n_) ** 0.6
    j = min(N, i + n_)
    duck[i:j] = np.minimum(duck[i:j], (1 - 0.7 * g) + 0.7 * g * seg[: j - i])
# marka ve son mermi kendi sesleriyle: doku kisik
for a0, b0 in ((T_marka, T_marka + S_("marka")), (T["kil_ucus"], T_sessiz)):
    i0, i1 = int(a0 * SR), int(b0 * SR)
    duck[i0:i1] = np.minimum(duck[i0:i1], 0.35)
bed *= duck[:, None]
_bed_kopya = bed.copy()
islak += bed

# --- 14 (Fable b): boss darbesinden once 0.40 sn tam sessizlik: ilk 0.08 sn soner (tik yok), sonra sifir; darbe kesimde (T_bv)
_kapi = np.ones(N, np.float32)
_k0 = int(T_boss * SR); _kf = int(0.08 * SR); _k1 = int(T_bv * SR)
_kapi[_k0:_k0 + _kf] = np.linspace(1, 0, _kf) ** 2; _kapi[_k0 + _kf:_k1] = 0
for _x in (kuru, islak, sfx, destek, soz):
    _x *= _kapi[:, None]
print("sessizlik %.2f-%.2f sn (darbe %.2f)" % (T_boss, T_bv, T_darbe))
# --- 14 (D): boss perdesinde yagmur oyundaki gibi x0.28 (darbeden kukremenin sonuna); kuru yolda, sozde kisilir
_yg = ses("yagmur_dongu")
if _yg is not None:
    _ys = T["boss_kukreme"] + S_("boss_kukreme") - T_bv
    _y = np.tile(_yg, (int((_ys + 0.5) * SR) // len(_yg) + 2, 1))[: int((_ys + 0.4) * SR)].copy()
    _y = kes(_y, _ys + 0.4, 0.4)
    _m = int(0.15 * SR); _y[:_m] *= np.linspace(0, 1, _m)[:, None]
    ekle(kuru, _y, T_bv, 0.55 * 0.28)


# --- 14: bombaci_sersem: oyunun sersemlik suzgeci (olaylardaki kesim frekansi, kare kare) miksi bogar; iki kat tek kutuplu alcak geciren
def SERSEM_SUZ(x):
    sh = etiketler.get("bombaci_sersem")
    if sh is None or "konum" not in sh:
        print("SERSEM SUZGECI: kesit yok"); return
    k = sh["konum"]; tz_, fc_ = [], []
    for kf, tip, d in olaylar(sh["src"]):
        if tip != "sersem" or not (k[0] - 1 <= kf <= k[-1] + 1):
            continue
        j = min(int(np.searchsorted(k, kf)), len(k) - 1)
        tz_.append(sh["k0"] / FPS + j / FPS); fc_.append(22000.0 if d[0] == "bitti" else float(d[1].replace(",", ".")))
    if not tz_:
        print("SERSEM SUZGECI: olay yok"); return
    a = max(0, int((tz_[0] - 0.02) * SR)); b = min(N, int((min(tz_[-1], (sh["k0"] + sh["n"]) / FPS) + 0.05) * SR))
    fc = np.interp(np.arange(a, b) / SR, tz_, fc_)
    al = 1 - np.exp(-2 * np.pi * np.minimum(fc, SR * 0.45) / SR)
    y = x[a:b].astype(np.float64); s1 = y[0].copy(); s2 = y[0].copy()
    out = np.empty_like(y)
    for i in range(len(y)):
        s1 += al[i] * (y[i] - s1); s2 += al[i] * (s1 - s2); out[i] = s2
    x[a:b] = out
    print("SERSEM SUZGECI %.2f-%.2f sn, en dusuk kesim %.0f Hz" % (a / SR, b / SR, min(fc_)))

# --- reverb ve miks
IRn = int(2.2 * SR); itt = np.arange(IRn) / SR


def ir(seed):
    r = np.random.default_rng(seed).normal(0, 1, IRn)
    r = yumusat(r, 4) * np.exp(-itt * 3.0) * (1 - np.exp(-itt * 400))
    r[: int(0.018 * SR)] = 0
    return r / np.sqrt(np.sum(r ** 2))


L_ = 1 << int(np.ceil(np.log2(N + IRn)))


def yankila(x, seed):
    X = np.fft.rfft(x.astype(np.float64), L_); Hh = np.fft.rfft(ir(seed), L_)
    return np.fft.irfft(X * Hh, L_)[:N]


# 12. surum miks: efekt (silah, patlama, balta) ayri yolda, kuru one, mekaniklerde yankisi az; muzik efekt zarfiyla kisilir (vurus aninda en cok
#   SC_DERIN, hemen geri gelir), mekaniklerde ayrica MUZIK_M; boss sozunde kuru muzik + boss sesleri de kisilir (11'de yalniz islak kisiliyordu).
#   Butun katsayilar 1 ve surus 2.2 iken 11. surumun miksiyle ayni; asagidaki olcum ikisini yan yana yazar.
ts_ = np.arange(N) / SR
soz_duck = np.ones(N)
a_, b_ = int(soz_kapi[0] * SR), int(soz_kapi[1] * SR); r_ = int(0.15 * SR)
soz_duck[a_ - r_:a_] = np.linspace(1, 0.15, r_); soz_duck[a_:b_] = 0.15; soz_duck[b_:b_ + r_] = np.linspace(0.15, 1, r_)
soz_k = np.ones(N); r2_ = int(0.3 * SR)
soz_k[a_ - r2_:a_] = np.linspace(1, SOZ_KURU, r2_); soz_k[a_:b_] = SOZ_KURU; soz_k[b_:b_ + r_] = np.linspace(SOZ_KURU, 1, r_)
T_mek0, T_mek1 = T["keles"], T["suru_kosu"]
mekanik = np.interp(ts_, [T_mek0 - 0.3, T_mek0, T_mek1 - 0.2, T_mek1 + 0.1], [0, 1, 1, 0])
oyun = np.interp(ts_, [0.0, T_kil - 0.3, T_kil], [1, 1, 0])          # son mermi ve logo kendi sesleriyle, degismez
Gd = 1 + (EF_KURU - 1) * oyun + (EF_KURU_M - EF_KURU) * mekanik
Gw = 1 + (EF_YANKI_M - 1) * mekanik
Wm = 1 + (MUZIK_YANKI_M - 1) * mekanik                              # muzigin yankisi
# efekt zarfi: 5 ms bloklarda tepe, aninda atak, 0.18 sn birakma
blk_ = int(0.005 * SR); nb_ = N // blk_ + 1
tp_ = np.zeros(nb_ * blk_); tp_[:N] = np.abs(sfx).max(axis=1) * Gd
tp_ = tp_.reshape(nb_, blk_).max(axis=1)
zr_ = np.zeros(nb_); s_ = 0.0; kb_ = float(np.exp(-blk_ / SR / 0.18))
for i_ in range(nb_):
    v_ = tp_[i_]; s_ = v_ if v_ > s_ else kb_ * s_ + (1 - kb_) * v_; zr_[i_] = s_
ref_ = float(np.percentile(zr_[: int(T_kil * SR / blk_)], 92))
gk_ = np.convolve(1 - SC_DERIN * np.clip(zr_ / max(ref_, 1e-6), 0, 1), np.ones(3) / 3, mode="same")
yan_ = np.interp(ts_, (np.arange(nb_) + 0.5) * blk_ / SR, gk_)
M = (1 - (1 - yan_) * oyun) * (1 - (1 - MUZIK_M) * mekanik)
_i0, _i1 = int(T_mek0 * SR), int(T_mek1 * SR)
print("muzik kisma (mekanikler): ortalama %.1f dB, en cok %.1f dB; zarf referansi %.3f"
      % (20 * np.log10(np.mean(M[_i0:_i1])), 20 * np.log10(np.min(M[_i0:_i1])), ref_))
mix = kuru.astype(np.float64) * (M * soz_k)[:, None] + destek + soz
mu11 = (kuru + destek).astype(np.float64); mu12 = kuru.astype(np.float64) * (M * soz_k)[:, None] + destek
ef11 = np.zeros((N, 2)); ef12 = np.zeros((N, 2))
for c_, sd_ in ((0, 21), (1, 22)):
    ry_ = 0.5 * yankila(islak[:, c_], sd_) * 6.0
    isl_ = (islak[:, c_] + ry_ * Wm) * soz_duck
    mix[:, c_] += isl_ * M; mu11[:, c_] += (islak[:, c_] + ry_) * soz_duck; mu12[:, c_] += isl_ * M
    ef12[:, c_] = (sfx[:, c_] * Gd + 0.5 * yankila(sfx[:, c_], sd_) * 6.0 * Gw) * soz_duck
    ef11[:, c_] = (sfx11[:, c_] + 0.5 * yankila(sfx11[:, c_], sd_) * 6.0) * soz_duck
    mix[:, c_] += ef12[:, c_]


def _oran(ef, mu, a, b):
    """kesitin tamaminda ve efektin en guclu %10 anlarinda (20 ms) efekt / muzik, dB"""
    w = int(0.02 * SR); k = max(1, (b - a) // w)
    e = (ef[a:a + k * w] ** 2).mean(axis=1).reshape(k, w).mean(axis=1)
    m = (mu[a:a + k * w] ** 2).mean(axis=1).reshape(k, w).mean(axis=1)
    s = np.argsort(e)[-max(1, k // 10):]
    return 10 * np.log10(e.mean() / (m.mean() + 1e-12) + 1e-12), 10 * np.log10(e[s].mean() / (m[s].mean() + 1e-12) + 1e-12)


print("efekt / muzik (11 -> 12): tum kesit | vurus anlari")
for ad in ("y_bolunmus", "y_rezonans", "y_kayip", "keles", "magnum", "sniper", "balta", "varil", "bomba_hava", "suru_kosu", "y_boss"):
    sh = etiketler[ad]; a0_, b0_ = int(sh["k0"] / FPS * SR), int((sh["k0"] + sh["n"]) / FPS * SR)
    o11 = _oran(ef11, mu11, a0_, b0_); o12 = _oran(ef12, mu12, a0_, b0_)
    print("  %-11s %6.1f -> %6.1f | %6.1f -> %6.1f dB" % (ad, o11[0], o12[0], o11[1], o12[1]))
def _db(x, a, b):
    return 20 * np.log10(np.sqrt(np.mean(np.asarray(x[a:b], dtype=np.float64) ** 2)) + 1e-9)


print("darbe anlari (0.4 sn): efekt kuru / efekt yanki / destek / kuru muzik / islak muzik")
for t_ in HIS_AN:
    a0_, b0_ = int(t_ * SR), int((t_ + 0.4) * SR)
    _ek = sfx[a0_:b0_] * Gd[a0_:b0_, None]; _ey = ef12[a0_:b0_] - _ek
    _km = kuru[a0_:b0_] * (M * soz_k)[a0_:b0_, None]; _im = mu12[a0_:b0_] - _km - destek[a0_:b0_]
    print("  %6.2f sn  %6.1f %6.1f %6.1f %6.1f %6.1f   (islak icinde yatak %.1f, digeri %.1f)" % (t_, _db(_ek, 0, len(_ek)), _db(_ey, 0, len(_ey)), _db(destek, a0_, b0_),
          _db(_km, 0, len(_km)), _db(_im, 0, len(_im)), _db(_bed_kopya, a0_, b0_), _db(islak - _bed_kopya, a0_, b0_)))
_s = np.sqrt(np.mean(soz[a_:b_] ** 2)) + 1e-9
_r11 = np.sqrt(np.mean((mu11 + ef11)[a_:b_] ** 2)) + 1e-9; _r12 = np.sqrt(np.mean((mu12 + ef12)[a_:b_] ** 2)) + 1e-9
print("boss sozu / arka plan: 11 %.1f dB -> 12 %.1f dB (pencere %.2f-%.2f sn)" % (20 * np.log10(_s / _r11), 20 * np.log10(_s / _r12), a_ / SR, b_ / SR))
with open(os.path.join(OUT14, "etiket14.txt"), "w") as _f:
    for ad, sh in etiketler.items():
        _f.write("%s %.4f %.4f\n" % (ad, sh["k0"] / FPS, sh["n"] / FPS))
mix *= _kapi[:, None]                                           # 14: on-boss sessizliginde yanki kuyruklari da susar
SERSEM_SUZ(mix)
i0, i1 = int(T_sessiz * SR), int(T_baslik * SR)
mix[i0:i1] *= np.linspace(0.5, 0.02, i1 - i0)[:, None]
# 11-13: tek kazanc egrisi: giris ~2 dB, Yanki perdesi (kayit -> kayip) ~3 dB yukari, yankinin bossa atisi ve baslik -2 dB, logo normal
_g_t = [0.0, T['y_kayit'] - 0.2, T['y_kayit'], T['keles'], T['keles'] + 0.3, T['y_boss'] - 0.15, T['y_boss'], T_drop - 0.1, T_drop + 0.15,
        T_baslik - 0.25, T_baslik, T_marka, T_marka + 0.25, T_son + 1.0]
_g_v = [1.25, 1.25, 1.4, 1.4, 1.0, 1.0, 0.8, 0.8, 1.0, 1.0, 0.8, 0.8, 1.0, 1.0]
mix *= np.interp(np.arange(N) / SR, _g_t, _g_v)[:, None]
p99 = float(np.percentile(np.abs(mix), 99.7))
mix *= 0.9 / max(p99, 1e-6)
# 12. surum: mekanik perdesi normalizasyondan sonra yukselir (diger perdeler degismez); 11. surumun miksi ayni zaman cizgisinde kendi
#   normalizasyonuyla kurulur, efekt ve muzigin mutlak duzeyi karsilastirilir
_f12 = 0.9 / max(p99, 1e-6)
_mek = np.interp(ts_, [T_mek0, T_mek0 + 0.3, T_mek1 - 0.3, T_mek1], [1.0, MEK_SEVIYE, MEK_SEVIYE, 1.0])
mix *= _mek[:, None]
_gc = np.interp(ts_, _g_t, _g_v)
_m11 = (mu11 + ef11 + soz) * _gc[:, None]
_f11 = 0.9 / max(float(np.percentile(np.abs(_m11), 99.7)), 1e-6)
del _m11
_k11 = _gc * _f11; _k12 = _gc * _f12 * _mek
if os.environ.get("OLAY_OLC"):
    _son = 10 ** (-1.2 / 20); _w = int(0.4 * SR)
    def _olc(y, tz):
        i0 = int(tz * SR); y = y if y.ndim == 1 else y.mean(axis=1); n = min(len(y), N - i0)
        if n <= 0: return -120.0
        z = y[:n] * Gd[i0:i0 + n] * _k12[i0:i0 + n] * _son
        if n < _w: return 20 * np.log10(np.sqrt(np.mean(z ** 2)) + 1e-12)
        return 10 * np.log10(np.convolve(z ** 2, np.ones(_w) / _w, mode="valid").max() + 1e-12)
    for et_, tip_, ad_, tz_, y_, g_ in _olay_kayit:
        print("OLAY %-15s %-6s %-28s %6.2f %6.1f dB" % (et_, tip_, ad_, tz_, _olc(y_ * g_, tz_)))


def _mutlak(ef, mu, k, a, b):
    w = int(0.02 * SR); n_ = max(1, (b - a) // w); c = slice(a, a + n_ * w)
    e = ((ef[c] * k[c, None]) ** 2).mean(axis=1).reshape(n_, w).mean(axis=1)
    m = ((mu[c] * k[c, None]) ** 2).mean(axis=1).reshape(n_, w).mean(axis=1)
    s = np.argsort(e)[-max(1, n_ // 10):]
    return 10 * np.log10(e[s].mean() + 1e-12), 10 * np.log10(m.mean() + 1e-12)


print("mutlak duzey 11 -> 12: efekt (vurus anlari) | muzik (kesit boyu)")
for ad in ("keles", "magnum", "sniper", "balta", "varil", "bomba_hava", "suru_kosu", "y_boss"):
    sh = etiketler[ad]; a0_, b0_ = int(sh["k0"] / FPS * SR), int((sh["k0"] + sh["n"]) / FPS * SR)
    e11, m11 = _mutlak(ef11, mu11, _k11, a0_, b0_); e12, m12 = _mutlak(ef12, mu12, _k12, a0_, b0_)
    print("  %-11s efekt %6.1f -> %6.1f (%+.1f) | muzik %6.1f -> %6.1f (%+.1f) dB" % (ad, e11, e12, e12 - e11, m11, m12, m12 - m11))
_mk = (ts_ >= T_mek0) & (ts_ < T_mek1)
print("mekaniklerde kirpici esigini (0.70) asan ornek: %%%.2f, normalizasyon 11 %.3f / 12 %.3f" % (100 * np.mean(np.abs(mix[_mk]) > 0.70), _f11, _f12))
del mu11, mu12, ef11, ef12
m = np.abs(mix); diz = 0.70
mix = np.where(m > diz, np.sign(mix) * (diz + (1 - diz) * np.tanh((m - diz) / (1 - diz))), mix).astype(np.float32)
son_n = int(0.6 * SR)
mix[-son_n:] *= np.linspace(1, 0, son_n)[:, None]
mix *= 10 ** (-1.2 / 20)                                        # 13: AAC gercek tepe payi
rms = 20 * np.log10(np.sqrt(np.mean(mix ** 2)) + 1e-9)
_a, _b = int((T_bv - 0.30) * SR), int(T_bv * SR)
print("SESSIZLIK KAPISI: boss oncesi son 0.30 sn rms %.1f dBFS (<= -45)" % (20 * np.log10(np.sqrt(np.mean(mix[_a:_b] ** 2)) + 1e-12)))
print("ses rms %.1f dBFS, tepe %.2f" % (rms, float(np.abs(mix).max())))
for ad in [e for e in ("sokak", "siluet", "fener_yuz", "jen_yakin", "y_kayit", "y_dogus", "kart_yanki", "y_bolunmus", "y_teleyakin", "y_rezonans",
                          "y_yanyana", "y_kayip", "keles", "keles_sekme", "pompali", "magnum", "sniper", "balta", "varil", "bomba_hava", "ikmal_etiket",
                          "seri", "suru_kosu", "sehir_genis", "golge_fener", "bombaci_sersem", "dev_simsek", "boss_vurus", "boss_ad", "boss_soz", "boss_kukreme",
                          "boss_yuz", "y_boss", "suru_yavas", "kart8", "baslik", "marka") if e in etiketler]:
    sh = etiketler[ad]; a_, b_ = int(sh["k0"] / FPS * SR), int((sh["k0"] + sh["n"]) / FPS * SR)
    print("  %-12s rms %6.1f  tepe %.2f" % (ad, 20 * np.log10(np.sqrt(np.mean(mix[a_:b_] ** 2)) + 1e-9), float(np.abs(mix[a_:b_]).max())))
sesyol = os.path.join(OUT14, "fragman14_ses.wav")
with wave.open(sesyol, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((np.clip(mix, -1, 1) * 32767).astype("<i2").tobytes())
subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-framerate", str(FPS), "-i", os.path.join(KARE, "f_%05d.jpg"), "-i", sesyol,
                "-vf", "scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p", "-c:v", "libx264", "-profile:v", "high", "-level", "4.1", "-preset", "slow", "-crf", "20", "-g", "30",
                "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv",
                "-c:a", "aac", "-b:a", "256k", "-movflags", "+faststart", "-shortest", CIKTI], check=True)
print("yazildi", CIKTI, os.path.getsize(CIKTI) // 1024, "KB")
