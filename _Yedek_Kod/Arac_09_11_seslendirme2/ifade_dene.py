# birkac alternatif ifadeyi bir modelle (mms|piper) N deneme soyletip Whisper isabetini olcer. ses calmaz.
# kullanim: python -I ifade_dene.py <model> <N> <cikti> "ifade 1" "ifade 2" ...
import os, sys
import numpy as np
import onnxruntime as ort
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import sentez, asr

sys.stdout.reconfigure(encoding="utf-8")
model = sentez.MMS() if sys.argv[1] == "mms" else sentez.Piper()
N = int(sys.argv[2]); CIKTI = sys.argv[3]; os.makedirs(CIKTI, exist_ok=True)
tan = asr.Tanima(os.path.join(sentez.KOK, "whisper"))
for ifade in sys.argv[4:]:
    hh = []
    for n in range(N):
        ort.set_seed(7 + n)
        x, _ = model.cumle(ifade)
        sentez.yaz_wav(os.path.join(CIKTI, f"{ifade[:20].replace(' ', '_').replace('!', '')}_{n}.wav"), x, model.SR)
        y, lp = tan.yaz(x, model.SR)
        h = asr.hata_orani(ifade, y); hh.append(h)
        print(f"{ifade:24s} #{n} hata {h:4.2f} lp {lp:6.2f} | {y}", flush=True)
    print(f"  == {ifade}: ortalama {np.mean(hh):.3f}, kusursuz {sum(1 for h in hh if h == 0)}/{N}", flush=True)
