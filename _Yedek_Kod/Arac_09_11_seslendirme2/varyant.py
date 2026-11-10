# fonem dizisi varyantlarini (G2P'yi atlayarak) Piper'a soyletir, her biri icin birkac tohum; Whisper isabetini olcer.
# kullanim: python -I varyant.py <cikti> <json: [[beklenen_metin, [fonem1, fonem2, ...]], ...]>
import json, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sentez, asr

sys.stdout.reconfigure(encoding="utf-8")
CIKTI = sys.argv[1]; os.makedirs(CIKTI, exist_ok=True)
isler = json.load(open(sys.argv[2], encoding="utf-8"))
TOHUM = int(sys.argv[3]) if len(sys.argv) > 3 else 3
p = sentez.Piper()
tan = asr.Tanima(os.path.join(sentez.KOK, "whisper"))
for beklenen, varyantlar in isler:
    for vi, fon in enumerate(varyantlar):
        hatalar, yazilar = [], []
        for t in range(TOHUM):
            ids = p.idler(fon)
            np.random.seed(1000 + t)
            x = p.s.run(None, {"input": np.array([ids], dtype=np.int64), "input_lengths": np.array([len(ids)], dtype=np.int64),
                               "scales": np.array([0.667, 1.0, 0.8], dtype=np.float32)})[0].reshape(-1).astype(np.float64)
            sentez.yaz_wav(os.path.join(CIKTI, f"{beklenen[:12]}_{vi}_{t}.wav".replace(" ", "_").replace("!", "").replace(".", "")), x, p.SR)
            y, lp = tan.yaz(x, p.SR)
            hatalar.append(asr.hata_orani(beklenen, y)); yazilar.append(y)
        print(f"{beklenen:28s} [{fon}]  ort hata {np.mean(hatalar):.2f}  | " + " / ".join(yazilar), flush=True)
