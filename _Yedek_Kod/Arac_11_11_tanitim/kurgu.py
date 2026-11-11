"""tanitim kurgusu: kaynak karelerden (splash mp4 kareleri, menu, karantina, sehir kayitlari) kesme listesi ->
kurgu\f_%05d.jpg + ses miksi (olaylar.txt'den atis / isabet / patlama / siren + muzik yatagi) -> ffmpeg mp4
kullanim: python kurgu.py <tanitim klasoru> <cikti.mp4>
"""
import sys, os, re, wave, math, subprocess, glob
import numpy as np
from PIL import Image

KOK = sys.argv[1]
CIKTI = sys.argv[2]
FF = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\vid\imageio_ffmpeg\binaries\ffmpeg-win-x86_64-v9.0.2.exe"
PROJE = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone"
FPS = 30
SR = 44100
W, H = 1920, 1080
KURGU = os.path.join(KOK, "kurgu")
WAVC = os.path.join(KOK, "wav_onbellek")
os.makedirs(KURGU, exist_ok=True)
os.makedirs(WAVC, exist_ok=True)
if "-sadeceSes" not in sys.argv:
    for f in glob.glob(os.path.join(KURGU, "*.jpg")):
        os.remove(f)
rng = np.random.default_rng(7)

# ------------------------------------------------------------------ kaynaklar
# ad -> (klasor, ilk indeks ofseti)
KAYNAK = {
    "splash": (os.path.join(KOK, "splash"), 1),
    "menu": (os.path.join(KOK, "menu"), 0),
    "kar": (os.path.join(KOK, "karantina2"), 0),
    "seh": (os.path.join(KOK, "sehir2"), 0),
}
GIRIS_BAS = {"kar": 0, "seh": 0}       # giris segmenti ilk kare (olaylar: seg|giris)


def kare_yolu(kaynak, k):
    kl, of = KAYNAK[kaynak]
    return os.path.join(kl, "f_%05d.jpg" % (k + of))


def olaylar(kaynak):
    yol = os.path.join(KAYNAK[kaynak][0], "olaylar.txt")
    if not os.path.exists(yol):
        return []
    out = []
    for s in open(yol, encoding="utf-8", errors="replace").read().splitlines():
        p = s.split("|")
        if len(p) >= 2:
            out.append((int(p[0]), p[1], p[2:]))
    return out


# ------------------------------------------------------------------ kesme listesi
# (kaynak, bas kare, son kare (haric), gecis: 'kes' | 'kar' (cross), kart adi | None)
T = lambda s: int(round(s * FPS))
EDL = [
    # acilis yayini (protectsplash.mp4)
    ("splash", T(1.0), T(2.7), "fadein", None),
    ("splash", T(5.1), T(6.3), "kes", None),
    ("splash", T(8.4), T(9.6), "kes", None),
    ("splash", T(10.4), T(12.2), "kes", None),
    ("splash", T(14.6), T(16.4), "kes", None),
    ("splash", T(17.6), T(19.4), "kes", None),
    # ana menu: harita sec + zorluk + yukleme
    ("menu", 96, 166, "kar", "k_menu"),
    ("menu", 196, 238, "kes", None),
    # giris sinematigi (karantina)
    ("kar", 62, 150, "kar", None),
    ("kar", 300, 378, "kes", None),
    ("kar", 404, 468, "kes", "k_giris"),
    ("kar", 522, 598, "kes", None),
    # giris sinematigi (sehir)
    ("seh", 380, 456, "kar", None),
    ("seh", 500, 562, "kes", None),
    # oynanis karantina
    ("kar", 658, 742, "kar", "k_dalga"),
    ("kar", 792, 882, "kes", "k_silahlar"),
    ("kar", 976, 1032, "kes", None),
    ("kar", 1070, 1116, "kes", None),
    ("kar", 1172, 1252, "kes", None),
    ("kar", 1306, 1346, "kes", None),
    ("kar", 1362, 1394, "kes", None),
    ("kar", 1456, 1502, "kes", "k_balta"),
    ("kar", 1524, 1562, "kes", None),
    ("kar", 1620, 1662, "kes", "k_bomba"),
    ("kar", 1716, 1760, "kes", None),
    ("kar", 1776, 1862, "kes", "k_boss"),
    ("kar", 1958, 2004, "kes", None),
    # sehir gece
    ("seh", 700, 752, "kar", "k_sehir"),
    ("seh", 756, 842, "kes", None),
]
GECIS = 9          # capraz gecis karesi
SON_KART_SURE = T(4.0)
SON_FADE = T(1.0)

# ------------------------------------------------------------------ kare dizisi
# her cikti karesi: (kaynakA, kA, kaynakB, kB, alfa)  alfa: B'nin agirligi
cikti = []
cut_bilgi = []   # (edl indeksi, cikti bas karesi, cikti son karesi, kaynak, bas, son)
onceki_son = None   # (kaynak, son kare) onceki kesitin kuyrugu
for i, (ky, b, s, gecis, kart) in enumerate(EDL):
    n = s - b
    bas_cikti = len(cikti)
    if gecis == "kar" and onceki_son is not None:
        # son GECIS kareyi onceki kesitin devamiyla karistir
        pk, ps = onceki_son
        # onceki kesitin GECIS kareden sonrasina erisim (kaynakta devam karesi var)
        for j in range(GECIS):
            a = (j + 1) / (GECIS + 1)
            cikti.append((pk, ps + j, ky, b + j, a))
        for j in range(GECIS, n):
            cikti.append((ky, b + j, None, None, 0.0))
    elif gecis == "fadein":
        for j in range(n):
            a = min(1.0, j / float(T(0.8)))
            cikti.append((None, None, ky, b + j, a))
    else:
        for j in range(n):
            cikti.append((ky, b + j, None, None, 0.0))
    cut_bilgi.append((i, bas_cikti, len(cikti), ky, b, s))
    onceki_son = (ky, s)

son_oyun_karesi = len(cikti)
# kapanis: son kesitin son karesi karararak + kart (siyah ustune)
pk, ps = onceki_son
for j in range(SON_KART_SURE):
    a = min(1.0, j / float(T(0.7)))      # siyaha
    cikti.append((pk, ps - 1, None, None, 0.0, "kapanis", a))
toplam = len(cikti)
print("cikti kare", toplam, "sure %.1f sn" % (toplam / FPS))

# kartlar: kesit basindan 0.25 sn sonra, 2.8 sn, 0.35 sn gecisli
KART_SURE, KART_GECIS = T(2.8), T(0.35)
kartlar = []
for (i, b0, s0, ky, b, s) in cut_bilgi:
    kart = EDL[i][4]
    if kart:
        kartlar.append((kart, b0 + T(0.25), min(s0 + T(1.2), b0 + T(0.25) + KART_SURE)))
kartlar.append(("k_son", son_oyun_karesi + T(0.5), toplam - SON_FADE + T(0.3)))
kart_img = {}


def kart_al(ad):
    if ad not in kart_img:
        kart_img[ad] = Image.open(os.path.join(KOK, "kartlar", ad + ".png")).convert("RGBA")
    return kart_img[ad]


def kart_alfa(k):
    for ad, b, s in kartlar:
        if b <= k < s:
            a = min(1.0, (k - b) / float(KART_GECIS), (s - 1 - k) / float(KART_GECIS))
            return ad, max(0.0, a)
    return None, 0.0


onbellek = {}


def yukle(ky, k):
    anahtar = (ky, k)
    if anahtar in onbellek:
        return onbellek[anahtar]
    yol = kare_yolu(ky, k)
    if not os.path.exists(yol):
        # kaynak bitti: son mevcut kare
        kl, of = KAYNAK[ky]
        n = len(glob.glob(os.path.join(kl, "f_*.jpg")))
        yol = kare_yolu(ky, n - 1)
    im = Image.open(yol).convert("RGB")
    if im.size != (W, H):
        im = im.resize((W, H), Image.LANCZOS)
    if len(onbellek) > 40:
        onbellek.clear()
    onbellek[anahtar] = im
    return im


siyah = Image.new("RGB", (W, H), (0, 0, 0))
SADECE_SES = "-sadeceSes" in sys.argv
for k, c in enumerate(cikti):
    if SADECE_SES:
        break
    if len(c) == 7:
        ky, ka, _, _, _, _, a = c
        im = Image.blend(yukle(ky, ka), siyah, a)
    else:
        kyA, kA, kyB, kB, a = c
        if kyA is None:
            im = Image.blend(siyah, yukle(kyB, kB), a)
        elif kyB is None:
            im = yukle(kyA, kA)
        else:
            im = Image.blend(yukle(kyA, kA), yukle(kyB, kB), a)
    ad, ka_ = kart_alfa(k)
    if ad and ka_ > 0:
        kart = kart_al(ad)
        if ka_ < 1:
            r, g, b_, al = kart.split()
            kart = Image.merge("RGBA", (r, g, b_, al.point(lambda v: int(v * ka_))))
        im = Image.alpha_composite(im.convert("RGBA"), kart).convert("RGB")
    if k >= toplam - SON_FADE:
        im = Image.blend(im, siyah, (k - (toplam - SON_FADE) + 1) / float(SON_FADE))
    im.save(os.path.join(KURGU, "f_%05d.jpg" % k), quality=93)
    if k % 300 == 0:
        print("kare", k, "/", toplam)
print("kareler yazildi")

# ------------------------------------------------------------------ ses
N = int(round(toplam / FPS * SR))
mix = np.zeros((N, 2), dtype=np.float32)


def wav_oku(yol):
    w = wave.open(yol, "rb")
    ch, sw, sr, n = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes()
    ham = w.readframes(n)
    w.close()
    if sw == 2:
        x = np.frombuffer(ham, dtype="<i2").astype(np.float32) / 32768.0
    elif sw == 3:
        b = np.frombuffer(ham, dtype=np.uint8).reshape(-1, 3)
        x = (b[:, 0].astype(np.int32) | (b[:, 1].astype(np.int32) << 8) | (b[:, 2].astype(np.int32) << 16))
        x = np.where(x >= 1 << 23, x - (1 << 24), x).astype(np.float32) / float(1 << 23)
    elif sw == 4:
        x = np.frombuffer(ham, dtype="<i4").astype(np.float32) / 2147483648.0
    else:
        raise ValueError(yol)
    x = x.reshape(-1, ch)
    if ch == 1:
        x = np.repeat(x, 2, axis=1)
    if sr != SR:
        idx = np.arange(0, len(x) - 1, sr / SR)
        x = np.stack([np.interp(idx, np.arange(len(x)), x[:, c]) for c in range(2)], axis=1).astype(np.float32)
    return x


klip_onbellek = {}
klip_yollari = {}
for kokdizin in [os.path.join(PROJE, "Assets", "Audio"), os.path.join(PROJE, "Assets", "Resources")]:
    for d, _, fs in os.walk(kokdizin):
        for f in fs:
            ad, uz = os.path.splitext(f)
            if uz.lower() in (".wav", ".mp3", ".ogg"):
                klip_yollari.setdefault(ad, os.path.join(d, f))


def klip(ad):
    """klip adi -> 44.1k stereo float dizi (mp3 ffmpeg ile wav'a cevrilir)"""
    if ad in klip_onbellek:
        return klip_onbellek[ad]
    yol = klip_yollari.get(ad)
    if yol is None:
        print("  klip yok:", ad)
        klip_onbellek[ad] = None
        return None
    if not yol.lower().endswith(".wav") or True:
        hedef = os.path.join(WAVC, ad + ".wav")
        if not os.path.exists(hedef):
            subprocess.run([FF, "-hide_banner", "-loglevel", "error", "-y", "-i", yol, "-ac", "2", "-ar", str(SR), "-c:a", "pcm_s16le", hedef], check=True)
        yol = hedef
    x = wav_oku(yol)
    klip_onbellek[ad] = x
    return x


def yerlestir(x, t, kazanc=1.0, perde=1.0, fade_in=0.0, fade_out=0.0, kes=None):
    if x is None or kazanc <= 0:
        return
    if kes is not None:
        x = x[: int(kes * SR)]
    if abs(perde - 1.0) > 1e-3:
        idx = np.arange(0, len(x) - 1, perde)
        x = np.stack([np.interp(idx, np.arange(len(x)), x[:, c]) for c in range(2)], axis=1).astype(np.float32)
    x = x * kazanc
    if fade_in > 0:
        n = min(len(x), int(fade_in * SR))
        x[:n] *= np.linspace(0, 1, n)[:, None]
    if fade_out > 0:
        n = min(len(x), int(fade_out * SR))
        x[-n:] *= np.linspace(1, 0, n)[:, None]
    i = int(round(t * SR))
    if i >= N:
        return
    a = max(0, -i)
    j = min(N, i + len(x))
    if j <= max(i, 0):
        return
    mix[max(i, 0):j] += x[a:a + (j - max(i, 0))]


def kaynak_sesi(x, src_t0, out_t0, sure):
    """surekli ses (splash sesi, giris muzigi) kaynak zamanindan cikti zamanina, kenarlar 40 ms"""
    i0 = int(src_t0 * SR)
    n = int(sure * SR)
    seg = x[i0:i0 + n].copy()
    yerlestir(seg, out_t0, 1.0, fade_in=0.04, fade_out=0.04)


def uc_boyut_kazanc(v, blend, d, dmin, dmax):
    if blend < 0.5:
        return v
    d = max(d, dmin)
    g = dmin / d
    if d > dmax:
        g = 0
    return v * g


SPLASH_SES = wav_oku(os.path.join(KOK, "splash", "ses.wav"))
muzik_giris = {"kar": klip("giris_muzik"), "seh": klip("giris_muzik_sehir")}
AMBIYANS = {"kar": "ruzgar_gunduz", "seh": "gece_bocekleri"}

# olay tipine gore sfx
ATLA_KLIP = {"jenerator_ugultu", "elektrik_kutusu_ugultu"}
for (i, b0, s0, ky, b, s) in cut_bilgi:
    out0 = b0 / FPS
    sure = (s0 - b0) / FPS
    if ky == "splash":
        kaynak_sesi(SPLASH_SES * 1.8, b / FPS, out0, sure)
        continue
    ev = olaylar(ky)
    giris_son = max([k for k, t, d in ev if t == "seg" and d and d[0] == "dalga1"] + [0])
    girişte = b < giris_son
    if girişte:
        # giris muzigi senkron (giris 0. kareden basliyor)
        kaynak_sesi(muzik_giris[ky] * 0.75, b / FPS, out0, sure)
        yerlestir(klip("ruzgar_gece"), out0, 0.10, kes=sure + 0.5, fade_in=0.2, fade_out=0.3)
    elif ky in AMBIYANS:
        yerlestir(klip(AMBIYANS[ky]), out0, 0.12, kes=sure + 0.5, fade_in=0.2, fade_out=0.3)
    for k, tip, d in ev:
        if not (b - 2 <= k < s):
            continue
        t = out0 + (k - b) / FPS
        if tip == "havuz":
            ad, v, p, bl, mes, dmin, dmax = d[0], float(d[1].replace(",", ".")), float(d[2].replace(",", ".")), float(d[3].replace(",", ".")), float(d[4].replace(",", ".")), float(d[5]), float(d[6])
            if ad in ATLA_KLIP:
                continue
            g = uc_boyut_kazanc(v, bl, mes, dmin, dmax)
            if ad == "vurus_tik":
                g *= 0.5
            if ad.startswith("pompali") or ad in ("MagnumSes", "magnum_gumleme", "Hand Gun 3"):
                g *= 0.6
            if ad.startswith("bomba_patlama"):
                g = max(g, 0.7)
            if ad in ("dalga_sireni", "boss_geliyor", "seri_basamak"):
                g = v
            yerlestir(klip(ad), t, g * 0.9, perde=p)
        elif tip == "ates" and d[0] == "Ak47":
            yerlestir(klip("Taramalises"), t, 0.85, perde=rng.uniform(0.97, 1.03))
        elif tip == "oldu":
            mes = float(d[1].replace(",", "."))
            yerlestir(klip("Death"), t, uc_boyut_kazanc(0.9, 1, mes, 2, 40))
        elif tip == "silah":
            yerlestir(klip("silah_degistir"), t, 0.6)
        elif tip == "ui":
            yerlestir(klip("ui_onay"), t, 0.55)
    # zombi homurtusu (dovus kesitlerinde)
    if not girişte and ky in ("kar", "seh") and sure > 1.0:
        for _ in range(2):
            yerlestir(klip("Normal"), out0 + rng.uniform(0, max(0.1, sure - 0.5)), 0.22, perde=rng.uniform(0.85, 1.05), kes=2.5, fade_out=0.4)

# menu muzigi: menu kesitleri boyunca (oyundaki gibi 8. sn'den), yukleme ekraninin sonunda soner
menu_kesitleri = [(b0, s0) for (i, b0, s0, ky, b, s) in cut_bilgi if ky == "menu"]
if menu_kesitleri:
    mb, ms = menu_kesitleri[0][0] / FPS, menu_kesitleri[-1][1] / FPS
    mm = klip("menu_muzik")
    yerlestir(mm[int(8 * SR):int((8 + ms - mb + 1.0) * SR)] * 0.85, mb - 0.3, 1.0, fade_in=0.8, fade_out=1.0)

# oynanis yatagi: sentetik gerilim dronu + nabiz (karantina oynanisindan kapanisa)
oyun_bas = [b0 for (i, b0, s0, ky, b, s) in cut_bilgi if EDL[i][4] == "k_dalga"][0] / FPS
yatak_sure = toplam / FPS - oyun_bas
n = int(yatak_sure * SR)
tt = np.arange(n) / SR
dron = 0.22 * np.sin(2 * np.pi * 55 * tt) + 0.12 * np.sin(2 * np.pi * 110.3 * tt + 0.3) + 0.06 * np.sin(2 * np.pi * 164.8 * tt)
dron *= 0.6 + 0.4 * np.sin(2 * np.pi * 0.09 * tt)
bpm = 104
nabiz = np.zeros(n, dtype=np.float32)
adim = 60.0 / bpm
for kk in range(int(yatak_sure / adim) + 1):
    i0 = int(kk * adim * SR)
    vur = np.exp(-np.arange(0, int(0.18 * SR)) / (0.045 * SR)) * np.sin(2 * np.pi * 48 * np.arange(0, int(0.18 * SR)) / SR)
    j = min(n, i0 + len(vur))
    if j > i0:
        nabiz[i0:j] += vur[: j - i0] * (0.9 if kk % 2 == 0 else 0.55)
gurultu = rng.normal(0, 1, n).astype(np.float32)
# yumusak alcak gecis (basit ortalama)
cek = np.ones(400) / 400
gurultu = np.convolve(gurultu, cek, mode="same")
gurultu *= 0.35 * (0.5 + 0.5 * np.sin(2 * np.pi * 0.23 * tt + 1.0))
yatak = (dron + nabiz + gurultu).astype(np.float32)
# son 1.5 sn'de yukselis yok, kapanista son
zarf = np.ones(n, dtype=np.float32)
gir = int(1.5 * SR)
zarf[:gir] = np.linspace(0, 1, gir)
cik = int(2.5 * SR)
zarf[-cik:] = np.linspace(1, 0, cik)
yatak *= zarf
yerlestir(np.stack([yatak, yatak], axis=1) * 0.5, oyun_bas, 1.0)
# kapanis vurusu
kap_t = son_oyun_karesi / FPS + 0.3
boom_n = int(2.2 * SR)
bt = np.arange(boom_n) / SR
boom = np.sin(2 * np.pi * (42 + 10 * np.exp(-bt * 3)) * bt) * np.exp(-bt * 1.8) * 0.8
boom += np.convolve(rng.normal(0, 1, boom_n), np.ones(60) / 60, mode="same") * np.exp(-bt * 6) * 0.25
yerlestir(np.stack([boom, boom], axis=1).astype(np.float32), kap_t, 0.9)

# son: seviye (yuzde 99.9 tepe 0.8'e) + yumusak sinirlayici (tek tuk patlama tepesi tum miksi kismasin)
tepe0 = float(np.max(np.abs(mix)))
p = float(np.percentile(np.abs(mix), 99.9))
mix *= 0.8 / max(p, 1e-6)
diz = 0.7
m = np.abs(mix)
mix = np.where(m > diz, np.sign(mix) * (diz + (1 - diz) * np.tanh((m - diz) / (1 - diz))), mix).astype(np.float32)
tepe = float(np.max(np.abs(mix)))
rms = 20 * np.log10(np.sqrt(np.mean(mix ** 2)) + 1e-9)
print("ses: ham tepe %.1f dBFS, son tepe %.1f dBFS, rms %.1f dBFS" % (20 * np.log10(tepe0 + 1e-9), 20 * np.log10(tepe + 1e-9), rms))
pcm = (np.clip(mix, -1, 1) * 32767.0).astype("<i2")
ses_yol = os.path.join(KOK, "kurgu_ses.wav")
with wave.open(ses_yol, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes(pcm.tobytes())

# ------------------------------------------------------------------ kodlama
cmd = [FF, "-hide_banner", "-loglevel", "error", "-y", "-framerate", str(FPS), "-i", os.path.join(KURGU, "f_%05d.jpg"), "-i", ses_yol,
       "-vf", "scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p",
       "-c:v", "libx264", "-preset", "slow", "-crf", "19", "-colorspace", "bt709", "-color_primaries", "bt709", "-color_trc", "bt709", "-color_range", "tv",
       "-c:a", "aac", "-b:a", "192k", "-movflags", "+faststart", "-shortest", CIKTI]
subprocess.run(cmd, check=True)
print("yazildi:", CIKTI, os.path.getsize(CIKTI) // 1024, "KB")
