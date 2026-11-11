"""video sesi: oyundaki gibi. giris sesi (0.9) + daktilo tus sesleri (AcilisGirisi.cs ile ayni formul) + 14.9 sn'de menu muzigi yumusak giris (0.5 * yumusak(s/3.5)).
kullanim: python video_ses.py <kare_klasoru> <cikti.wav>
"""
import sys, wave, math
import numpy as np

SR = 44100
PROJE = r"C:\Users\saban\YenıOyun\Protectthezone\Protectthezone"
kare_klasoru, cikti = sys.argv[1], sys.argv[2]

# oyundaki sabitler (AcilisGirisi.cs)
T_SATIR = [2.4, 4.1, 5.8, 7.7]
HIZ = 34.0
SATIRLAR = [("03:47", "KARANTİNA ÇEVRESİ İHLAL EDİLDİ"), ("03:52", "DIŞ HATLAR ÇEVRİMDIŞI"),
            ("04:01", "SON YÖNERGE: ENERJİ HATLARINI KORUYUN"), ("04:09", "TAKVİYE YOK.")]
T_MENU = 14.9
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
    v = oyun_t - z0
    i = int(round(v * SR))
    if i >= N: return
    a = max(0, -i)
    j = min(N, i + len(x))
    if j <= max(i, 0): return
    mix[max(i, 0):j] += x[a:a + (j - max(i, 0))] * kazanc


# giris sesi: oyun zamani 0'da baslar, sesi 0.9
giris = oku(PROJE + r"\Assets\Resources\Acilis\acilis_ses.wav")
yerlestir(giris, 0.0, 0.9)

# daktilo sesleri: oyun kodu n harf yazilinca (ilk harf haric, bosluk haric) tik calar; ilk karede degil, harfin degistigi karede
tikler = [oku(PROJE + rf"\Assets\Resources\Acilis\tik_{i}.wav") for i in range(3)]
sayi = 0
for i, (zaman, metin) in enumerate(SATIRLAR):
    tam = "> " + zaman + "   " + metin
    for n in range(2, len(tam) + 1):
        if tam[n - 1] == " ": continue
        t = T_SATIR[i] + (n - 1) / HIZ
        t = math.ceil(t * FPS - 1e-6) / FPS          # kare siniri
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
