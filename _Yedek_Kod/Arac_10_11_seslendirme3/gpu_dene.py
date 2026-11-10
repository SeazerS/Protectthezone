# chatterbox ekran kartinda (rocm): hiz ve ilk ornekler. ses calmaz, wav yazar.
import os, sys, time
os.environ.setdefault("HF_HOME", os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "hf"))
import numpy as np
import torch
from chatterbox.mtl_tts import ChatterboxMultilingualTTS
import wave


def yaz(yol, x, sr):
    x = np.asarray(x, dtype=np.float64).reshape(-1)
    x = x / max(1e-9, np.max(np.abs(x))) * 0.9
    with wave.open(yol, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(sr)
        w.writeframes((np.clip(x, -1, 1) * 32767).astype("<i2").tobytes())


cikti = sys.argv[1]
os.makedirs(cikti, exist_ok=True)
t = time.time()
m = ChatterboxMultilingualTTS.from_pretrained(device="cuda")
print("yuklendi %.1f sn" % (time.time() - t), flush=True)
for i in range(3):
    torch.manual_seed(i)
    t = time.time()
    wav = m.generate("Birinci dalga. İlk temas. Savunma hattını tut.", language_id="tr", exaggeration=0.5, cfg_weight=0.5)
    torch.cuda.synchronize()
    x = wav.squeeze().cpu().numpy()
    yaz(os.path.join(cikti, f"gpu_{i}.wav"), x, m.sr)
    print(f"{i}: {len(x)/m.sr:.2f} sn ses, {time.time()-t:.1f} sn surdu", flush=True)
