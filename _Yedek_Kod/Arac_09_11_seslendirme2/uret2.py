# seslendirme uretimi v2: her satir icin birkac deneme (tohum + noktalama), Whisper ile yaziya dokup en dogru olani secer.
# kullanim: python -I uret2.py <cikti_klasoru> <spiker_modeli: mms|piper> <deneme_sayisi> [ad ...]
# cikti: <cikti>/ham/<ad>__<n>.wav (adaylar), <cikti>/secim.json (secilen + butun adaylarin yazisi). ses calmaz.
import json, os, sys, time
import numpy as np
import onnxruntime as ort
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sentez, asr, satirlar

sys.stdout.reconfigure(encoding="utf-8")
CIKTI, SPIKER, DENEME = sys.argv[1], sys.argv[2], int(sys.argv[3])
SECILI = set(sys.argv[4:])
os.makedirs(os.path.join(CIKTI, "ham"), exist_ok=True)
piper = sentez.Piper()
mms = sentez.MMS() if SPIKER == "mms" else None
tan = asr.Tanima(os.path.join(sentez.KOK, "whisper"))
secim_yol = os.path.join(CIKTI, "secim.json")
secim = json.load(open(secim_yol, encoding="utf-8")) if os.path.exists(secim_yol) else {}

# karakter ayarlari: komuta biraz daha canli (gurultu), sure cesitliligi dogal
AYAR = {"komuta": dict(gurultu=0.72, sure_gurultu=0.8), "spiker": dict(gurultu=0.75, sure_gurultu=0.85)}


def sentezle(model, metin, hiz, ara, tohum, ayar):
    parcalar = []
    for i, c in enumerate(sentez.cumleler(metin)):
        ort.set_seed(tohum * 101 + i)
        if model is piper:
            x, _ = piper.cumle(c, hiz=hiz, **ayar)
        else:
            x, _ = mms.cumle(c)
        parcalar.append(x)
        parcalar.append(np.zeros(int(ara * model.SR)))
    return np.concatenate(parcalar[:-1]) if len(parcalar) > 1 else parcalar[0]


for ad, karakter, metin, hiz, ara in satirlar.SATIRLAR:
    if SECILI and ad not in SECILI: continue
    model = piper if (karakter == "komuta" or SPIKER == "piper") else mms
    adaylar = []
    for n in range(DENEME):
        # tek denemelerde ! yerine . (unlem son unsuzu yutabiliyor: olculdu); cift denemeler unlemli
        soylenen = metin if (n % 2 == 0 or "!" not in metin) else metin.replace("!", ".")
        t = time.time()
        x = sentezle(model, soylenen, hiz, ara, 7 + n, AYAR[karakter])
        yol = os.path.join(CIKTI, "ham", f"{ad}__{n}.wav")
        sentez.yaz_wav(yol, x, model.SR)
        yazi, lp = tan.yaz(x, model.SR)
        h = asr.hata_orani(metin, yazi)
        adaylar.append({"n": n, "yazi": yazi, "hata": round(h, 3), "lp": round(lp, 3), "unlem": "!" in soylenen,
                        "sure": round(len(x) / model.SR, 2), "model": "piper" if model is piper else "mms", "tohum": 7 + n})
        print(f"{ad:18s} #{n} hata {h:4.2f} lp {lp:6.2f} {'!' if '!' in soylenen else '.'} | {yazi}   ({time.time() - t:.0f} sn)", flush=True)
    # secim: once harf hatasi, esitse unlemli (gerilim), sonra tanima guveni
    en = min(adaylar, key=lambda a: (a["hata"], 0 if a["unlem"] else 1, -a["lp"]))
    secim[ad] = {"karakter": karakter, "metin": metin, "secilen": en["n"], "adaylar": adaylar, "sr": piper.SR if model is piper else mms.SR}
    json.dump(secim, open(secim_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    print(f"  >> {ad}: #{en['n']} (hata {en['hata']}, lp {en['lp']})", flush=True)
