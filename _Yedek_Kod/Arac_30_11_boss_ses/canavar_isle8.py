# -*- coding: utf-8 -*-
# 30.11: boss sozu CANAVAR zinciri (12.11'dekinden cok daha canavarimsi): derin bicimlendirici + alt oktav govde + bogaz hirlamasi (28-36 Hz
# titresimli genlik, kayan) + ust bant hiriltisi + nefes + oyunun kendi zombi homurtusu (sozun zarfiyla) + gogus rafi + sikistirma + kisa sokak yankisi.
# Robot tinisi veren seyler YOK: ikizleme / tarak suzgec yok, perde kaydirma PSOLA ile bicimlendiriciyle birlikte (insan boyutu buyur).
# python canavar_isle8.py <aday.wav> <cikti klasoru> [--siddet 1|2|3] [--ad boss_soz]  -> boss_soz.wav + boss_soz_zarf.txt (60 Hz cene zarfi)
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Arac_12_11_boss_giris"))
import ses_isle as S
from ortak import oku, PROJE

SR = S.SR
rng = np.random.default_rng(3011)
SIDDET = {
    # bicim, perde Hz, alt kazanc, hirlama, hirilti, nefes, homurtu, govde, sure carpani
    1: dict(bicim=0.84, perde=64, alt=0.40, hirlama=0.25, hirilti=0.20, nefes=0.08, homurtu=0.10, govde=0.5, sure=1.05),
    2: dict(bicim=0.80, perde=56, alt=0.50, hirlama=0.40, hirilti=0.30, nefes=0.12, homurtu=0.18, govde=0.55, sure=1.08),
    3: dict(bicim=0.76, perde=50, alt=0.60, hirlama=0.55, hirilti=0.40, nefes=0.15, homurtu=0.25, govde=0.6, sure=1.10),
    # 2. tur: 3 whisper'da cozulemedi (hata 0.46-0.88), 2 sinirda; derinlik korunup hirlama / homurtu / hirilti azaltilir, daha yavas (anlasilir)
    4: dict(bicim=0.82, perde=62, alt=0.45, hirlama=0.30, hirilti=0.25, nefes=0.10, homurtu=0.12, govde=0.55, sure=1.10),
    5: dict(bicim=0.80, perde=58, alt=0.50, hirlama=0.30, hirilti=0.25, nefes=0.10, homurtu=0.12, govde=0.55, sure=1.12),
    6: dict(bicim=0.80, perde=56, alt=0.50, hirlama=0.22, hirilti=0.20, nefes=0.08, homurtu=0.08, govde=0.5, sure=1.12),
    # 3. tur ("Karantina bitti... Infaz basliyor." kisa heceler hirlamada kayboldu): derinlik ayni, doku hafif, daha yavas
    7: dict(bicim=0.80, perde=58, alt=0.45, hirlama=0.18, hirilti=0.18, nefes=0.08, homurtu=0.06, govde=0.5, sure=1.15),
}


def esit(*k):
    n = min(len(a) for a in k)
    return [a[:n] for a in k]


def canavar(x, sr, p):
    x = S.kirp_sessiz(x.astype(np.float64))
    # ana katman: iri govde (bicimlendirici asagi) + derin perde, hece hizi hafif yavas; aralik 0.8 = daha duz, tehditkar
    a, sa = S.degistir(x, sr, p["bicim"], p["perde"], 0.8, p["sure"])
    # alt katman: daha da iri, sadece govde (900 Hz alti)
    b, sb = S.degistir(x, sr, p["bicim"] - 0.1, p["perde"] * 0.68, 0.7, p["sure"])
    a, b = esit(S.yeniden_ornekle(a, sa), S.yeniden_ornekle(b, sb))
    b = S.fft_suzgec(b, ust=900)
    n = len(a); t = np.arange(n) / SR
    env = S.zarf_takip(a, 0.006, 0.09)
    env = env / (np.percentile(env, 98) + 1e-9)
    # bogaz hirlamasi: 28-36 Hz arasi kayan, titrek genlik modulasyonu (vocal fry); sadece sesli kisimlarda
    fg = 32 + 4 * np.sin(2 * np.pi * 0.7 * t) + S.fft_suzgec(rng.normal(0, 1, n), None, 3) * 2.0
    faz = np.cumsum(2 * np.pi * fg / SR)
    am = (0.5 + 0.5 * np.sin(faz)) ** 1.6
    hirlama = a * (0.35 + 0.65 * am)
    # ust bant hiriltisi: doygun kopya
    hirilti = np.tanh(S.fft_suzgec(a, alt=1200, ust=5000) * 9) / 9
    # gogus govdesi
    govde = S.fft_suzgec(a, ust=180)
    # nefes: sozun zarfiyla sekillenen gurultu (1.5-6.5 kHz)
    nefes = S.fft_suzgec(rng.normal(0, 1, n), 1500, 6500) * np.clip(env, 0, 1) ** 1.3 * 0.25
    # oyunun kendi zombi homurtusu (Normal.wav), sozun zarfiyla: canavarin gogsunden gelen homurtu
    hom, hsr = oku(os.path.join(PROJE, "Assets", "Audio", "Enemy", "Normal.wav"))
    hom = S.yeniden_ornekle(hom.astype(np.float64), hsr)
    hom = np.tile(hom, int(np.ceil(n / len(hom))) + 1)[:n]
    hom = S.fft_suzgec(hom, 120, 2200) * np.clip(env, 0, 1) ** 0.8
    hom /= np.max(np.abs(hom)) + 1e-9
    y = a * 1.0 + b * p["alt"] + hirlama * p["hirlama"] + hirilti * p["hirilti"] + govde * p["govde"] + nefes * p["nefes"] + hom * p["homurtu"]
    y = S.raf(y, 6500, -8, yukari=True)
    y = S.raf(y, 160, 4, yukari=False)
    y = S.sikistir(S.normal(y), esik_db=-16, oran=3, makyaj_db=3)
    y = S.yanki(S.normal(y), sure=1.3, islak=0.22)
    y = S.kirp_sessiz(y, esik=0.004, on=0.02, son=0.35)
    return S.normal(y, 0.9)


if __name__ == "__main__":
    arg = sys.argv[1:]
    siddet = 2; ad = "boss_soz"
    if "--siddet" in arg:
        i = arg.index("--siddet"); siddet = int(arg[i + 1]); del arg[i:i + 2]
    if "--ad" in arg:
        i = arg.index("--ad"); ad = arg[i + 1]; del arg[i:i + 2]
    yol, cikti = arg[0], arg[1]
    os.makedirs(cikti, exist_ok=True)
    x, sr = oku(yol)
    y = canavar(x, sr, SIDDET[siddet])
    S.yaz(os.path.join(cikti, ad + ".wav"), y)
    z = S.cene_zarfi(y)
    open(os.path.join(cikti, ad + "_zarf.txt"), "w", encoding="ascii").write(" ".join("%.3f" % v for v in z))
    print("%s siddet %d: %.2f sn, zarf %d" % (ad, siddet, len(y) / SR, len(z)))
