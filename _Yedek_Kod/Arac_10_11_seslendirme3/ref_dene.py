# referans ses denemesi: her aday referansla iki satir, iki tohum. ses calmaz, wav yazar.
# kullanim: python ref_dene.py <cikti> <ref klasoru> <ad1,ad2,...|varsayilan>
import os, sys, time
os.environ.setdefault("HF_HOME", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "hf"))
import numpy as np
import torch
from chatterbox.mtl_tts import ChatterboxMultilingualTTS
import wave


def yaz(yol, x, sr):
    x = np.asarray(x, dtype=np.float64).reshape(-1)
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())


cikti, klasor, adlar = sys.argv[1], sys.argv[2], sys.argv[3].split(",")
os.makedirs(cikti, exist_ok=True)
m = ChatterboxMultilingualTTS.from_pretrained(device="cuda")
SATIR = {"A": "Savunma kritik! Jeneratörü onar, hemen!", "B": "Birinci dalga. İlk temas. Savunma hattını tut."}
for ad in adlar:
    ref = None if ad == "varsayilan" else os.path.join(klasor, ad + ".wav")
    kisa = ad[:6]
    for sk, metin in SATIR.items():
        for tohum in (0, 1):
            torch.manual_seed(tohum)
            t = time.time()
            wav = m.generate(metin, language_id="tr", audio_prompt_path=ref, exaggeration=0.65, cfg_weight=0.5)
            x = wav.squeeze().cpu().numpy()
            yaz(os.path.join(cikti, f"{kisa}_{sk}{tohum}.wav"), x, m.sr)
            print(f"{kisa} {sk}{tohum} {len(x)/m.sr:.2f} sn ({time.time()-t:.1f} sn)", flush=True)
