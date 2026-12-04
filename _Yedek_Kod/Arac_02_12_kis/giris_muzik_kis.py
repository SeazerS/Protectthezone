# -*- coding: utf-8 -*-
# 02.12 kış: Şehir giriş müziğinin kış sürümü. 01.11'deki giris_muzik.py aynen kullanılır (pad, nabız, geçişler, elektrik patlaması,
# kesme darbesi aynı zaman çizelgesinde); yalnız iki katman değişir:
#   yağmur yatağı   -> gerçek gece rüzgârı kaydı (ruzgar_gece.wav), tipi gibi kabarıp söner
#   gök gürültüsü   -> uzakta trafo / hat patlaması (Resources/Kis/uzak_trafo_1-2.wav, gerçek kayıtlardan), şimşek anlarında
# python giris_muzik_kis.py <proje kok> <cikti.wav>
import importlib.util, os, subprocess, sys
import numpy as np

PROJE, CIKTI = sys.argv[1], sys.argv[2]
KAYNAK = os.path.join(PROJE, "_Yedek_Kod", "Arac_01_11_giris", "gece", "python", "giris_muzik.py")
FF = r"E:\ptz_tts\ffmpeg\ffmpeg.exe"
# kaynak betik haritayı sys.argv'dan okuyor
sys.argv = [KAYNAK, CIKTI, "sehir"]
spec = importlib.util.spec_from_file_location("giris_muzik", KAYNAK)
gm = importlib.util.module_from_spec(spec)
spec.loader.exec_module(gm)
SR, N, DUR = gm.SR, gm.N, gm.DUR


def oku(yol, kanal):
    r = subprocess.run([FF, "-v", "error", "-i", os.path.join(PROJE, yol), "-ac", str(kanal), "-ar", str(SR), "-f", "f32le", "-"], capture_output=True)
    x = np.frombuffer(r.stdout, "<f4").astype(np.float64)
    return x.reshape(-1, kanal).T if kanal > 1 else x


ruzgar_kayit = oku("Assets\\Audio\\Karantina\\ruzgar_gece.wav", 2)
trafo = [oku("Assets\\Resources\\Kis\\uzak_trafo_%d.wav" % i, 1) for i in (1, 2)]


def ruzgar():
    """sehir kış: baştan sona gerçek gece rüzgârı; şimşek (ark) anlarına doğru hafif kabarır, başlığa doğru kısılır."""
    y = np.zeros((2, N))
    sev = gm.egri([(0, 0.0), (0.5, 1.0), (gm.T_ELEKTRIK, 1.0), (gm.T_ELEKTRIK + 0.1, 0.85), (21.0, 0.6), (24.5, 0.0)])
    kabarma = np.ones(N)
    for t0, guc in gm.T_SIMSEK:
        kabarma += 0.35 * guc * np.exp(-((gm.T - (t0 + 0.6)) / 1.4) ** 2)
    bas = int(5.0 * SR)
    for c in range(2):
        x = ruzgar_kayit[c][bas:bas + N]
        if len(x) < N:
            x = np.pad(x, (0, N - len(x)))
        x = gm.fft_suz(x, 'yuksek', 70, 2)
        x /= (np.std(x) + 1e-9)
        y[c] = x * 0.034 * sev * kabarma
    return y


def trafo_arki(t0, guc):
    """sehir kış: şimşek anında uzakta trafo patlar (çatırtı + boğuk gümleme), gök gibi yuvarlanmaz."""
    y = np.zeros((2, N))
    gecikme = 0.05 + 0.8 * (1.0 - min(1.0, guc))
    k = trafo[int(round(t0 * 10)) % 2]
    k = k / (np.max(np.abs(k)) + 1e-9)
    for c in range(2):
        gm.vurus_ekle(y[c], k, t0 + gecikme + 0.011 * c, 0.85 * guc)
    return y


gm.yagmur = ruzgar
gm.gok_gurultusu = trafo_arki
y = gm.karistir()
gm.kaydet(CIKTI, y)
print("yazildi", CIKTI, "tepe_db", round(20 * np.log10(np.max(np.abs(y))), 1))
for a, b in ((0, 4.4), (4.4, 8), (8, 12), (12, 15.4), (15.4, 18.35), (18.4, 19.1), (19.25, 21.8), (21.8, 26)):
    seg = y[:, int(a * SR):int(b * SR)]
    print(f'{a:5.1f}-{b:5.1f}  rms_db {20 * np.log10(np.sqrt(np.mean(seg ** 2)) + 1e-12):6.1f}  tepe_db {20 * np.log10(np.max(np.abs(seg)) + 1e-12):6.1f}')
