"""video sesi (acilis girisi 2. surum): oyundaki gibi. giris sesi (0.9) + daktilo tus sesleri (AcilisGirisi.cs ile ayni formul,
guc kesilince durur) + 16.3 sn'de menu muzigi yumusak giris (0.5 * yumusak(s/3.5)).
kullanim: python video_ses2.py <kare_klasoru> <cikti.wav> [<ses klasoru: acilis_ses.wav + tik_0..2.wav>]
"""
import sys, wave, math
import numpy as np

SR = 44100
PROJE = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone"
kare_klasoru, cikti = sys.argv[1], sys.argv[2]
SES_KLASORU = sys.argv[3] if len(sys.argv) > 3 else PROJE + r"\Assets\Resources\Acilis"

# oyundaki sabitler (AcilisGirisi.cs)
T_SATIR = [2.4, 4.0, 6.0, 7.9, 9.68]
HIZ = 34.0
SATIRLAR = [("03:47", "KARANTİNA ÇİTİ YIKILDI"), ("03:52", "NÖBETÇİLERDEN SES GELMİYOR"),
            ("04:01", "IŞIKLARI SÖNDÜRMEYİN. KARANLIKTA GÖRÜYORLAR"), ("04:09", "TAKVİYE GELMEYECEK."),
            ("04:12", "SESİMİZİ DUYUYORLAR. SAKIN SES ÇIKARMAYIN")]
FISILTI, T_FISILTI, T_YUZ, FISILTI_HIZ = "BENİ DUYAN VAR MI?", 11.0, 11.6, 26.0
T_KES = 10.9
T_MENU = 16.3
FPS = 30.0
rng = np.random.default_rng(11)


def oku(yol, ilk_sn=None):
    w = wave.open(yol, "rb")
    n = w.getnframes() if ilk_sn is None else min(w.getnframes(), int(ilk_sn * w.getframerate()))
    ch = w.getnchannels(); sr = w.getframerate()
    x = np.frombuffer(w.readframes(n), dtype="<i2").astype(np.float32) / 32768.0
    w.close()
    x = x.reshape(-1, ch)
    if ch == 1: x = np.repeat(x, 2, axis=1)
    assert sr == SR, (yol, sr)
    return x


def yumusak(x):
    x = min(1.0, max(0.0, x))
    return x * x * (3 - 2 * x)


# kare zamanlari (oyun zamani): ilk kare z0, sonra 1/30 adim; video suresi kare sayisindan
z = [float(s.replace(",", ".")) for s in open(kare_klasoru + r"\zaman.txt", encoding="utf-8").read().split()]
z0 = z[0]
n_kare = len(z)
sure = n_kare / FPS
N = int(round(sure * SR))
mix = np.zeros((N, 2), dtype=np.float32)


def yerlestir(x, oyun_t, kazanc=1.0):
    """oyun zamani oyun_t'de baslayan sesi videoya koy (video zamani = oyun zamani - z0)"""
    i = int(round((oyun_t - z0) * SR))
    if i >= N: return
    a = max(0, -i)
    j = min(N, i + len(x))
    if j <= max(i, 0): return
    mix[max(i, 0):j] += x[a:a + (j - max(i, 0))] * kazanc


# giris sesi: oyun zamani 0'da baslar, sesi 0.9
yerlestir(oku(SES_KLASORU + r"\acilis_ses.wav"), 0.0, 0.9)

# daktilo sesleri: n harf yazilinca (ilk harf ve bosluk haric) o karede tik; guc kesilince yazma durur
tikler = [oku(SES_KLASORU + rf"\tik_{i}.wav") for i in range(3)]
sayi = 0
for i, (zaman, metin) in enumerate(SATIRLAR):
    tam = "> " + zaman + "   " + metin
    for n in range(2, len(tam) + 1):
        t = math.ceil((T_SATIR[i] + (n - 1) / HIZ) * FPS - 1e-6) / FPS
        if t >= T_KES: break
        if tam[n - 1] == " ": continue
        klip = tikler[rng.integers(0, 3)]
        p = rng.uniform(0.93, 1.1)
        idx = np.arange(0, len(klip) - 1, p)
        rs = np.stack([np.interp(idx, np.arange(len(klip)), klip[:, c]) for c in range(2)], axis=1).astype(np.float32)
        yerlestir(rs, t, rng.uniform(0.28, 0.4))
        sayi += 1

# karanlikta yazilan satir: 26 harf/sn, yuz gelince durur
for n in range(2, len(FISILTI) + 1):
    t = math.ceil((T_FISILTI + (n - 1) / FISILTI_HIZ) * FPS - 1e-6) / FPS
    if t >= T_YUZ: break
    if FISILTI[n - 1] == " ": continue
    klip = tikler[rng.integers(0, 3)]
    p = rng.uniform(0.93, 1.1)
    idx = np.arange(0, len(klip) - 1, p)
    rs = np.stack([np.interp(idx, np.arange(len(klip)), klip[:, c]) for c in range(2)], axis=1).astype(np.float32)
    yerlestir(rs, t, rng.uniform(0.28, 0.4))
    sayi += 1

# menu muzigi: giris bitince bastan, 3.5 sn'de yumusak giris (kaynak ses 0.5)
muzik = oku(PROJE + r"\Assets\Audio\Uretilen\menu_muzik.wav", ilk_sn=8.0)
zarf = np.array([0.5 * yumusak((k / SR) / 3.5) for k in range(len(muzik))], dtype=np.float32)
yerlestir(muzik * zarf[:, None], T_MENU, 1.0)

tepe = float(np.max(np.abs(mix)))
if tepe > 0.97: mix *= 0.97 / tepe
pcm = (np.clip(mix, -1, 1) * 32767.0).astype("<i2")
with wave.open(cikti, "wb") as w:
    w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes(pcm.tobytes())
rms = 20 * np.log10(np.sqrt(np.mean(mix ** 2)) + 1e-9)
print(f"video suresi {sure:.2f} sn ({n_kare} kare), z0={z0:.3f}, tus sesi {sayi}, tepe {20*np.log10(tepe+1e-9):.1f} dBFS, rms {rms:.1f} dBFS")
