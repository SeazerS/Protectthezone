# 4. tur oyun klibi islemi (numpy, isle2 yardimcilari). ses calmaz.
# spiker: %5 yavaslatma (daha derin, agir), hizli sikistirma, az doygunluk, ikizleme (18 ms, -9 dB), salon (1.6 sn, -14 dB), sinirlayici.
# komuta: dar telsiz bandi YOK; yakin temiz ses: HP 90, 3 kHz +3 dB, sikistirma, kucuk oda (-20 dB), basta/sonda kisa sessiz telsiz tiklamasi.
# secim: python -I isle4.py <aday klasoru> <cikti> [ad ...]  -> <cikti>/aday/<ad>__<n>.wav (ilk 3, drama sirasiyla) + sira.json
import json, os, sys, wave, zlib
import numpy as np
B = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad"
sys.path.insert(0, os.path.join(B, "arac")); sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import asr, isle2
import satirlar5 as S

I = isle2
SR = I.SR
sys.stdout.reconfigure(encoding="utf-8")


def gecik(y, ms, db):
    n = int(ms / 1000 * SR)
    return y + np.concatenate([np.zeros(n), y[:-n]]) * 10 ** (db / 20)


def spiker4(x):
    x = I.kirp(x, 0.03, 0.12)
    y = I.hp(x, 70)
    y = I.alt_raf(y, 160, 2.0)                    # tok alt
    y = I.tepe(y, 3200, 2.5, 0.9)                 # unsuz netligi
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.9
    y = I.sikistir(y, -20, 3.0)
    y = I.sikistir(y, -12, 6.0, 0.001, 0.05)      # hizli: anons sesi tok ve esit
    y = y / (np.max(np.abs(y)) + 1e-9) * 0.9
    y = 0.75 * y + 0.25 * np.tanh(1.8 * y) / np.tanh(1.8)
    y = gecik(y, 18, -9.0)                        # ikizleme: buyuk / kalin
    kuru = np.concatenate([y, np.zeros(int(0.9 * SR))])        # kuyruk kisa: siradaki duyuru beklemesin
    islak = I.katla(kuru, I.salon(1.4, 1.1))[:len(kuru)]
    islak = islak / (I.etkin_rms(islak) + 1e-9) * I.etkin_rms(y) * 10 ** (-14 / 20)
    out = kuru + islak
    k = int(0.45 * SR); out[-k:] *= np.linspace(1, 0, k) ** 2
    return out, -13.0, (0, len(y))


def komuta4(x):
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
    # kisa, sessiz telsiz acilis / kapanis tiklamasi (hala telsiz cagrisi okunsun)
    bas = I.squelch(0.05, True) * I.etkin_rms(y) * 0.7
    son = I.squelch(0.045, False) * I.etkin_rms(y) * 0.55
    a = len(bas) + int(0.02 * SR)
    aralik = (a, a + len(y))
    y = np.concatenate([bas, np.zeros(int(0.02 * SR)), y, np.zeros(int(0.015 * SR)), son])
    return y, -14.0, aralik


def isle(yol_ham, karakter, ad):
    I.rng = np.random.default_rng(zlib.crc32(os.path.basename(yol_ham).encode("utf-8")))
    x, sr = asr.oku_wav(yol_ham)
    if karakter == "spiker":
        x = asr.ornekle(x, sr, int(round(sr * 1.05)))     # %5 yavas: ayni orneklemede calinca daha derin ve agir
    x = asr.ornekle(x, sr, SR)
    y, hedef, aralik = spiker4(x) if karakter == "spiker" else komuta4(x)
    return I.seviye(y, hedef, ad, aralik)


def drama_puani(r, karakter):
    d = r["drama"]
    p = 0.30 * d["f0_aralik_st"] + 1.2 * d["yon_degisim_sn"] + 0.5 * d["f0_std_st"] + 0.06 * d["enerji_aralik_db"]
    p -= 6.0 * r.get("sentez", 0.0) + 3.0 * max(0.0, r.get("nefes", 0.0) - 0.1)
    p += 0.2 * r["lp"]
    hiz = d["hiz"] or 12
    if karakter == "spiker":
        # anons: vurgulu ama kisa (seri duyurusu kuyrugu kilitlemesin): 7-14 harf/sn bandi, uzatilmis okuma sert ceza
        if hiz < 7: p -= 0.8 * (7 - hiz)
        if hiz > 14: p -= 0.3 * (hiz - 14)
        if d["konusma_sure"] > 2.2: p -= 2.0 * (d["konusma_sure"] - 2.2)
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


def referans_sec(kok, satirlar):
    # karakter basina TEK referans (ses tutarli kalsin): once kapsama (uygun adayi olan satir sayisi), sonra satir basi en iyi
    # drama puani ortalamasi; spiker ve komuta farkli konusmaci olsun
    ozet = {}
    for s in satirlar:
        _, ayar, uygun = uygunlar(kok, s)
        for ref in {a["ref"] for a in ayar.values()}:
            puanlar = [drama_puani(r, s["karakter"]) for n, r in uygun if ayar[n]["ref"] == ref]
            o = ozet.setdefault((s["karakter"], ref), dict(kapsama=0, toplam=0, puan=[]))
            o["toplam"] += 1
            if puanlar: o["kapsama"] += 1; o["puan"].append(max(puanlar))
    def konusmaci(ref):
        j = os.path.join(S.REF_KLASOR, ref[:-4] + ".json")
        return json.load(open(j, encoding="utf-8")).get("konusmaci", ref) if os.path.exists(j) else ref
    secim = {}
    for kar in ("spiker", "komuta"):
        adaylar = [(k[1], o) for k, o in ozet.items() if k[0] == kar]
        adaylar.sort(key=lambda ro: (-ro[1]["kapsama"], -(sum(ro[1]["puan"]) / max(1, len(ro[1]["puan"])))))
        for ref, o in adaylar:
            if any(konusmaci(ref) == konusmaci(v) for v in secim.values()): continue
            secim[kar] = ref; break
        for ref, o in adaylar:
            print(f"  {kar:7s} {ref:22s} kapsama {o['kapsama']}/{o['toplam']} ort puan {sum(o['puan'])/max(1,len(o['puan'])):.2f}{'  <- secildi' if secim.get(kar) == ref else ''}")
    return secim


if __name__ == "__main__":
    arg = sys.argv[1:]
    ilk = 3
    if "--ilk" in arg:   # satir basina islenecek aday sayisi
        i = arg.index("--ilk"); ilk = int(arg[i + 1]); del arg[i:i + 2]
    kok, cikti = arg[0], arg[1]
    secili = set(arg[2:])
    os.makedirs(os.path.join(cikti, "aday"), exist_ok=True)
    sira_yol = os.path.join(cikti, "sira.json")
    sira = json.load(open(sira_yol, encoding="utf-8")) if os.path.exists(sira_yol) else {}
    ref_secim = referans_sec(kok, S.SATIRLAR)
    json.dump(ref_secim, open(os.path.join(cikti, "referans_secimi.json"), "w", encoding="utf-8"), indent=1)
    for s in S.SATIRLAR:
        ad = s["ad"]
        if secili and ad not in secili: continue
        olcum, ayar, uygun = uygunlar(kok, s)
        if not olcum: print(f"{ad:18s} olcum yok, atlandi"); continue
        uygun = [(n, r) for n, r in uygun if ayar[n]["ref"] == ref_secim.get(s["karakter"])]
        sirali = sorted(uygun, key=lambda nr: -drama_puani(nr[1], s["karakter"]))[:ilk]
        liste = []
        for n, r in sirali:
            y = isle(os.path.join(kok, ad, f"{ad}__{n}.wav"), s["karakter"], ad)
            yol = os.path.join(cikti, "aday", f"{ad}__{n}.wav")
            with wave.open(yol, "wb") as w:
                w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
                w.writeframes((np.clip(y, -1, 1) * 32767).astype("<i2").tobytes())
            liste.append(dict(n=n, puan=drama_puani(r, s["karakter"]), ayar=ayar[n], ham=r, sinirlama_db=I.SINIRLAMA.get(ad), sure=round(len(y) / SR, 2)))
        sira[ad] = dict(metin=s["metin"], karakter=s["karakter"], uygun=len(uygun), toplam=len(olcum), adaylar=liste)
        json.dump(sira, open(sira_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print(f"{ad:18s} {len(uygun):2d}/{len(olcum)} uygun -> " + ", ".join(f"#{a['n']} ({a['puan']:.2f})" for a in liste), flush=True)
