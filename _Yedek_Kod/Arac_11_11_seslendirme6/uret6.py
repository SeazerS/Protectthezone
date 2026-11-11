# 6. tur aday uretimi: chatterbox (ekran karti), referans GERCEK insan kaydi (FLEURS id). ses calmaz, wav yazar.
# kullanim: python uret6.py <cikti> <parca> <parca_say> --ref spiker=<id> --ref komuta=<id> [ad ...]
import json, os, sys, time, wave
os.environ.setdefault("HF_HOME", r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\hf")
import numpy as np
import torch
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import satirlar6 as S
from chatterbox.mtl_tts import ChatterboxMultilingualTTS

KLASOR = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\referans_ses\fleurs_dev\dev"
sys.stdout.reconfigure(encoding="utf-8")


def tr_kucuk(s): return s.replace("İ", "i").replace("I", "ı").lower()


def yaz(yol, x, sr):
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(np.asarray(x, dtype=np.float64).reshape(-1), -1, 1) * 32767).astype("<i2").tobytes())


arg = sys.argv[1:]
ref = {}
while "--ref" in arg:
    i = arg.index("--ref"); k, v = arg[i + 1].split("=", 1); ref[k] = os.path.join(KLASOR, v + ".wav"); del arg[i:i + 2]
# --ek k: ayni ayarlar k kez daha, yeni tohumla ve biraz dusuk duyguyla (telaffuzu zor satirlar icin)
ek = 0
if "--ek" in arg:
    i = arg.index("--ek"); ek = int(arg[i + 1]); del arg[i:i + 2]
cikti, parca, parca_say = arg[0], int(arg[1]), int(arg[2])
secili = set(arg[3:])
m = ChatterboxMultilingualTTS.from_pretrained(device="cuda")
son = None
satirlar = [s for s in S.SATIRLAR if not secili or s["ad"] in secili]
for i, s in enumerate(satirlar):
    if i % parca_say != parca: continue
    ad = s["ad"]
    d = os.path.join(cikti, ad); os.makedirs(d, exist_ok=True)
    kayit_yol = os.path.join(d, "adaylar.json")
    kayit = json.load(open(kayit_yol, encoding="utf-8")) if os.path.exists(kayit_yol) else []
    r = ref[s["karakter"]]
    ayarlar = list(s["ayarlar"]) + [dict(a, tohum=a["tohum"] + 100 * (j + 1), ex=round(a["ex"] * 0.85, 2)) for j in range(ek) for a in s["ayarlar"]]
    for n, a in enumerate(ayarlar):
        yol = os.path.join(d, f"{ad}__{n}.wav")
        if os.path.exists(yol): continue
        if son != (r, a["ex"]):
            m.prepare_conditionals(r, exaggeration=a["ex"]); son = (r, a["ex"])
        torch.manual_seed(a["tohum"])
        t = time.time()
        x = m.generate(tr_kucuk(s["metin"]), language_id="tr", exaggeration=a["ex"], cfg_weight=a["cfg"], temperature=a["sicaklik"]).squeeze().cpu().numpy()
        yaz(yol, x, m.sr)
        kayit.append(dict(n=n, **a, metin=s["metin"], ref=os.path.basename(r), sure=round(len(x) / m.sr, 2), sn=round(time.time() - t, 1)))
        json.dump(kayit, open(kayit_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
        print(f"{ad} #{n} ex {a['ex']} cfg {a['cfg']} -> {len(x)/m.sr:.2f} sn ({time.time()-t:.1f} sn)", flush=True)
