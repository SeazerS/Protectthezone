# boss sozu adaylari: chatterbox (ekran karti), referans GERCEK insan kaydi (FLEURS, derin erkek). ses calmaz, wav yazar.
# kullanim: python soz_uret.py <cikti>
import json, os, sys, time, wave
os.environ.setdefault("HF_HOME", r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\hf")
os.environ.setdefault("HF_HUB_OFFLINE", "1")
import numpy as np
import torch
from chatterbox.mtl_tts import ChatterboxMultilingualTTS

sys.stdout.reconfigure(encoding="utf-8")
KLASOR = r"C:\Users\saban\AppData\Local\Temp\claude\9a57fe988a82ea0e\f28d9b7a-03aa-4d42-9d6e-42387737441c\scratchpad\referans_ses\fleurs_dev\dev"
REFLER = {"derin98": "9440291734787576132", "derin94": "3490740693686601995"}
METINLER = {"duz": "son ışık da sönecek.", "duraksa": "son ışık da... sönecek."}
AYARLAR = [(0.35, 0.3), (0.5, 0.3), (0.65, 0.35), (0.5, 0.45), (0.8, 0.3)]
TOHUMLAR = [11, 23]


def yaz(yol, x, sr):
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(np.asarray(x, dtype=np.float64).reshape(-1), -1, 1) * 32767).astype("<i2").tobytes())


cikti = sys.argv[1]
os.makedirs(cikti, exist_ok=True)
kayit_yol = os.path.join(cikti, "adaylar.json")
kayit = json.load(open(kayit_yol, encoding="utf-8")) if os.path.exists(kayit_yol) else []
m = ChatterboxMultilingualTTS.from_pretrained(device="cuda")
son = None
for rad, rid in REFLER.items():
    ref = os.path.join(KLASOR, rid + ".wav")
    for mad, metin in METINLER.items():
        for ex, cfg in AYARLAR:
            for tohum in TOHUMLAR:
                ad = f"{rad}_{mad}_e{int(ex*100)}_c{int(cfg*100)}_s{tohum}"
                yol = os.path.join(cikti, ad + ".wav")
                if os.path.exists(yol):
                    continue
                if son != (ref, ex):
                    m.prepare_conditionals(ref, exaggeration=ex); son = (ref, ex)
                torch.manual_seed(tohum)
                t = time.time()
                x = m.generate(metin, language_id="tr", exaggeration=ex, cfg_weight=cfg, temperature=0.7).squeeze().cpu().numpy()
                yaz(yol, x, m.sr)
                kayit.append(dict(ad=ad, ref=rad, metin=metin, ex=ex, cfg=cfg, tohum=tohum, sure=round(len(x) / m.sr, 2)))
                json.dump(kayit, open(kayit_yol, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
                print(f"{ad} -> {len(x)/m.sr:.2f} sn ({time.time()-t:.1f} sn)", flush=True)
