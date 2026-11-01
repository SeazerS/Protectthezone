# Protectthezone - ana menu muzigi (30.10): karanlik, gerilimli ambiyans; 64 sn dikissiz dongu, stereo.
# Re minor: Dm - Bb - Gm - A (her biri 8 sn), iki tur. Katmanlar: dedune testere pad (bant sinirli toplamsal),
# alt bas, 4 sn'de bir uzak gumburtu, seyrek uzak metal cinlamasi, ikinci turda keceli piyano motifi, hafif ruzgar.
# Kullanim: python menu_muzik.py <proje_kok> <cikti_assets_kok>
import os, sys
import numpy as np

KOK = sys.argv[1]
sys.path.insert(0, os.path.join(KOK, '_Yedek_KarantinaSokagi', 'Arac_Python', 'ses'))
import dsp
from dsp import *

signal = dsp.signal
CIKTI = os.path.join(sys.argv[2], 'Assets', 'Audio', 'Uretilen', 'menu_muzik.wav')
DONGU = 64.0
KUYRUK = 8.0
N = sure(DONGU + KUYRUK)
T = zaman(N)


def hz(midi):
    return 440.0 * 2 ** ((midi - 69) / 12.0)


def yumusak_zarf(n, atak, birakma, toplam):
    t = zaman(n)
    a = np.clip(t / atak, 0, 1)
    r = np.clip((toplam - t) / birakma, 0, 1)
    return (0.5 - 0.5 * np.cos(np.pi * a)) * (0.5 - 0.5 * np.cos(np.pi * r))


def testere(f, n, kesim=1400.0, ust=5000.0):
    """Bant sinirli testere (toplamsal), yumusak alcak geciren egriyle."""
    t = zaman(n)
    y = np.zeros(n)
    k = 1
    while k * f < ust:
        hk = k * f
        g = (1.0 / k) / (1.0 + (hk / kesim) ** 3)
        y += g * np.sin(2 * np.pi * hk * t + rng.random() * 2 * np.pi)
        k += 1
    return y


def ekle(hedef, bas_sn, x, pan=0.0):
    """Stereo hedefe (2,N) mono/stereo parcayi ekler; dongu sonunu asan kisim kuyruga gider."""
    i = sure(bas_sn)
    if x.ndim == 1:
        sol, sag = np.sqrt(0.5 * (1 - pan)), np.sqrt(0.5 * (1 + pan))
        x = np.stack([x * sol, x * sag])
    m = min(x.shape[1], N - i)
    hedef[:, i:i + m] += x[:, :m]


# ---------------------------------------------------------------- akorlar
AKOR = [  # (kok midi, akor notalari)
    (38, [50, 53, 57, 62]),      # Dm: D3 F3 A3 D4
    (34, [50, 53, 58, 62]),      # Bb: D3 F3 Bb3 D4
    (31, [50, 55, 58, 62]),      # Gm: D3 G3 Bb3 D4
    (33, [49, 52, 57, 61]),      # A : C#3 E3 A3 C#4
]


def pad(hedef):
    tohum(501)
    for tur in range(2):
        for j, (kok, notalar) in enumerate(AKOR):
            bas = tur * 32 + j * 8
            uzun = 8.0 + 3.5
            n = sure(uzun)
            zarf = yumusak_zarf(n, 2.2, 3.8, uzun)
            for nota in notalar:
                for ses, (sapma, pan) in enumerate(((-0.07, -0.6), (0.0, 0.0), (0.07, 0.6))):
                    f = hz(nota + sapma)
                    kesim = 900 if tur == 0 else 1300   # ikinci tur biraz daha acik
                    x = testere(f, n, kesim) * zarf * 0.06
                    # yavas nefes (periyodik degil ama her akorun kendi zarfi icinde)
                    x *= 1 + 0.15 * np.sin(2 * np.pi * (0.13 + 0.03 * ses) * zaman(n) + rng.random() * 6.28)
                    ekle(hedef, bas, x, pan)
            # alt bas: kok bir oktav asagida, sinus + az ikinci harmonik
            f = hz(kok + 12)
            tb = zaman(n)
            alt = (np.sin(2 * np.pi * f * tb) + 0.25 * np.sin(4 * np.pi * f * tb)) * zarf * 0.22
            ekle(hedef, bas, alt)


def gumburtu(hedef):
    tohum(502)
    for i in range(16):
        bas = i * 4.0
        n = sure(1.6)
        t = zaman(n)
        f = 38 + 34 * np.exp(-t / 0.09)
        x = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / 0.45)
        x += alcak(beyaz(n), 180, 2) * np.exp(-t / 0.08) * 0.6
        g = 0.55 if i % 2 == 0 else 0.38
        ekle(hedef, bas, x * g)
        if i % 4 == 3:   # her 16 sn'de bir ikinci, yakin vurus (kalp atisi gibi)
            ekle(hedef, bas + 0.42, x * g * 0.55)


def metal(hedef):
    tohum(503)
    for bas, perde, pan in ((5.5, 1.0, -0.5), (21.5, 0.84, 0.4), (37.5, 1.12, -0.3), (53.5, 0.75, 0.55)):
        n = sure(4.0)
        modlar = [(96 * perde, 1.0, 1.6), (233 * perde, 0.7, 1.2), (417 * perde, 0.5, 0.9), (689 * perde, 0.35, 0.6),
                  (1123 * perde, 0.2, 0.4), (1790 * perde, 0.12, 0.25)]
        x = modal(n, modlar, 0.4, (400, 3000), 0.01)
        x = alcak(x, 1800, 2) * 0.11
        ekle(hedef, bas, x, pan)


def piyano_tonu(f, sure_sn, guc):
    n = sure(sure_sn)
    t = zaman(n)
    y = np.zeros(n)
    for k in range(1, 9):
        fk = k * f * np.sqrt(1 + 0.0004 * k * k)
        if fk > 7000: break
        y += (1.0 / k ** 1.6) * np.sin(2 * np.pi * fk * t + rng.random() * 0.3) * np.exp(-t * (0.55 + 0.35 * k))
    vurus = alcak(beyaz(n), 2500, 2) * np.exp(-t / 0.004) * 0.15
    y = alcak(y + vurus, 2600, 2)   # keceli: yumusak tini
    return y * np.clip(t / 0.004, 0, 1) * guc


MELODI = [  # (sn, midi, guc)
    (2.0, 74, 0.5), (10.0, 69, 0.45), (18.0, 70, 0.45), (26.0, 69, 0.45), (27.6, 73, 0.35),
    (32.0, 69, 0.6), (33.5, 65, 0.5), (34.5, 64, 0.45), (36.0, 62, 0.55), (38.5, 57, 0.35),
    (40.0, 65, 0.55), (41.5, 62, 0.5), (42.5, 60, 0.45), (44.0, 58, 0.55), (46.5, 53, 0.35),
    (48.0, 67, 0.55), (49.5, 70, 0.55), (50.5, 69, 0.5), (52.0, 67, 0.55), (54.5, 62, 0.35),
    (56.0, 64, 0.55), (57.5, 61, 0.5), (59.0, 57, 0.55), (61.5, 52, 0.3),
]


def melodi(hedef):
    tohum(504)
    for bas, nota, guc in MELODI:
        x = piyano_tonu(hz(nota), 5.0, guc * 0.26)
        ekle(hedef, bas, x, 0.15 * np.sin(nota))


def ruzgar(hedef):
    tohum(505)
    for c in range(2):
        x = bant(pembe(N), 250, 2600, 2)
        t = T
        mod = 0.6 + 0.4 * np.sin(2 * np.pi * t / 16.0 + c * 1.7) * np.sin(2 * np.pi * t / 6.4 + c)
        hedef[c] += x / (np.std(x) + 1e-12) * mod * 0.012


def main():
    kuru = np.zeros((2, N))
    pad(kuru)
    gumburtu(kuru)
    metal(kuru)
    melodi(kuru)
    tohum(506)
    ir = ir_olustur(5.0, 4.2, 2.4, 0.035, stereo=True)
    # stereo yansima: orta (L+R)/2 iki kanalli tepkiyle katlanir
    orta = kuru.mean(axis=0)
    islak = np.stack([signal.fftconvolve(orta, ir[c])[:N] for c in range(2)])
    islak *= np.std(kuru) / (np.std(islak) + 1e-12)
    y = 0.62 * kuru + 0.55 * islak
    ruzgar(y)

    # dikissiz dongu: 64 sn'den tasan kuyruk (birakmalar, yansima) basa eklenir
    n = sure(DONGU)
    dongu = y[:, :n].copy()
    dongu[:, :N - n] += y[:, n:]
    dongu = np.stack([yuksek(c, 25, 2) for c in np.concatenate([dongu, dongu], axis=1)])[:, n:]   # DC/infra; dikis korunur

    rms = np.sqrt(np.mean(dongu ** 2))
    dongu *= 10 ** (-19 / 20) / rms
    dongu = yumusak_kirp(dongu / 0.93, 1.2) * 0.93 if np.max(np.abs(dongu)) > 0.89 else dongu
    os.makedirs(os.path.dirname(CIKTI), exist_ok=True)
    kaydet(CIKTI, dongu)
    tepe = 20 * np.log10(np.max(np.abs(dongu)))
    print('menu_muzik: %.1f sn, tepe %.1f dB, rms %.1f dB, dikis farki %.4f' % (
        dongu.shape[1] / SR, tepe, 20 * np.log10(np.sqrt(np.mean(dongu ** 2))), np.max(np.abs(dongu[:, 0] - dongu[:, -1]))))


if __name__ == '__main__':
    main()
