# 5. tur oyun klibi islemi. ses calmaz. venv python ile calisir (parselmouth + onnxruntime).
# once DERINLESTIRME (Praat PSOLA: perde medyani asagi, biçimlendirici asagi, sure korunur), sonra zincir:
# spiker: tok alt, net unsuz, sert sikistirma, doygunluk, ikizleme (14 ms) + yanki (85 ms) + kisa salon (kuyruk 0.6 sn: kombo takilmasin)
# komuta: yakin temiz ses (HP 90, 3 kHz +3 dB, sikistirma, kucuk oda), basta/sonda kisa telsiz tiki
# kullanim: python isle5.py <aday klasoru> <cikti> [--ilk n] [ad ...]  -> <cikti>/aday/<ad>__<n>.wav (ilk n, drama sirasiyla) + sira.json
import json, os, sys, wave, zlib
import numpy as np
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
sys.path.insert(0, os.path.join(B, "arac")); sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr, isle2, derin, drama
import satirlar5 as S

I = isle2
SR = I.SR
sys.stdout.reconfigure(encoding="utf-8")

# karakter basina derinlestirme: medyan Hz, biçimlendirici orani (< 1 daha buyuk govde), perde hareketi carpani
DERIN = {"spiker": (98.0, 0.90, 1.0), "komuta": (110.0, 0.95, 1.0)}


def gecik(y, ms, db):
    n = int(ms / 1000 * SR)
    return y + np.concatenate([np.zeros(n), y[:-n]]) * 10 ** (db / 20)


def spiker5(x):
    x = I.kirp(x, 0.03, 0.12)
    y = I.hp(x, 70)
    y = I.alt_raf(y, 130, 3.0)                    # tok alt (derin anons govdesi)
    y = I.tepe(y, 3000, 3.0, 0.9)                 # unsuz netligi
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.9
    y = I.sikistir(y, -20, 3.5)
    y = I.sikistir(y, -12, 6.0, 0.001, 0.05)      # hizli: anons sesi tok ve esit
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.9
    y = 0.70 * y + 0.30 * np.tanh(2.0 * y) / np.tanh(2.0)
    y = gecik(y, 14, -8.0)                        # ikizleme: buyuk / kalin
    y = gecik(y, 85, -15.0)                       # kisa yanki: arena hissi
    kuru = np.concatenate([y, np.zeros(int(0.6 * SR))])
    islak = I.katla(kuru, I.salon(1.2, 0.9))[:len(kuru)]
    islak = islak / (I.etkin_rms(islak) + 1e-9) * I.etkin_rms(y) * 10 ** (-13 / 20)
    out = kuru + islak
    k = int(0.35 * SR); out[-k:] *= np.linspace(1, 0, k) ** 2
    return out, -12.5, (0, len(y))


def komuta5(x):
    x = I.kirp(x, 0.05, 0.15)
    y = I.hp(I.hp(x, 90), 90)
    y = I.lp(y, 11000)
    y = I.tepe(y, 3000, 3.0, 0.9)
    y = I.tepe(y, 350, -1.5, 0.8)
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.9
    y = I.sikistir(y, -22, 3.0)
    y = I.sikistir(y, -15, 3.5, 0.002, 0.06)
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.9
    y = 0.9 * y + 0.1 * np.tanh(1.5 * y) / np.tanh(1.5)
    kuru = np.concatenate([y, np.zeros(int(0.5 * SR))])
    oda = I.katla(kuru, I.salon(0.6, 0.5))[:len(kuru)]
    oda = oda / (I.etkin_rms(oda) + 1e-9) * I.etkin_rms(y) * 10 ** (-20 / 20)
    y = kuru + oda
    k = int(0.3 * SR); y[-k:] *= np.linspace(1, 0, k) ** 2
    bas = I.squelch(0.05, True) * I.etkin_rms(y) * 0.7
    son = I.squelch(0.045, False) * I.etkin_rms(y) * 0.55
    a = len(bas) + int(0.02 * SR)
    aralik = (a, a + len(y))
    y = np.concatenate([bas, np.zeros(int(0.02 * SR)), y, np.zeros(int(0.015 * SR)), son])
    return y, -14.0, aralik


def isle(yol_ham, karakter, ad, ham=None):
    I.rng = np.random.default_rng(zlib.crc32(os.path.basename(yol_ham).encode("utf-8")))
    x, sr = asr.oku_wav(yol_ham)
    med, fo, ar = DERIN[karakter]
    try:
        x = derin.derin(x, sr, med, fo, ar)
    except Exception as e:
        print(f"   {ad}: derinlestirme basarisiz ({str(e)[:40]})"); return None
    x = x / (np.max(np.abs(x)) + 1e-9) * 0.9
    # derinlestirme saglam mi: perde hedefte, sesli oran ve hareket korunmus (PSOLA yuksek perdeli adayda bozulabiliyor)
    if karakter == "spiker":
        m = drama.olc(x.astype(np.float64), sr)
        r_aralik = ham["drama"]["f0_aralik_st"] if ham else 0.0
        r_sesli = ham["drama"].get("sesli_oran", 0.0) if ham else 0.0
        if not (80 <= m["f0_med"] <= 135) or m["sesli_oran"] < 0.6 * r_sesli or m["f0_aralik_st"] < 0.55 * r_aralik:
            print(f"   {ad}: derin hali tutarsiz (f0 {m['f0_med']} Hz, sesli {m['sesli_oran']}/{r_sesli}, aralik {m['f0_aralik_st']} / ham {r_aralik})"); return None
    x = asr.ornekle(x, sr, SR)
    y, hedef, aralik = spiker5(x) if karakter == "spiker" else komuta5(x)
    return I.seviye(y, hedef, ad, aralik)


def drama_puani(r, karakter):
    d = r["drama"]
    p = 0.30 * d["f0_aralik_st"] + 1.2 * d["yon_degisim_sn"] + 0.5 * d["f0_std_st"] + 0.06 * d["enerji_aralik_db"]
    p -= 6.0 * r.get("sentez", 0.0) + 3.0 * max(0.0, r.get("nefes", 0.0) - 0.1)
    p += 0.2 * r["lp"]
    hiz = d["hiz"] or 12
    if karakter == "spiker":
        # kisa ve keskin: 9-16 harf/sn, konusma 1.8 sn'yi gecmesin (derinlestirme sureyi degistirmez; kombo kuyrugu icin kisa olmali)
        if hiz < 9: p -= 0.9 * (9 - hiz)
        if hiz > 16: p -= 0.3 * (hiz - 16)
        if d["konusma_sure"] > 1.8: p -= 3.0 * (d["konusma_sure"] - 1.8)
        # ham perde hedefe yakin olsun: yuksek perdeli (haykiran) okumayi 9 yarim ton indirmek yapay iz birakiyor
        if d["f0_med"] > 130: p -= 0.12 * (d["f0_med"] - 130)
    else:
        if hiz < 9: p -= 0.2 * (9 - hiz)
        if hiz > 16: p -= 0.25 * (hiz - 16)
    return round(p, 3)


def uygunlar(kok, s):
    yo, ya = os.path.join(kok, s["ad"], "olcum.json"), os.path.join(kok, s["ad"], "adaylar.json")
    if not (os.path.exists(yo) and os.path.exists(ya)): return {}, {}, []
    olcum = json.load(open(yo, encoding="utf-8"))
    ayar = {str(a["n"]): a for a in json.load(open(ya, encoding="utf-8"))}
    olcum = {n: r for n, r in olcum.items() if n in ayar}
    uygun = [(n, r) for n, r in olcum.items() if r["hata"] == 0 and "sentez" in r and r["sentez"] < 0.10 and r.get("nefes", 0) < 0.25]
    return olcum, ayar, uygun


if __name__ == "__main__":
    arg = sys.argv[1:]
    ilk = 3
    if "--ilk" in arg:
        i = arg.index("--ilk"); ilk = int(arg[i + 1]); del arg[i:i + 2]
    kok, cikti = arg[0], arg[1]
    secili = set(arg[2:])
    os.makedirs(os.path.join(cikti, "aday"), exist_ok=True)
    sira_yol = os.path.join(cikti, "sira.json")
    sira = json.load(open(sira_yol, encoding="utf-8")) if os.path.exists(sira_yol) else {}
    for s in S.SATIRLAR:
        ad = s["ad"]
        if secili and ad not in secili: continue
        olcum, ayar, uygun = uygunlar(kok, s)
        if not olcum: print(f"{ad:18s} olcum yok, atlandi"); continue
        sirali = sorted(uygun, key=lambda nr: -drama_puani(nr[1], s["karakter"]))
        liste = []
        for n, r in sirali:
            if len(liste) >= ilk: break
            y = isle(os.path.join(kok, ad, f"{ad}__{n}.wav"), s["karakter"], ad, r)
            if y is None: continue
            yol = os.path.join(cikti, "aday", f"{ad}__{n}.wav")
            with wave.open(yol, "wb") as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
                w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
            liste.append(dict(n=n, puan=drama_puani(r, s["karakter"]), ayar=ayar[n], ham=r, sinirlama_db=I.SINIRLAMA.get(ad), sure=round(len(y) / SR, 2)))
        sira[ad] = dict(metin=s["metin"], karakter=s["karakter"], uygun=len(uygun), toplam=len(olcum), adaylar=liste)
        json.dump(sira, open(sira_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print(f"{ad:18s} {len(uygun):2d}/{len(olcum)} uygun -> " + ", ".join(f"#{a['n']} ({a['puan']:.2f})" for a in liste), flush=True)
