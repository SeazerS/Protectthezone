# iki modeli ayni satirlarla dener, Whisper ile geri yazar, harf hata oranini olcer. ses calmaz.
import os, sys, time
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sentez, asr

sys.stdout.reconfigure(encoding="utf-8")
CIKTI = sys.argv[1]
os.makedirs(CIKTI, exist_ok=True)
SATIRLAR = [
    ("seri_cifte", "Çifte!"), ("seri_uclu", "Üçlü!"), ("seri_katliam", "Katliam!"), ("seri_durdurulamaz", "Durdurulamaz!"),
    ("seri_ordu", "Tek kişilik ordu!"), ("kafadan", "Kafadan!"), ("uzak_atis", "Uzak atış!"),
    ("dalga_2", "İkinci dalga. Karantina ihlali. Daha kalabalıklar, daha hızlılar."),
    ("savunma_kritik", "Savunma kritik! Jeneratörü onar, hemen!"),
    ("yanki_dogus", "Yankı protokolü devrede. Önceki halin sahada, yanında savaşıyor."),
]
tan = asr.Tanima(os.path.join(sentez.KOK, "whisper"))
modeller = [("piper", sentez.Piper()), ("mms", sentez.MMS())]
toplam = {m: [] for m, _ in modeller}
for ad, metin in SATIRLAR:
    for mad, m in modeller:
        parcalar = []
        for c in sentez.cumleler(metin):
            x, fon = m.cumle(c)
            parcalar += [x, np.zeros(int(0.25 * m.SR))]
        x = np.concatenate(parcalar)
        sentez.yaz_wav(os.path.join(CIKTI, f"{mad}_{ad}.wav"), x, m.SR)
        t = time.time()
        yazi, lp = tan.yaz(x, m.SR)
        h = asr.hata_orani(metin, yazi)
        toplam[mad].append(h)
        print(f"{mad:6s} {ad:18s} hata {h:5.2f} lp {lp:6.2f} | {yazi}", flush=True)
for mad in toplam:
    print(mad, "ortalama harf hatasi", round(float(np.mean(toplam[mad])), 3))
