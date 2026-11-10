# secim 1. asama: harf hatasiz adaylari puanla, en iyi 3'unu oyun klibine isle (komuta telsiz / spiker salon, 44.1 kHz 16 bit).
# 2. asama son_sec.py: islenmis hali whisper (ekran karti) ile denetler, tutan ilk adayi secer. ses calmaz.
# kullanim: python -I isle3.py <aday klasoru> <cikti klasoru> [ad ...]   -> <cikti>/aday/<ad>__<n>.wav + <cikti>/sira.json
import json, os, sys, wave
import numpy as np
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
sys.path.insert(0, os.path.join(B, "arac")); sys.path.insert(0, os.path.join(B, "ses3"))
import asr, isle2
import satirlar3 as S

sys.stdout.reconfigure(encoding="utf-8")


def telsiz_hafif(x):
    # isle2.telsiz'in yumusagi: bant biraz genis, ikinci sikistirma ve doygunluk az (sert islem sesi yapay gosteriyordu)
    I = isle2
    x = I.kirp(x, 0.06, 0.15)
    y = I.hp(I.hp(x, 180), 180)
    y = I.lp(I.lp(y, 6500), 7500)
    y = I.tepe(y, 2300, 2.5, 0.9)
    y = I.tepe(y, 450, -1.5, 0.8)
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.9
    y = I.sikistir(y, -24, 3.0)
    y = I.sikistir(y, -18, 3.0, 0.002, 0.06)
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.9
    y = 0.8 * y + 0.2 * np.tanh(1.6 * y) / np.tanh(1.6)
    g = I.hp(I.lp(I.pembe(len(y)), 5000), 300)
    g = g / (np.sqrt(np.mean(g ** 2)) + 1e-9) * I.etkin_rms(y) * 10 ** (-42 / 20)
    y = y + g
    bas = I.squelch(0.07, True) * I.etkin_rms(y) * 1.2
    son = I.squelch(0.06, False) * I.etkin_rms(y) * 0.9
    a = len(bas) + int(0.025 * I.SR)
    aralik = (a, a + len(y))
    y = np.concatenate([bas, np.zeros(int(0.025 * I.SR)), y, np.zeros(int(0.02 * I.SR)), son])
    return y, -14.0, aralik


isle2.telsiz = telsiz_hafif


def puan(r, s, ex):
    # ses kalitesi (dnsmos) + tanima guveni; nefes / tuhaf ses ve asiri hiz / yavaslik cezasi; gergin satirda canli perde arti
    harf = len(" ".join(asr.sade(s["metin"])))
    hiz = harf / max(0.3, r["sure"])
    p = r["ovr"] + 0.5 * r["sig"] + 0.3 * r["lp"] - 4.0 * r["sentez"] - 2.0 * max(0.0, r["nefes"] - 0.1)
    p += (0.05 if ex >= 0.8 else 0.03) * min(r["yayilim"], 7.0)
    if hiz < 10: p -= 0.2 * (10 - hiz)
    if hiz > 19: p -= 0.2 * (hiz - 19)
    return round(p, 3)


if __name__ == "__main__":
    kok, cikti = sys.argv[1], sys.argv[2]
    secili = set(sys.argv[3:])
    os.makedirs(os.path.join(cikti, "aday"), exist_ok=True)
    sira_yol = os.path.join(cikti, "sira.json")
    sira = json.load(open(sira_yol, encoding="utf-8")) if os.path.exists(sira_yol) else {}
    for s in S.SATIRLAR:
        ad = s["ad"]
        if secili and ad not in secili: continue
        olcum = json.load(open(os.path.join(kok, ad, "olcum.json"), encoding="utf-8"))
        ayar = {str(a["n"]): a for a in json.load(open(os.path.join(kok, ad, "adaylar.json"), encoding="utf-8"))}
        hatasiz = [(n, r) for n, r in olcum.items() if r["hata"] == 0 and "sig" in r]
        sirali = sorted(hatasiz, key=lambda nr: -puan(nr[1], s, ayar[nr[0]]["ex"]))[:3]
        liste = []
        for n, r in sirali:
            y = isle2.isle(os.path.join(kok, ad, f"{ad}__{n}.wav"), s["karakter"], ad)
            yol = os.path.join(cikti, "aday", f"{ad}__{n}.wav")
            with wave.open(yol, "wb") as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(isle2.SR)
                w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
            liste.append(dict(n=n, puan=puan(r, s, ayar[n]["ex"]), ayar=ayar[n], ham=r, sinirlama_db=isle2.SINIRLAMA.get(ad), sure=round(len(y) / isle2.SR, 2)))
        sira[ad] = dict(metin=s["metin"], karakter=s["karakter"], hatasiz=len(hatasiz), toplam=len(olcum), adaylar=liste)
        json.dump(sira, open(sira_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print(f"{ad:18s} {len(hatasiz):2d}/{len(olcum)} hatasiz -> " + ", ".join(f"#{a['n']} ({a['puan']:.2f})" for a in liste), flush=True)
