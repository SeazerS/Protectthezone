# 6. tur oyun klibi islemi: HAFIF. ses calmaz.
# 5. turdaki robotluk kaynaklari KALDIRILDI: PSOLA perde kaydirma (derinlestirme), 14 ms ikizleme (tarak suzgec = metalik robot tinisi),
# cift sert sikistirma, doygunluk, sentetik stil referansi. derinlik artik konusmacinin kendi tinisinden.
# spiker: tok alt +2 dB, unsuz netligi +2.5 dB, tek yumusak sikistirma, kisa salon (arena) kuyrugu 0.5 sn
# komuta: temiz yakin ses, tek yumusak sikistirma, cok kucuk oda (telsiz efekti yok)
# kullanim: python isle6.py <aday klasoru> <cikti> [--ilk n] [ad ...]  -> <cikti>/aday/<ad>__<n>.wav + sira.json (vurgu puani sirasiyla)
import json, os, sys, wave, zlib
import numpy as np
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
sys.path.insert(0, os.path.join(B, "arac")); sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr, isle2
import satirlar6 as S

I = isle2
SR = I.SR
sys.stdout.reconfigure(encoding="utf-8")


def tepe_norm(y, k=0.9): return y / (np.max(np.abs(y)) + 1e-9) * k


def ifade_sonu(x, sr, bosluk=0.2, en_az=0.35):
    """ilk ifadenin sonu: model ifadeden sonra bazen anlamsiz hece / tekrar ekliyor; en az 'bosluk' sn sessizlikte kes"""
    h = int(0.01 * sr)
    n = len(x) // h
    db = np.array([20 * np.log10(np.sqrt(np.mean(x[i * h:(i + 1) * h] ** 2)) + 1e-9) for i in range(n)])
    ses = db > db.max() - 28
    idx = np.nonzero(ses)[0]
    if len(idx) == 0: return len(x)
    bas = son = idx[0]; sessiz = 0
    for i in range(bas, n):
        if ses[i]: son = i; sessiz = 0
        else:
            sessiz += 1
            if sessiz * 0.01 >= bosluk and (son - bas) * 0.01 >= en_az: break
    return min(len(x), (son + 1) * h + int(0.06 * sr))


def spiker6(x):
    x = I.kirp(x, 0.03, 0.10)
    k = ifade_sonu(x, SR)
    x = x[:k].copy()
    f = int(0.04 * SR); x[-f:] *= np.linspace(1, 0, f)
    y = I.hp(x, 70)
    y = I.alt_raf(y, 140, 2.0)
    y = I.tepe(y, 3200, 2.5, 0.9)
    y = tepe_norm(y)
    y = I.sikistir(y, -18, 2.5, 0.003, 0.10)
    y = tepe_norm(y)
    kuru = np.concatenate([y, np.zeros(int(0.5 * SR))])
    islak = I.katla(kuru, I.salon(1.0, 0.8))[:len(kuru)]
    islak = islak / (I.etkin_rms(islak) + 1e-9) * I.etkin_rms(y) * 10 ** (-17 / 20)
    out = kuru + islak
    k = int(0.3 * SR); out[-k:] *= np.linspace(1, 0, k) ** 2
    return out, -12.5, (0, len(y))


def komuta6(x):
    x = I.kirp(x, 0.05, 0.15)
    y = I.hp(x, 85)
    y = I.lp(y, 12000)
    y = I.tepe(y, 3000, 2.0, 0.9)
    y = tepe_norm(y)
    y = I.sikistir(y, -20, 2.2, 0.004, 0.12)
    y = tepe_norm(y)
    kuru = np.concatenate([y, np.zeros(int(0.4 * SR))])
    oda = I.katla(kuru, I.salon(0.5, 0.4))[:len(kuru)]
    oda = oda / (I.etkin_rms(oda) + 1e-9) * I.etkin_rms(y) * 10 ** (-24 / 20)
    out = kuru + oda
    k = int(0.25 * SR); out[-k:] *= np.linspace(1, 0, k) ** 2
    return out, -14.0, (0, len(y))


def isle(yol_ham, karakter, ad):
    I.rng = np.random.default_rng(zlib.crc32(os.path.basename(yol_ham).encode("utf-8")))
    x, sr = asr.oku_wav(yol_ham)
    x = asr.ornekle(tepe_norm(x), sr, SR)
    y, hedef, aralik = spiker6(x) if karakter == "spiker" else komuta6(x)
    return I.seviye(y, hedef, ad, aralik)


def uygunlar(kok, s):
    yo, ya = os.path.join(kok, s["ad"], "olcum.json"), os.path.join(kok, s["ad"], "adaylar.json")
    if not (os.path.exists(yo) and os.path.exists(ya)): return {}, {}, []
    olcum = json.load(open(yo, encoding="utf-8"))
    ayar = {str(a["n"]): a for a in json.load(open(ya, encoding="utf-8"))}
    olcum = {n: r for n, r in olcum.items() if n in ayar}
    uygun = [(n, r) for n, r in olcum.items() if r["hata"] == 0 and r.get("sentez", 1.0) < 0.10 and r.get("nefes", 0) < 0.25]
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
        sirali = sorted(uygun, key=lambda nr: -nr[1]["puan"])
        liste = []
        for n, r in sirali[:ilk]:
            y = isle(os.path.join(kok, ad, f"{ad}__{n}.wav"), s["karakter"], ad)
            yol = os.path.join(cikti, "aday", f"{ad}__{n}.wav")
            with wave.open(yol, "wb") as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
                w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
            liste.append(dict(n=n, puan=r["puan"], ayar=ayar[n], ham=r, sinirlama_db=I.SINIRLAMA.get(ad), sure=round(len(y) / SR, 2)))
        sira[ad] = dict(metin=s["metin"], karakter=s["karakter"], uygun=len(uygun), toplam=len(olcum), adaylar=liste)
        json.dump(sira, open(sira_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print(f"{ad:18s} {len(uygun):2d}/{len(olcum)} uygun -> " + ", ".join(f"#{a['n']} ({a['puan']:.2f})" for a in liste), flush=True)
