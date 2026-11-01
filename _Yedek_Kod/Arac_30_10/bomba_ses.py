# Protectthezone - bomba atma sesleri (30.10): pim cekme, savurma + kasik, yerde sekme.
# Kullanim: python bomba_ses.py <proje_kok> <cikti_assets_kok>
#   proje_kok: dsp.py icin (_Yedek_KarantinaSokagi/Arac_Python/ses), cikti: <...>/Assets/Audio/Uretilen
import os, sys
import numpy as np

KOK = sys.argv[1]
sys.path.insert(0, os.path.join(KOK, '_Yedek_KarantinaSokagi', 'Arac_Python', 'ses'))
import dsp
from dsp import *

CIKTI = os.path.join(sys.argv[2], 'Assets', 'Audio', 'Uretilen')
IR_KUCUK = ir_olustur(0.35, 0.3, 0.15, 0.004)
IR_SOKAK = ir_olustur(1.6, 1.3, 0.55, 0.015)


def yaz(ad, x):
    x = dc_sil(np.asarray(x))
    # yansima kuyrugu -55 dB'nin altina inince kes (havuzdaki kaynak bosuna mesgul kalmasin)
    esik = np.max(np.abs(x)) * 10 ** (-55 / 20)
    son = np.nonzero(np.abs(x) > esik)[0][-1] + sure(0.03)
    x = kenar_yumusat(x[:son], 0, 0.03)
    yol = os.path.join(CIKTI, ad + '.wav')
    kaydet(yol, x)
    print('%-18s %.2f sn  tepe %.1f dB  rms %.1f dB' % (ad, len(x) / SR, 20 * np.log10(np.max(np.abs(x)) + 1e-12),
                                                      20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-12)))


def darbe(n, modlar, gurultu, bant_, sure_):
    return modal(n, modlar, vurus_gurultu=gurultu, vurus_bant=bant_, vurus_sure=sure_)


def pim(s):
    # Pim yuvasindan surtunerek cikar (metal cizirti), cikinca "ting", halka elde iki kez sallanir; elin hisirtisi.
    tohum(s)
    n = sure(0.5)
    t = zaman(n)
    y = np.zeros(n)
    ns = sure(0.11)
    ts = zaman(ns)
    surtunme = bant(beyaz(ns), 2600, 8500, 2)
    # takilarak cikar: 380-520 Hz'lik puruzlu darbeler
    puruz = (np.sin(2 * np.pi * np.cumsum(np.linspace(380, 520, ns)) / SR) > 0.6).astype(float)
    puruz = alcak(puruz, 3000, 2)
    zarf = np.clip(ts / 0.02, 0, 1) * np.clip((0.11 - ts) / 0.03, 0, 1)
    y[:ns] += 0.5 * surtunme * (0.35 + puruz) * zarf
    for bas, g, perde, boz in ((0.105, 1.0, 1.0, 1.0), (0.19, 0.28, 1.07, 0.7), (0.255, 0.16, 0.96, 0.6)):
        k = sure(0.2)
        d = darbe(k, [(4150 * perde, 1.0, 0.075 * boz), (6230 * perde, 0.6, 0.05 * boz), (8400 * perde, 0.35, 0.03 * boz),
                      (2870 * perde, 0.3, 0.04 * boz)], 0.6, (4000, 11000), 0.0008)
        i = sure(bas)
        y[i:i + k] += g * d[:n - i]
    el = alcak(beyaz(n), 1800, 2) * np.exp(-((t - 0.08) / 0.07) ** 2) * 0.12
    y += el
    y = yansit(y, IR_KUCUK, islak=0.12)
    return normalle_tepe(kenar_yumusat(y, 0.002, 0.05), -7)


def firlat(s):
    # Kol savrulur (hava + kumas hisirtisi, perdesi yukselip duser), kasik (emniyet kolu) firlayip "cink" der.
    tohum(s)
    n = sure(0.55)
    t = zaman(n)
    merkez = 0.15
    zarf = np.exp(-((t - merkez) / 0.06) ** 2)
    f, tt, Z = dsp.signal.stft(beyaz(n), SR, nperseg=512, noverlap=384)
    orta = np.interp(tt, [0, merkez - 0.06, merkez, merkez + 0.1, 0.55], [350, 500, 1500, 700, 400])
    M = np.exp(-(np.log((f[:, None] + 1) / orta[None, :]) / 0.55) ** 2)
    _, hava = dsp.signal.istft(Z * M, SR, nperseg=512, noverlap=384)
    hava = hava[:n] if len(hava) >= n else np.pad(hava, (0, n - len(hava)))
    y = hava / (np.max(np.abs(hava)) + 1e-12) * zarf
    y += 0.25 * bant(beyaz(n), 2000, 6000, 2) * np.exp(-((t - 0.12) / 0.04) ** 2)
    for bas, g, perde in ((0.135, 0.42, 1.0), (0.158, 0.2, 1.12)):
        k = sure(0.12)
        d = darbe(k, [(2780 * perde, 1.0, 0.04), (4480 * perde, 0.65, 0.03), (6900 * perde, 0.4, 0.018)], 0.7, (3000, 10000), 0.0007)
        i = sure(bas)
        y[i:i + k] += g * d[:n - i]
    y = yansit(y, IR_KUCUK, islak=0.1)
    return normalle_tepe(kenar_yumusat(y, 0.005, 0.08), -6)


def sekme(s):
    # Dokme demir bomba asfalta / betona carpar: tok govde sesi + kisa metal cinlamasi + kum/cakil citirtisi.
    tohum(s)
    n = sure(0.4)
    t = zaman(n)
    f0 = rng.uniform(150, 210)
    y = np.sin(2 * np.pi * f0 * t) * np.exp(-t / 0.028) * 0.9
    y += alcak(beyaz(n), 1400, 2) * np.exp(-t / 0.012) * 0.8
    y += 0.4 * darbe(n, [(rng.uniform(1250, 1700), 1.0, rng.uniform(0.05, 0.08)), (rng.uniform(2500, 3100), 0.7, 0.045),
                         (rng.uniform(3900, 4800), 0.4, 0.03), (rng.uniform(5600, 6600), 0.25, 0.02)], 0.5, (2000, 8000), 0.001)
    for _ in range(int(rng.integers(3, 7))):
        tz = rng.uniform(0.005, 0.06)
        k = sure(0.004)
        i = sure(tz)
        y[i:i + k] += yuksek(beyaz(k), 3500) * np.exp(-zaman(k) / 0.0008) * rng.uniform(0.05, 0.18)
    y = yansit(y, IR_SOKAK, islak=0.12)
    return normalle_tepe(kenar_yumusat(y, 0.0003, 0.08), -3)


if __name__ == '__main__':
    os.makedirs(CIKTI, exist_ok=True)
    yaz('bomba_pim', pim(400))
    yaz('bomba_firlat', firlat(401))
    for i in range(3):
        yaz('bomba_sekme_%d' % (i + 1), sekme(410 + i))
