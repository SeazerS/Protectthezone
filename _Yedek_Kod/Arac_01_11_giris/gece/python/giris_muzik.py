# Protect The Zone - giris sahnesi muzigi (sadece numpy). 26 sn, stereo, 44.1 kHz. Iki harita, iki parca.
# Zaman cizelgesi GirisPlani.cs ile ayni: cekim gecisleri 4.4 / 8.0 / 12.0 / 15.4, siyaha kesme 19.2, baslik 19.4-21.8.
#   karantina: cigligin basi 12.3, kosma 13.6, patlamalar 9.6 ve 17.2
#   sehir:     simsekler 2.2 / 5.7 / 7.1 / 12.5 / 13.9 / 16.8, elektrik patlamasi 18.4, yagmur bastan sona
# Kullanim: python giris_muzik.py <cikti.wav> [karantina|sehir]
import sys
import wave
import numpy as np

SR = 44100
DUR = 26.0
N = int(DUR * SR)
T = np.arange(N) / SR
HARITA = sys.argv[2] if len(sys.argv) > 2 else 'karantina'
rng = np.random.default_rng(20261101 if HARITA == 'karantina' else 20261102)

T_KES = 19.2
T_CEKIM = [4.4, 8.0, 12.0, 15.4]
T_CIGLIK = 12.3
T_KOS = 13.6
T_PATLAMA = [(9.6, 1.0), (17.2, 0.6)]
T_SIMSEK = [(2.2, 0.45), (5.7, 1.0), (7.1, 0.7), (12.5, 1.1), (13.9, 0.6), (16.8, 0.4)]
T_ELEKTRIK = 18.4


def sm(x):
    x = np.clip(x, 0.0, 1.0)
    return x * x * (3 - 2 * x)


def egri(noktalar):
    """[(sn, deger)] arasi yumusak gecis."""
    ts = np.array([p[0] for p in noktalar], dtype=float)
    vs = np.array([p[1] for p in noktalar], dtype=float)
    y = np.zeros(N)
    for i in range(len(ts) - 1):
        m = (T >= ts[i]) & (T < ts[i + 1])
        u = (T[m] - ts[i]) / (ts[i + 1] - ts[i])
        y[m] = vs[i] + (vs[i + 1] - vs[i]) * sm(u)
    y[T >= ts[-1]] = vs[-1]
    y[T < ts[0]] = vs[0]
    return y


def kes(x, t0=T_KES, uzun=0.004):
    """t0'dan sonra sinyali kapat (siyaha kesme)."""
    g = np.clip(1.0 - (T - t0) / uzun, 0.0, 1.0)
    return x * g


def fft_suz(x, tur, fc, derece=4):
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    f[0] = 1e-3
    if tur == 'alcak':
        X *= 1.0 / np.sqrt(1.0 + (f / fc) ** (2 * derece))
    else:
        r = (f / fc) ** derece
        X *= r / np.sqrt(1.0 + r * r)
    return np.fft.irfft(X, len(x))


def gurultu_sup(fc_t, bant_oktav, tohum):
    """zamanla degisen bant gecirgen gurultu: STFT ile log-frekansta gauss kesim."""
    g = np.random.default_rng(tohum)
    w = g.standard_normal(N)
    M, H = 4096, 1024
    pencere = np.hanning(M)
    f = np.fft.rfftfreq(M, 1 / SR)
    f[0] = 1.0
    cikti = np.zeros(N + M)
    sigma = bant_oktav / 2.355
    for i in range(0, N - M, H):
        fc = fc_t[min(N - 1, i + M // 2)]
        seg = np.fft.rfft(w[i:i + M] * pencere)
        seg *= np.exp(-0.5 * (np.log2(f / fc) / sigma) ** 2)
        cikti[i:i + M] += np.fft.irfft(seg, M) * pencere
    y = cikti[:N] / 1.5
    return y / (np.std(y) + 1e-12)


def vurus_ekle(tampon, x, t0, kazanc=1.0):
    i = int(round(t0 * SR))
    if i >= len(tampon):
        return
    m = min(len(x), len(tampon) - i)
    tampon[i:i + m] += x[:m] * kazanc


def kick(f0, f1, tau_f, bozunma, sure, tok=0.15):
    n = int(sure * SR)
    tt = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-tt / tau_f)
    ph = 2 * np.pi * np.cumsum(f) / SR
    y = np.sin(ph) * np.exp(-tt / bozunma)
    # ust harmonik: kucuk hoparlorde de duyulsun
    y += 0.35 * np.sin(2 * ph) * np.exp(-tt / (bozunma * 0.6)) + 0.12 * np.sin(3 * ph) * np.exp(-tt / (bozunma * 0.4))
    tik = fft_suz(rng.standard_normal(n), 'alcak', 1800, 2) * np.exp(-tt / 0.006) * tok
    return y + tik


def modal(sure, modlar, sans=0.0):
    n = int(sure * SR)
    tt = np.arange(n) / SR
    y = np.zeros(n)
    for f, a, d in modlar:
        y += a * np.sin(2 * np.pi * f * tt + rng.random() * 6.28) * np.exp(-tt / d)
    if sans > 0:
        y += sans * fft_suz(rng.standard_normal(n), 'yuksek', 1500, 2) * np.exp(-tt / 0.01)
    return y


def ir_olustur(sure, rt_alcak, rt_orta, rt_yuksek):
    n = int(sure * SR)
    tt = np.arange(n) / SR
    ir = np.zeros(n)
    for f1, f2, rt in ((25, 300, rt_alcak), (300, 1600, rt_orta), (1600, 9000, rt_yuksek)):
        x = rng.standard_normal(n)
        x = fft_suz(fft_suz(x, 'yuksek', f1, 2), 'alcak', f2, 2)
        ir += x * np.exp(-6.9 * tt / rt)
    ir[:int(0.012 * SR)] *= np.linspace(0, 1, int(0.012 * SR))
    return ir / (np.sqrt(np.sum(ir ** 2)) + 1e-12)


def evrisim(x, ir):
    n = len(x) + len(ir) - 1
    m = 1 << (n - 1).bit_length()
    y = np.fft.irfft(np.fft.rfft(x, m) * np.fft.rfft(ir, m), m)[:len(x)]
    return y


def pan(x, p):
    return np.stack([x * np.sqrt(0.5 * (1 - p)), x * np.sqrt(0.5 * (1 + p))])


# ------------------------------------------------------------------ katmanlar
def alt_vizilti(f=36.71, bitis=T_KES):
    """alt ses (varsayilan D1)."""
    tt = T
    y = np.sin(2 * np.pi * f * tt) + 0.4 * np.sin(2 * np.pi * 2 * f * tt + 0.7) + 0.2 * np.sin(2 * np.pi * 3 * f * tt + 1.9)
    titresim = 1.0 + 0.12 * np.sin(2 * np.pi * 0.11 * tt)
    seviye = egri([(0, 0), (3.0, 0.26), (8.0, 0.3), (15.4, 0.4), (bitis - 0.1, 0.55)])
    on = kes(y * titresim * seviye, bitis)
    # kesmeden sonra: yavasca geri gelen alt ses
    geri = egri([(19.9, 0), (22.8, 0.28), (26, 0.12)]) * y
    return on + geri


def pad(notalar=(73.42, 77.78, 110.0, 116.54, 146.83), bitis=T_KES):
    """minor ikili + 5'li: gerilimli kume; kesim frekansi ve perde yukselir. (varsayilan D2 Eb2 A2 Bb2 D3)"""
    ses = np.zeros((2, N))
    kesim = egri([(1.0, 260), (8.0, 700), (15.4, 1500), (19.1, 3200)])
    perde = egri([(0, 0), (12.0, 0), (15.4, 1.5), (19.1, 5.0)])      # yari ses
    seviye = egri([(0.5, 0), (4.0, 0.05), (8.0, 0.1), (15.4, 0.17), (19.1, 0.26)])
    carpan = 2.0 ** (perde / 12.0)
    for ni, f0 in enumerate(notalar):
        for vi, (cent, p) in enumerate(((-7, -0.6), (0, 0.0), (7, 0.6))):
            f = f0 * 2 ** (cent / 1200.0) * carpan
            faz = 2 * np.pi * np.cumsum(f) / SR + rng.random() * 6.28
            ses_k = np.zeros(N)
            for k in range(1, 15):
                hf = f * k
                g = 1.0 / k / (1.0 + (hf / kesim) ** 4)
                ses_k += g * np.sin(k * faz)
            titre = 1.0 + 0.1 * np.sin(2 * np.pi * (0.09 + 0.02 * vi + 0.01 * ni) * T + rng.random() * 6.28)
            x = kes(ses_k * seviye * titre * (0.7 if f0 > 140 else 1.0), bitis)
            ses += pan(x, p)
    return ses


def parilti():
    """cam gibi yuksek sesler, ince ve seyrek."""
    ses = np.zeros((2, N))
    for f, p, bas, son in ((2637, -0.5, 1.2, 9.0), (3136, 0.45, 2.0, 10.5), (3951, -0.2, 6.0, 12.0)):
        sev = egri([(bas, 0), (bas + 1.5, 1), (son - 1.5, 0.8), (son, 0)])
        x = np.sin(2 * np.pi * f * T) * sev * (1 + 0.4 * np.sin(2 * np.pi * 0.23 * T + f))
        ses += pan(x * 0.0035, p)
    return ses


def yukselis(bitis=T_KES):
    """8 sn'den kesmeye kadar yukselen gurultu: 400 Hz -> 7 kHz."""
    fc = 400.0 * (7000.0 / 400.0) ** egri([(8.0, 0), (bitis - 0.1, 1)])
    seviye = egri([(8.0, 0), (13.6, 0.08), (17.0, 0.3), (bitis - 0.1, 0.55)])
    ses = np.zeros((2, N))
    for c in range(2):
        x = gurultu_sup(fc, 1.4, 11 + c)
        ses[c] = kes(x * seviye * 0.17, bitis)
    return ses


def kalp_atisi(son=T_KOS, bpm_artis=26.0):
    """4.6 sn'den sona: yavas kalp atisi, hizlaniyor."""
    y = np.zeros(N)
    t = 4.6
    while t < son:
        bpm = 52.0 + bpm_artis * sm((t - 4.6) / (son - 4.6))
        seviye = 0.12 + 0.3 * sm((t - 4.6) / (son - 4.6))
        lub = kick(78, 44, 0.03, 0.09, 0.4, 0.05)
        dub = kick(66, 40, 0.03, 0.08, 0.4, 0.03)
        vurus_ekle(y, lub, t, seviye)
        vurus_ekle(y, dub, t + 0.26, seviye * 0.7)
        t += 60.0 / bpm
    return y


def kosu_vurusu():
    """13.6'dan kesmeye: 124 bpm'e hizlanan, vurgusu 4'te bir olan kick."""
    y = np.zeros(N)
    t = T_KOS
    i = 0
    while t < T_KES - 0.05:
        bpm = 112.0 + 22.0 * sm((t - T_KOS) / (T_KES - T_KOS))
        seviye = 0.26 + 0.3 * sm((t - T_KOS) / (T_KES - T_KOS))
        if i % 4 == 0:
            seviye *= 1.25
        vurus_ekle(y, kick(86, 40, 0.035, 0.16, 0.6, 0.12), t, seviye)
        # ara vurus: alcak tom
        vurus_ekle(y, kick(120, 70, 0.04, 0.10, 0.4, 0.05), t + 60.0 / bpm * 0.5, seviye * 0.35)
        t += 60.0 / bpm
        i += 1
    return kes(y)


def gecis_vuruslari():
    """cekim gecislerinde: kesmeden hemen once ters gurultu sisi, kesmede alcak darbe."""
    y = np.zeros((2, N))
    for ci, tc in enumerate(T_CEKIM):
        guc = 0.5 + 0.12 * ci
        sure = 0.45
        n = int(sure * SR)
        x = fft_suz(fft_suz(rng.standard_normal(n), 'yuksek', 900, 2), 'alcak', 6500, 2)
        x *= np.linspace(0, 1, n) ** 2.2
        for c in range(2):
            vurus_ekle(y[c], x if c == 0 else np.roll(x, 37), tc - sure, 0.2 * guc)
        d = kick(100, 38, 0.04, 0.22, 0.9, 0.1)
        for c in range(2):
            vurus_ekle(y[c], d, tc, 0.55 * guc)
    # cigliktan once kisa sessizlik: tum bu katmanlar o aralikta kisilir (karistirirken)
    return y


def cinlama():
    """metalik kisa cinlamalar: cekim gecislerinde cok kisik."""
    y = np.zeros((2, N))
    for tc, perde, p in ((8.0, 1.0, -0.4), (15.4, 0.84, 0.5)):
        x = modal(3.0, [(96 * perde, 1.0, 1.6), (233 * perde, 0.7, 1.2), (417 * perde, 0.5, 0.9), (689 * perde, 0.35, 0.6),
                        (1123 * perde, 0.2, 0.4), (1790 * perde, 0.12, 0.25)], 0.2)
        x = fft_suz(x, 'alcak', 2200, 2) * 0.1
        for c, k in enumerate((np.sqrt(0.5 * (1 - p)), np.sqrt(0.5 * (1 + p)))):
            vurus_ekle(y[c], x, tc, k)
    return y


def carpma(perde=1.0, metal_kazanc=0.28, catlak_kazanc=0.6):
    """19.2'de: devasa darbe + kuru catlama + metal + yankili kuyruk."""
    cikti = np.zeros((2, N))
    boom = kick(95 * perde, 26, 0.09, 0.75, 3.2, 0.2)
    boom += 0.6 * kick(58 * perde, 30, 0.12, 0.9, 3.2, 0.0)
    n = int(1.2 * SR)
    tt = np.arange(n) / SR
    patlama = fft_suz(rng.standard_normal(n), 'alcak', 1400, 3) * np.exp(-tt / 0.28)
    catlak = fft_suz(rng.standard_normal(n), 'yuksek', 1200, 2) * np.exp(-tt / 0.035)
    metal = modal(3.5, [(110 * perde, 1.0, 1.7), (233 * perde, 0.8, 1.4), (417 * perde, 0.55, 1.2), (689 * perde, 0.4, 0.9), (1123 * perde, 0.25, 0.7), (1790 * perde, 0.15, 0.5)], 0.3)
    metal = fft_suz(metal, 'alcak', 2800, 2)
    kuru = np.zeros(N)
    vurus_ekle(kuru, boom * 0.95, T_KES)
    vurus_ekle(kuru, patlama * 0.9, T_KES)
    vurus_ekle(kuru, catlak * catlak_kazanc, T_KES)
    vurus_ekle(kuru, metal * metal_kazanc, T_KES + 0.01)
    ir = [ir_olustur(4.2, 5.0, 3.6, 2.4) for _ in range(2)]
    for c in range(2):
        islak = evrisim(kuru, ir[c])
        islak *= np.std(kuru[int(T_KES * SR):int((T_KES + 1.5) * SR)]) / (np.std(islak[int(T_KES * SR):int((T_KES + 1.5) * SR)]) + 1e-12)
        cikti[c] = 0.6 * kuru + 0.62 * islak
    return cikti


def yanki_sonrasi():
    """darbeden sonra: kulak cinlamasi ve baslik altinda 3 kalp atisi (oyuncuya gecerken)."""
    y = np.zeros((2, N))
    sev = egri([(19.3, 0), (19.45, 1), (21.5, 0.5), (24.0, 0)])
    cin = np.sin(2 * np.pi * 3950 * T) * sev * 0.011
    cin += np.sin(2 * np.pi * 5230 * T + 1.1) * sev * 0.004
    y += pan(cin, 0.0)
    kalp = np.zeros(N)
    for i, tb in enumerate((21.55, 22.62, 23.78)):
        seviye = 0.55 - 0.1 * i
        vurus_ekle(kalp, kick(74, 42, 0.03, 0.10, 0.5, 0.06), tb, seviye)
        vurus_ekle(kalp, kick(64, 38, 0.03, 0.09, 0.5, 0.04), tb + 0.27, seviye * 0.68)
    y += pan(kalp, 0.0)
    return y


def patlama_vurgusu(t0, guc):
    """karantina: patlamanin altina alt darbe + boguk gurultu (oyundaki patlama sesi de caliyor)."""
    y = np.zeros((2, N))
    d = kick(70, 26, 0.12, 0.7, 2.8, 0.25)
    n = int(1.6 * SR)
    tt = np.arange(n) / SR
    gurultu = fft_suz(rng.standard_normal(n), 'alcak', 700, 3) * np.exp(-tt / 0.45)
    for c in range(2):
        vurus_ekle(y[c], d, t0, 0.9 * guc)
        vurus_ekle(y[c], np.roll(gurultu, 61 * c), t0, 0.55 * guc)
    return y


def gok_gurultusu(t0, guc):
    """sehir: simsekten hemen sonra catirti (yakinsa) + uzun yuvarlanan gurleme."""
    y = np.zeros((2, N))
    gecikme = 0.05 + 1.1 * (1.0 - min(1.0, guc))       # uzak simsegin sesi gec gelir
    sure = 4.5
    n = int(sure * SR)
    tt = np.arange(n) / SR
    # yuvarlanma: yavas rastgele genlik
    yavas = fft_suz(rng.standard_normal(n), 'alcak', 5, 2)
    yavas = 0.55 + 0.45 * yavas / (np.max(np.abs(yavas)) + 1e-9)
    zarf = (1 - np.exp(-tt / (0.08 + 0.25 * (1 - min(1.0, guc))))) * np.exp(-tt / (1.3 + 0.6 * guc)) * yavas
    kesim = 90 + 140 * min(1.0, guc)
    for c in range(2):
        g = fft_suz(rng.standard_normal(n), 'alcak', kesim, 3) * zarf
        g /= (np.max(np.abs(g)) + 1e-9)
        # kucuk hoparlorde de duyulsun: orta bantta yirtik gurleme
        o = fft_suz(fft_suz(rng.standard_normal(n), 'alcak', 650, 2), 'yuksek', 180, 2) * zarf ** 1.5
        o /= (np.max(np.abs(o)) + 1e-9)
        vurus_ekle(y[c], g, t0 + gecikme + 0.013 * c, 1.25 * guc)
        vurus_ekle(y[c], o, t0 + gecikme + 0.02 * c, 0.45 * guc)
    if guc >= 0.9:
        # yakin catirti: kisa patlak dizisi
        m = int(0.45 * SR)
        tm = np.arange(m) / SR
        catir = fft_suz(rng.standard_normal(m), 'yuksek', 900, 2)
        catir *= np.exp(-tm / 0.09) * (rng.random(m) > 0.55)
        catir = fft_suz(catir, 'alcak', 7000, 2)
        catir /= (np.max(np.abs(catir)) + 1e-9)
        for c in range(2):
            vurus_ekle(y[c], np.roll(catir, 23 * c), t0 + 0.03, 0.42 * guc)
    return y


def yagmur():
    """sehir: bastan sona yagmur yatagi + seyrek damla tikirtilari; basliga dogru kisilir."""
    y = np.zeros((2, N))
    sev = egri([(0, 0.0), (0.4, 1.0), (T_ELEKTRIK, 1.0), (T_ELEKTRIK + 0.1, 0.8), (21.0, 0.55), (24.5, 0.0)])
    for c in range(2):
        x = fft_suz(fft_suz(rng.standard_normal(N), 'yuksek', 900, 2), 'alcak', 7500, 2)
        x /= (np.std(x) + 1e-9)
        damla = np.zeros(N)
        for t in rng.uniform(0, DUR, 900):
            m = int(0.012 * SR)
            vurus_ekle(damla, rng.standard_normal(m) * np.exp(-np.arange(m) / (0.002 * SR)), t, rng.uniform(0.3, 1.0))
        damla = fft_suz(damla, 'yuksek', 2500, 2)
        y[c] = (x * 0.018 + damla * 0.03) * sev
    return y


def elektrik_vizilti():
    """sehir: 8 sn'den elektrik patlamasina kadar yukselen 50 Hz vizilti + cizirtilar."""
    f = 50.0
    v = np.zeros(N)
    for k in range(1, 18):
        v += np.sin(2 * np.pi * f * k * T + k * 0.7) / k * (1.4 if k == 2 else 1.0)
    v = fft_suz(v, 'alcak', 1800, 2)
    sev = egri([(8.0, 0), (12.0, 0.04), (15.4, 0.1), (T_ELEKTRIK - 0.05, 0.22)])
    titre = 1.0 + 0.3 * np.sin(2 * np.pi * 7.3 * T) * egri([(15.4, 0), (T_ELEKTRIK, 1)])
    cizirti = np.zeros(N)
    yogunluk = egri([(8.0, 2.0), (15.4, 8.0), (T_ELEKTRIK, 22.0)])
    t = 8.0
    while t < T_ELEKTRIK:
        m = int(rng.uniform(0.004, 0.03) * SR)
        vurus_ekle(cizirti, rng.standard_normal(m) * np.exp(-np.arange(m) / (0.3 * m)), t, rng.uniform(0.2, 1.0))
        t += rng.exponential(1.0 / yogunluk[int(t * SR)])
    cizirti = fft_suz(cizirti, 'yuksek', 1800, 2)
    x = kes(v * sev * titre * 0.5 + cizirti * 0.06, T_ELEKTRIK)
    return np.stack([x, np.roll(x, 31)])


def elektrik_patlamasi():
    """sehir 18.4: buyuk cizirtili patlak + alt darbe + guc kesilirken inen ses, sonra sessizlik."""
    y = np.zeros((2, N))
    n = int(0.5 * SR)
    tt = np.arange(n) / SR
    zap = fft_suz(rng.standard_normal(n), 'yuksek', 1500, 2) * np.exp(-tt / 0.07)
    zap += np.sign(np.sin(2 * np.pi * 100 * tt)) * np.exp(-tt / 0.12) * 0.5
    zap = fft_suz(zap, 'alcak', 9000, 2)
    zap /= (np.max(np.abs(zap)) + 1e-9)
    boom = kick(82, 28, 0.08, 0.5, 2.0, 0.25)
    # guc kesilir: 420 Hz'ten 35 Hz'e inen ugultu
    m = int(0.75 * SR)
    tm = np.arange(m) / SR
    fr = 35 + 385 * np.exp(-tm / 0.18)
    ph = 2 * np.pi * np.cumsum(fr) / SR
    iniş = (np.sin(ph) + 0.5 * np.sin(2 * ph) + 0.25 * np.sin(3 * ph)) * np.exp(-tm / 0.35)
    for c in range(2):
        vurus_ekle(y[c], np.roll(zap, 17 * c), T_ELEKTRIK, 0.7)
        vurus_ekle(y[c], boom, T_ELEKTRIK, 0.75)
        vurus_ekle(y[c], iniş, T_ELEKTRIK + 0.06, 0.3)
    return y


# ------------------------------------------------------------------ karisim
def karistir():
    sehir = HARITA == 'sehir'
    sol_sag = np.zeros((2, N))
    if sehir:
        # soguk renk: C#2 D2 G2 G#2 C#3 (tritonlu kume), elektrik patlamasinda her sey susar
        bitis = T_ELEKTRIK + 0.03
        sol_sag += pan(alt_vizilti(34.65, bitis), 0.0)
        sol_sag += pad((69.30, 73.42, 98.0, 103.83, 138.59), bitis)
        sol_sag += parilti()
        sol_sag += yukselis(bitis)
        sol_sag += pan(kes(kalp_atisi(T_ELEKTRIK - 0.1, 44.0), bitis), 0.0)
        sol_sag += elektrik_vizilti()
        g = gecis_vuruslari()
        sol_sag += np.stack([kes(g[0], bitis), kes(g[1], bitis)])
        for t0, guc in T_SIMSEK:
            sol_sag += gok_gurultusu(t0, guc)
    else:
        sol_sag += pan(alt_vizilti(), 0.0)
        sol_sag += pad()
        sol_sag += parilti()
        sol_sag += yukselis()
        sol_sag += pan(kalp_atisi() * 1.0, 0.0)
        sol_sag += pan(kosu_vurusu(), 0.0)
        sol_sag += gecis_vuruslari()
        sol_sag += cinlama()

        # cigliktan once kisa nefes: muzik kisilir, cigligin ilk anindan sonra tekrar acilir
        kap = 1.0 - 0.88 * (sm((T - 12.05) / 0.12) - sm((T - 12.52) / 0.2))
        kap = np.where((T > 12.0) & (T < 12.8), kap, 1.0)
        # patlamadan hemen once de nefes: yatak kisilir, darbeyle geri gelir
        for t0, guc in T_PATLAMA:
            kap *= 1.0 - 0.7 * guc * np.where((T > t0 - 0.4) & (T < t0 + 1.4), sm((T - (t0 - 0.35)) / 0.3) - sm((T - (t0 + 0.2)) / 1.0), 0.0)
        sol_sag *= kap
        for t0, guc in T_PATLAMA:
            sol_sag += patlama_vurgusu(t0, guc)

    # reverb gonderisi (hafif): yapistirici
    ir = ir_olustur(2.6, 3.2, 2.4, 1.6)
    for c in range(2):
        islak = evrisim(sol_sag[c], ir)
        islak *= (np.std(sol_sag[c][:int(19 * SR)]) + 1e-9) / (np.std(islak[:int(19 * SR)]) + 1e-9)
        sol_sag[c] = 0.82 * sol_sag[c] + 0.34 * islak
    if sehir:
        sol_sag += elektrik_patlamasi()
    # yatak sessiz kalsin: darbenin tepesi yataktakinin en az iki kati olsun
    darbe = carpma(0.82, 0.18, 0.35) if sehir else carpma()
    on_tepe = np.max(np.abs(sol_sag[:, :int(T_KES * SR)]))
    darbe_tepe = np.max(np.abs(darbe))
    sol_sag *= min(1.0, 0.6 * darbe_tepe / (on_tepe + 1e-9))
    sol_sag += darbe
    sol_sag += yanki_sonrasi()
    if sehir:
        sol_sag += yagmur()

    # kosu sonrasi kapanis: son 1.6 sn kisilir, basta 20 ms
    sol_sag *= np.clip(T / 0.02, 0, 1)
    sol_sag *= np.clip((DUR - T) / 1.6, 0, 1)
    # yumusak sinirlayici
    sol_sag = np.tanh(sol_sag * 0.95) / np.tanh(0.95)
    # DC ve cok alcak: 18 Hz altini at
    for c in range(2):
        sol_sag[c] = fft_suz(sol_sag[c], 'yuksek', 18, 2)
    tepe = np.max(np.abs(sol_sag))
    sol_sag *= 0.89 / tepe
    return sol_sag


def kaydet(yol, y):
    pcm = (np.clip(y.T, -1, 1) * 32767).astype('<i2')
    with wave.open(yol, 'wb') as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


if __name__ == '__main__':
    y = karistir()
    kaydet(sys.argv[1], y)
    rms = np.sqrt(np.mean(y ** 2, axis=0))
    print('sure', DUR, 'tepe_db', round(20 * np.log10(np.max(np.abs(y))), 1))
    print('harita', HARITA)
    for a, b in ((0, 4.4), (4.4, 8), (8, 12), (12, 15.4), (15.4, 18.35), (18.4, 19.1), (19.25, 21.8), (21.8, 26)):
        seg = y[:, int(a * SR):int(b * SR)]
        print(f'{a:5.1f}-{b:5.1f}  rms_db {20 * np.log10(np.sqrt(np.mean(seg ** 2)) + 1e-12):6.1f}  tepe_db {20 * np.log10(np.max(np.abs(seg)) + 1e-12):6.1f}')

